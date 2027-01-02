using System;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        Pair meeting;
        Cat partner;
        bool Occupied(Point step)
        {
            if (partner==null || partner.Area!=Area) return false;
            // While crouching, a cat still occupies its old perch and has
            // already picked a landing spot. Reserve both until takeoff.
            return NearStep(step,partner.home) || NearStep(step,partner.target);
        }
        bool NearStep(Point step,Point? taken)
        {
            return taken.HasValue && Math.Abs(taken.Value.X-step.X)<155*Scale &&
                Math.Abs(taken.Value.Y-step.Y)<105*Scale;
        }
        double meetX;
        int towards;
        internal bool Meeting { get { return meeting!=null; } }
        void CancelMeeting() { if (meeting!=null) meeting.Stop(); }

        // Use the normal descent and walking paths. A cat that arrives first
        // waits in the standing pose until the other has turned to face it.
        void Join(Pair pair,double x,int direction)
        {
            CancelApproach();
            StopPlay();
            EndLook();
            floorAction=null;
            target=null;
            Returning=false;
            meeting=pair;
            meetX=x;
            towards=direction;
            if (Sleeping) WakeUp();
            else if (Perched || OnWindow) LeaveStep();
            else if (Seated) Set(Pose.Rise,.36);
            else WalkToFriend();
        }

        void WalkToFriend()
        {
            if (Math.Abs(X-meetX)>.01) Walk(meetX,null);
            else
            {
                goal=X;
                if (Face!=towards) Set(Pose.Pivot,.86);
                else Set(Pose.Nuzzle,0);
            }
        }

        internal sealed class Pair
        {
            readonly Cat a,b;
            double nextVisit;
            bool touching,bask;
            internal Pair(Cat first,Cat second)
            {
                a=first; b=second;
                a.partner=b; b.partner=a;
                nextVisit=a.Clock+18;
            }
            internal void Detach()
            {
                Stop();
                a.partner=b.partner=null;
            }
            internal bool Active { get { return a.meeting==this; } }
            double Gap
            {
                get
                {
                    // The short-haired head is set three units farther back.
                    int offset=(a.Appearance==Look.Blue?3:0)+(b.Appearance==Look.Blue?3:0);
                    return (226-offset)*a.Scale;
                }
            }
            internal bool CanMeet
            {
                get
                {
                    return !Active && a!=b && a.Area==b.Area && a.Scale==b.Scale &&
                        a.UsesSheets && b.UsesSheets && a.CanInterrupt && b.CanInterrupt &&
                        !a.Quiet && !b.Quiet && !a.Returning && !b.Returning &&
                        !a.BusyWithProp && !b.BusyWithProp &&
                        a.Safe(a.Area.Right)-a.Safe(a.Area.Left)>=Gap;
                }
            }
            internal bool Meet(bool sun)
            {
                if (!CanMeet) return false;
                Cat left=a.X<=b.X?a:b,right=left==a?b:a;
                double gap=Gap;
                double place=Limit((left.X+right.X-gap)*.5,left.Safe(a.Area.Left),right.Safe(a.Area.Right)-gap);
                touching=false;
                bask=sun;
                left.Join(this,place,1);
                right.Join(this,place+gap,-1);
                return true;
            }

            // Arrange the runners in their existing left/right order. They
            // reverse together, so the former follower leads the return leg.
            int leg,runDirection;
            double runLength,runTime,startA,startB;
            bool moving,nextChase;
            double EdgeMargin { get { return 155*a.Scale; } }
            double Spacing { get { return 286*a.Scale; } }
            internal bool Racing { get { return Active && leg!=0; } }
            internal bool CanChase
            {
                get { return CanMeet && a.Area.Width-2*EdgeMargin-Spacing>=135*a.Scale; }
            }
            internal bool Chase()
            {
                if (!CanChase) return false;
                Cat left=a.X<=b.X?a:b,right=left==a?b:a;
                double low=a.Area.Left+EdgeMargin;
                double high=a.Area.Right-EdgeMargin-Spacing;
                runDirection=left.X+right.X<=a.Area.Left+a.Area.Right?1:-1;
                runLength=Math.Min(495*a.Scale,(high-low)*.82);
                double place=Limit((left.X+right.X-Spacing)*.5,low,high);
                place=runDirection>0?Math.Min(high-runLength,place):Math.Max(low+runLength,place);
                leg=1;
                moving=false;
                left.Join(this,place,runDirection);
                right.Join(this,place+Spacing,runDirection);
                return true;
            }
            static void Advance(Cat c,double x)
            {
                double moved=Math.Abs(x-c.X);
                c.X=x;
                c.Stride=(c.Stride+moved/(128*c.Scale))%1;
            }
            static void Reverse(Cat c)
            {
                c.goal=c.meetX=c.X;
                c.towards=-c.Face;
                c.Set(Pose.Pivot,.86);
            }
            void RunTogether(double dt)
            {
                if (!moving)
                {
                    if (a.PoseNow!=Pose.Nuzzle || b.PoseNow!=Pose.Nuzzle) return;
                    startA=a.X; startB=b.X;
                    moving=true;
                    runTime=0;
                    a.Set(Pose.Trot,0); b.Set(Pose.Trot,0);
                }
                runTime+=dt;
                double seconds=.38+runLength/(240*a.Scale);
                double t=Limit(runTime/seconds,0,1);
                double u=t*t*(3-2*t);
                // Small phase lag without compressing the safety gap.
                double lag=.06*Math.Sin(Math.PI*t)*Math.Sin(Math.PI*t);
                bool aFirst=(startA-startB)*runDirection>0;
                Advance(a,startA+runDirection*runLength*(u-(aFirst?0:lag)));
                Advance(b,startB+runDirection*runLength*(u-(aFirst?lag:0)));
                if (t<1) return;
                moving=false;
                if (leg==1)
                {
                    leg=2; runDirection=-runDirection;
                    Reverse(a); Reverse(b);
                }
                else
                {
                    Clear();
                    a.Relax(Pose.Watch,2.25);
                    b.Perform(Pose.Listen);
                }
            }

            static bool OnFloor(Cat c)
            {
                return !c.Visiting && !c.Perched && c.Y==c.Area.Bottom &&
                    c.PoseNow!=Pose.Leap && c.PoseNow!=Pose.Carry;
            }
            static bool Closing(Cat c,int direction)
            {
                return (c.PoseNow==Pose.Walk || c.PoseNow==Pose.Trot) &&
                    c.Face==direction && (c.goal-c.X)*direction>.01;
            }
            static void GiveWay(Cat c,Cat other,int direction)
            {
                c.StopPlay();
                if (c.Returning)
                {
                    // A home beyond the other cat still has to be reachable.
                    // Vault the obstruction, then use the normal reroute on landing.
                    double far=c.Safe(other.X+direction*266*c.Scale);
                    if ((c.goal-other.X)*direction>=195*c.Scale &&
                        (far-other.X)*direction>=195*c.Scale && c.Area.Height>=370*c.Scale)
                    {
                        c.Jump(null,far,c.Area.Bottom,false);
                        c.arc=800*c.Scale;
                        c.duration=.86;
                    }
                    else c.Sleep(true); // occupied bed, no new preference
                    return;
                }
                double retreat=c.Safe(c.X-direction*174*c.Scale);
                if (Math.Abs(retreat-c.X)>=32*c.Scale) c.Walk(retreat,null);
                else c.Relax(Pose.Watch,2.4);
            }
            void ShareFloor(double dt)
            {
                if (a.Area!=b.Area || a.Scale!=b.Scale || !OnFloor(a) || !OnFloor(b)) return;
                Cat left=a.X<=b.X?a:b,right=left==a?b:a;
                bool l=Closing(left,1),r=Closing(right,-1);
                if (!l && !r) return;
                // Include the next timer step, even if Windows has coalesced ticks.
                // Allow for the head of a cat that is turning into our path.
                bool facing=(left.Face>0 || left.PoseNow==Pose.Pivot) &&
                            (right.Face<0 || right.PoseNow==Pose.Pivot);
                double threshold=facing?306:279;
                double advance=(l?(left.PoseNow==Pose.Trot?318:left.Speed):0)+
                               (r?(right.PoseNow==Pose.Trot?318:right.Speed):0);
                if (right.X-left.X>(threshold+dt*advance)*a.Scale) return;
                if (l) GiveWay(left,right,1);
                if (r && !(left.PoseNow==Pose.Leap && right.Returning)) GiveWay(right,left,-1);
            }

            static bool AtLeisure(Cat c)
            {
                return c.Playful && c.Period!=DayPart.Night && !c.Visiting && !c.Perched &&
                    !c.target.HasValue && c.game==Game.None && c.Y==c.Area.Bottom &&
                    (c.PoseNow==Pose.Walk || c.PoseNow==Pose.Watch || c.PoseNow==Pose.Listen);
            }
            void Clear()
            {
                a.meeting=b.meeting=null;
                leg=0; moving=false;
                nextVisit=a.Clock+65;
            }
            static void Resume(Cat c)
            {
                if (c.PoseNow==Pose.Nuzzle || c.PoseNow==Pose.Walk || c.PoseNow==Pose.Pivot || c.PoseNow==Pose.Trot)
                    c.Relax(Pose.Watch,1.5);
            }
            internal void Stop()
            {
                if (!Active) return;
                Clear();
                Resume(a);
                Resume(b);
            }
            internal void Tick(double dt)
            {
                if (!Active) ShareFloor(dt);
                a.Tick(dt); b.Tick(dt);
                if (!Active)
                {
                    if (a.Clock>=nextVisit && AtLeisure(a) && AtLeisure(b))
                    {
                        bool started=nextChase && Chase();
                        if (started || Meet(a.Period==DayPart.Sunny)) nextChase=!nextChase;
                    }
                    return;
                }
                if (Racing) { RunTogether(dt); return; }
                if (a.PoseNow!=Pose.Nuzzle || b.PoseNow!=Pose.Nuzzle) return;
                if (!touching)
                {
                    touching=true;
                    a.Set(Pose.Nuzzle,2.25);
                    b.Set(Pose.Nuzzle,2.25);
                }
                else if (a.Progress>=1 && b.Progress>=1)
                {
                    Clear();
                    a.Perform(bask?Pose.Bask:Pose.Yawn);
                    b.Perform(bask?Pose.Bask:Pose.Groom);
                }
            }
        }
    }
}
