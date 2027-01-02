using System;
using System.Drawing;

namespace SillCat
{
    internal sealed partial class Cat
    {
        enum Game { None, Pointer, Firefly, Pounce, Catch }
        Game game;
        double nextPlay, playStart, lastPointer, teaseUntil, playSpeed;
        int teaseSide;
        internal bool Playful { get; set; }
        internal bool Chasing { get { return game==Game.Pointer; } }
        internal bool Toy { get { return game==Game.Firefly || game==Game.Pounce || game==Game.Catch; } }
        internal bool CanPlay { get { return !Meeting && !BusyWithProp && CanInterrupt && !Visiting && !Perched &&
            Y==Area.Bottom && !Returning && !Quiet && game==Game.None; } }
        internal void StopPlay()
        {
            teaseSide=0;
            if (game==Game.None) return;
            game=Game.None;
            nextPlay=Clock+8;
            if (PoseNow==Pose.Trot || PoseNow==Pose.Wiggle) Set(Pose.Watch,1.1);
        }

        // Only the current target and a short timeout survive an input sample.
        // A second movement on the same side is an invitation to chase.
        internal void Pointer(Point cursor,double speed,bool available)
        {
            double dx=(cursor.X-X)/Scale,dy=(Y-cursor.Y)/Scale;
            if (PlayingWand)
            {
                GuideWand(dx,dy,available && Area.Contains(cursor));
                return;
            }
            if (!available || !Area.Contains(cursor) || Meeting || dy< -55 || dy>280 || Math.Abs(dx)>424)
            {
                EndLook();
                teaseSide=0;
                if (Chasing) StopPlay();
                return;
            }
            if (PointerCue(dx,dy,speed)) { teaseSide=0; return; }
            if (dy<5 || dy>138)
            {
                teaseSide=0;
                if (Chasing) StopPlay();
                Follow(dx,dy);
                return;
            }
            if (Chasing)
            {
                if (dx*Face<=0 || speed>1800) { StopPlay(); return; }
                lastPointer=Clock;
                goal=Safe(cursor.X-Face*89*Scale);
                if (dx*Face<=98) EndChase();
                return;
            }
            if (Playful && CanPlay && Clock>=nextPlay && Clock>=nextPaw &&
                (PoseNow==Pose.Walk || PoseNow==Pose.Watch || PoseNow==Pose.Gaze) && Math.Abs(dx)>118 && speed>=95 &&
                speed<=(Personality==Temper.Shy?400+Memory.Trust*65:1150))
            {
                int dir=dx>0?1:-1;
                if (teaseSide==dir && Clock<=teaseUntil)
                {
                    Face=dir;
                    target=null;
                    goal=Safe(cursor.X-Face*89*Scale);
                    game=Game.Pointer;
                    playStart=lastPointer=Clock;
                    playSpeed=Speed;
                    Set(Pose.Trot,0);
                    teaseSide=0;
                }
                else { teaseSide=dir; teaseUntil=Clock+.25; }
                return;
            }
            teaseSide=0;
            Notice(cursor,speed);
            if (Math.Abs(dx)<118 || speed<95) Follow(dx,dy);
        }

        void EndChase()
        {
            StopPlay();
            nextPaw=Clock+3;
            Set(Pose.Paw,.88);
        }

        internal void Firefly()
        {
            if (!CanPlay) return;
            double right=Safe(Area.Right)-X, left=X-Safe(Area.Left);
            if (Math.Max(left,right)<120*Scale) return;
            Face=right>=left?1:-1;
            target=null;
            game=Game.Firefly;
            playStart=Clock;
            playSpeed=Speed;
            goal=Safe(X+Face*(Math.Min(365*Scale,Math.Max(left,right))-94*Scale));
            Set(Pose.Wiggle,.89);
        }

        internal PointF Light
        {
            get
            {
                double t=Clock-playStart;
                double u=game==Game.Catch || PoseNow==Pose.Land ? 1 : game==Game.Pounce ? Flight : 0;
                double flutter=151+18*Math.Sin(t*6.2)+5*Math.Cos(t*10);
                double dx=flutter*(1-u)+91*u;
                double height=78+(20-15*u)*Math.Sin(t*5.3);
                // Keep the light flying above the floor, independent of the cat's jump.
                return new PointF((float)(dx*Face*Scale),(float)(Area.Bottom-Y-height*Scale));
            }
        }

        void Trot(double dt)
        {
            if (Chasing && (Clock-lastPointer>.48 || Clock-playStart>3.4))
            {
                StopPlay();
                return;
            }
            double maximum=Personality==Temper.Sleepy?238:Personality==Temper.Shy?268:318;
            playSpeed=Math.Min(maximum,playSpeed+620*dt);
            double move=Math.Min(Math.Max(0,(goal-X)*Face),playSpeed*Scale*dt);
            X+=Face*move;
            Stride=(Stride+move/(128*Scale))%1;
            if ((goal-X)*Face>.01) return;
            if (Chasing) { EndChase(); return; }
            game=Game.Pounce;
            Jump(null,Safe(X+Face*94*Scale),Area.Bottom,false);
            arc=134*Scale;
            duration=.38;
        }
    }
}
