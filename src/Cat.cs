using System;
using System.Drawing;
using System.Collections.Generic;

namespace SillCat
{
    internal enum Look { Ginger, Blue, Ragdoll, Classic }
    internal enum Pose { Walk, Watch, Wash, Nap, Paw, Love, Gather, Leap, Land, Carry,
                         Aim, Groom, Stretch, Roll, Settle, Lie, Rise, Wake, Blink, Flinch,
                         Trot, Climb, Wiggle, Bow, Pivot, Listen, Swish, Uncurl, Sprawl, CurlBack,
                         Yawn, Scratch, Bask, Gaze, Nuzzle, Eat, Wand, Box, Trail, Sniff, Glance }

    // Physical desktop pixels, including negative coordinates on secondary displays.
    // (X, Y) is the point between the paws, independent of direction and art scale.
    internal sealed partial class Cat
    {
        readonly Random rng;
        internal Rectangle Area { get; private set; }
        internal double Scale { get; private set; }
        internal Pose PoseNow { get; private set; }
        internal double X, Y, Age, Clock, Stride, Flight;
        internal int Face = 1;
        internal Point[] Steps { get; private set; }
        internal bool Quiet;
        internal Look Appearance { get; private set; }
        internal bool UsesSheets { get { return Appearance!=Look.Classic; } }
        internal bool Sleeping { get { return PoseNow==Pose.Nap || PoseNow==Pose.Sprawl; } }
        // Both halves share the same paw anchor. The atlas stores the second half
        // right-facing so the longer side of the canvas always covers the tail.
        internal int DrawingFace { get { return PoseNow==Pose.Pivot && Progress>=.5 ? -Face : Face; } }
        internal double Progress { get { return until>0 ? Limit(Age/until,0,1) : 0; } }
        internal bool Perched { get { return home.HasValue; } }
        internal bool Looking { get { return PoseNow==Pose.Aim; } }
        Pose? floorAction;
        Pose afterSit;
        double afterSeconds;
        internal bool CanInterrupt { get { return PoseNow!=Pose.Carry && PoseNow!=Pose.Leap && PoseNow!=Pose.Climb; } }
        bool Seated { get { return HasProp || PoseNow==Pose.Gaze || PoseNow==Pose.Yawn || PoseNow==Pose.Scratch ||
                                  PoseNow==Pose.Bask || PoseNow==Pose.Watch || PoseNow==Pose.Listen || PoseNow==Pose.Wash ||
                                  PoseNow==Pose.Groom || PoseNow==Pose.Blink ||
                                  PoseNow==Pose.Flinch || PoseNow==Pose.Paw || PoseNow==Pose.Love; } }

        Point? home, target;
        double until, goal, fromX, fromY, toX, toY, duration, arc;
        double nextPaw;

        internal Cat(Rectangle area, double scale, int seed)
        {
            rng = new Random(seed);
            gestures=new Random(seed^0x362718a);
            nextFlick=2.1+gestures.NextDouble()*3;
            tailPhase=gestures.NextDouble();
            Hour=10;
            Playful=true;
            Steps = new Point[0];
            Resize(area, scale, area.Left + area.Width * .37);
        }

        internal static double Limit(double x, double left, double right)
        {
            return Math.Max(left, Math.Min(x, right));
        }

        // The tail can hang past a screen edge, but the head and the feet stay visible.
        double Safe(double x)
        {
            double margin = Math.Min(Area.Width * .46, (UsesSheets ? 124 : 100) * Scale);
            return Limit(x, Area.Left + margin, Area.Right - margin);
        }

        internal void Resize(Rectangle area, double scale, double x)
        {
            CancelMeeting();
            Returning=false;
            edge=Edge.None;
            window=IntPtr.Zero; frame=Rectangle.Empty;
            StopPlay();
            nextWindow=Clock+2;
            Area = area;
            Scale = scale;
            X = Safe(x);
            Face=1;
            Y = Area.Bottom;
            home = target = null;
            floorAction=null;
            Steps = new Point[0];
            scanned=false;
            if (Quiet) Set(Pose.Nap, 60);
            else Walk(X + area.Width * .23, null);
        }

        internal void SetSteps(Point[] list,bool observe=false)
        {
            var filtered = new List<Point>();
            foreach (Point p in list)
            {
                if (Area.Contains(p) && p.Y >= Area.Top + (UsesSheets ? 154 : 143) * Scale &&
                    p.Y < Area.Bottom - 22 * Scale && p.X >= Area.Left + 35 * Scale && p.X <= Area.Right - 35 * Scale)
                    filtered.Add(p);
            }
            var previous=Steps;
            Steps = filtered.ToArray();
            if (observe) ChangedSteps(previous);
            else scanned=false;
            if (PoseNow == Pose.Carry) return;
            if (home.HasValue && !Exists(home)) { Drop(); return; }
            if (target.HasValue && !Exists(target))
            {
                if (PoseNow == Pose.Leap) Drop();
                else if (Returning) Route();
                else if (Looking || PoseNow==Pose.Gather)
                {
                    // Losing the next ledge does not invalidate the present one.
                    target=null;
                    Set(Pose.Watch,1.75);
                }
                else target = null;
            }
        }

        bool Exists(Point? step) { return step.HasValue && Array.IndexOf(Steps, step.Value) >= 0; }

        void Set(Pose pose, double seconds)
        {
            if (pose!=Pose.Nap && pose!=Pose.Sprawl && pose!=Pose.Uncurl && pose!=Pose.Lie && pose!=Pose.Settle)
                napRecorded=false;
            PoseNow = pose;
            Age = 0;
            until = seconds;
            if (pose==Pose.Wand) StartWand();
        }

        void Walk(double x, Point? destination)
        {
            goal = Safe(x);
            target = destination;
            int direction=goal>=X ? 1 : -1;
            if (UsesSheets && direction!=Face && Math.Abs(goal-X)>20*Scale &&
                !Visiting && !Perched && Y==Area.Bottom)
            {
                Set(Pose.Pivot,.86);
                return;
            }
            Face=direction;
            Set(Pose.Walk, 0);
        }

        Point? Higher(bool fromFloor)
        {
            // Reservoir sampling avoids sorting the desktop or building a graph every frame.
            int matches = 0;
            Point? pick = null;
            foreach (Point step in Steps)
            {
                if (Occupied(step) || !Reach(X,Y,step,fromFloor)) continue;
                if (rng.Next(++matches) == 0) pick = step;
            }
            return pick;
        }

        internal void Explore()
        {
            CancelMeeting();
            Returning=false;
            Quiet = false;
            floorAction=null;
            if (!CanInterrupt) return;
            CancelApproach();
            StopPlay();
            if (OnWindow) { Dismount(); return; }
            if (UsesSheets && Sleeping) { WakeUp(); return; }
            if (UsesSheets && Perched) { LeaveStep(); return; }
            if (UsesSheets && Seated) { Set(Pose.Rise,.36); return; }
            if (home.HasValue)
            {
                Point? higher = Higher(false);
                if (higher.HasValue) Gather(higher);
                else Gather(null);
                return;
            }
            if (CanVisit && Clock>=stableAt && Clock>=nextWindow) { VisitWindow(); return; }
            Point? pick = Higher(true);
            if (pick.HasValue) Approach(pick.Value);
            else Wander();
        }

        void Wander()
        {
            int dir = rng.Next(2) == 0 ? -1 : 1;
            double distance = (180 + rng.NextDouble() * 575) * Scale;
            if (Math.Abs(Safe(X + dir * distance) - X) < 75 * Scale) dir *= -1;
            Walk(X + dir * distance, null);
        }

        void WakeUp()
        {
            if (PoseNow==Pose.Sprawl) Set(Pose.CurlBack,.72);
            else if (Perched || OnWindow) Set(Pose.Wake,.48);
            else Set(Pose.Stretch,1.95);
        }

        void LeaveStep()
        {
            if (OnWindow) { Dismount(); return; }
            Point? next=Meeting || floorAction.HasValue ? null : Higher(false);
            Gather(next);
        }

        void Gather(Point? next)
        {
            target = next;
            if (next.HasValue && Math.Abs(next.Value.X - X) > 4) Face = next.Value.X > X ? 1 : -1;
            if (UsesSheets && next.HasValue) Set(Pose.Aim, .27);
            else Set(Pose.Gather, .19);
        }

        void Jump(Point? step, double x, double y, bool falling)
        {
            home = null;
            target = step;
            fromX = X; fromY = Y; toX = x; toY = y;
            if (Math.Abs(x - X) > 3) Face = x > X ? 1 : -1;
            double headroom=(UsesSheets ? 121 : 85)*Scale;
            if (x - Area.Left < headroom) Face = 1;
            if (Area.Right - x < headroom) Face = -1;
            // A ballistic path through an apex above both endpoints. A drop starts at rest.
            double clearance = Math.Max(0, Math.Min(Y, y) - Area.Top - (UsesSheets ? 155 : 130) * Scale);
            double lift = falling ? 0 : Math.Min(clearance, Scale * 47 + Math.Abs(x-X) * .12);
            double gravity = 1900 * Scale;
            double ascent = Math.Sqrt(2 * (Math.Max(0, Y - y) + lift) / gravity);
            double descent = Math.Sqrt(2 * (Math.Max(0, y - Y) + lift) / gravity);
            duration = Math.Max(.14, ascent + descent);
            arc = .5 * gravity * duration * duration;
            Flight = 0;
            Set(Pose.Leap, duration);
        }

        void Drop() { Jump(null, Safe(X), Area.Bottom, true); }

        internal void Carry(double x, double y)
        {
            CancelMeeting();
            Returning=false;
            StopPlay();
            edge=Edge.None;
            home = target = null;
            floorAction=null;
            X = x; Y = y;
            if (PoseNow != Pose.Carry) Set(Pose.Carry, 0);
        }

        internal void Release()
        {
            Y = Limit(Y, Area.Top + (UsesSheets ? 152 : 120) * Scale, Area.Bottom);
            if (TryRailDrop()) return;
            Point? best = null;
            double score = 90;
            foreach (Point p in Steps)
            {
                double dx = (p.X - X) / Scale, dy = (p.Y - Y) / Scale;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < score) { score = d; best = p; }
            }
            if (best.HasValue) Jump(best, best.Value.X, best.Value.Y, false);
            else Drop();
        }

        // Rendered actions use a seated or lying entry pose. Remember the chosen
        // behavior across those short transitions instead of snapping the skeleton.
        void Relax(Pose pose,double seconds)
        {
            target=null;
            if (!UsesSheets) { Set(pose,seconds); return; }
            afterSit=pose; afterSeconds=seconds;
            if (PoseNow==Pose.Nap && pose==Pose.Sprawl) Set(Pose.Uncurl,.84);
            else if (PoseNow==Pose.Nap && (pose==Pose.Roll || pose==Pose.Stretch || pose==Pose.Nap))
                Set(pose,seconds);
            else if (Seated || PoseNow==Pose.Settle || (Perched && PoseNow==Pose.Land)) FromSeat();
            else Set(Pose.Settle,.36);
        }

        void FromSeat()
        {
            if (afterSit==Pose.Roll || afterSit==Pose.Nap || afterSit==Pose.Sprawl || afterSit==Pose.Stretch)
                Set(Pose.Lie,.48);
            else Set(afterSit,afterSeconds);
        }

        internal void Perform(Pose action)
        {
            if (!CanInterrupt || !UsesSheets) return;
            CancelMeeting();
            CancelApproach(); StopPlay();
            Returning=false;
            Quiet=false;
            floorAction=null;
            if ((Perched || OnWindow) && (action==Pose.Stretch || action==Pose.Roll ||
                                          action==Pose.Sprawl || action==Pose.Pivot || action==Pose.Glance || action==Pose.Sniff ||
                                          action==Pose.Eat || action==Pose.Wand || action==Pose.Box))
            {
                floorAction=action;
                if (PoseNow==Pose.Nap) WakeUp();
                else LeaveStep();
                return;
            }
            if (action==Pose.Wand || action==Pose.Eat || action==Pose.Box)
            {
                if (action!=Pose.Box && (Face>0?Area.Right-X:X-Area.Left)<(action==Pose.Wand?191:126)*Scale)
                    Face=X<Area.Left+Area.Width*.5?1:-1;
                Relax(action,action==Pose.Eat?3.65:action==Pose.Wand?10:5.6);
            }
            else if (action==Pose.Pivot || action==Pose.Sniff || action==Pose.Glance)
            {
                if (Seated || Sleeping)
                {
                    floorAction=action;
                    if (Sleeping) WakeUp();
                    else Set(Pose.Rise,.36);
                    return;
                }
                target=null;
                if (action!=Pose.Pivot) { Inspect(action,false); return; }
                goal=Safe(X-Face*155*Scale);
                Set(Pose.Pivot,.86);
            }
            else if (action==Pose.Yawn) Relax(action,2.38);
            else if (action==Pose.Scratch) Relax(action,2.58);
            else if (action==Pose.Bask) Relax(action,7.2);
            else if (action==Pose.Listen) Relax(action,2.12);
            else if (action==Pose.Sprawl && PoseNow!=Pose.Sprawl) Relax(action,16);
            else if (action==Pose.Groom) Relax(action,1.86);
            else if (action==Pose.Roll) Relax(action,2.54);
            else if (action==Pose.Stretch) Relax(action,1.95);
        }

        internal void ChangeCoat(Look look)
        {
            if (look==Appearance) return;
            CancelMeeting();
            bool wasRendered=UsesSheets;
            Appearance=look;
            // A change of fur uses precisely the same rig, clock and destination.
            if (wasRendered && UsesSheets) return;
            Returning=false;
            floorAction=null;
            if (!CanInterrupt) return;
            CancelApproach(); StopPlay();
            target=null;
            Set(Quiet ? Pose.Nap : Pose.Watch,1.8);
        }

        internal void Rest(bool sleep)
        {
            CancelMeeting();
            Returning=false;
            Quiet = sleep;
            floorAction=null;
            if (!CanInterrupt) return;
            CancelApproach(); StopPlay();
            target=null;
            if (sleep && Sleeping) return;
            if (sleep) Relax(Pose.Nap,60);
            else if (UsesSheets && Sleeping) WakeUp();
            else Set(Pose.Watch,.9);
        }

        internal void Pet()
        {
            CancelMeeting();
            if (!CanInterrupt) return;
            CancelApproach(); StopPlay();
            target = null;
            floorAction=null;
            Returning=false;
            if (Clock>=nextBond && !Quiet) { Memory.Bond(); nextBond=Clock+3; }
            if (PoseNow==Pose.Box && Progress>.2 && Progress<.88)
            {
                Age=until*.55;
                return;
            }
            Set(Pose.Love, 1.45);
        }

        void Pause()
        {
            target=null;
            if (Quiet) { Relax(Pose.Nap,60); return; }
            if (OnWindow)
            {
                if (UsesSheets && Period==DayPart.Sunny && rng.Next(3)==0) Perform(Pose.Bask);
                else if (UsesSheets && rng.Next(3)==0) Set(Pose.Bow,2.1);
                else Relax(Pose.Watch,2+rng.NextDouble()*3);
                return;
            }
            if (Playful && CanPlay && Clock>=nextPlay && Clock>8 && rng.Next(100)<PlayChance)
            {
                if (RevisitFavorite()) return;
                Firefly();
                if (Toy) return;
            }
            if (rng.Next(100)<SleepChance)
            {
                if (Bed!=null && rng.Next(4)!=0) BeginReturn();
                else Sleep(false);
                return;
            }
            int roll=rng.Next(12);
            if (UsesSheets && roll==0 && !Perched) Perform(Pose.Roll);
            else if (UsesSheets && roll==2 && !Perched) Set(Pose.Bow,2.1);
            else if (UsesSheets && roll==1) Perform(Pose.Groom);
            else if (UsesSheets && roll==4) Perform(Pose.Listen);
            else if (UsesSheets && (roll==8 || (roll==5 && Period==DayPart.Night))) Perform(Pose.Yawn);
            else if (UsesSheets && roll==9) Perform(Pose.Scratch);
            else if (UsesSheets && roll>=10 && Period==DayPart.Sunny) Perform(Pose.Bask);
            else if (roll<4) Relax(Pose.Wash,UsesSheets ? 1.84 : 2.9);
            else Relax(Pose.Watch,1.8+rng.NextDouble()*3);
        }

        internal void Tick(double dt)
        {
            Age += dt; Clock += dt;
            if (Sleeping) RecordNap();
            AdvanceMotion(dt);
            switch (PoseNow)
            {
                case Pose.Sniff:
                case Pose.Glance:
                    if (Age>=until)
                    {
                        if (resumeWalk) Walk(goal,null);
                        else Explore();
                    }
                    return;
                case Pose.Wand:
                    if (Age>=until) Set(Pose.Watch,1.2);
                    else Swing(dt);
                    return;
                case Pose.Gaze: TrackEyes(dt); return;
                case Pose.Nuzzle: return; // advanced together by Pair.Tick
                case Pose.Carry: return;
                case Pose.Climb: Climb(dt); return;
                case Pose.Wiggle:
                    if (Age>=until) Set(Pose.Trot,0);
                    return;
                case Pose.Trot: if (!Meeting) Trot(dt); return;
                case Pose.Bow:
                    if (Age>=until) Explore();
                    return;
                case Pose.Pivot:
                    if (Age>=until)
                    {
                        Face=-Face;
                        Stride=0;
                        if ((goal-X)*Face>.01) Set(Pose.Walk,0);
                        else if (Meeting) WalkToFriend();
                        else Relax(Pose.Watch,1.8);
                    }
                    return;
                case Pose.Walk:
                    if (!Meeting && CanVisit && Clock>=stableAt && Clock>=nextWindow && !Returning && !target.HasValue)
                    {
                        VisitWindow();
                        return;
                    }
                    double remaining=Math.Abs(goal-X);
                    double speed=Scale*Speed;
                    if (UsesSheets)
                    {
                        // Shift weight at the start and settle into the last step.
                        double start=.38+.62*Limit(Age/.18,0,1);
                        double end=.32+.68*Limit(remaining/(16*Scale),0,1);
                        speed*=Math.Min(start,end);
                    }
                    double move=Math.Min(remaining,speed*dt);
                    X += Face * move;
                    Stride = (Stride + move / (Scale * 85)) % 1;
                    if (Math.Abs(goal - X) < .01)
                    {
                        if (Meeting) { WalkToFriend(); return; }
                        if (edge==Edge.Approach)
                        {
                            Face=side;
                            edge=Edge.Spring;
                            Set(Pose.Gather,.19);
                        }
                        else if (Exists(target)) Gather(target);
                        else if (Returning) Route();
                        else Pause();
                    }
                    return;
                case Pose.Settle:
                    if (Age>=until) FromSeat();
                    return;
                case Pose.Lie:
                    if (Age>=until)
                    {
                        if (afterSit==Pose.Sprawl) Set(Pose.Uncurl,.84);
                        else Set(afterSit,afterSeconds);
                    }
                    return;
                case Pose.Uncurl:
                    if (Age>=until) Set(Pose.Sprawl,afterSeconds);
                    return;
                case Pose.Sprawl:
                    if (!Quiet && Age>=until) WakeUp();
                    return;
                case Pose.CurlBack:
                    if (Age>=until) Set(Pose.Stretch,1.95);
                    return;
                case Pose.Roll:
                    if (Age>=until) Set(Pose.Nap,2.5);
                    return;
                case Pose.Wake:
                    if (Age>=until) { if (Returning) Route(); else LeaveStep(); }
                    return;
                case Pose.Stretch:
                case Pose.Rise:
                    if (Age>=until)
                    {
                        if (Returning) Route();
                        else if (Meeting) WalkToFriend();
                        else if (floorAction.HasValue) Perform(floorAction.Value);
                        else Explore();
                    }
                    return;
                case Pose.Aim:
                    if (Age>=until)
                    {
                        if (Exists(target)) Set(Pose.Gather,.19);
                        else Drop();
                    }
                    return;
                case Pose.Gather:
                    if (Age < until) return;
                    if (edge==Edge.Spring) { Spring(); return; }
                    if (Exists(target)) Jump(target, target.Value.X, target.Value.Y, false);
                    else Jump(null, Safe(X + Face * 155 * Scale), Area.Bottom, false);
                    return;
                case Pose.Leap:
                    Flight = Math.Min(1, Age / duration);
                    X = fromX + (toX - fromX) * Flight;
                    Y = fromY + (toY - fromY) * Flight - arc * Flight * (1 - Flight);
                    if (Flight >= 1)
                    {
                        home = target; target = null;
                        X = toX; Y = toY;
                        if (TouchWindow()) return;
                        Set(Pose.Land, .23);
                    }
                    return;
                case Pose.Land:
                    if (Age < until) return;
                    if (Meeting) { WalkToFriend(); return; }
                    if (Quiet) { StopPlay(); Set(Pose.Nap, 60); return; }
                    if (game==Game.Pounce) { game=Game.Catch; Set(Pose.Paw,.88); return; }
                    if (OnWindow)
                    {
                        Walk(X<(LeftStop+RightStop)*.5?RightStop:LeftStop,null);
                        return;
                    }
                    if (Returning) { Route(); return; }
                    if (!Perched && floorAction.HasValue)
                    {
                        Perform(floorAction.Value);
                        return;
                    }
                    if (home.HasValue && rng.Next(100)<(Personality==Temper.Curious?75:Personality==Temper.Shy?55:35))
                    {
                        Point? next = Higher(false);
                        if (next.HasValue) { Gather(next); return; }
                    }
                    Pause();
                    return;
                default:
                    if (Age < until) return;
                    if (game==Game.Catch) StopPlay();
                    if (Quiet) { if (PoseNow != Pose.Nap) Set(Pose.Nap, 60); return; }
                    if (UsesSheets && PoseNow==Pose.Nap) WakeUp();
                    else if (OnWindow) Dismount();
                    else if (UsesSheets && Perched) LeaveStep();
                    else if (UsesSheets && Seated) Set(Pose.Rise,.36);
                    else if (home.HasValue && rng.Next(3) == 0) Gather(null);
                    else if (home.HasValue || rng.Next(5) < 3) Explore();
                    else Wander();
                    return;
            }
        }
    }
}
