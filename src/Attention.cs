using System;
using System.Collections.Generic;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        // The gait uses distance, but the tail and the two ears have clocks of
        // their own. A separate seed keeps these small motions out of routing.
        readonly Random gestures;
        double nextFlick,flickStart=-10,alertUntil,tailPhase,lift=.18,tailSpeed,interest;
        double nextInspection;
        bool farFirst,resumeWalk,scanned;
        internal bool NoticesIcons=true;
        internal int TailFrame { get { return (int)(tailPhase*24); } }
        internal int TrailFrame { get { return (int)Math.Round(Limit(lift,0,1)*39); } }
        internal bool Inspecting { get { return PoseNow==Pose.Sniff || PoseNow==Pose.Glance; } }
        internal int EarFrame(bool near)
        {
            double t=Clock-flickStart-((near==farFirst)?.135:0);
            if (t<=0 || t>=.36) return 0;
            double amount=t<.085?t/.085:Math.Pow(1-(t-.085)/.275,1.55);
            return (int)Math.Round(amount*((near==farFirst)?2:3));
        }
        void Alert(bool behind)
        {
            if (!UsesSheets || Sleeping || Quiet || Returning || Meeting || !CanInterrupt) return;
            alertUntil=Clock+.75;
            if (Clock-flickStart<.86) return;
            farFirst=behind;
            flickStart=Clock;
            nextFlick=Clock+2.8+gestures.NextDouble()*3.6;
        }

        void AdvanceMotion(double dt)
        {
            if (!UsesSheets) return;
            if (Clock>=nextFlick && (PoseNow==Pose.Walk || PoseNow==Pose.Watch || PoseNow==Pose.Gaze))
            {
                farFirst=gestures.Next(2)==0;
                flickStart=Clock;
                nextFlick=Clock+3.2+gestures.NextDouble()*5;
            }
            bool running=PoseNow==Pose.Trot;
            double arousal=(Clock<alertUntil || running || Inspecting)?1:0;
            interest+=(arousal-interest)*(1-Math.Exp(-(arousal>interest?6:1.6)*dt));
            double rate=Personality==Temper.Sleepy?.17:Personality==Temper.Shy?.211:.25;
            tailPhase=(tailPhase+dt*(rate+.046*Math.Sin(Clock*1.3)+interest*.19))%1;
            // A damped lift with a slower secondary wave at the tip. The
            // standing tail does not restart on every footfall or coat change.
            double wave=Math.Sin(tailPhase*Math.PI*2);
            double want=.165+.084*wave+.053*Math.Cos(3.05*Clock)+.69*interest;
            for(double remaining=dt;remaining>0;remaining-=.015)
            {
                double h=Math.Min(.015,remaining);
                tailSpeed+=((want-lift)*78-12*tailSpeed)*h;
                lift+=tailSpeed*h;
            }
        }

        bool FreeToInspect
        {
            get
            {
                return Playful && UsesSheets && CanPlay && !target.HasValue && PoseNow==Pose.Walk &&
                    Clock>=nextInspection && Clock>=nextPaw && Math.Abs(goal-X)>24*Scale;
            }
        }
        void Inspect(Pose action,bool resume)
        {
            resumeWalk=resume;
            nextInspection=Clock+7;
            Set(action,action==Pose.Sniff?2.08:2.32);
        }
        bool PointerCue(double dx,double dy,double speed)
        {
            if (!FollowEyes || !UsesSheets || Quiet || Returning || Meeting || game!=Game.None) return false;
            double ahead=dx*Face;
            if (Math.Abs(dx)<250 && dy>=18 && dy<223) Alert(ahead<0);
            if (!FreeToInspect || dy<46 || dy>137 || speed>170) return false;
            // Keep the approach clear. If gaze or chase starts on the first
            // distant sample, the cat is no longer walking at nose distance.
            if (ahead>=115 && dy>=70)
            {
                if (ahead<=168) Inspect(Pose.Sniff,true);
                return true;
            }
            if (ahead<=-112)
            {
                if (ahead>=-206) Inspect(Pose.Glance,true);
                return true;
            }
            return false;
        }

        // Reuse the current icon geometry refresh. Ignore initial inventory,
        // mass reflows, and shifts too small to distinguish from layout jitter.
        void ChangedSteps(Point[] previous)
        {
            bool ready=scanned;
            scanned=true;
            if (!ready || !NoticesIcons || Period==DayPart.Night || !FreeToInspect ||
                previous.Length==0 || Steps.Length==0 || Math.Abs(previous.Length-Steps.Length)>3) return;
            var old=new HashSet<Point>(previous);
            int changed=0;
            double closest=double.MaxValue,horizontal=0;
            foreach(Point p in Steps)
            {
                if (old.Contains(p)) continue;
                if (++changed>3) return;
                double dx=(p.X-X)/Scale,dy=(Y-p.Y)/Scale;
                if (Math.Abs(dx)>220 || Math.Abs(dx)<40 || dy<45 || dy>185) continue;
                bool jitter=false;
                foreach(Point before in previous)
                    if (Math.Abs(before.X-p.X)<10*Scale && Math.Abs(before.Y-p.Y)<10*Scale)
                    { jitter=true; break; }
                if (jitter || Occupied(p)) continue;
                double d=dx*dx+dy*dy;
                if (d<closest) { horizontal=dx*Face; closest=d; }
            }
            if (horizontal==0) return;
            Alert(horizontal<0);
            Inspect(horizontal<0?Pose.Glance:Pose.Sniff,true);
        }
    }
}
