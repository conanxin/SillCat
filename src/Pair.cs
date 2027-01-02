using System;

namespace SillCat
{
    internal sealed partial class Cat
    {
        Pair meeting;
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
                nextVisit=a.Clock+18;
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

            static bool AtLeisure(Cat c)
            {
                return c.Playful && c.Period!=DayPart.Night && !c.Visiting && !c.Perched &&
                    !c.target.HasValue && c.game==Game.None && c.Y==c.Area.Bottom &&
                    (c.PoseNow==Pose.Walk || c.PoseNow==Pose.Watch || c.PoseNow==Pose.Listen);
            }
            void Clear()
            {
                a.meeting=b.meeting=null;
                nextVisit=a.Clock+65;
            }
            static void Resume(Cat c)
            {
                if (c.PoseNow==Pose.Nuzzle || c.PoseNow==Pose.Walk || c.PoseNow==Pose.Pivot)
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
                a.Tick(dt); b.Tick(dt);
                if (!Active)
                {
                    if (a.Clock>=nextVisit && AtLeisure(a) && AtLeisure(b))
                        Meet(a.Period==DayPart.Sunny);
                    return;
                }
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
