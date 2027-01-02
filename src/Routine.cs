using System;
using System.Collections.Generic;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        internal Habits Memory=new Habits();
        internal int Display { get; set; }
        internal int Hour { get; set; }
        internal Temper Personality { get; set; }
        internal bool Returning { get; private set; }
        internal bool CanChooseSpot { get { return CanInterrupt && !Visiting && (Perched || Y==Area.Bottom); } }
        internal Habits.Spot Bed { get { return Memory.Favorite(Display); } }
        bool napRecorded;
        double nextBond;
        double Speed { get { return (Personality==Temper.Sleepy?81:Personality==Temper.Shy?97:112)*(Period==DayPart.Night?.78:1); } }
        internal int SleepChance
        {
            get
            {
                int natural=Period==DayPart.Night?44:
                    Period==DayPart.Sunny && Hour>=12 && Hour<15?28:15;
                int extra=Personality==Temper.Sleepy?22:Personality==Temper.Shy?5:0;
                return (int)Limit(natural+extra+3*Memory.Bias(Hour),5,78);
            }
        }

        // Only explicit requests teach the daily rhythm. A spontaneous nap cannot
        // amplify its own probability on the next visit.
        internal void RequestExplore()
        {
            Memory.Choose(Hour,false);
            Explore();
        }
        internal void RequestRest(bool sleep)
        {
            Memory.Choose(Hour,sleep);
            Rest(sleep);
        }
        internal void Pin()
        {
            if (!CanChooseSpot) return;
            Returning=false;
            Memory.Remember(Display,Area,X,Y,Perched,true);
        }
        internal void Forget()
        {
            Memory.Clear();
            Returning=false;
            napRecorded=Sleeping;
            nextBond=0;
        }
        void RecordNap()
        {
            if (Visiting || napRecorded || Age<8) return;
            napRecorded=true;
            Memory.Remember(Display,Area,X,Y,Perched,false);
        }

        // Store coordinates relative to the work area. An absent or unreachable
        // ledge is never invented. Fall back to the floor below it for this nap.
        Point? Resolve(Point at)
        {
            Point? best=null;
            double limit=42*Scale;
            foreach (Point step in Steps)
            {
                double dx=step.X-at.X,dy=step.Y-at.Y;
                double d=Math.Sqrt(dx*dx+dy*dy);
                if (d<limit) { limit=d; best=step; }
            }
            return best;
        }

        bool Reach(double x,double y,Point step,bool ground)
        {
            double rise=(y-step.Y)/Scale;
            return rise>=22 && rise<=245 && (ground || Math.Abs(x-step.X)/Scale<=305-.45*rise);
        }

        // Walk the directed jump graph backwards only when choosing the next hop.
        // The first reachable predecessor gives a shortest route by number of jumps.
        Point? NextHop(Point bed)
        {
            var queue=new Queue<Point>();
            var seen=new HashSet<Point>();
            queue.Enqueue(bed);
            seen.Add(bed);
            while (queue.Count>0)
            {
                Point goalStep=queue.Dequeue();
                if (Reach(X,Y,goalStep,!Perched)) return goalStep;
                foreach (Point p in Steps)
                    if (!Occupied(p) && p.Y>goalStep.Y && Reach(p.X,p.Y,goalStep,false) && seen.Add(p)) queue.Enqueue(p);
            }
            return null;
        }
        void Approach(Point step)
        {
            double side=step.X>X?-1:1;
            Walk(step.X+side*Math.Min(118*Scale,Math.Abs(step.X-X)),step);
        }
        internal void ReturnHome()
        {
            if (!CanInterrupt || Bed==null) return;
            CancelMeeting();
            Memory.Choose(Hour,true);
            Quiet=false;
            floorAction=null;
            BeginReturn();
        }
        void BeginReturn()
        {
            CancelApproach(); StopPlay();
            Returning=true;
            target=null;
            if (OnWindow) { Dismount(); return; }
            if (UsesSheets && Sleeping) { WakeUp(); return; }
            if (UsesSheets && !Perched && Seated) { Set(Pose.Rise,.36); return; }
            Route();
        }
        void Route()
        {
            var bed=Bed;
            if (bed==null) { Returning=false; Set(Pose.Watch,1.5); return; }
            Point at=bed.In(Area);
            Point? ledge=bed.Ledge?Resolve(at):null;
            if (ledge.HasValue && Occupied(ledge.Value)) ledge=null;
            if (ledge.HasValue)
            {
                if (home==ledge) { Sleep(false); return; }
                Point? hop=NextHop(ledge.Value);
                if (hop.HasValue)
                {
                    if (Perched) Gather(hop);
                    else Approach(hop.Value);
                    return;
                }
            }
            if (Perched) { Gather(null); return; }
            if (Math.Abs(X-Safe(at.X))>.5) Walk(at.X,null);
            else Sleep(bed.Ledge);
        }
        void Sleep(bool fallback)
        {
            bool sideNap=UsesSheets && !Returning && !fallback && !Perched && !Visiting && rng.Next(2)==0;
            Returning=false;
            double seconds=9+rng.Next(11)+Math.Max(0,SleepChance-20)*.35;
            Relax(sideNap?Pose.Sprawl:Pose.Nap,seconds);
            napRecorded=fallback;
        }

        internal void Notice(Point pointer,double speed=340)
        {
            if (Meeting || Quiet || Returning || (Visiting && !OnWindow) || Clock<nextPaw ||
                !(PoseNow==Pose.Walk || PoseNow==Pose.Watch || PoseNow==Pose.Wash || PoseNow==Pose.Gaze || PoseNow==Pose.Listen || PoseNow==Pose.Groom)) return;
            double dx=(pointer.X-X)/Scale,dy=(Y-pointer.Y)/Scale;
            if (Math.Abs(dx)<17 || Math.Abs(dx)>113 || dy<12 || dy>110) return;
            if ((dx<0 && X-Area.Left<97*Scale) || (dx>0 && Area.Right-X<97*Scale)) return;
            Face=dx>0?1:-1;
            target=null;
            nextPaw=Clock+(Personality==Temper.Sleepy?6:4);
            double alarm=(Personality==Temper.Shy?390:Personality==Temper.Sleepy?740:1040)+70*Memory.Trust;
            if (speed>alarm) Set(Pose.Flinch,.82);
            else if (speed<155 || (Personality==Temper.Shy && Memory.Trust<3) ||
                     (Personality==Temper.Sleepy && speed<480)) Relax(Pose.Blink,1.55);
            else Set(Pose.Paw,.88);
        }
    }
}
