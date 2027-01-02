using System;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        // The transient window surface never enters Steps, the icon route graph or Habits.
        enum Edge { None, Approach, Spring, Grip, Climb, Crest, Landing, Riding }
        Edge edge;
        IntPtr window;
        Rectangle frame;
        int side;
        double nextWindow, stableAt;
        internal bool OnWindow { get { return edge==Edge.Riding; } }
        internal bool Visiting { get { return edge!=Edge.None; } }
        internal bool HasWindow { get { return window!=IntPtr.Zero; } }
        internal bool CanVisit { get { return HasWindow && CanInterrupt && !Perched && !Visiting &&
            Y==Area.Bottom && Area.Bottom-frame.Bottom<=245*Scale && (Space(1) || Space(-1)); } }
        internal double Turn
        {
            get
            {
                if (edge==Edge.Climb) return 1;
                if (edge!=Edge.Grip && edge!=Edge.Crest) return 0;
                double f=edge==Edge.Grip?Flight:1-Flight;
                return f*f*(3-2*f);
            }
        }
        // Leave room for fully extended forepaws at the end of a walk.
        double LeftStop { get { return Math.Max(Safe(Area.Left),frame.Left+110*Scale); } }
        double RightStop { get { return Math.Min(Safe(Area.Right),frame.Right-110*Scale); } }
        double Lip { get { return side==1?frame.Left:frame.Right; } }
        bool Space(int direction)
        {
            return (direction==1?frame.Left-Area.Left:Area.Right-frame.Right)>=176*Scale;
        }

        internal void SetWindow(IntPtr id,Rectangle bounds)
        {
            if (id==IntPtr.Zero || bounds.Top<Area.Top+161*Scale || bounds.Top>Area.Bottom-72*Scale ||
                bounds.Height<54*Scale || Math.Min(bounds.Right,Area.Right)-Math.Max(bounds.Left,Area.Left)<310*Scale)
            {
                id=IntPtr.Zero;
                bounds=Rectangle.Empty;
            }
            if (window==id && frame==bounds) return;
            Rectangle old=frame;
            bool same=window==id;
            window=id; frame=bounds;
            stableAt=Clock+1.2;
            if (!Visiting) return;
            if (OnWindow && same && HasWindow)
            {
                X=Limit(X+frame.Left-old.Left,LeftStop,RightStop);
                Y=frame.Top;
                if (PoseNow==Pose.Walk)
                {
                    goal=Limit(goal+frame.Left-old.Left,LeftStop,RightStop);
                    if (Math.Abs(goal-X)>.01) Face=goal>X?1:-1;
                }
                return;
            }
            // Do not follow a replacement window or bend a jump in midair.
            bool grounded=edge==Edge.Approach || edge==Edge.Spring;
            edge=Edge.None;
            if (grounded) Set(Pose.Watch,1.2);
            else Drop();
        }

        internal void VisitWindow()
        {
            if (!CanVisit) return;
            CancelMeeting();
            StopPlay();
            Quiet=Returning=false;
            floorAction=null;
            side=Space(1) && (!Space(-1) || Math.Abs(X-frame.Left)<=Math.Abs(X-frame.Right)) ? 1 : -1;
            edge=Edge.Approach;
            nextWindow=Clock+40;
            Walk(Lip-side*112*Scale,null);
        }

        // User actions can interrupt the approach while all four paws are still grounded.
        void CancelApproach()
        {
            if (edge==Edge.Approach || edge==Edge.Spring) edge=Edge.None;
        }
        bool TryRailDrop()
        {
            if (!HasWindow || Math.Abs(Y-frame.Top)>66*Scale ||
                X<frame.Left-14*Scale || X>frame.Right+14*Scale) return false;
            side=X<(LeftStop+RightStop)*.5?1:-1;
            edge=Edge.Landing;
            Jump(null,Limit(X,LeftStop,RightStop),frame.Top,false);
            return true;
        }

        void Spring()
        {
            if (Area.Bottom-frame.Top<268*Scale)
            {
                edge=Edge.Landing;
                Jump(null,side==1?LeftStop:RightStop,frame.Top,false);
                return;
            }
            edge=Edge.Grip;
            double grip=Math.Min(Area.Bottom-166*Scale,frame.Bottom);
            Jump(null,Lip,Math.Max(grip,frame.Top+78*Scale),false);
            // Grip on the way up. The feet turn towards the side at contact.
            arc=112*Scale;
            duration=.41;
        }
        void Climb(double dt)
        {
            double move=Math.Min(Y-(frame.Top+78*Scale),dt*245*Scale);
            Y-=move;
            Stride=(Stride+move/(103*Scale))%1;
            if (Y<=frame.Top+78*Scale+.01)
            {
                edge=Edge.Crest;
                Jump(null,side==1?LeftStop:RightStop,frame.Top,false);
            }
        }
        bool TouchWindow()
        {
            if (edge==Edge.Grip)
            {
                edge=Edge.Climb;
                Face=side; Stride=0;
                Set(Pose.Climb,0);
                return true;
            }
            if (edge==Edge.Crest || edge==Edge.Landing)
            {
                edge=Edge.Riding;
                Face=side;
            }
            return false;
        }
        void Dismount()
        {
            if (!OnWindow) return;
            int exit=X<(LeftStop+RightStop)*.5?-1:1;
            if (!Space(-exit) && Space(exit)) exit=-exit;
            edge=Edge.None;
            nextWindow=Clock+40;
            double landing=exit<0 ? frame.Left-90*Scale : frame.Right+90*Scale;
            // A very wide window can have no room on the nearer side.
            if (Math.Abs(landing-X)>350*Scale) landing=X;
            Jump(null,Safe(landing),Area.Bottom,false);
        }
    }
}
