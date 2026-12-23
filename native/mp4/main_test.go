package main

import (
	"errors"
	"testing"

	"github.com/Eyevinn/mp4ff/mp4"
)

func TestTimeline(t *testing.T) {
	track := mp4.CreateEmptyInit().AddEmptyTrack(90000, "video", "und")
	track.Mdia.Mdhd.Duration = 12000
	s := track.Mdia.Minf.Stbl
	s.Stts = &mp4.SttsBox{SampleCount: []uint32{4}, SampleTimeDelta: []uint32{3000}}
	if err := timeline(track, 4); err != nil {
		t.Fatal(err)
	}
	track.Edts = &mp4.EdtsBox{Elst: []*mp4.ElstBox{{Entries: []mp4.ElstEntry{{MediaTime: 6000, MediaRateInteger: 1}}}}}
	// Decode order I P B B is presented I B B P.
	s.Ctts = &mp4.CttsBox{EndSampleNr: []uint32{0, 1, 2, 4}, SampleOffset: []int32{6000, 12000, 3000}}
	if err := timeline(track, 4); err != nil {
		t.Fatal(err)
	}
	for _, offset := range []int32{-6000, 3000, 6000, 11999, 15000} {
		s.Ctts.SampleOffset[1] = offset
		if !errors.Is(timeline(track, 4), unsupported) {
			t.Fatalf("accepted invalid composition offset %d", offset)
		}
	}
	s.Ctts.SampleOffset[1] = 12000
	track.Edts.Elst[0].Entries[0].MediaRateInteger = 2
	if !errors.Is(timeline(track, 4), unsupported) {
		t.Fatal("accepted speed change")
	}
}

func TestInvalidArguments(t *testing.T) {
	for _, args := range [][]string{nil, {"probe"}, {"mux", "input.mp4"}, {"test", "a", "b", "c"}} {
		if run(args) == nil {
			t.Fatalf("accepted %v", args)
		}
	}
}

func TestIntermediateTiming(t *testing.T) {
	source := mp4.CreateEmptyInit().AddEmptyTrack(30000, "video", "und")
	source.Mdia.Minf.Stbl.Stts = &mp4.SttsBox{SampleCount: []uint32{3}, SampleTimeDelta: []uint32{1001}}
	encoded := mp4.CreateEmptyInit().AddEmptyTrack(10000000, "video", "und")
	s := encoded.Mdia.Minf.Stbl
	// 29.97 fps needs alternating integer durations in 100-ns units.
	s.Stts = &mp4.SttsBox{SampleCount: []uint32{1, 1, 1}, SampleTimeDelta: []uint32{333667, 333666, 333667}}
	if err := intermediateTiming(source, encoded, 3); err != nil {
		t.Fatal(err)
	}
	s.Stts.SampleTimeDelta[0] += 10001
	s.Stts.SampleTimeDelta[1] -= 10001
	if intermediateTiming(source, encoded, 3) == nil {
		t.Fatal("accepted timing drift with unchanged total duration")
	}
	s.Stts.SampleTimeDelta[0] -= 10001
	s.Stts.SampleTimeDelta[1] += 10001
	if intermediateTiming(source, encoded, 4) == nil {
		t.Fatal("accepted missing sample")
	}
	s.Ctts = &mp4.CttsBox{EndSampleNr: []uint32{0, 3}, SampleOffset: []int32{1}}
	if intermediateTiming(source, encoded, 3) == nil {
		t.Fatal("accepted reordered intermediate")
	}
	s.Ctts = nil
	s.Stss = &mp4.StssBox{SampleNumber: []uint32{2}}
	if intermediateTiming(source, encoded, 3) == nil {
		t.Fatal("accepted leading non-keyframe")
	}
}

func TestVideoBitrate(t *testing.T) {
	video := mp4.CreateEmptyInit().AddEmptyTrack(90000, "video", "und")
	video.Mdia.Mdhd.Duration = 180000
	m := movie{video: video, chunks: []chunk{{length: 1100, video: true}, {length: 400, video: false}, {length: 900, video: true}}}
	if got := m.bitrate(); got != 8000 {
		t.Fatalf("unexpected video bitrate %d", got)
	}
}
