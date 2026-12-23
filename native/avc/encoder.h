// Copyright 2026 DIMEncode contributors. MIT license.
// Progressive 8-bit 4:2:0, one reference frame, no frame reordering.
#pragma once
#include <algorithm>
#include <array>
#include <cstdint>
#include <stdexcept>
#include <vector>

namespace avc {
using Bytes = std::vector<uint8_t>;

class Bits {
    Bytes bytes;
    unsigned offset = 0;
public:
    void put(unsigned value, unsigned count) {
        while (count) {
            if (!offset) bytes.push_back(0);
            bytes.back() |= ((value >> --count) & 1u) << (7-offset);
            offset = (offset+1)%8;
        }
    }
    void ue(unsigned value) {
        unsigned word = value+1, width=1;
        for (unsigned n=word; n>1; n>>=1) ++width;
        put(0,width-1);
        put(word,width);
    }
    void se(int value) { ue(value <= 0 ? unsigned(-2*value) : unsigned(2*value-1)); }
    void align() { if (offset) put(0,8-offset); }
    Bytes finish(uint8_t header) {
        put(1,1);
        align();
        Bytes nal{header};
        unsigned zeros=0;
        for (auto byte:bytes) {
            if (zeros==2 && byte<=3) { nal.push_back(3); zeros=0; }
            nal.push_back(byte);
            zeros=byte==0 ? zeros+1 : 0;
        }
        return nal;
    }
};

class Encoder {
    using Block=std::array<uint8_t,384>;
    unsigned w,h,cols,rows,index=0, pictures=0,level=0;
    std::vector<Block> ref;
    struct Motion { int x=0, y=0; bool inter=false; };
    static Motion predictor(Motion a,Motion b,Motion c) {
        if (int(a.inter)+int(b.inter)+int(c.inter)==1)
            return a.inter?a:b.inter?b:c;
        auto median=[](int x,int y,int z){return std::clamp(z,std::min(x,y),std::max(x,y));};
        return {median(a.x,b.x,c.x),median(a.y,b.y,c.y),true};
    }
    Block load(const uint8_t *src,unsigned x,unsigned y) const {
        Block b;
        for(unsigned j=0;j<16;++j) for(unsigned i=0;i<16;++i)
            b[j*16+i]=src[std::min(y*16+j,h-1)*w+std::min(x*16+i,w-1)];
        const auto *uv=src+w*h;
        for(unsigned j=0;j<8;++j) for(unsigned i=0;i<8;++i) {
            unsigned pos=std::min(y*8+j,h/2-1)*w+2*std::min(x*8+i,w/2-1);
            b[256+j*8+i]=uv[pos]; b[320+j*8+i]=uv[pos+1];
        }
        return b;
    }
    bool matchMotion(const std::vector<Block>& previous, unsigned x, unsigned y,
                     int dx, int dy, const Block& src, unsigned tolerance, Block& result) const {
        if (!dx && !dy) {
            const auto& stationary=previous[y*cols+x];
            if (!close(src,stationary,tolerance)) return false;
            result=stationary;
            return true;
        }
        for (unsigned plane=0; plane<3; ++plane) {
            int side=plane?8:16, shift=plane?1:0;
            // Motion compensation uses the coded picture before display cropping.
            int planeWidth=int(cols)*side, planeHeight=int(rows)*side;
            int left=int(x)*side+dx/(1<<shift), top=int(y)*side+dy/(1<<shift);
            for(int row=0;row<side;++row) for(int col=0;col<side;++col) {
                int px=std::clamp(left+col,0,planeWidth-1);
                int py=std::clamp(top+row,0,planeHeight-1);
                int k=(py/side)*int(cols)+px/side;
                unsigned offset=plane?256+64*(plane-1):0;
                unsigned pos=offset+row*side+col;
                auto sample=previous[k][offset+(py%side)*side+px%side];
                if (unsigned(std::abs(int(src[pos])-int(sample)))>tolerance) return false;
                result[pos]=sample;
            }
        }
        return true;
    }
    static bool close(const Block& a,const Block& b,unsigned tolerance) {
        for(size_t i=0;i<a.size();++i)
            if(unsigned(std::abs(int(a[i])-int(b[i])))>tolerance) return false;
        return true;
    }
public:
    Encoder(unsigned width,unsigned height,unsigned rate,unsigned scale):
        w(width),h(height),cols((w+15)/16),rows((h+15)/16) {
        if (!w||!h||w%2||h%2||w>4096||h>4096||!rate||!scale)
            throw std::runtime_error("Unsupported AVC picture");
        struct Limit {unsigned id,size,mbps;};
        for(auto v:{Limit{31,3600,108000},Limit{40,8192,245760},Limit{42,8704,522240},Limit{51,36864,983040},Limit{52,36864,2073600}}) {
            if(cols*rows<=v.size && uint64_t(cols)*rows*rate<=uint64_t(v.mbps)*scale) {level=v.id; break;}
        }
        if(!level) throw std::runtime_error("Unsupported AVC level");
        ref.resize(cols*rows);
    }
    Bytes sps() const {
        Bits b; b.put(66,8); b.put(0xc0,8); b.put(level,8);
        b.ue(0); b.ue(0); b.ue(2); b.ue(1); b.put(0,1);
        b.ue(cols-1); b.ue(rows-1); b.put(1,1); b.put(1,1);
        bool crop=cols*16!=w||rows*16!=h;
        b.put(crop,1);
        if(crop){b.ue(0);b.ue((cols*16-w)/2);b.ue(0);b.ue((rows*16-h)/2);}
        b.put(0,1); return b.finish(0x67);
    }
    Bytes pps() const {
        Bits b; b.ue(0); b.ue(0); b.put(0,2); b.ue(0); b.ue(0); b.ue(0);
        b.put(0,3); b.ue(0); b.ue(0); b.ue(0); b.put(1,1); b.put(0,2);
        return b.finish(0x68);
    }
    Bytes frame(const uint8_t* nv12,unsigned tolerance=2) {
        const bool key=pictures%120==0;
        if(key) index=0;
        Bits b; b.ue(0); b.ue(key?2:0); b.ue(0); b.put(index,4);
        if(key) { b.ue((pictures/120)%2); b.put(0,2); }
        else { b.put(0,1); b.put(0,1); b.put(0,1); }
        b.ue(0); b.ue(1); // fixed slice QP, disable deblocking for exact reference
        unsigned skipped=0;
        std::vector<bool> pcm(cols*rows);
        const std::vector<Block> previous = key ? std::vector<Block>() : ref;
        std::vector<Motion> motion(cols*rows);
        for(unsigned y=0;y<rows;++y) for(unsigned x=0;x<cols;++x) {
            unsigned k=y*cols+x;
            Block src=load(nv12,x,y);
            if(!key) {
                Motion a=x?motion[k-1]:Motion{}, top=y?motion[k-cols]:Motion{};
                Motion diagonal=y && x+1<cols?motion[k-cols+1]:y && x?motion[k-cols-1]:Motion{};
                Motion pred=y?predictor(a,top,diagonal):a;
                const bool zeroSkip=!x || !y || (a.inter && !a.x && !a.y) ||
                                     (top.inter && !top.x && !top.y) || (!pred.x && !pred.y);
                bool matched=false;
                // Even-pixel vectors retain integer chroma alignment.
                static constexpr int steps[]{0,2,-2,4,-4,6,-6,8,-8,10,-10,12,-12,14,-14,16,-16};
                Block candidate;
                for(int dy:steps) {
                    if(matched) break;
                    for(int dx:steps) {
                        if(!matchMotion(previous,x,y,dx,dy,src,tolerance,candidate)) continue;
                        if(!dx && !dy && zeroSkip) ++skipped;
                        else {
                            b.ue(skipped); skipped=0;
                            b.ue(0); // P_L0_16x16, single reference
                            b.se(dx*4-pred.x); b.se(dy*4-pred.y); b.ue(0);
                        }
                        motion[k]={dx*4,dy*4,true};
                        ref[k]=candidate; matched=true; break;
                    }
                }
                if(matched) continue;
            }
            if(!key) { b.ue(skipped); skipped=0; }
            // DC intra prediction when every available border sample in each
            // plane is identical. This subset also makes chroma DC uniform.
            Block dc{};
            bool uniform=true;
            for(unsigned plane=0;plane<3 && uniform;++plane) {
                unsigned side=plane?8:16, off=plane?256+64*(plane-1):0;
                uint8_t val=x?ref[k-1][off+side-1]:y?ref[k-cols][off+side*(side-1)]:128;
                for(unsigned i=0;i<side;++i) {
                    if(x && ref[k-1][off+side*i+side-1]!=val) uniform=false;
                    if(y && ref[k-cols][off+side*(side-1)+i]!=val) uniform=false;
                }
                std::fill_n(dc.begin()+off,side*side,val);
            }
            if(uniform && close(src,dc,tolerance)) {
                b.ue(key?3:8); b.ue(0); b.ue(0);
                unsigned nc=(x && pcm[k-1]?16:0)+(y && pcm[k-cols]?16:0);
                if(x && y) nc=(nc+1)/2;
                if(nc>=8) b.put(3,6); else b.put(1,1);
                ref[k]=dc;
            } else {
                b.ue(key?25:30); b.align();
                for(auto sample:src) b.put(sample,8);
                ref[k]=src; pcm[k]=true;
            }
        }
        if(skipped) b.ue(skipped);
        ++pictures; index=(index+1)%16;
        return b.finish(key?0x65:0x41);
    }
};
}
