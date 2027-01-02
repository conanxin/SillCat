using System;

namespace SillCat
{
    internal enum DayPart { Free, Dawn, Sunny, Evening, Night }

    internal sealed partial class Cat
    {
        internal bool FollowEyes=true, DailyRhythm=true;
        internal DayPart Period
        {
            get
            {
                if (!DailyRhythm) return DayPart.Free;
                if (Hour<6 || Hour>=22) return DayPart.Night;
                if (Hour<9) return DayPart.Dawn;
                if (Hour<17) return DayPart.Sunny;
                return DayPart.Evening;
            }
        }
        internal int PlayChance
        {
            get
            {
                if (Period==DayPart.Night) return 0;
                int chance=Personality==Temper.Sleepy?8:20;
                return Period==DayPart.Dawn || Period==DayPart.Evening ? chance+10 : chance;
            }
        }

        // Only two normalized angles are kept, never a list of pointer positions.
        // The atlas runs from the cat's left to its right regardless of screen origin.
        double gazeX, gazeY, wantedX, wantedY, lastLook;
        internal int GazeFrame
        {
            get { return (int)Math.Round(gazeX*4)+4 + 9*(2+(int)Math.Round(gazeY*2)); }
        }
        internal void EndLook()
        {
            lastLook=0;
            gazeX=gazeY=wantedX=wantedY=0;
            if (PoseNow==Pose.Gaze) Set(Pose.Watch,1.15);
            else if (PoseNow==Pose.Settle && afterSit==Pose.Gaze)
            {
                afterSit=Pose.Watch;
                afterSeconds=1.15;
            }
        }
        void Follow(double dx,double dy)
        {
            if (!UsesSheets || !FollowEyes || Meeting || Quiet || Returning || target.HasValue ||
                (Visiting && !OnWindow) || game!=Game.None || Math.Abs(dx)>340 || dy>280 || dy< -55)
                return;
            if (PoseNow!=Pose.Gaze && !(PoseNow==Pose.Settle && afterSit==Pose.Gaze))
            {
                if (PoseNow!=Pose.Watch && PoseNow!=Pose.Walk && PoseNow!=Pose.Listen) return;
                gazeX=.38; gazeY=0;
                Relax(Pose.Gaze,0);
            }
            wantedX=Limit((dx*Face-31)/155,-1,1);
            wantedY=Limit((109-dy)/87,-1,1);
            lastLook=Clock;
        }
        void TrackEyes(double dt)
        {
            if (!FollowEyes || Clock-lastLook>2.25) { EndLook(); return; }
            double rate=1-Math.Exp(-dt*10);
            gazeX+=(wantedX-gazeX)*rate;
            gazeY+=(wantedY-gazeY)*rate;
        }
    }
}
