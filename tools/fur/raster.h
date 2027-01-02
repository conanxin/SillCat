// SillCat offline groom renderer, C++17. Orthographic camera along +Z, Y down.
// Each frame is independent. The Windows client only loads the baked RGBA strips.
#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>
#include <stdexcept>
#include <zlib.h>

namespace fur {
using namespace std;
constexpr int W=304,H=168, S=4, X=W*S, Y=H*S;
constexpr float pi=3.14159265358979f, tau=2*pi, floorY=160;
float sat(float t) { return clamp(t,0.f,1.f); }
float ease(float t) { t=sat(t);return t*t*(3-2*t); }
float ramp(float a,float b,float x) { return ease((x-a)/(b-a)); }
float sq(float t) { return t*t; }
float bump(float x) { return 1/(1+sq(x)*sq(x)); }
struct V {
    float x=0,y=0,z=0;
    V operator+(V b)const {return {x+b.x,y+b.y,z+b.z};}
    V operator-(V b)const {return {x-b.x,y-b.y,z-b.z};}
    V operator*(float k)const {return {x*k,y*k,z*k};}
    V operator*(V b)const {return {x*b.x,y*b.y,z*b.z};}
    float dot(V b)const {return x*b.x+y*b.y+z*b.z;}
    V cross(V b)const {return {y*b.z-z*b.y,z*b.x-x*b.z,x*b.y-y*b.x};}
    float len()const {return sqrtf(dot(*this));}
    V unit()const {return *this*(1.f/max(1.e-7f,len()));}
};
constexpr V ex={1,0,0},ey={0,1,0},ez={0,0,1};
template<class T> T mix(T x,T y,float t){return x+(y-x)*t;}
V bezier(V a,V b,V c,V d,float t){
    float v=1-t;return a*(v*v*v)+b*(3*v*v*t)+c*(3*v*t*t)+d*(t*t*t);
}
struct Basis {
    V x=ex,y=ey,z=ez;
    V operator()(V p)const {return x*p.x+y*p.y+z*p.z;}
    static Basis along(V axis){
        V a=axis.unit(),c=(ez-a*a.z).unit();
        if(abs(a.z)>.989f)c=(ey-a*a.y).unit();
        return {a,c.cross(a),c};
    }
    static Basis turn(float yaw,float pitch,float roll){
        V r={cosf(yaw),0,-sinf(yaw)}, f={sinf(yaw),0,cosf(yaw)};
        V v=ey*cosf(pitch)-f*sinf(pitch);
        return {r*cosf(roll)+v*sinf(roll),v*cosf(roll)-r*sinf(roll),
                f*cosf(pitch)+ey*sinf(pitch)};
    }
};
struct Random {
    uint32_t state;
    float next(){
        state^=state<<13;state^=state>>17;state^=state<<5;
        return float(state>>8)*(1.f/16777216);
    }
    float noise(){return next()*2-1;}
    V jitter(){return {noise(),noise(),noise()};}
};
using Bytes=vector<unsigned char>;
struct Pixel {float z=-1000; V col;};
struct Canvas {
    float cosine=1,sine=0;
    bool reverse=false;
    V view(V v)const{return {cosine*v.x-sine*v.z,v.y,sine*v.x+cosine*v.z};}
    V project(V p)const{
        if(cosine==1 && sine==0)return p;
        V q=view(p-ex*170);
        if(reverse)q.x=-q.x;
        return q+ex*170;
    }
    vector<Pixel> pix=vector<Pixel>(X*Y);
    void dotAt(int x,int y,float depth,V c){
        if(unsigned(x)>=X||unsigned(y)>=int(floorY*S))return;
        Pixel &p=pix[y*X+x];
        if(depth>=p.z){p.z=depth;p.col=c;}
    }
    void stroke(V a,V b,float width,V c,float end=0.5f){
        a=project(a);b=project(b);
        V delta=b-a;
        int n=max(1,int(max(abs(delta.x),abs(delta.y))*S*1.05f+.5f));
        float inv=1.f/n;
        for(int i=0;i<=n;i++){
            float q=i*inv;
            V p=a+delta*q;
            int x=int(p.x*S),y=int(p.y*S);
            float r=width*S*.5f*(1+(end-1)*q);
            dotAt(x,y,p.z,c);
            if(r>.73f){
                dotAt(x-1,y,p.z,c);dotAt(x,y-1,p.z,c);
                if(r>1.12f){
                    dotAt(x+1,y,p.z,c);dotAt(x,y+1,p.z,c);
                    dotAt(x-1,y-1,p.z,c);
                }
            }
        }
    }
    void curve(V a,V b,V c,V d,float width,V color){
        V prev=a;
        for(int i=1;i<=16;i++){
            V next=bezier(a,b,c,d,i/16.f);
            // A whisker bends along a contact surface rather than cutting through it.
            if(next.y>155) next.y=155+4.5f*tanhf((next.y-155)/4.5f);
            stroke(prev,next,width*(1.02f-i*.045f),color,.96f);
            prev=next;
        }
    }
    void copy(Bytes &dest,int stride,int left,int top,int x=0,int y=0,int w=W,int h=H){
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            V color;int n=0;
            for(int k=0;k<S;k++)for(int l=0;l<S;l++){
                auto &p=pix[((j+y)*S+k)*X+(i+x)*S+l];
                if(p.z>-800){color=color+p.col;++n;}
            }
            if(!n)continue;
            color=color*(1.f/n);
            auto out=&dest[4*((top+j)*stride+left+i)];
            out[0]=clamp(color.x+.5f,0.f,255.f);
            out[1]=clamp(color.y+.5f,0.f,255.f);
            out[2]=clamp(color.z+.5f,0.f,255.f);
            out[3]=(255*n+S*S/2)/(S*S);
        }
    }
};

void write32(Bytes &buf,uint32_t x){
    for(int i=3;i>=0;i--)buf.push_back((x>>(8*i))&255);
}
void chunk(Bytes &buf,const char *tag,const Bytes &payload){
    write32(buf,payload.size());int start=buf.size();
    buf.insert(buf.end(),tag,tag+4);
    buf.insert(buf.end(),payload.begin(),payload.end());
    write32(buf,crc32(0,buf.data()+start,4+payload.size()));
}
void png(const string &name,int w,int h,const Bytes &rgba){
    Bytes raw; raw.reserve((w*4+1)*h);
    for(int y=0;y<h;y++){
        raw.push_back(1); // PNG Sub
        for(int i=0;i<w*4;i++){
            int p=y*w*4+i;
            raw.push_back(rgba[p]-(i>=4?rgba[p-4]:0));
        }
    }
    uLongf len=compressBound(raw.size());Bytes z(len);
    if(compress2(z.data(),&len,raw.data(),raw.size(),6)!=Z_OK)throw runtime_error("zlib failed");
    z.resize(len);
    Bytes file={137,80,78,71,13,10,26,10},hdr;
    write32(hdr,w);write32(hdr,h);hdr.insert(hdr.end(),{8,6,0,0,0});
    chunk(file,"IHDR",hdr);chunk(file,"IDAT",z);chunk(file,"IEND",{});
    FILE *out=fopen(name.c_str(),"wb");
    if(!out || fwrite(file.data(),1,file.size(),out)!=file.size() || fclose(out))
        throw runtime_error("Write failed: "+name);
}
} // namespace fur
