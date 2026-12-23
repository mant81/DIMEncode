// Windows-only, one job per process. All input paths are wide strings.
#define NOMINMAX
#include <windows.h>
#include <wrl/client.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include "../avc/output.h"
#include <fcntl.h>
#include <io.h>
#include <sys/stat.h>
#include <memory>
extern "C" {
#include <libvmaf/libvmaf.h>
}
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <stdexcept>
#include <vector>

using Microsoft::WRL::ComPtr;
using Bytes = std::vector<uint8_t>;
static void require(bool ok, const char *message) {
    if (!ok) throw std::runtime_error(message);
}
// Only log API names; never include input paths in diagnostic messages.
#define check(expr) checkResult((expr), #expr)
static void checkResult(HRESULT result, const char *api) {
    if (FAILED(result)) {
        fprintf(stderr, "%s: HRESULT %08lx\n", api, (unsigned long)result);
        throw std::runtime_error("Media Foundation error");
    }
}
struct Video {
    UINT32 width{}, height{}, rate{}, scale{};
    uint32_t frames{};
};

struct Reader : Video {
    static constexpr DWORD stream = MF_SOURCE_READER_FIRST_VIDEO_STREAM;
    ComPtr<IMFSourceReader> reader;
    LONGLONG start{};
    Bytes nv12;

    explicit Reader(const wchar_t *path) {
        check(MFCreateSourceReaderFromURL(path, nullptr, &reader));
        check(reader->SetStreamSelection(MF_SOURCE_READER_ALL_STREAMS, FALSE));
        check(reader->SetStreamSelection(stream, TRUE));
        ComPtr<IMFMediaType> type;
        check(reader->GetNativeMediaType(stream, 0, &type));
        GUID subtype;
        check(type->GetGUID(MF_MT_SUBTYPE, &subtype));
        // The MP4 probe checks avc1 before invoking us. Some MF sources
        // expose a decoded I420/NV12 stream as their first native type.
        require(subtype == MFVideoFormat_H264 || subtype == MFVideoFormat_H264_ES ||
                subtype == MFVideoFormat_I420 || subtype == MFVideoFormat_NV12,
                "Unsupported native video type");
        check(MFGetAttributeSize(type.Get(), MF_MT_FRAME_SIZE, &width, &height));
        check(MFGetAttributeRatio(type.Get(), MF_MT_FRAME_RATE, &rate, &scale));
        require(width >= 64 && height >= 64 && width <= 4096 && height <= 4096 &&
                !(width & 1) && !(height & 1) && scale && rate >= scale && rate <= 120ull * scale,
                "Unsupported resolution or frame rate");
        ComPtr<IMFMediaType> decoded;
        check(MFCreateMediaType(&decoded));
        check(decoded->SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Video));
        check(decoded->SetGUID(MF_MT_SUBTYPE, MFVideoFormat_NV12));
        check(reader->SetCurrentMediaType(stream, nullptr, decoded.Get()));
        verifyType();
        nv12.resize(width * height * 3 / 2);
    }
    void verifyType() {
        ComPtr<IMFMediaType> type;
        check(reader->GetCurrentMediaType(stream, &type));
        GUID format;
        check(type->GetGUID(MF_MT_SUBTYPE, &format));
        UINT32 w{}, h{};
        check(MFGetAttributeSize(type.Get(), MF_MT_FRAME_SIZE, &w, &h));
        require(format == MFVideoFormat_NV12 && w == width && h == height, "Changed video format");
    }
    bool next() {
        while (true) {
            DWORD flags;
            LONGLONG pts;
            ComPtr<IMFSample> sample;
            check(reader->ReadSample(stream, 0, nullptr, &flags, &pts, &sample));
            require(!(flags & (MF_SOURCE_READERF_ERROR | MF_SOURCE_READERF_NATIVEMEDIATYPECHANGED |
                               MF_SOURCE_READERF_STREAMTICK)), "Discontinuous input");
            if (flags & MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED) verifyType();
            if (!sample) {
                if (flags & MF_SOURCE_READERF_ENDOFSTREAM) return false;
                continue;
            }
            require(!MFGetAttributeUINT32(sample.Get(), MFSampleExtension_Interlaced, 0), "Interlaced video");
            if (!frames) start = pts;
            require(std::abs(double(pts) - start - frames * 1e7 * scale / rate) <= 10000, "Non-CFR timestamps");
            ComPtr<IMFMediaBuffer> buffer;
            check(sample->ConvertToContiguousBuffer(&buffer));
            ComPtr<IMF2DBuffer> plane;
            DWORD size;
            if (SUCCEEDED(buffer.As(&plane))) {
                check(plane->GetContiguousLength(&size));
                require(size == nv12.size(), "NV12 layout");
                check(plane->ContiguousCopyTo(nv12.data(), size));
            } else {
                check(buffer->GetCurrentLength(&size));
                require(size == nv12.size(), "NV12 stride");
                BYTE *p;
                check(buffer->Lock(&p, nullptr, nullptr));
                memcpy(nv12.data(), p, size);
                check(buffer->Unlock());
            }
            ++frames;
            return true;
        }
    }
};

static void encode(Reader &v, const wchar_t *path, UINT32 bitsPerSecond) {
    const int fd = _wopen(path, _O_BINARY | _O_WRONLY | _O_CREAT | _O_EXCL, _S_IREAD | _S_IWRITE);
    require(fd >= 0, "Cannot create video output");
    std::unique_ptr<FILE, decltype(&fclose)> file(_fdopen(fd, "wb"), fclose);
    if (!file) { _close(fd); throw std::runtime_error("Cannot open video stream"); }
    AvcOutput writer(file.get(), v.width, v.height, v.rate, v.scale, bitsPerSecond);
    while (v.next()) {
        writer.add(v.nv12.data());
        printf("frame=%u\n", v.frames);
        fflush(stdout);
    }
    require(v.frames > 0, "Empty input");
    writer.finish();
    require(fclose(file.release()) == 0, "Cannot close video output");
}

static void picture(VmafPicture &p, const Reader &v) {
    require(!vmaf_picture_alloc(&p, VMAF_PIX_FMT_YUV420P, 8, v.width, v.height), "VMAF picture");
    const auto *src = v.nv12.data();
    for (UINT32 y = 0; y < v.height; ++y, src += v.width)
        memcpy(static_cast<uint8_t*>(p.data[0]) + p.stride[0] * y, src, v.width);
    for (UINT32 y = 0; y < v.height / 2; ++y, src += v.width) {
        auto *u = static_cast<uint8_t*>(p.data[1]) + p.stride[1] * y;
        auto *chromaV = static_cast<uint8_t*>(p.data[2]) + p.stride[2] * y;
        for (UINT32 x = 0; x < v.width / 2; ++x) {
            u[x] = src[2*x];
            chromaV[x] = src[2*x+1];
        }
    }
}

static void quality(Reader &v, const wchar_t *path) {
    Reader result(path);
    require(v.width == result.width && v.height == result.height &&
            uint64_t(v.rate) * result.scale == uint64_t(result.rate) * v.scale, "Changed video properties");
    VmafConfiguration cfg{};
    cfg.n_threads = 2;
    VmafContext *ctx = nullptr;
    VmafModel *model = nullptr;
    VmafModelConfig mc{};
    require(!vmaf_init(&ctx, cfg) && !vmaf_model_load(&model, &mc, "vmaf_v0.6.1") &&
            !vmaf_use_features_from_model(ctx, model) &&
            !vmaf_use_feature(ctx, "float_ssim", nullptr), "VMAF init");
    while (v.next()) {
        require(result.next(), "Missing output frame");
        VmafPicture ref{}, dist{};
        picture(ref, v);
        picture(dist, result);
        require(!vmaf_read_pictures(ctx, &ref, &dist, v.frames - 1), "VMAF compare");
    }
    require(v.frames > 0 && !result.next(), "Frame count");
    require(!vmaf_read_pictures(ctx, nullptr, nullptr, 0), "VMAF flush");
    double scores[4]{};
    for (int i : {0, 2}) {
        const auto pool = i ? VMAF_POOL_METHOD_MIN : VMAF_POOL_METHOD_MEAN;
        require(!vmaf_score_pooled(ctx, model, pool, &scores[i], 0, v.frames-1) &&
                !vmaf_feature_score_pooled(ctx, "float_ssim", pool, &scores[i+1], 0, v.frames-1) &&
                std::isfinite(scores[i]) && std::isfinite(scores[i+1]), "VMAF score");
    }
    vmaf_model_destroy(model);
    vmaf_close(ctx);
    printf("%u %.10g %.10g %.10g %.10g\n", v.frames, scores[0], scores[1], scores[2], scores[3]);
}

int wmain(int argc, wchar_t **argv) {
    try {
        const bool encoding = argc == 5 && !wcscmp(argv[1], L"encode");
        require(encoding || (argc == 4 && !wcscmp(argv[1], L"quality")), "Invalid codec command");
        check(CoInitializeEx(nullptr, COINIT_MULTITHREADED));
        check(MFStartup(MF_VERSION));
        {
            Reader input(argv[2]);
            if (encoding) {
                wchar_t *end;
                long bps = wcstol(argv[4], &end, 10);
                require(end != argv[4] && !*end && bps > 0 && bps < LONG_MAX, "Invalid bitrate");
                encode(input, argv[3], static_cast<UINT32>(bps));
            } else quality(input, argv[3]);
        }
        MFShutdown();
        CoUninitialize();
        return 0;
    } catch (const std::exception &e) {
        fprintf(stderr, "%s\n", e.what());
        return 1;
    }
}
