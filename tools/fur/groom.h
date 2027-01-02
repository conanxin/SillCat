#pragma once
#include "raster.h"
namespace fur {
constexpr V ginger={221,136,63}, cream={254,232,192}, ivory={255,250,227},
            cinnamon={159,76,32}, umber={87,42,23},nose={211,115,94};
enum class Coat {Back, Chest, Flank, Leg, Sock, Head, Chin, Muzzle, Belly, Tail, Plain};
enum class Breed {Ginger,Blue,Ragdoll};
struct Groom {
    Canvas &canvas;
    Breed breed=Breed::Ginger;
    float sweep=0,otherEar=0,mouth=0,sun=0,lookX=0,lookY=0;
    // Soft window light from upper left. Keep a warm bounce on the underside.
    V light(V n,V color,float ambient){
        n=canvas.view(n);
        float c=n.dot({-.34f,-.72f,.60f});
        float energy=.76f+.315f*c+.062f*max(0.f,1-abs(n.z));
        V rim=V{28,22,15}*sq(sat(.85f-n.z))*sat(-n.y);
        V base=color*(energy*ambient)+rim;
        if(sun>0){
            float beam=sun*sat(.16f+.88f*n.dot({.61f,-.75f,.24f}));
            base=base+V{57,33,4}*beam+V{13,3,-13}*sun;
        }
        return base;
    }
    struct Hair {
        V color;
        float length;
        V flow;
    };
    bool blue()const { return breed==Breed::Blue; }
    bool rag()const { return breed==Breed::Ragdoll; }
    V mask()const {return blue()?V{87,103,126}:V{83,55,47};}
    Hair coatPattern(Coat kind,V u,V p,Hair h,float tuft,int id)const{
        if(breed==Breed::Ginger)return h;
        float y=u.y, edge=tuft*.05f;
        if(blue()){
            h.length*=kind==Coat::Tail?.42f:kind==Coat::Head?.72f:.43f;
            h.color=mix(V{91,107,129},V{146,161,174},sat(.27f+.36f*y+.16f*tuft));
            if(kind==Coat::Belly || kind==Coat::Chest)h.color=h.color+V{12,12,12};
            if(kind==Coat::Muzzle || kind==Coat::Chin)h.color=h.color+V{34,32,26};
            if(kind==Coat::Tail)h.color=h.color*(1-.23f*ramp(.63f,1,u.x));
        }else{
            V milk={255,248,232}, sand={195,159,134};
            h.color=milk;
            switch(kind){
                case Coat::Head:{
                    float split=abs(p.x)-(5.f+.59f*p.y)+tuft*.85f;
                    float dark=ramp(-1,1.5f,split)*ramp(15,5,p.y+1.4f*tuft);
                    h.color=mix(milk,mix(mask(),sand,.22f+.15f*y),dark);
                    h.length*=1.14f;
                    break;
                }
                case Coat::Back:case Coat::Flank:
                    h.color=mix(sand,milk,ramp(-.42f,.56f,y+edge+u.x*.38f));
                    if(kind==Coat::Flank)h.color=mix(h.color,mask(),ramp(-.25f,-1,u.x)*.26f);
                    break;
                case Coat::Tail:
                    h.color=mix(V{117,85,72},V{67,46,43},ramp(0,.9f,u.x));
                    h.length*=1.12f;
                    break;
                case Coat::Leg:
                    h.color=mix(milk,sand,.4f*ramp(.35f,-.74f,y));
                    break;
                case Coat::Chest:h.length*=1.17f;break;
                default:break;
            }
        }
        if(id==58)h.color={240,114,118};
        return h;
    }
    // Markings are sampled in local coat space, so stripes follow breathing and joints.
    Hair paint(Coat kind,V u,V p,V base,float length,V dir,float tufts){
        float j=tufts*.25f;
        switch(kind){
            case Coat::Back:
            case Coat::Flank:{
                float x=p.x+(kind==Coat::Flank?-36.f:0);
                float g=sin(.17f*x+.88f*sin(p.y*.09f+x*.084f)+j);
                float band=ramp(.49f,.97f,g)*ramp(.57f,-.26f,u.y);
                base=mix(base,cinnamon,band*.72f);
                base=mix(base,cream,ramp(.08f,.96f,u.y+j*.15f)*.86f);
                length*=.8f+.34f*u.y+.17f*abs(u.z);
                break;
            }
            case Coat::Chest:
                base=mix(base,cream,ramp(-.45f,.7f,u.x+u.y*.48f+.2f*j));
                break;
            case Coat::Leg:
                base=mix(base,cinnamon,ramp(.52f,.93f,cosf(p.x*.53f+u.z*.6f+j))*.45f);
                base=mix(base,cream,ramp(.5f,-.8f,u.y)*.24f);
                break;
            case Coat::Head:{
                float q=abs(p.x),y=p.y;
                float brow=ramp(-4,-13,y+q*.22f);
                float mark=ramp(.35f,.95f,cosf((q-.16f*y)*.84f+j))*brow;
                float cheek=ramp(11,21,q)*ramp(.45f,1,cosf(y*.83f+q*.31f+j));
                base=mix(base,cinnamon,.88f*max(cheek,mark));
                base=mix(base,cream,ramp(1,14,y)*.88f);
                float eye=sq((q-10)/9)+sq((y+2)/6);
                base=mix(base,ivory,bump(eye)*sat(u.z*2)*.74f);
                length*=.38f+1.2f*ramp(.68f,.04f,u.z)*ramp(-8,7,y);
                dir={u.x*.98f,.36f+u.y*.84f,-.52f};
                break;
            }
            case Coat::Tail:
                base=mix(base,cinnamon,ramp(.35f,.98f,cosf(u.x*31+j+u.y*.55f))*.68f);
                base=mix(base,cream,ramp(.82f,.99f,u.x));
                break;
            case Coat::Belly:base=mix(base,ivory,.65f);break;
            default:break;
        }
        return {base,length,dir};
    }
    void hair(V p,V normal,V dir,V color,float length,float tuft,Random &rng){
        // Separate guard hairs catch the rim. Short fibers fill the undercoat.
        float variation=rng.noise(), bright=rng.noise(), fine=rng.next();
        float L=length*(.91f+.25f*variation+.20f*tuft);
        if(fine<.085f)L*=1.46f;
        // Longer guard hairs trail the body more than the dense undercoat.
        if(sweep>0 && L>5){
            float lag=sweep*sat((L-5)*.095f);
            dir.x-=lag;dir.y-=lag*(.45f+.35f*tuft);
            if(fine<.085f)color=color+V{14,11,8}*sat(normal.z+.45f);
        }
        V axis=(dir+normal*.54f+rng.jitter()*.132f).unit();
        V end=p+axis*L;
        end.y+=.0065f*L*L;
        if(end.y>floorY-.28f)end.y=floorY-.28f;
        V root=p-normal*.36f;
        V bend=mix(root,end,.44f)+normal*(.095f*L);
        bend.y=min(bend.y,floorY-.3f);
        color=color*(1+.154f*bright+.036f*tuft);
        float thick=fine<.10f?.35f:.62f;
        canvas.stroke(root,bend,thick,color*.92f,.9f);
        canvas.stroke(bend,end,thick*.91f,color*1.045f,.32f);
    }

    // Uniform sphere directions stay fixed for every frame. A single call paints an
    // oriented ellipsoid of skin and attaches thousands of hairs to the surface.
    void volume(int id,V center,V radii,Basis axes,Coat coat,V color,float length,
                V comb,float ambient=1, int samples=0){
        Random points{uint32_t(191767*id+3319)},rng{uint32_t(id*31337+9001)};
        int count=samples?samples:int(14*(radii.x*radii.y+radii.y*radii.z+radii.z*radii.x))+80;
        for(int i=0;i<count;i++){
            float z=points.noise(),angle=tau*points.next(),r=sqrtf(max(0.f,1-z*z));
            V u={cosf(angle)*r,sinf(angle)*r,z}, local=u*radii;
            V n=axes(V{u.x/radii.x,u.y/radii.y,u.z/radii.z}.unit());
            V p=center+axes(local);
            // A separate RNG for each follicle prevents flicker when a surface turns.
            rng.state=(unsigned(id)*14233+unsigned(i)*2654435761u)|1u;
            if(canvas.view(n).z<-.56f||p.y>floorY)continue;
            float tuft=sinf(14*u.z+4*u.y+2*sinf(5*u.x))+.54f*sinf(17*u.y-8*u.x);
            Hair h=paint(coat,u,local,color,length,comb,tuft);
            h=coatPattern(coat,u,local,h,tuft,id);
            V dir=axes(h.flow)+V{tuft*.12f,tuft*.07f,tuft*.12f};
            V tint=light(n,h.color,ambient);
            // The short underlayer prevents pinholes through sparsely covered edges.
            canvas.stroke(p-n*.34f,p,.89f,tint*.87f,1);
            if(length>0)hair(p,n,dir,tint,h.length,tuft,rng);
        }
    }

    void tail(V base,V a,V b,V tip,float lightness=1){
        Random random{712839};
        constexpr int count=30000;
        for(int i=0;i<count;i++){
            float t=random.next(),angle=tau*random.next();
            V p=bezier(base,a,b,tip,t);
            V dir=(bezier(base,a,b,tip,t+.001f)-bezier(base,a,b,tip,t-.001f)).unit();
            V side=dir.cross(ez).unit(),n=side*cosf(angle)+dir.cross(side)*sinf(angle);
            float tuft=sinf(11*angle+9*t)+.52f*cosf(angle*5-16*t);
            float taper=sqrtf(1-sq(ramp(.82f,1,t)));
            float radius=(5.6f+3.3f*sinf(pi*t)+.4f*tuft)*taper;
            if(blue())radius*=.88f;
            V q=p+n*radius;
            if(q.y>floorY)continue;
            float hairLength=(7+6*sinf(pi*t))*(1-.67f*ramp(.8f,1,t));
            Hair h=paint(Coat::Tail,{t,cosf(angle),sinf(angle)},q,ginger,hairLength,dir,tuft);
            h=coatPattern(Coat::Tail,{t,0,0},q,h,tuft,0);
            Random rng{uint32_t(5347+i*77777u)};
            hair(q,n,dir+n*.08f,light(n,h.color,lightness),h.length,tuft,rng);
        }
    }

    // Ears use two curved triangular sheets with a pale tuft on the inner rim.
    void ear(V center,Basis face,int side,float flick){
        V base=center+face({side*13.f,-12,-3});
        V edge=face({side*9.4f,-.5f,-5.9f});
        V peak=center+face({side*((blue()?18.4f:20.2f)+flick),(blue()?-27.f:-32.f)+abs(flick)*.64f,-8});
        Random points{uint32_t(9230+side)};
        for(int i=0;i<3400;i++){
            float u=points.noise(),t=1-sqrtf(points.next());
            float fold=1-sq(u);
            V p=mix(base+edge*u,peak,t);
            p=p+face({0,1,-2.4f*fold})*(1-t);
            float inner=ramp(.88f,.68f,abs(u))*ramp(.90f,.68f,t);
            V earColor=breed==Breed::Ginger?ginger:mask();
            V c=mix(earColor,blue()?V{151,117,124}:V{173,86,62}+V{42,37,31}*t,inner);
            Random rng{uint32_t(i*43789u+1)};
            V n=face({u*.34f,-.21f,1}).unit();
            V col=light(n,c,side>0?.88f:1.f);
            canvas.stroke(p-ey*.62f,p+ey*.63f,.85f,col);
            if(inner<.45f || (i%9==0)){
                bool pale=(u<-.55f || u>.63f) && t<.68f && rng.next()<.57f;
                V comb=face({-u*(pale?.99f:.19f)*side,-.83f,.12f});
                hair(p,n,comb,pale?(blue()?V{200,211,226}:cream*.93f):col,pale?4.3f:1.75f,.1f,rng);
            }
        }
    }

    void head(V c,float yaw,float pitch,float roll,float blink,float flick,float lick){
        Basis f=Basis::turn(yaw,pitch,roll);
        auto pos=[&](float x,float y,float z){return c+f({x,y,z});};
        for(int i:{-1,1})ear(c,f,i,i<0?flick:-.4f*flick+otherEar);
        volume(41,c,{blue()?24.8f:22.f,blue()?21.8f:20.f,20.8f},f,Coat::Head,ginger,4.2f,{},1.05f);
        volume(42,pos(0,13+mouth*12,19-mouth),{9,5.5,7},f,Coat::Chin,ivory,1.9f,{0,1,-.3f});
        volume(43,pos(0,3,19),{5.8f,7,6.5f},f,Coat::Plain,{236,167,96},1.3f,{0,-1,-.2f});
        for(int side:{-1,1}){
            float v=side;
            volume(44+side,pos(5.3f*v,8,21.5f),{7.7f,6.1f,6.7f},f,Coat::Muzzle,
                ivory,1.5f,{v,.6f,0},1.01f);
            // Eyelids and iris turn with the cheek normal rather than a flat decal.
            float glance=side*.46f;
            V sideAxis=f({cosf(glance),0,-sinf(glance)});
            V front=f({sinf(glance),0,cosf(glance)});
            V eye=pos(10.2f*v,-2.3f,18.85f);
            if(canvas.view(front).z<.08f)continue;
            float open=1-blink;
            for(int x=-29;x<=29;x++){
                float u=x/29.f;
                float radius=max(0.f,1-u*u);
                float h=(blue()?4.16f:3.62f)*open*powf(radius,.69f);
                float y0=1.4f*radius-.88f*u*v;
                V line=eye+sideAxis*(u*5.25f)+f.y*y0+front*(1.05f+1.25f*radius);
                for(float y=-h-1.15f;y<h+.66f;y+=.20f){
                    V color={45,23,13};
                    if(y>=-h && y<=h){
                        float value=sat(.36f+.14f*y);
                        color=mix(V{81,93,46},V{178,190,106},value);
                        if(blue())color=mix(V{145,68,13},V{255,194,56},value);
                        if(rag())color=mix(V{22,75,139},V{98,204,255},value);
                        if(sq((u-.04f-lookX)/.41f)+sq((y-lookY)/4.1f)<1)color={21,23,16};
                        if(sq(u+.26f-lookX*.45f)+sq((y+1.9f-.4f*lookY)/4.f)<.047f)color=ivory;
                    }
                    V pt=line+f.y*y;
                    canvas.stroke(pt,pt,.46f,color,1);
                }
            }
            canvas.curve(pos(6*v,-8,19),pos(9*v,-11,18),pos(13*v,-9,16),pos(18*v,-6,14),1.7f,breed==Breed::Ginger?V{117,53,22}:mask()*.78f);
        }
        // Nose leather, mouth, whisker follicles and whiskers.
        for(int j=0;j<21;j++)for(int i=-23;i<=23;i++){
            float t=j/20.f;
            V p=pos(i*.178f*(1-.79f*t),3.6f+3.9f*t,28.f+.8f*sinf(pi*t));
            V color=mix(blue()?V{83,72,91}:nose,V{104,46,36},sat(t*.40f+(abs(i)>14&&j>6&&j<13?.71f:0)));
            canvas.stroke(p,p,.48f,color,1);
        }
        canvas.stroke(pos(0,7,28),pos(0,11.6f,27.5f),.75f,umber);
        for(float v:{-1.f,1.f}){
            canvas.curve(pos(0,11.5f,27.7f),pos(v*2,13.6f,27),pos(v*6,14,25),pos(v*9,12,24),1.22f,umber);
            for(int i=0;i<5;i++){
                float y=5+i*1.74f;
                V root=pos(v*(6.5f+i%2*2),y,28-i*.22f);
                canvas.stroke(root,root+f.x*.37f,.8f,{124,78,53});
                canvas.curve(root,pos(16*v,y-1,33),pos(25*v,y-8+i*2,36),
                             pos(v*(34-i),y-7+i*5,37-i*1.9f),.54f,ivory);
            }
        }
        if(mouth>.02f){
            // Open the jaw beneath the muzzle. The tongue curls forward as
            // the lips part, leaving a dark rim and two small upper canines.
            float height=6.6f*mouth;
            for(float y=-1;y<=1;y+=.055f)for(float x=-1;x<=1;x+=.053f){
                if(x*x+y*y>=1)continue;
                V shade=mix(V{51,19,27},V{129,48,59},sat(.45f+.55f*y));
                float z=26.9f-.8f*x*x;
                if(sq(x/.79f)+sq((y-.62f)/.57f)<1){
                    shade=mix(V{191,76,98},V{255,158,162},sat(.68f+y*.4f-abs(x)*.62f));
                    if(abs(x)<.055f && y<.54f)shade=shade*.8f;
                    z+=.6f;
                }
                if(y<-.12f && abs(abs(x)-.68f)<.24f*(-.12f-y))shade=ivory;
                V pt=pos(8.2f*x,12+height*(y+1),z);
                canvas.stroke(pt,pt,.55f,shade);
            }
        }
        if(lick>.04f)volume(58,pos(0,13+lick*2,27),{3.2f,1.6f+lick*3,2},f,
                 Coat::Plain,{240,114,118},0,{},1.1f);
    }
};
} // namespace fur
