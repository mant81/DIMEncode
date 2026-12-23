#pragma once
#include "encoder.h"
#include "mp4.h"
#include <cmath>

// A target is a budget, not a guaranteed length. Cap distortion when the
// budget is unattainable; the managed validator rejects oversized output.
class AvcOutput {
    avc::Encoder encoder;
    Mp4Writer writer;
    double bytesPerFrame, debt=0;
public:
    AvcOutput(FILE* f,unsigned w,unsigned h,unsigned rate,unsigned scale,unsigned bps):
        encoder(w,h,rate,scale),writer(f,w,h,rate,scale,encoder.sps(),encoder.pps()),
        bytesPerFrame(double(bps)*scale/(8.*rate)) {}
    void add(const uint8_t* nv12) {
        unsigned tolerance=unsigned(std::clamp(2.+debt/bytesPerFrame,0.,12.));
        auto nal=encoder.frame(nv12,tolerance);
        writer.nal(nal);
        debt=std::clamp(debt+double(nal.size())-bytesPerFrame,-2.*bytesPerFrame,10.*bytesPerFrame);
    }
    void finish() { writer.finish(); }
};
