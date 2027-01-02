#pragma once
#include "raster.h"
#include <numeric>

namespace fur {
// A clip shares a palette to keep colors stable during motion. Quantize edge
// samples separately so that antialiased whiskers keep their fractional alpha.
struct ColorBin {
    int n=0, total[4]={};
    int channel(int k)const { return (total[k]+n/2)/n; }
};
struct Box {
    int begin,end,split=0;
    double error=0;
};
struct Palette {
    vector<int> lookup=vector<int>(1<<19,-1);
    vector<ColorBin> bins;
    vector<int> order;
    Bytes colors={0,0,0},alpha={0};

    static int key(const uint8_t *p){
        return ((p[0]>>3)<<14)|((p[1]>>3)<<9)|((p[2]>>3)<<4)|(p[3]>>4);
    }
    Box measure(int a,int b){
        Box box{a,b};
        if(b-a<2)return box;
        double mass=0,s[4]={},q[4]={};
        for(int i=a;i<b;i++){
            auto &bin=bins[order[i]];
            // Weight rare features such as irises more than raw pixel counts do.
            double weight=sqrt(double(bin.n));
            mass+=weight;
            for(int k=0;k<4;k++){
                double x=bin.channel(k);
                s[k]+=x*weight;q[k]+=x*x*weight;
            }
        }
        for(int k=0;k<4;k++){
            double variance=(q[k]-s[k]*s[k]/mass)*(k==3?2:1);
            if(variance>box.error){box.split=k;box.error=variance;}
        }
        return box;
    }
    void partition(bool opaque,int limit){
        order.clear();
        for(int i=0;i<int(bins.size());i++)
            if((bins[i].channel(3)==255)==opaque)order.push_back(i);
        if(order.empty())return;
        vector<Box> groups={measure(0,int(order.size()))};
        while(int(groups.size())<limit){
            auto &box=*max_element(groups.begin(),groups.end(),[](Box a,Box b){return a.error<b.error;});
            if(box.error<=0)break;
            int a=box.begin,b=box.end,axis=box.split;
            stable_sort(order.begin()+a,order.begin()+b,[&](int i,int j){
                return bins[i].channel(axis)<bins[j].channel(axis);});
            double sum=0;
            for(int i=a;i<b;i++)sum+=sqrt(double(bins[order[i]].n));
            int m=a;
            for(double part=0;m<b-1 && part<sum*.5;m++)part+=sqrt(double(bins[order[m]].n));
            box=measure(a,m);
            groups.push_back(measure(m,b));
        }
        for(auto box:groups){
            ColorBin average;
            for(int i=box.begin;i<box.end;i++){
                auto &bin=bins[order[i]];
                average.n+=bin.n;
                for(int k=0;k<4;k++)average.total[k]+=bin.total[k];
            }
            for(int k=0;k<3;k++)colors.push_back(average.channel(k));
            alpha.push_back(average.channel(3));
            for(int i=box.begin;i<box.end;i++)indices[order[i]]=int(alpha.size())-1;
        }
    }
    Bytes indices;
    void write(const string &fileName,int w,int h,const Bytes &rgba){
        for(size_t i=0;i<rgba.size();i+=4){
            if(rgba[i+3]==0)continue;
            int &id=lookup[key(&rgba[i])];
            if(id<0){id=int(bins.size());bins.emplace_back();}
            auto &b=bins[id];b.n++;
            for(int k=0;k<4;k++)b.total[k]+=rgba[i+k];
        }
        indices.resize(bins.size());
        partition(false,72);partition(true,183);
        Bytes raw;raw.reserve((w+1)*h);
        for(int j=0;j<h;j++){
            raw.push_back(0);
            for(int i=0;i<w;i++){
                const auto *p=&rgba[(j*w+i)*4];
                raw.push_back(p[3]?indices[lookup[key(p)]]:0);
            }
        }
        uLongf bytes=compressBound(raw.size());Bytes data(bytes);
        if(compress2(data.data(),&bytes,raw.data(),raw.size(),7)!=Z_OK)throw runtime_error("zlib failed");
        data.resize(bytes);
        Bytes file={137,80,78,71,13,10,26,10},header;
        write32(header,w);write32(header,h);header.insert(header.end(),{8,3,0,0,0});
        chunk(file,"IHDR",header);chunk(file,"PLTE",colors);chunk(file,"tRNS",alpha);
        chunk(file,"IDAT",data);chunk(file,"IEND",{});
        FILE *out=fopen(fileName.c_str(),"wb");
        if(!out||fwrite(file.data(),1,file.size(),out)!=file.size()||fclose(out))
            throw runtime_error("Cannot write "+fileName);
    }
};
} // namespace fur
