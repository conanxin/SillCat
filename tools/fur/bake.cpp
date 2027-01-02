#include "rig.h"
#include "palette.h"
#include <filesystem>
namespace fur {
void link(Groom &g,int seed,V a,V b,float radius,float fluff,V col,float brightness,Coat coat,int density){
    V d=b-a;
    g.volume(seed,(a+b)*.5f,{max(radius,d.len()*.52f+radius*.38f),radius,radius*.91f},
        Basis::along(d),coat,col,fluff,{.94f,.08f,0},brightness,density);
}

void leg(Groom &g,const Rig &r,int i){
    bool rear=i<2, near=i%2;
    float side=near?1.f:-1.f,lum=near?1.f:.79f;
    int id=60+i*9;
    float u=r.twist;
    V down={0,cosf(u),sinf(u)},across={0,-sinf(u),cosf(u)};
    V hip=(rear?r.hip:r.chest)+across*(side*13.f)+r.joint[i];
    V foot=r.paws[i];
    V d=foot-hip;
    float gap=d.dot(down);
    float fold=sat((74-gap)*.024f);
    V knee,hock;
    if(rear){
        knee=hip+down*(19-11*fold)+ex*(12+fold*14+d.x*.25f)+across*(side*2);
        hock=mix(hip,foot,.67f)-ex*(19+fold*7)+down*(1-fold*9);
        if(near && r.scratch>0){
            knee=mix(knee,V{167,107,32},r.scratch);
            hock=mix(hock,V{146,97,42},r.scratch);
        }
        link(g,id,hip-down*10,knee,15,7,ginger,lum,Coat::Flank,11500);
        link(g,id+1,knee,hock,10,5,ginger,lum,Coat::Leg,5100);
    }else{
        knee=mix(hip,foot,.4f)-ex*(7+fold*8)+down*(4+fold*7);
        if(near)knee=mix(knee,hip+V{4,28,6}+ex*(d.x*.39f),r.wave);
        hock=mix(knee,foot,.8f)-ex*4-down*3;
        link(g,id,hip-down*12,knee,11,7,ginger,lum,Coat::Plain,6500);
        link(g,id+1,knee,hock,7,4,ginger,lum,Coat::Leg,3800);
    }
    V ankle=foot-ex*3-down*3;
    link(g,id+2,hock,ankle,5.5f,2.7f,{237,170,94},lum,Coat::Leg,3000);
    link(g,id+3,mix(hock,ankle,rear?.63f:.1f),foot,5.1f,1.4f,cream,lum,Coat::Sock,1900);
    Basis basis={ex,down,across};
    g.volume(id+4,foot,{8.1f,5.2f,6.2f},basis,Coat::Sock,ivory,1.24f,{1,0,0},lum,1800);
    for(int k=-1;k<=1;k++){
        g.volume(id+6+k,foot+ex*(6-abs(k))+down+across*(3.2f*k),
            {3.6f,4.6f,2.3f},basis,Coat::Sock,ivory,1.05f,{1,0,0},lum,590);
    }
}
bool tracksEars(const string &name){
    return name=="Walk" || name=="Trot" || name=="Watch" || name=="Gaze";
}
void render(Canvas &can,const string &name,float t,Breed breed,bool proof=false){
    Rig r=pose(name,t);
    Groom g{can,breed};
    g.separateEars=!proof && tracksEars(name);
    g.sniff=r.sniff;
    g.lookX=r.lookX;g.lookY=r.lookY;g.sun=r.sun;g.mouth=r.mouth;
    if(name=="Yawn")g.otherEar=10*r.mouth;
    if(name=="Pivot"){
        float a=pivotAngle(t);can.cosine=cosf(a);can.sine=sinf(a);
        can.reverse=t>.5f;
    }
    if(name=="Listen")g.otherEar=12*bump((t-.49f)*17)+6*bump((t-.83f)*22);
    if(name=="Glance")g.otherEar=6*bump((t-.24f)*14);
    if(name=="Swish" || name=="Trail"){
        g.tail(r.hip-ex*13-ey*12,r.tailA,r.tailB,r.tailEnd);
        return;
    }
    if(name=="Walk" || name=="Trot" || name=="Climb" || name=="Wiggle" || name=="Bow")
        g.sweep=(name=="Trot"?.21f:.12f)*(.8f+.4f*sinf(2*tau*t-.84f));
    if(g.blue()){
        // Short, strong neck and a rounder trunk. Paw contacts remain unchanged.
        r.head.x-=3;r.chest.x-=3;r.hip.x+=3;
    }
    V hips=r.hip,shoulder=r.chest;
    Basis body=Basis::along(shoulder-hips);
    V y=body.y*cosf(r.twist)+body.z*sinf(r.twist);
    V z=body.z*cosf(r.twist)-body.y*sinf(r.twist);
    body.y=y;body.z=z;
    V mid=mix(hips,shoulder,.48f);
    float length=(shoulder-hips).len();
    g.volume(1,mid,{length*.5f+23,(g.blue()?30.f:26.f)+4*r.curl,g.blue()?26.f:23.f},body,
        Coat::Back,ginger,10,{-1,.79f,0},1,55000);
    g.volume(2,hips-body.x*1.2f,{26,27,21},body,
        Coat::Flank,ginger,10,{-1,.71f,0},.96f,25500);
    g.volume(3,mid+y*14,{length*.46f+6,15,19},body,
        Coat::Belly,cream,8,{-.62f,.92f,0},.89f,24000);
    V neck=mix(shoulder,r.head,.48f);
    g.volume(4,neck,{(r.head-shoulder).len()*.52f+14,23,21},
        Basis::along(r.head-shoulder),Coat::Chest,ginger,8.5f,{-1,.35f,0},1.03f,31000);
    g.volume(5,shoulder+body.x*3,{21,28,21},body,Coat::Chest,
        {224,141,64},10,{-.18f,.92f,0},.98f,26000);
    for(int i=0;i<4;i++)leg(g,r,i);
    if(name!="Watch" && name!="Listen" && name!="Gaze" && (proof || (name!="Walk" && name!="Trot")))g.tail(hips-ex*13-y*12,r.tailA,r.tailB,r.tailEnd);
    g.head(r.head,r.yaw,r.pitch,r.roll,r.blink,r.flick,r.tongue);
}
struct Clip { string name;int frames;bool loop; };
const vector<Clip> clips={
    {"Walk",48,true},{"Watch",24,true},{"Wash",24,false},{"Groom",24,false},
    {"Nap",16,true},{"Paw",16,false},{"Love",16,false},{"Aim",8,false},
    {"Gather",6,false},{"Leap",16,false},{"Land",6,false},{"Carry",12,true},
    {"Stretch",32,false},{"Roll",40,false},{"Settle",8,false},{"Lie",10,false},
    {"PerchedAim",8,false},{"PerchedGather",6,false},{"PerchedLand",6,false},
    {"Blink",20,false},{"Flinch",16,false},
    {"Trot",32,true},{"Climb",24,true},{"Bow",28,false},{"Wiggle",20,false},
    {"Pivot",24,false},{"Uncurl",16,false},{"Sprawl",24,true},
    {"Listen",24,false},{"Swish",24,true},
    {"Gaze",45,false},{"Yawn",32,false},{"Scratch",40,false},
    {"Bask",40,false},{"Nuzzle",32,false},
    {"Eat",48,false},{"Wand",32,false},{"Box",64,false},
    {"Trail",40,false},{"Sniff",36,false},{"Glance",40,false}
};
// A row matches one body frame. Four angles per ear, mirror in the
// player with the whole cat. Use the exact pose of the head in each row.
void ears(const Clip &c,const string &out,Breed breed){
    constexpr int w=88,h=76;
    bool moving=c.name=="Walk" || c.name=="Trot";
    int x=moving?205:157,y=moving?5:0;
    Bytes image(w*8*h*c.frames*4);
    #pragma omp parallel for schedule(dynamic)
    for(int i=0;i<c.frames;i++){
        Rig r=pose(c.name,float(i)/(c.frames-(c.loop?0:1)));
        if(breed==Breed::Blue)r.head.x-=3;
        Basis face=Basis::turn(r.yaw,r.pitch,r.roll);
        Canvas canvas;
        for(int j=0;j<8;j++){
            int side=j<4?-1:1;
            Groom g{canvas,breed};
            g.ear(r.head,face,side,(j%4)*4.f);
            canvas.copy(image,w*8,(j%8)*w,i*h,x,y,w,h);
            for(int row=y*S;row<(y+h)*S;row++)
                fill_n(&canvas.pix[row*X+x*S],w*S,Pixel{});
        }
        for(auto &p:canvas.pix)if(p.z>-800){
            int pos=int(&p-canvas.pix.data()); fprintf(stderr,"Ear outside tile in %s %d (%d,%d)\n",c.name.c_str(),i,(pos%X)/S,(pos/X)/S);
            abort();
        }
    }
    Palette{}.write(out+"/"+c.name+"Ears.png",w*8,h*c.frames,image);
}
// Evaluate the continuous rig, not just the frames selected for a sheet.
// A paw that stays planted must be stationary in screen coordinates.
void verifyGait(bool running,bool climbing){
    constexpr int samples=4096;
    const float stance=climbing?.57f:running?.48f:.625f;
    const float lead=climbing?.31f:running?.5f:.19f;
    const float stride=climbing?103:running?128:85;
    float worst=0,lift[4]={};
    Rig first=gait(0,running,climbing),prev=first;
    for(int i=1;i<=samples;i++){
        float t=float(i)/samples;
        Rig r=gait(t,running,climbing);
        int contacts=0;
        for(int j=0;j<4;j++){
            float p=stepPhase(t,j,lead);
            if(p<=stance){
                if(abs(r.paws[j].y-154)>.001f)throw runtime_error("Paw above ground in stance");
                ++contacts;
                if(p>=1.f/samples){
                    float slip=abs(r.paws[j].x-prev.paws[j].x+stride/samples);
                    worst=max(worst,slip);
                }
            }
            if(r.paws[j].y>154.001f)throw runtime_error("Foot below surface");
            lift[j]=max(lift[j],154-r.paws[j].y);
        }
        if(!running && contacts<2)throw runtime_error("Lost walking support");
        prev=r;
    }
    for(int j=0;j<4;j++)
        if(lift[j]<10 || (first.paws[j]-prev.paws[j]).len()>.001f)
            throw runtime_error("Incomplete stride");
    if(worst>.0001f || (first.head-prev.head).len()>.001f)
        throw runtime_error("Gait discontinuity");
    printf("%s: %d samples, max stance displacement %.7f\n",
        climbing?"climb":running?"trot":"walk",samples,worst);
}
void bake(Clip c,string out,Breed breed){
    if(tracksEars(c.name))ears(c,out,breed);
    int cols=min(8,c.frames),rows=(c.frames+cols-1)/cols;
    Bytes image(W*cols*H*rows*4);
    #pragma omp parallel for schedule(dynamic)
    for(int i=0;i<c.frames;i++){
        Canvas canvas;
        render(canvas,c.name,float(i)/(c.frames-(c.loop?0:1)),breed);
        canvas.copy(image,cols*W,(i%cols)*W,(i/cols)*H);
    }
    Palette{}.write(out+"/"+c.name+".png",W*cols,H*rows,image);
    fprintf(stderr,"%s: %d frames\n",c.name.c_str(),c.frames);
}
}
int main(int argc,char **args){
    using namespace fur;
    string looks=argc>2?args[2]:"all";
    if(argc>1&&string(args[1])=="--proof"){
        Bytes image(W*3*H*4*4);
        vector<pair<string,float>> samples={{"Walk",0},{"Walk",.21f},{"Watch",.2f},
          {"Wash",.53f},{"Groom",.45f},{"Nap",.35f},
          {"Stretch",.62f},{"Roll",.47f},{"Paw",.42f},
          {"Sniff",.35f},{"Glance",.48f},{"Trot",.31f}};
        #pragma omp parallel for
        for(int i=0;i<12;i++){
            Canvas can;
            render(can,samples[i].first,samples[i].second,Breed::Ginger,true);
            if(samples[i].first=="Watch")render(can,"Swish",.2f,Breed::Ginger);
            can.copy(image,W*3,(i%3)*W,(i/3)*H);
        }
        png("build/proof.png",W*3,H*4,image);
        return 0;
    }
    if(argc>1 && string(args[1])=="--check"){
        verifyGait(false,false);
        verifyGait(true,false);
        verifyGait(false,true);
        return 0;
    }
    bool any=false;
    for(auto item:vector<pair<string,Breed>>{{"ginger",Breed::Ginger},{"blue",Breed::Blue},{"ragdoll",Breed::Ragdoll}}){
        if(looks!="all" && item.first!=looks)continue;
        string out="assets/"+item.first;
        filesystem::create_directories(out);
        for(auto &clip:clips)if(argc==1||string(args[1])=="all"||clip.name==args[1]||
            (string(args[1])=="toys" && (clip.name=="Eat" || clip.name=="Wand" || clip.name=="Box")) ||
            (string(args[1])=="daily" && (clip.name=="Yawn" || clip.name=="Gaze" || clip.name=="Bask" ||
                clip.name=="Scratch" || clip.name=="Nuzzle"))){
            any=true;bake(clip,out,item.second);
        }
    }
    return any?0:1;
}
