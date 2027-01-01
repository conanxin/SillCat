using System;
using System.Drawing;
using System.Collections.Generic;

namespace SillCat
{
    internal enum Pose { Walk, Watch, Wash, Nap, Paw, Love, Gather, Leap, Land, Carry }

    // Physical desktop pixels, including negative coordinates on secondary displays.
    // (X, Y) is the point between the paws, independent of direction and art scale.
    internal sealed class Cat
    {
        readonly Random rng;
        internal Rectangle Area { get; private set; }
        internal double Scale { get; private set; }
        internal Pose PoseNow { get; private set; }
        internal double X, Y, Age, Clock, Stride, Flight;
        internal int Face = 1;
        internal Point[] Steps { get; private set; }
        internal bool Quiet;
        Point? home, target;
        double until, goal, fromX, fromY, toX, toY, duration, arc;
        double nextPaw;

        internal Cat(Rectangle area, double scale, int seed)
        {
            rng = new Random(seed);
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
            double margin = Math.Min(Area.Width * .46, 100 * Scale);
            return Limit(x, Area.Left + margin, Area.Right - margin);
        }

        internal void Resize(Rectangle area, double scale, double x)
        {
            Area = area;
            Scale = scale;
            X = Safe(x);
            Y = Area.Bottom;
            home = target = null;
            Steps = new Point[0];
            if (Quiet) Set(Pose.Nap, 60);
            else Walk(X + area.Width * .23, null);
        }

        internal void SetSteps(Point[] list)
        {
            var filtered = new List<Point>();
            foreach (Point p in list)
            {
                if (Area.Contains(p) && p.Y >= Area.Top + 143 * Scale &&
                    p.Y < Area.Bottom - 22 * Scale && p.X >= Area.Left + 35 * Scale && p.X <= Area.Right - 35 * Scale)
                    filtered.Add(p);
            }
            Steps = filtered.ToArray();
            if (PoseNow == Pose.Carry) return;
            if (home.HasValue && !Exists(home)) { Drop(); return; }
            if (target.HasValue && !Exists(target))
            {
                if (PoseNow == Pose.Leap || PoseNow == Pose.Gather) Drop();
                else target = null;
            }
        }

        bool Exists(Point? step) { return step.HasValue && Array.IndexOf(Steps, step.Value) >= 0; }

        void Set(Pose pose, double seconds)
        {
            PoseNow = pose;
            Age = 0;
            until = seconds;
        }

        void Walk(double x, Point? destination)
        {
            goal = Safe(x);
            target = destination;
            Face = goal >= X ? 1 : -1;
            Set(Pose.Walk, 0);
        }

        Point? Higher(bool fromFloor)
        {
            // Reservoir sampling avoids sorting the desktop or building a graph every frame.
            int matches = 0;
            Point? pick = null;
            foreach (Point step in Steps)
            {
                double rise = (Y - step.Y) / Scale, reach = Math.Abs(X - step.X) / Scale;
                if (rise < 22 || rise > 245 || (!fromFloor && reach > 305 - .45 * rise)) continue;
                if (rng.Next(++matches) == 0) pick = step;
            }
            return pick;
        }

        internal void Explore()
        {
            Quiet = false;
            if (PoseNow == Pose.Carry || PoseNow == Pose.Leap) return;
            if (home.HasValue)
            {
                Point? higher = Higher(false);
                if (higher.HasValue) Gather(higher);
                else Gather(null);
                return;
            }
            Point? pick = Higher(true);
            if (pick.HasValue)
            {
                double side = pick.Value.X > X ? -1 : 1;
                Walk(pick.Value.X + side * Math.Min(118 * Scale, Math.Abs(pick.Value.X - X)), pick);
            }
            else Wander();
        }

        void Wander()
        {
            int dir = rng.Next(2) == 0 ? -1 : 1;
            double distance = (180 + rng.NextDouble() * 575) * Scale;
            if (Math.Abs(Safe(X + dir * distance) - X) < 75 * Scale) dir *= -1;
            Walk(X + dir * distance, null);
        }

        void Gather(Point? next)
        {
            target = next;
            if (next.HasValue && Math.Abs(next.Value.X - X) > 4) Face = next.Value.X > X ? 1 : -1;
            Set(Pose.Gather, .19);
        }

        void Jump(Point? step, double x, double y, bool falling)
        {
            home = null;
            target = step;
            fromX = X; fromY = Y; toX = x; toY = y;
            if (Math.Abs(x - X) > 3) Face = x > X ? 1 : -1;
            if (x - Area.Left < 85 * Scale) Face = 1;
            if (Area.Right - x < 85 * Scale) Face = -1;
            // A ballistic path through an apex above both endpoints. A drop starts at rest.
            double clearance = Math.Max(0, Math.Min(Y, y) - Area.Top - 130 * Scale);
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
            home = target = null;
            X = x; Y = y;
            if (PoseNow != Pose.Carry) Set(Pose.Carry, 0);
        }

        internal void Release()
        {
            Y = Limit(Y, Area.Top + 120 * Scale, Area.Bottom);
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

        internal void Rest(bool sleep)
        {
            Quiet = sleep;
            if (PoseNow == Pose.Carry || PoseNow == Pose.Leap) return;
            target = null;
            Set(sleep ? Pose.Nap : Pose.Watch, .9);
        }

        internal void Pet()
        {
            if (PoseNow == Pose.Carry || PoseNow == Pose.Leap) return;
            target = null;
            Set(Pose.Love, 1.45);
        }

        internal void Notice(Point pointer)
        {
            if (Quiet || Clock < nextPaw ||
                !(PoseNow == Pose.Walk || PoseNow == Pose.Watch || PoseNow == Pose.Wash)) return;
            double dx = (pointer.X - X) / Scale, dy = (Y - pointer.Y) / Scale;
            if (Math.Abs(dx) < 17 || Math.Abs(dx) > 113 || dy < 12 || dy > 110) return;
            if ((dx < 0 && X - Area.Left < 97 * Scale) ||
                (dx > 0 && Area.Right - X < 97 * Scale)) return;
            Face = dx > 0 ? 1 : -1;
            target = null;
            nextPaw = Clock + 4;
            Set(Pose.Paw, .88);
        }

        void Pause()
        {
            target = null;
            int roll = rng.Next(10);
            if (Quiet || roll < 2) Set(Pose.Nap, 9 + rng.Next(11));
            else if (roll < 6) Set(Pose.Wash, 2.9);
            else Set(Pose.Watch, 1.8 + rng.NextDouble() * 3);
        }

        internal void Tick(double dt)
        {
            Age += dt; Clock += dt;
            switch (PoseNow)
            {
                case Pose.Carry: return;
                case Pose.Walk:
                    double move = Math.Min(Math.Abs(goal - X), Scale * 112 * dt);
                    X += Face * move;
                    Stride = (Stride + move / (Scale * 85)) % 1;
                    if (Math.Abs(goal - X) < .01)
                    {
                        if (Exists(target)) Gather(target);
                        else Pause();
                    }
                    return;
                case Pose.Gather:
                    if (Age < until) return;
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
                        Set(Pose.Land, .23);
                    }
                    return;
                case Pose.Land:
                    if (Age < until) return;
                    if (Quiet) { Set(Pose.Nap, 60); return; }
                    if (home.HasValue && rng.Next(4) != 0)
                    {
                        Point? next = Higher(false);
                        if (next.HasValue) { Gather(next); return; }
                    }
                    Pause();
                    return;
                default:
                    if (Age < until) return;
                    if (Quiet) { if (PoseNow != Pose.Nap) Set(Pose.Nap, 60); return; }
                    if (home.HasValue && rng.Next(3) == 0) Gather(null);
                    else if (home.HasValue || rng.Next(5) < 3) Explore();
                    else Wander();
                    return;
            }
        }
    }
}
