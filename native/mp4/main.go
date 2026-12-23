// dimmux rewrites a progressive MP4 with baseline H.264 samples from Media Foundation.
// Audio packets are copied verbatim. Never replace or modify the input.
package main

import (
	"bytes"
	"crypto/sha256"
	"errors"
	"fmt"
	"io"
	"math"
	"os"
	"sort"

	"github.com/Eyevinn/mp4ff/aac"

	"github.com/Eyevinn/mp4ff/avc"

	"github.com/Eyevinn/mp4ff/mp4"
)

var unsupported = errors.New("unsupported MP4")
var invalid = errors.New("invalid sample tables")

type chunk struct {
	offset, length uint64
	entry          *uint32
	count          uint32
	video          bool
}
type movie struct {
	file   *mp4.File
	video  *mp4.TrakBox
	frames uint32
	chunks []chunk
}

func inspect(in *os.File, reference *movie) (*movie, error) {
	f, err := mp4.DecodeFile(in, mp4.WithDecodeMode(mp4.DecModeLazyMdat))
	if err != nil {
		return nil, err
	}
	if f.IsFragmented() || f.Ftyp == nil || f.Moov == nil || f.Mdat == nil {
		return nil, unsupported
	}
	m := &movie{file: f}
	for _, box := range f.Children {
		switch box.Type() {
		case "ftyp", "moov", "mdat", "free", "skip":
		case "uuid":
			if reference == nil {
				return nil, unsupported
			}
		default:
			return nil, unsupported
		}
	}
	for _, t := range f.Moov.Traks {
		if t.Mdia == nil || t.Mdia.Minf == nil || t.Mdia.Hdlr == nil || t.Tkhd == nil || t.Mdia.Mdhd == nil {
			return nil, invalid
		}
		s := t.Mdia.Minf.Stbl
		if s == nil || s.Stsd == nil || s.Stsz == nil || s.Stts == nil || s.Stsc == nil {
			return nil, invalid
		}
		// The MF sink can use 64-bit chunk offsets even for small files.
		if reference != nil && s.Co64 != nil && s.Stco == nil {
			s.Stco = &mp4.StcoBox{}
			for _, offset := range s.Co64.ChunkOffset {
				if offset > math.MaxUint32 {
					return nil, unsupported
				}
				s.Stco.ChunkOffset = append(s.Stco.ChunkOffset, uint32(offset))
			}
			s.Co64 = nil
		}
		n := s.Stsz.GetNrSamples()
		if len(s.Stsz.SampleSize) > 0 && len(s.Stsz.SampleSize) != int(s.Stsz.SampleNumber) {
			return nil, invalid
		}
		if s.Stsd.SampleCount != 1 || s.Stco == nil || s.Co64 != nil || s.Saio != nil || s.Saiz != nil || n == 0 || n > 10000000 {
			return nil, unsupported
		}
		video := t.Mdia.Hdlr.HandlerType == "vide"
		if video {
			if m.video != nil || t.Tkhd.Matrix != mp4.UnityMatrix() && t.Tkhd.Matrix != [9]int32{} {
				return nil, unsupported
			}
			v := s.Stsd.AvcX
			if v == nil || v.Width == 0 || v.Height == 0 || v.Width%2 != 0 || v.Height%2 != 0 || v.DataReferenceIndex != 1 {
				return nil, unsupported
			}
			if v.Type() != "avc1" || v.AvcC == nil || len(v.AvcC.SPSnalus) != 1 {
				return nil, unsupported
			}
			profile, err := avc.ParseSPSNALUnit(v.AvcC.SPSnalus[0], true)
			if err != nil {
				return nil, err
			}
			if reference != nil && profile.Profile != 66 {
				return nil, unsupported
			}
			if profile.Width != uint(v.Width) || profile.Height != uint(v.Height) || !profile.FrameMbsOnlyFlag || profile.BitDepthLumaMinus8 != 0 || profile.BitDepthChromaMinus8 != 0 || profile.ChromaFormatIDC != 1 {
				return nil, unsupported
			}
			if u := profile.VUI; u != nil && (u.VideoFullRangeFlag || u.ColourPrimaries == 9 || u.TransferCharacteristics > 6) {
				return nil, unsupported
			}
			for _, b := range v.Children {
				switch b.Type() {
				case "avcC", "btrt", "pasp":
				case "colr":
					c, ok := b.(*mp4.ColrBox)
					if !ok || c.FullRangeFlag || c.ColorPrimaries == 9 || c.TransferCharacteristics > 6 || len(c.ICCProfile) > 0 {
						return nil, unsupported
					}
				default:
					return nil, unsupported
				}
			}
			if reference != nil {
				if n != reference.frames || len(f.Moov.Traks) != 1 {
					return nil, invalid
				}
				if err := intermediateTiming(reference.video, t, n); err != nil {
					return nil, err
				}
			} else if err := timeline(t, n); err != nil {
				return nil, err
			}
			m.video = t
			m.frames = n
		} else if t.Mdia.Hdlr.HandlerType != "soun" || s.Stsd.Mp4a == nil || s.Stsd.Mp4a.DataReferenceIndex != 1 {
			return nil, unsupported
		}
		if !video {
			e := s.Stsd.Mp4a.Esds
			if e == nil || e.DecConfigDescriptor == nil || e.DecConfigDescriptor.ObjectType != 0x40 || e.DecConfigDescriptor.DecSpecificInfo == nil {
				return nil, unsupported
			}
			cfg, err := aac.DecodeAudioSpecificConfigHeader(bytes.NewReader(e.DecConfigDescriptor.DecSpecificInfo.DecConfig))
			if err != nil || cfg.ObjectType != 2 && cfg.ObjectType != 5 && cfg.ObjectType != 29 {
				return nil, unsupported
			}
		}
		var next uint32 = 1
		var last uint64
		for i, offset := range s.Stco.ChunkOffset {
			c, err := s.Stsc.GetChunk(uint32(i + 1))
			if err != nil || s.Stsc.GetSampleDescriptionID(i+1) != 1 || c.StartSampleNr != next || c.NrSamples > n+1-next || uint64(offset) < last {
				return nil, invalid
			}
			next += c.NrSamples
			size, err := s.Stsz.GetTotalSampleSize(c.StartSampleNr, next-1)
			if err != nil || size == 0 {
				return nil, invalid
			}
			last = uint64(offset) + size
			m.chunks = append(m.chunks, chunk{uint64(offset), size, &s.Stco.ChunkOffset[i], c.NrSamples, video})
		}
		if next != n+1 {
			return nil, invalid
		}
	}
	if m.video == nil {
		return nil, unsupported
	}
	sort.Slice(m.chunks, func(i, j int) bool { return m.chunks[i].offset < m.chunks[j].offset })
	end := f.Mdat.PayloadAbsoluteOffset()
	limit := end + f.Mdat.GetLazyDataSize()
	stat, err := in.Stat()
	if err != nil || limit > uint64(stat.Size()) {
		return nil, invalid
	}
	for _, c := range m.chunks {
		if c.offset < end || c.offset+c.length > limit {
			return nil, invalid
		}
		end = c.offset + c.length
	}
	return m, nil
}

// H.264 decode order may differ from display order. Only discard ctts after
// proving the original presentation timestamps form the same zero-based grid.
func timeline(t *mp4.TrakBox, n uint32) error {
	s := t.Mdia.Minf.Stbl
	if len(s.Stts.SampleCount) != 1 || s.Stts.SampleCount[0] != n || s.Stts.SampleTimeDelta[0] == 0 {
		return unsupported
	}
	delta := int64(s.Stts.SampleTimeDelta[0])
	if uint64(delta)*uint64(n) != t.Mdia.Mdhd.Duration || t.Mdia.Mdhd.Timescale == 0 {
		return unsupported
	}
	var shift int64
	if t.Edts != nil {
		if len(t.Edts.Elst) != 1 || len(t.Edts.Elst[0].Entries) != 1 {
			return unsupported
		}
		e := t.Edts.Elst[0].Entries[0]
		if e.MediaRateInteger != 1 || e.MediaRateFraction != 0 || e.MediaTime < 0 || e.MediaTime > 1<<32 {
			return unsupported
		}
		shift = e.MediaTime
	}
	if s.Ctts == nil {
		if shift != 0 {
			return unsupported
		}
		return nil
	}
	offsets, err := s.Ctts.CompositionTimeOffsets(n)
	if err != nil {
		return err
	}
	seen := make([]bool, n)
	for i, v := range offsets {
		pts := int64(i)*delta + int64(v) - shift
		k := pts / delta
		if pts < 0 || pts%delta != 0 || k >= int64(n) || seen[k] {
			return unsupported
		}
		seen[k] = true
	}
	return nil
}

func (m *movie) bitrate() uint64 {
	var size uint64
	for _, c := range m.chunks {
		if c.video {
			size += c.length
		}
	}
	h := m.video.Mdia.Mdhd
	return uint64(math.Round(8 * float64(size) * float64(h.Timescale) / float64(h.Duration)))
}

// A SinkWriter may round each endpoint on its 100-ns clock. Compare
// accumulated sample boundaries against the original rational timeline.
// Reject frame reordering or a drift exceeding one millisecond.
func intermediateTiming(original, encoded *mp4.TrakBox, n uint32) error {
	s := encoded.Mdia.Minf.Stbl
	if encoded.Edts != nil {
		if len(encoded.Edts.Elst) != 1 || len(encoded.Edts.Elst[0].Entries) != 1 {
			return unsupported
		}
		e := encoded.Edts.Elst[0].Entries[0]
		if e.MediaTime != 0 || e.MediaRateInteger != 1 || e.MediaRateFraction != 0 {
			return unsupported
		}
	}
	if s.Ctts != nil {
		offsets, err := s.Ctts.CompositionTimeOffsets(n)
		if err != nil {
			return err
		}
		for _, v := range offsets {
			if v != 0 {
				return unsupported
			}
		}
	}
	if s.Stss != nil {
		var last uint32
		for _, k := range s.Stss.SampleNumber {
			if k <= last || k > n || last == 0 && k != 1 {
				return invalid
			}
			last = k
		}
		if last == 0 {
			return invalid
		}
	}
	scale := float64(encoded.Mdia.Mdhd.Timescale)
	if scale == 0 {
		return invalid
	}
	period := float64(original.Mdia.Minf.Stbl.Stts.SampleTimeDelta[0]) / float64(original.Mdia.Mdhd.Timescale)
	var ticks uint64
	var sample uint32
	for i, count := range s.Stts.SampleCount {
		d := s.Stts.SampleTimeDelta[i]
		if count == 0 || count > n-sample || d == 0 {
			return invalid
		}
		ticks += uint64(d) * uint64(count)
		sample += count
		// Within one stts run drift is linear, so checking its endpoints suffices.
		if math.Abs(float64(ticks)/scale-float64(sample)*period) > 0.001 {
			return errors.New("intermediate video timing mismatch")
		}
	}
	if sample != n {
		return invalid
	}
	return nil
}

// Retain original stts, sample-to-chunk mapping, audio and track metadata.
// Consume encoded samples in display order regardless of MF chunk boundaries.
func (m *movie) replaceVideo(encoded *movie) error {
	s := m.video.Mdia.Minf.Stbl
	old := s.Stsd.AvcX
	fresh := encoded.video.Mdia.Minf.Stbl
	v := fresh.Stsd.AvcX
	if v.Width != old.Width || v.Height != old.Height {
		return errors.New("H.264 dimensions changed")
	}
	entry := mp4.CreateVisualSampleEntryBox("avc1", old.Width, old.Height, v.AvcC)
	for _, b := range old.Children {
		if b.Type() == "colr" || b.Type() == "pasp" {
			entry.AddChild(b)
		}
	}
	sd := &mp4.StsdBox{}
	sd.AddChild(entry)
	updated := &mp4.StblBox{}
	updated.AddChild(sd)
	updated.AddChild(s.Stts)
	if fresh.Stss != nil {
		updated.AddChild(fresh.Stss)
	}
	updated.AddChild(s.Stsc)
	updated.AddChild(fresh.Stsz)
	updated.AddChild(s.Stco)
	*s = *updated
	if m.video.Edts != nil {
		m.video.Edts.Elst[0].Entries[0].MediaTime = 0
	}
	return nil
}

func mux(m *movie, in *os.File, source, dest string) (err error) {
	raw, err := os.Open(source)
	if err != nil {
		return err
	}
	defer raw.Close()
	encoded, err := inspect(raw, m)
	if err != nil {
		return fmt.Errorf("encoded H.264: %w", err)
	}
	if err = m.replaceVideo(encoded); err != nil {
		return err
	}
	out, err := os.OpenFile(dest, os.O_CREATE|os.O_EXCL|os.O_RDWR, 0600)
	if err != nil {
		return err
	}
	success := false
	defer func() {
		closeErr := out.Close()
		if err == nil {
			err = closeErr
		}
		if !success || err != nil {
			os.Remove(dest)
		}
	}()
	brand := mp4.NewFtyp("isom", 512, []string{"isom", "iso2", "avc1", "mp41"})
	if err = brand.Encode(out); err != nil {
		return err
	}
	if err = mp4.EncodeHeaderWithSize("mdat", 8, false, out); err != nil {
		return err
	}
	pos := brand.Size() + 8
	digest := sha256.New()
	w := io.MultiWriter(out, digest)
	var cursor int
	var consumed uint64
	var index uint32
	for _, c := range m.chunks {
		if pos > 0xffffffff {
			return unsupported
		}
		*c.entry = uint32(pos)
		if !c.video {
			if _, err = io.CopyN(w, io.NewSectionReader(in, int64(c.offset), int64(c.length)), int64(c.length)); err != nil {
				return err
			}
			pos += c.length
			continue
		}
		remaining, err := m.video.Mdia.Minf.Stbl.Stsz.GetTotalSampleSize(index+1, index+c.count)
		if err != nil {
			return err
		}
		index += c.count
		for remaining > 0 {
			if cursor >= len(encoded.chunks) {
				return invalid
			}
			src := encoded.chunks[cursor]
			part := min(remaining, src.length-consumed)
			if _, err = io.CopyN(w, io.NewSectionReader(raw, int64(src.offset+consumed), int64(part)), int64(part)); err != nil {
				return err
			}
			remaining -= part
			pos += part
			consumed += part
			if consumed == src.length {
				cursor++
				consumed = 0
			}
		}
	}
	if index != m.frames || cursor != len(encoded.chunks) {
		return invalid
	}
	if pos > 0xffffffff {
		return unsupported
	}
	if err = m.file.Moov.Encode(out); err != nil {
		return err
	}
	if _, err = out.Seek(int64(brand.Size()), io.SeekStart); err != nil {
		return err
	}
	if err = mp4.EncodeHeaderWithSize("mdat", pos-brand.Size(), false, out); err != nil {
		return err
	}
	if _, err = out.Seek(0, io.SeekStart); err != nil {
		return err
	}
	check, err := inspect(out, nil)
	if err != nil {
		return fmt.Errorf("output verification: %w", err)
	}
	if check.frames != m.frames || len(check.chunks) != len(m.chunks) {
		return invalid
	}
	// Ensure the decoded output index preserves packet sizes, timing, edits
	// and descriptors as well as matching the written media bytes.
	expectedIndex, actualIndex := sha256.New(), sha256.New()
	if err = m.file.Moov.Encode(expectedIndex); err != nil {
		return err
	}
	if err = check.file.Moov.Encode(actualIndex); err != nil {
		return err
	}
	if !bytes.Equal(expectedIndex.Sum(nil), actualIndex.Sum(nil)) {
		return errors.New("index verification failed")
	}
	actual := sha256.New()
	for i, c := range check.chunks {
		if c.offset != uint64(*m.chunks[i].entry) || c.video != m.chunks[i].video || c.count != m.chunks[i].count {
			return invalid
		}
		if _, err = io.CopyN(actual, io.NewSectionReader(out, int64(c.offset), int64(c.length)), int64(c.length)); err != nil {
			return err
		}
	}
	if !bytes.Equal(actual.Sum(nil), digest.Sum(nil)) {
		return errors.New("payload verification failed")
	}
	success = true
	return nil
}

func run(args []string) error {
	if !(len(args) == 2 && args[0] == "probe" || len(args) == 4 && args[0] == "mux") {
		return errors.New("expected probe input.mp4 | mux input.mp4 video.mp4 result.mp4")
	}
	in, err := os.Open(args[1])
	if err != nil {
		return err
	}
	defer in.Close()
	m, err := inspect(in, nil)
	if err != nil {
		return err
	}
	if args[0] == "probe" {
		fmt.Println(m.frames, m.bitrate())
		return nil
	}
	return mux(m, in, args[2], args[3])
}
func main() {
	if err := run(os.Args[1:]); err != nil {
		fmt.Fprintln(os.Stderr, err)
		if errors.Is(err, unsupported) {
			os.Exit(14)
		}
		os.Exit(1)
	}
}
