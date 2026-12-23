// Copyright 2026 DIMEncode contributors. MIT license.
// Single contiguous chunk of length-prefixed AVC access units, constant frame rate.
#pragma once
#include <cstdint>
#include <cstdio>
#include <limits>
#include <stdexcept>
#include <vector>

class Mp4Writer {
    using Bytes = std::vector<uint8_t>;
    FILE* file;
    unsigned width, height, rate, scale;
    Bytes sps, pps;
    std::vector<uint32_t> sizes, sync;
    uint64_t mediaSize = 0;

    static void integer(Bytes& b, uint64_t n, unsigned bytes=4) {
        while(bytes) b.push_back(uint8_t(n >> (8 * --bytes)));
    }
    static void tag(Bytes& b,const char* s) { b.insert(b.end(),s,s+4); }
    static void box(Bytes& parent,const char* type,const Bytes& body) {
        if(body.size()>UINT32_MAX-8) throw std::runtime_error("MP4 table too large");
        integer(parent,body.size()+8); tag(parent,type);
        parent.insert(parent.end(),body.begin(),body.end());
    }
    static void matrix(Bytes& b) {
        for(unsigned v : {65536u,0u,0u,0u,65536u,0u,0u,0u,0x40000000u}) integer(b,v);
    }
    void write(const Bytes& b) {
        if(fwrite(b.data(),1,b.size(),file)!=b.size()) throw std::runtime_error("MP4 write");
    }
    Bytes sampleTable() const {
        Bytes entry(6); integer(entry,1,2); entry.resize(24);
        integer(entry,width,2); integer(entry,height,2);
        integer(entry,0x480000); integer(entry,0x480000); integer(entry,0); integer(entry,1,2);
        entry.resize(74); integer(entry,24,2); integer(entry,65535,2);
        Bytes config{1,sps.at(1),sps.at(2),sps.at(3),255,225};
        integer(config,sps.size(),2); config.insert(config.end(),sps.begin(),sps.end());
        config.push_back(1); integer(config,pps.size(),2); config.insert(config.end(),pps.begin(),pps.end());
        box(entry,"avcC",config);
        Bytes stbl, desc(4); integer(desc,1); box(desc,"avc1",entry); box(stbl,"stsd",desc);
        Bytes times(4); integer(times,1); integer(times,sizes.size()); integer(times,scale); box(stbl,"stts",times);
        Bytes chunks(4); integer(chunks,1); integer(chunks,1); integer(chunks,sizes.size()); integer(chunks,1); box(stbl,"stsc",chunks);
        Bytes lengths(8); integer(lengths,sizes.size()); for(auto n:sizes) integer(lengths,n); box(stbl,"stsz",lengths);
        Bytes offset(4); integer(offset,1); integer(offset,44); box(stbl,"stco",offset);
        Bytes keys(4); integer(keys,sync.size()); for(auto n:sync) integer(keys,n); box(stbl,"stss",keys);
        return stbl;
    }
public:
    Mp4Writer(FILE* output,unsigned w,unsigned h,unsigned r,unsigned s,const Bytes& seq,const Bytes& pic):
        file(output),width(w),height(h),rate(r),scale(s),sps(seq),pps(pic) {
        Bytes brands,header; tag(brands,"isom"); integer(brands,512);
        tag(brands,"isom"); tag(brands,"iso2"); tag(brands,"avc1"); box(header,"ftyp",brands);
        integer(header,1); tag(header,"mdat"); integer(header,0,8); write(header);
    }
    void nal(const Bytes& n) {
        if(n.empty() || n.size()>UINT32_MAX-4 || sizes.size()==UINT32_MAX) throw std::runtime_error("Invalid AVC sample");
        if((n.front()&31)==5) sync.push_back(uint32_t(sizes.size()+1));
        sizes.push_back(uint32_t(n.size()+4)); mediaSize+=sizes.back();
        Bytes prefix; integer(prefix,n.size()); write(prefix); write(n);
    }
    void finish() {
        if(sizes.empty()) throw std::runtime_error("Empty video");
        uint64_t duration=uint64_t(scale)*sizes.size();
        Bytes movie, track, media, info;
        Bytes mvhd(20); mvhd[0]=1; integer(mvhd,rate); integer(mvhd,duration,8);
        integer(mvhd,65536); integer(mvhd,256,2); mvhd.resize(mvhd.size()+10); matrix(mvhd);
        mvhd.resize(mvhd.size()+24); integer(mvhd,2); box(movie,"mvhd",mvhd);
        Bytes tkhd(20); tkhd[0]=1; tkhd[3]=7; integer(tkhd,1); integer(tkhd,0); integer(tkhd,duration,8);
        tkhd.resize(tkhd.size()+16); matrix(tkhd); integer(tkhd,width<<16); integer(tkhd,height<<16); box(track,"tkhd",tkhd);
        Bytes mdhd(20); mdhd[0]=1; integer(mdhd,rate); integer(mdhd,duration,8); integer(mdhd,0x55c4,2); integer(mdhd,0,2); box(media,"mdhd",mdhd);
        Bytes handler(8); tag(handler,"vide"); handler.resize(25); box(media,"hdlr",handler);
        Bytes vmhd(12); vmhd[3]=1; box(info,"vmhd",vmhd);
        Bytes url{0,0,0,1},dref(4),dinf; integer(dref,1); box(dref,"url ",url); box(dinf,"dref",dref); box(info,"dinf",dinf);
        box(info,"stbl",sampleTable()); box(media,"minf",info); box(track,"mdia",media); box(movie,"trak",track);
        Bytes trailer; box(trailer,"moov",movie); write(trailer);
        if(fseek(file,36,SEEK_SET)) throw std::runtime_error("MP4 seek");
        Bytes length; integer(length,mediaSize+16,8); write(length);
        if(fflush(file)) throw std::runtime_error("MP4 flush");
    }
};
