#include "output.h"
#include <fstream>
#include <iostream>
#include <memory>
#include <string>
int main(int argc,char** argv) {
    try {
        if(argc!=8) throw std::runtime_error("width height rate scale bps input output");
        unsigned w=std::stoul(argv[1]),h=std::stoul(argv[2]);
        std::ifstream src(argv[6],std::ios::binary);
        if(!src) throw std::runtime_error("input");
        std::unique_ptr<FILE,decltype(&fclose)> dest(fopen(argv[7],"wbx"),fclose);
        if(!dest) throw std::runtime_error("output");
        AvcOutput out(dest.get(),w,h,std::stoul(argv[3]),std::stoul(argv[4]),std::stoul(argv[5]));
        std::vector<uint8_t> pixels(size_t(w)*h*3/2);
        while(src.read(reinterpret_cast<char*>(pixels.data()),pixels.size())) out.add(pixels.data());
        if(!src.eof()||src.gcount()) throw std::runtime_error("Incomplete frame");
        out.finish();
    } catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}
}
