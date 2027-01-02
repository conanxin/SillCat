using System;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        internal bool CanOffer { get { return UsesSheets && CanInterrupt && !Quiet && !Returning; } }
        internal bool PlayingWand { get { return PoseNow==Pose.Wand; } }
        static bool IsActivity(Pose p) { return p==Pose.Eat || p==Pose.Wand || p==Pose.Box; }
        internal bool HasProp { get { return IsActivity(PoseNow); } }
        internal bool BusyWithProp
        {
            get { return HasProp || (PoseNow==Pose.Settle && IsActivity(afterSit)) ||
                    (floorAction.HasValue && IsActivity(floorAction.Value)); }
        }
        internal bool Wide { get { return Toy || PlayingWand; } }

        double nextFavorite=90;
        internal void Offer(Pose action)
        {
            if (!CanOffer || !IsActivity(action)) return;
            Memory.Enjoy(action);
            nextFavorite=Clock+90;
            Perform(action);
        }

        // Use an existing play opportunity. Only human choices teach a
        // preference, otherwise a single favorite could reinforce itself.
        internal bool RevisitFavorite()
        {
            if (!Playful || Period==DayPart.Night || Clock<nextFavorite || !CanOffer ||
                !CanPlay || !Memory.HasRoutine) return false;
            nextFavorite=Clock+90;
            nextPlay=Clock+8;
            Perform(Memory.FavoriteActivity.Value);
            return true;
        }

        // Coordinates are local to the front paws. The toy can still sway
        // autonomously in click-through mode, without tracking the pointer.
        double lureX,lureY,vx,vy,aimX,aimY,aimUntil,swatAt,readyAt;
        internal PointF Lure { get { return new PointF((float)lureX,(float)lureY); } }
        internal double Swat { get { return Limit((Age-swatAt)/.78,0,1); } }
        internal int Hits { get; private set; }
        bool struck;
        void StartWand()
        {
            lureX=142; lureY=-86;
            vx=vy=aimUntil=0;
            Hits=0;
            readyAt=.16;
            swatAt=-2;
            struck=true;
        }
        void GuideWand(double dx,double dy,bool available)
        {
            if (!available || dx*Face<15 || dx*Face>300 || dy<8 || dy>225)
            {
                aimUntil=0;
                return;
            }
            aimX=Limit(dx*Face,66,151);
            aimY=Limit(-dy,-117,-58);
            aimUntil=Age+.58;
        }
        void Swing(double dt)
        {
            bool guided=Age<aimUntil;
            double x=guided?aimX:114+32*Math.Cos(4.1*Age);
            double y=guided?aimY:-91+15*Math.Sin(5.7*Age+.4);
            // A damped spring, substepped for slower Windows timers.
            for(double remaining=dt;remaining>0;remaining-=.012)
            {
                double h=Math.Min(.012,remaining);
                vx+=((x-lureX)*175-vx*18)*h;
                vy+=((y-lureY)*175-vy*18)*h;
                lureX=Limit(lureX+vx*h,60,159);
                lureY=Limit(lureY+vy*h,-122,-51);
            }
            if (Age>readyAt && lureX<117 && lureY< -63 && until-Age>.8)
            {
                swatAt=Age;
                readyAt=Age+.94;
                struck=false;
            }
            if (!struck && Swat>=.42 && Swat<=.62 &&
                Math.Abs(lureX-96)<28 && Math.Abs(lureY+98)<29)
            {
                vx=480;vy=-250;struck=true;
                ++Hits;
            }
        }
    }
}
