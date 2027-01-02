#pragma once
#include "groom.h"
namespace fur {
struct Rig {
    V hip={123,76,0},chest={212,79,0},head={249,58,0};
    V tailA={80,68,0},tailB={60,125,0},tailEnd={22,116,0};
    // Each pair is far, near. Paw centers are six units above contact.
    V paws[4]={{108,154,-13},{133,154,14},{213,154,-12},{231,154,14}};
    float yaw=1.17f,pitch=.12f,roll=0,blink=0,flick=0,tongue=0;
    float mouth=0,scratch=0,sun=0,lookX=0,lookY=0;
    float sit=0,curl=0,twist=0,wave=0,sniff=0;
    V joint[4];
};
Rig blend(Rig r,const Rig &b,float t){
    r.hip=mix(r.hip,b.hip,t);r.chest=mix(r.chest,b.chest,t);r.head=mix(r.head,b.head,t);
    r.tailA=mix(r.tailA,b.tailA,t);r.tailB=mix(r.tailB,b.tailB,t);r.tailEnd=mix(r.tailEnd,b.tailEnd,t);
    r.yaw=mix(r.yaw,b.yaw,t);r.pitch=mix(r.pitch,b.pitch,t);r.roll=mix(r.roll,b.roll,t);
    r.blink=mix(r.blink,b.blink,t);r.flick=mix(r.flick,b.flick,t);r.tongue=mix(r.tongue,b.tongue,t);
    r.sit=mix(r.sit,b.sit,t);r.curl=mix(r.curl,b.curl,t);
    r.twist=mix(r.twist,b.twist,t);r.wave=mix(r.wave,b.wave,t);
    for(int i=0;i<4;i++)r.paws[i]=mix(r.paws[i],b.paws[i],t);
    return r;
}
// A planted paw moves backwards at the exact speed of the surface. During
// recovery its toes tuck in, then extend just ahead of the next touchdown.
float stepPhase(float t,int i,float lead){
    return fmodf(t+(i%2?0:.5f)+(i<2?lead:0),1.f);
}
Rig gait(float t,bool running,bool climbing){
    Rig r;
    float stance=climbing?.57f:running?.48f:.625f;
    float stride=climbing?103:running?128:85;
    float lead=running?.5f:climbing?.31f:.19f;
    for(int i=0;i<4;i++){
        float phase=stepPhase(t,i,lead);
        float swing=sat((phase-stance)/(1-stance));
        // Hermite recovery with the same velocity as the ground on both
        // sides of the seam. Smooth the vertical toe velocity at contact.
        float x=stride*(.5f*stance-phase+ease(swing));
        float toe=sinf(pi*swing);
        float lift=(i<2?17.f:15.f)*toe*toe*(1+.17f*sinf(tau*swing));
        r.paws[i].x=(i<2?123:222)+x+(i%2?0:-1);
        r.paws[i].y=154-lift*(running?1.58f:climbing?.79f:1);
        r.paws[i].z+=(i%2?1:-1)*lift*.23f;
        // The scapula slides along the ribcage as the forelimb reaches.
        // The pelvis rotates through a much smaller arc.
        float reach=cosf(tau*(phase-.025f));
        float weight=cosf(tau*(phase-stance*.46f));
        r.joint[i]={(i<2?2.5f:5.f)*reach,(i<2?1.3f:2.6f)*weight-lift*.16f,
                    (i%2?1.f:-1.f)*weight*1.8f};
    }
    float pulse=sinf(2*tau*t),sway=sinf(tau*t);
    float fore=cosf(2*tau*(t-.073f)),hind=cosf(2*tau*(t+lead-.06f));
    r.hip.y+=(running?5.1f:3.3f)*hind;
    r.chest.y+=(running?5.7f:3.f)*fore;
    r.hip.z+=4.f*sinf(tau*(t+lead));r.chest.z+=3.2f*sway;
    r.chest.x-=1.8f*sinf(2*tau*t-.42f);r.hip.x-=1.6f*sinf(2*tau*(t+lead));
    r.head.y+=(running?3.2f:1.55f)*cosf(2*tau*t-1.52f);
    r.head.x+=sinf(2*tau*t-1.8f)*1.28f;
    r.pitch+=.038f*pulse;r.yaw+=.045f*sway;r.roll=.034f*sway;
    r.tailB.y+=8*sinf(tau*t-.5f);r.tailEnd.y+=11*sinf(tau*t-1.29f);
    r.tailEnd.x+=3*cosf(tau*t);r.tailEnd.z+=13*sway;
    if(running){
        r.chest.x+=5;r.head.y+=5;r.pitch-=.09f;
        r.tailA={93,56+4*sway,0};r.tailB={49,79+11*sway,10};
        r.tailEnd={24,53+13*sinf(tau*t-.74f),9*sway};
    }else if(!climbing){
        r.head.y+=5;r.yaw+=.09f;r.pitch-=.04f;
    }
    if(climbing){
        // The wall is the paw plane. The player turns this camera view upright.
        r.hip.y+=18;r.chest.y+=17;r.head.y+=19;r.pitch+=.24f;
        r.head.x-=4;r.yaw-=.16f;
        r.tailA={72,85+4*pulse,0};r.tailB={75,45+11*sway,0};
        r.tailEnd={26,61+8*sinf(tau*t-1),5};
    }
    return r;
}
Rig sitting(float t=0){
    float u=sinf(tau*t);
    Rig r;r.sit=1;
    r.hip={139,109,0};r.chest={189,84+u*1.6f,0};r.head={201,51+u*1.3f,0};
    r.paws[0]={163,154,-16};r.paws[1]={171,154,20};
    r.paws[2]={195,154,-15};r.paws[3]={187,154,14};
    r.tailA={98,143,-6};r.tailB={55,144,11};r.tailEnd={29+3*u,129+9*u,22};
    r.yaw=.59f-.47f*sinf(tau*t);r.pitch=-.03f+.045f*u;
    r.flick=3*sinf(tau*t*4)*bump((t-.72f)*10);
    r.blink=bump((t-.36f)*25);
    return r;
}
Rig asleep(float t=0){
    float s=sinf(tau*t);
    Rig r;r.curl=1;
    r.hip={138,121+.8f*s,0};r.chest={186,123+s*1.65f,2};r.head={212,133+.63f*s,14};
    r.yaw=.36f;r.pitch=.24f;r.roll=.29f;r.blink=1;
    r.paws[0]={154,153,-15};r.paws[1]={169,153,18};
    r.paws[2]={198,154,-3};r.paws[3]={189,154,21};
    r.tailA={66,143,39};r.tailB={133,153,57};r.tailEnd={180+3*s,147,41};
    r.flick=4*sinf(tau*t*3)*bump((t-.63f)*12);
    return r;
}
// Pivot about the center between the two pairs of paws. Planted paws retain
// their world-space contact until their own part of the step begins.
float pivotAngle(float t){return pi*ease(t);}
V spin(V v,float a){
    return {v.x*cosf(a)-v.z*sinf(a),v.y,v.x*sinf(a)+v.z*cosf(a)};
}
Rig turning(float t){
    Rig r;float a=pivotAngle(t),lift=sinf(pi*t);
    r.hip.y+=4*lift;r.chest.y-=2*lift;
    r.head.y-=6*lift;r.head.z+=12*lift;
    r.yaw=a+1.17f*(1-2*ramp(0,.78f,t));
    r.pitch-=.11f*lift;r.roll=.11f*sinf(t*tau);
    r.flick=4*bump((t-.21f)*16);
    V center={170,0,0};
    for(int i=0;i<4;i++){
        float phase=(i<2?.125f:0)+(i%2?.25f:0);
        float s=0,raise=0;
        for(int j=0;j<2;j++){
            float u=sat((t-phase-.5f*j)/.125f);
            s+=.5f*ease(u);
            raise+=sinf(pi*u);
        }
        V start=r.paws[i]-center, end=r.paws[i^1]-center;
        end.z=-end.z;
        // Stay near the joint between footfalls, avoiding overextended ankles.
        r.paws[i]=center+spin(mix(start,end,t),(pi*s-a)*.56f)-ey*(raise*13);
    }
    r.tailA.y-=14*lift;r.tailB.y-=53*lift;r.tailEnd.y-=67*lift;
    r.tailEnd.z-=68*lift;r.tailB.z-=46*lift;r.tailEnd.x+=22*lift;
    return r;
}
Rig onSide(float t){
    Rig r=asleep();
    float breath=sinf(tau*t),dream=bump((t-.58f)*15);
    r.hip={117,131+breath*.75f,0};r.chest={198,129+breath*2,0};
    r.head={233,129+breath*.6f,12};
    r.twist=.93f;r.roll=-.85f;r.yaw=.45f;r.pitch=.11f;
    r.paws[0]={78,151,-6};r.paws[1]={91,153,27};
    r.paws[2]={256,149,-8};r.paws[3]={267+2*dream,153,26};
    r.tailA={71,133,15};r.tailB={44,158,41};r.tailEnd={25+5*breath,135+6*breath,38};
    r.flick=6*dream;r.curl=.5f;
    return r;
}
Rig crouching(){
    Rig r;r.hip={134,107,0};r.chest={199,104,0};r.head={233,73,0};r.pitch=-.32f;
    r.tailA={77,78,0};r.tailB={86,143,1};r.tailEnd={26,134,5};
    r.paws[0].x=125;r.paws[1].x=147;r.paws[2].x=202;r.paws[3].x=218;
    return r;
}
// A desktop icon is much narrower than a walking stride. Tuck the feet
// near the anchor and fold the back legs before leaving or touching down.
Rig compact(){
    Rig r=crouching();
    r.hip={141,103,0};r.chest={183,102,0};r.head={213,76,0};
    r.paws[0].x=150;r.paws[1].x=159;r.paws[2].x=186;r.paws[3].x=194;
    r.tailA={102,87,0};r.tailB={61,134,0};r.tailEnd={30,120,0};
    return r;
}
Rig pose(const string &name,float t){
    Rig r;float wave=sinf(tau*t);
    if(name=="Pivot")return turning(t);
    if(name=="Sprawl")return onSide(t);
    if(name=="Uncurl"){
        r=blend(asleep(),onSide(0),ease(t));
        r.head.y-=11*sinf(pi*t);
        r.paws[3].y-=10*sinf(pi*t);
        return r;
    }
    if(name=="Trail"){
        // A family of tail silhouettes, from a trailing plume to a raised
        // question mark. The player selects the lift independently of stride.
        r.tailA={78-8*t,62-45*t,-4};
        r.tailB={64-20*t,125-139*t,9*t};
        r.tailEnd={22+12*t,118-76*t-13*sinf(pi*t),9*sinf(tau*t)};
        return r;
    }
    if(name=="Sniff"){
        float lean=ramp(.01f,.28f,t)*ramp(.99f,.76f,t);
        float inhale=bump((t-.35f)*18)+.94f*bump((t-.59f)*18);
        r.sniff=inhale;
        r.head=r.head+V{7*lean+2*inhale,-7*lean-3*inhale,2*lean};
        r.hip.x+=2*lean;r.chest.x+=5*lean;r.chest.y-=3*lean+inhale;
        r.pitch-=.29f*lean+.05f*inhale;r.yaw+=.12f*lean;
        r.flick=7*bump((t-.16f)*17);r.blink=.85f*bump((t-.73f)*15);
        r.tailB.y-=44*lean;r.tailEnd.y-=64*lean+5*wave;
        return r;
    }
    if(name=="Glance"){
        float turn=ramp(.03f,.39f,t)*ramp(.96f,.64f,t);
        float follow=ramp(.12f,.46f,t)*ramp(.99f,.68f,t);
        r.yaw-=2.17f*turn;r.roll=.14f*turn;r.pitch-=.18f*turn;
        r.head=r.head+V{-31*turn-9*follow,-10*follow,23*turn};
        r.chest.x-=6*follow;r.chest.z+=9*turn;r.hip.z-=3*turn;
        r.twist=-.16f*follow;r.lookX=-.32f*turn;
        r.blink=.77f*bump((t-.73f)*21);
        r.flick=11*bump((t-.1f)*20)+5*bump((t-.49f)*19);
        r.tailB.y-=34*follow;r.tailEnd.y-=58*follow+8*sinf(tau*t);
        r.tailEnd.x+=9*follow;
        return r;
    }
    if(name=="Swish"){
        r=sitting();
        float k=.5f-.5f*cosf(tau*t);
        r.tailB.y-=22*k;r.tailEnd.y-=48*k;
        r.tailEnd.x+=23*k+5*wave;r.tailEnd.z+=18*wave;
        return r;
    }
    if(name=="Listen"){
        r=sitting();
        float k=ramp(0,.38f,t)*ramp(1,.68f,t);
        r.yaw-=.54f*k;r.roll=.25f*k;
        r.head=r.head+V{4,-3,4}*k;r.chest.y-=2*k;
        r.blink=.4f*bump((t-.78f)*19);
        r.flick=10*bump((t-.2f)*15)+6*bump((t-.64f)*17);
        return r;
    }
    if(name=="Walk"||name=="Trot"||name=="Climb")return gait(t,name=="Trot",name=="Climb");
    if(name=="Wiggle"){
        float k=ramp(0,.42f,t)*ramp(1,.86f,t);
        float shake=k*sinf(tau*2.5f*t);
        r.chest={212,79+34*k,0};r.head={249,58+32*k,0};
        r.hip={123+2*shake,76-9*k+3*shake,8*shake};
        r.pitch-=.22f*k;r.yaw-=.28f*k;r.flick=3*shake;
        r.tailA.y-=17*k;r.tailB.y-=61*k;r.tailEnd.y-=66*k+19*shake;
        r.tailEnd.z+=24*shake;r.paws[3].x+=11*k;
        return r;
    }
    if(name=="Bow"){
        float k=ramp(0,.38f,t)*ramp(1,.66f,t);
        float lift=ramp(.59f,.83f,t)*ramp(1,.83f,t);
        r.hip.x-=10*k;r.hip.y-=6*k;r.chest.y+=38*k;r.chest.x-=13*k;
        r.head.y+=55*k-9*lift;r.head.x-=6*k;
        r.tailA.y-=29*k;r.tailB.y-=108*k;r.tailEnd.y-=74*k+9*wave;
        r.tailEnd.x+=17*k;r.blink=k;r.pitch+=.26f*k-.30f*lift;
        r.paws[2].x+=54*k;r.paws[3].x+=41*k;
        r.flick=3*bump((t-.86f)*15);return r;
    }
    if(name=="Eat"){
        // Keep the front toes behind the bowl. Lower the shoulders and flex
        // the neck before making four small bites above the rim.
        r=sitting();
        float k=ramp(.04f,.24f,t)*ramp(.94f,.77f,t);
        float chew=sinf(tau*4*sat((t-.23f)/.54f))*k;
        r.hip.x+=3*k;r.chest=r.chest+V{16,16,0}*k;
        r.head=mix(r.head,V{244+chew*2,108+chew*4,7},k);
        r.yaw+=.4f*k;r.pitch+=.94f*k+.05f*chew;
        r.roll=.09f*wave*k;
        r.blink=k*(.52f+.48f*chew)+bump((t-.9f)*28);
        r.tongue=k*sat(chew)+bump((t-.89f)*25);
        r.tailEnd.y-=17*sinf(pi*t)+7*wave;r.flick=3*chew;
        r.paws[3].x+=12*k;r.wave=.65f*k;
        return r;
    }
    if(name=="Wand"){
        // One swat. The player chooses when to start it as the lure swings by.
        r=sitting();
        float k=ramp(.05f,.42f,t)*ramp(.96f,.58f,t);
        float reach=ramp(.14f,.43f,t)*ramp(.91f,.55f,t);
        r.head=r.head+V{15*k,-4*k,-2*k};r.yaw+=.57f*k;
        r.pitch-=.24f*k;r.flick=5*bump((t-.51f)*16);
        r.blink=.8f*bump((t-.56f)*12);r.chest.x+=14*k;
        r.paws[3]=mix(r.paws[3],V{265,61-8*wave,28},reach);
        r.paws[3].y-=26*sinf(pi*reach);r.wave=reach;
        r.tailB.y-=9*k;r.tailEnd.y-=32*k;
        return r;
    }
    if(name=="Box"){
        // Tuck once, pop up, duck below the rim and peek out the other way.
        r=sitting();
        float inside=ramp(.02f,.19f,t)*ramp(.98f,.83f,t);
        float first=ramp(.22f,.32f,t)*ramp(.54f,.46f,t);
        float second=ramp(.58f,.68f,t)*ramp(.88f,.81f,t);
        float open=first+second;
        float turn=.47f*first-.52f*second;
        float bob=2*sinf(tau*3*t);
        r.hip=mix(r.hip,{144,132,0},inside);
        r.chest=mix(r.chest,{175,128-42*open+bob,6},inside);
        r.head=mix(r.head,{172+turn*21,130-65*open+bob,14},inside);
        r.pitch=mix(r.pitch,.37f-.45f*open,inside);r.yaw=mix(r.yaw,turn,inside);
        r.roll=open*.15f*wave;
        r.blink=inside*(1-open)+bump((t-.405f)*40)+bump((t-.744f)*42);
        r.flick=6*bump((t-.36f)*24)-4*bump((t-.79f)*30);
        r.tailB.y-=inside*(22+23*wave);r.tailEnd.y-=inside*(56+33*wave);
        r.paws[2]=mix(r.paws[2],{154,94,37},first);
        r.paws[3]=mix(r.paws[3],{194,94,39},second);
        r.wave=second;
        return r;
    }
    if(name=="Gaze"){
        // Nine directions across the desktop, five elevations. Eye motion
        // leads the neck at each end of its comfortable range.
        int tile=int(t*44+.5f);
        float x=((tile%9)-4)/4.f,y=((tile/9)-2)/2.f;
        r=sitting();
        r.head=r.head+V{5*x,5*y,3*(1-abs(x))};
        r.yaw=.25f+.88f*x;r.pitch=.41f*y;
        r.roll=-.09f*x*(1-y*y);r.flick=1.5f*x;
        r.lookX=.35f*x;r.lookY=1.45f*y;
        return r;
    }
    if(name=="Yawn"){
        r=sitting(t);
        float lift=ramp(.08f,.54f,t)*ramp(.93f,.62f,t);
        float stretch=ramp(0,.45f,t)*ramp(1,.60f,t);
        r.yaw=.46f-.35f*stretch;r.roll=.10f*wave;
        r.mouth=ramp(.14f,.5f,t)*ramp(.82f,.62f,t);
        r.blink=ramp(.06f,.32f,t)*ramp(.91f,.63f,t);
        r.pitch=.12f-.48f*lift+.2f*bump((t-.84f)*18);
        r.head=r.head+V{4*stretch,-8*lift,4*stretch};
        r.chest.y-=4*lift;r.flick=7*r.mouth;
        r.tailEnd.y-=20*lift;
        return r;
    }
    if(name=="Scratch"){
        r=sitting();
        float k=ramp(.02f,.24f,t)*ramp(.98f,.8f,t);
        float kick=sinf(tau*5*sat((t-.19f)/.66f))*k;
        r.scratch=k;
        r.chest.x-=4*k;r.chest.y+=8*k;r.hip.z-=6*k;
        r.head=r.head+V{-12*k,23*k+2*kick,2*k};
        r.pitch+=.25f*k;r.roll+=(-.49f*k+.07f*kick);
        r.yaw+=.19f*k;r.blink=k*(.93f+.07f*kick);
        r.flick=5*k-4*kick;
        r.paws[1]=mix(r.paws[1],{163+5*kick,70-8*kick,31},k);
        r.paws[1].x-=20*sinf(pi*k);
        r.paws[1].z+=13*sinf(pi*k);
        r.tailEnd.y-=13*k;r.tailEnd.x+=4*kick;
        return r;
    }
    if(name=="Bask"){
        r=sitting();
        float k=ramp(0,.22f,t)*ramp(1,.82f,t);
        float breath=sinf(tau*2*t)*k;
        r.sun=k;
        r.head=r.head+V{5*k,-7*k+1.7f*breath,4*k};
        r.chest.y+=2*breath-4*k;
        r.yaw-=.32f*k+.21f*wave*k;r.pitch-=.5f*k+.06f*breath;r.roll=.14f*wave*k;
        r.blink=ramp(0,.17f,t)*ramp(1,.9f,t);
        r.flick=5*bump((t-.47f)*19);r.tailEnd.y-=12*k+10*breath;
        return r;
    }
    if(name=="Nuzzle"){
        // Two mirrored cats are 224 model units apart. Only the noses
        // should meet. Keep all paws planted as the neck inclines.
        float lean=ramp(.02f,.42f,t)*ramp(.98f,.64f,t);
        r.head=r.head+V{7*lean,-4*lean+wave*3.5f,3*lean};
        r.chest.x+=3*lean;r.yaw+=.23f*lean;
        r.pitch-=.14f*lean;r.roll=.09f*wave;
        r.blink=ramp(.27f,.46f,t)*ramp(.81f,.57f,t);
        r.tailA.y-=35*lean;r.tailB.y-=95*lean;
        r.tailEnd.y-=83*lean+16*wave;r.tailEnd.x+=15*lean;r.flick=3*wave;
        return r;
    }
    if(name=="Watch")return sitting(t);
    if(name=="Nap")return asleep(t);
    if(name=="Settle")return blend(r,sitting(),ease(t));
    if(name=="Lie")return blend(sitting(),asleep(),ease(t));
    if(name=="Blink"){
        r=sitting();
        float lean=ramp(0,.41f,t)*ramp(1,.59f,t);
        r.blink=ramp(.16f,.39f,t)*ramp(.83f,.59f,t);
        r.head=r.head+V{6,6,4}*lean;
        r.chest.x+=3*lean;r.pitch+=.17f*lean;r.yaw-=.5f*lean;
        r.roll=.19f*lean;r.tailEnd.y-=14*sinf(pi*t);
        r.flick=3.8f*bump((t-.79f)*12);
        return r;
    }
    if(name=="Flinch"){
        r=sitting();
        float recoil=ramp(0,.19f,t)*ramp(1,.29f,t);
        r.head=r.head+V{-21,9,-3}*recoil;r.chest.x-=10*recoil;
        r.yaw+=.44f*recoil;r.pitch-=.25f*recoil;r.roll=-.18f*recoil;
        r.blink=bump((t-.135f)*9);r.flick=10*recoil;
        r.tailB.y-=17*recoil;r.tailEnd.y-=31*recoil;r.tailEnd.x+=12*recoil;
        return r;
    }
    if(name=="Wash"||name=="Groom"){
        bool licking=name=="Groom";
        r=sitting();
        float activity=ramp(0,.22f,t)*ramp(1,.85f,t);
        float lick=.5f-.5f*cosf(tau*t*3);
        r.head=mix(r.head,licking?V{190,71+lick*8,21}:V{200,66+lick*6,6},activity);
        r.pitch+=activity*(licking?.92f+.17f*lick:.37f*lick);
        r.yaw-=activity*(licking?1.35f:.37f);
        r.roll-=activity*(licking?.25f:.05f);
        r.blink=activity;r.tongue=activity*lick;
        if(!licking){
            float wipe=.5f+.5f*sinf(t*tau*2);
            r.paws[3]=mix(r.paws[3],V{194+wipe*5,90-22*wipe,33},activity);
            r.wave=activity;
        }
        return r;
    }
    if(name=="Paw"){
        r=sitting();float reach=ramp(0,.32f,t)*ramp(1,.49f,t);
        r.head=r.head+V{14,1,0}*reach;r.yaw+=.57f*reach;
        r.paws[3]=mix(r.paws[3],{269,88-18*sinf(pi*t),18},reach);
        r.chest.x+=9*reach;r.wave=reach;
        return r;
    }
    if(name=="Love"){
        r=sitting();
        float k=ramp(0,.27f,t)*ramp(1,.7f,t);
        r.head=r.head+V{3*wave,-5,0}*k;
        r.yaw-=.35f*k;r.pitch-=.29f*k;r.roll=-.26f*k+.08f*wave;r.blink=k;
        r.tailEnd.y-=20*k;
        return r;
    }
    if(name=="Stretch"){
        Rig s=r;
        s.hip={123,74,0};s.chest={202,117,0};s.head={242,122,1};
        s.pitch=.27f;s.yaw=1.06f;s.blink=.94f;
        s.tailA={94,40,0};s.tailB={71,8,5};s.tailEnd={39,34,6};
        s.paws[2]={265,154,-18};s.paws[3]={278,154,19};
        s.paws[0].x=104;s.paws[1].x=116;
        s.chest.y+=4*sinf(t*pi);
        if(t<.55f)return blend(asleep(),s,ramp(0,.53f,t));
        return blend(s,r,ramp(.65f,1,t));
    }
    if(name=="Roll"){
        r=asleep();
        float k=ramp(0,.38f,t)*ramp(1,.62f,t);
        r.twist=(2.58f+.22f*sinf(tau*t*2))*k;
        r.hip.x-=8*k;r.chest.x+=7*k;
        r.head=mix(r.head,V{229+wave*4,131,11},k);
        r.roll-=1.78f*k;r.yaw+=.09f*k;r.pitch-=.17f*k;r.blink-=.87f*k;
        r.tailA=mix(r.tailA,{82,122,0},k);
        r.tailB=mix(r.tailB,{71,158,15},k);
        r.tailEnd=mix(r.tailEnd,{37,129+9*wave,8},k);
        for(int i=0;i<4;i++){
            float kick=sinf(tau*t*3+i*1.4f);
            V root=i<2?r.hip:r.chest;
            V p={i<2?26+kick*7:9+kick*6,56+kick*10,(i%2?1.f:-1.f)*19};
            float u=r.twist;
            r.paws[i]=mix(r.paws[i],root+V{p.x,p.y*cosf(u)-p.z*sinf(u),
                p.y*sinf(u)+p.z*cosf(u)},k);
            r.paws[i].y=min(154.f,r.paws[i].y);
        }
        return r;
    }
    if(name=="PerchedLand"){
        auto s=compact();s.pitch=.1f;s.head.y+=10;
        return blend(s,sitting(),ease(t));
    }
    if(name=="PerchedAim"){
        auto s=sitting();s.pitch-=.42f*ease(t);s.yaw+=.33f*ease(t);
        s.head.y-=5*ease(t);s.tailEnd.y-=10*sinf(pi*t);return s;
    }
    if(name=="PerchedGather")return blend(pose("PerchedAim",1),compact(),ease(t));
    if(name=="Aim"){
        r.pitch-=.53f*ease(t);r.head.y-=7*ease(t);
        r.tailEnd.y-=17*sinf(t*pi);r.flick=3*sinf(pi*t);
        return r;
    }
    if(name=="Gather")return blend(pose("Aim",1),compact(),ease(t));
    if(name=="Leap"){
        float u=sinf(pi*t);
        r.hip={133,86-12*u+12*wave,0};r.chest={207,85-9*u-10*wave,0};
        r.head={242,63-6*u-12*wave,0};r.pitch=.04f-.41f*wave;
        r.tailA={74,74+12*wave,0};r.tailB={56,112+16*wave,0};r.tailEnd={26,111+22*wave,0};
        r.paws[0]={79-25*u,127+8*wave,-14};r.paws[1]={92-16*u,124+7*wave,16};
        r.paws[2]={246+23*u,117-19*wave,-14};r.paws[3]={252+23*u,128-15*wave,14};
        r=blend(compact(),r,ramp(0,.22f,t));
        auto s=compact();s.pitch=.1f;s.head.y+=10;
        return blend(r,s,ramp(.76f,1,t));
    }
    if(name=="Land"){
        auto s=compact();s.head.y+=10;s.pitch=.1f;
        return blend(s,r,ease(t));
    }
    if(name=="Carry"){
        r.hip={147,75,0};r.chest={200,63,0};r.head={226,47,0};r.yaw=.47f;
        r.tailA={109,68,0};r.tailB={128,134,0};r.tailEnd={82+10*wave,136,0};
        for(int i=0;i<4;i++)r.paws[i]={float(i<2?124:211)+(i%2?8:-8)+8*wave,
            float(i<2?151:138),(i%2?1.f:-1.f)*13};
        return r;
    }
    throw runtime_error("Unknown action "+name);
}
} // namespace fur
