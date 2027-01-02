using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Globalization;

namespace SillCat
{
    // Original vector rig. Coordinates: 242 x 148, standing contact at (132, 146).
    // All path data lives here so that a new coat needs no sprite editor or asset pack.
    internal sealed class Art
    {
        internal const int Width = 242, Height = 148, Pivot = 132, Floor = 146;
        const int Ink = 0x572e29, Fur = 0xf79a43, Light = 0xffbc68, Rust = 0xcd5926;
        const int Shade = 0xe37a30, Milk = 0xfff4d9, Cream = 0xffdaaa, Eye = 0x2c2626;
        const double Pi = Math.PI;
        readonly Graphics g;
        readonly static Dictionary<string, GraphicsPath> paths = new Dictionary<string, GraphicsPath>();

        Art(Graphics graphics)
        {
            g = graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        static Color C(int rgb) { return Color.FromArgb(unchecked((int)0xff000000) | rgb); }
        static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        // Tiny subset of absolute SVG paths, cached once on the painting thread.
        static GraphicsPath Path(string data)
        {
            GraphicsPath path;
            if (paths.TryGetValue(data, out path)) return path;
            string[] a = data.Split(new char[] {' '}, StringSplitOptions.RemoveEmptyEntries);
            path = new GraphicsPath();
            PointF p = new PointF();
            for (int i = 0; i < a.Length;)
            {
                string op = a[i++];
                if (op == "Z") { path.CloseFigure(); continue; }
                PointF q = new PointF(N(a[i++]), N(a[i++]));
                if (op == "M") path.StartFigure();
                else if (op == "L") path.AddLine(p, q);
                else if (op == "C")
                {
                    PointF r = new PointF(N(a[i++]), N(a[i++]));
                    PointF s = new PointF(N(a[i++]), N(a[i++]));
                    path.AddBezier(p, q, r, s);
                    q = s;
                }
                else throw new FormatException(op);
                p = q;
            }
            paths.Add(data, path);
            return path;
        }

        void Shape(int color, string path, float line = 0)
        {
            using (var brush = new SolidBrush(C(color))) g.FillPath(brush, Path(path));
            if (line > 0) Line(Ink, line, path);
        }

        void Line(int color, float width, string path)
        {
            using (var pen = new Pen(C(color), width))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = pen.EndCap = LineCap.Round;
                g.DrawPath(pen, Path(path));
            }
        }

        void Oval(int color, float x, float y, float rx, float ry, float line = 0)
        {
            using (var b = new SolidBrush(C(color))) g.FillEllipse(b, x-rx, y-ry, rx*2, ry*2);
            if (line > 0)
                using (var pen = new Pen(C(Ink), line)) g.DrawEllipse(pen, x-rx, y-ry, rx*2, ry*2);
        }

        GraphicsState At(double x, double y, double angle = 0)
        {
            GraphicsState s = g.Save();
            g.TranslateTransform((float)x, (float)y);
            if (angle != 0) g.RotateTransform((float)angle);
            return s;
        }

        void Head(double x, double y, double angle, bool shut, double look, double twitch)
        {
            GraphicsState start = At(x, y, angle);
            // The far ear sits behind the crown.
            Shape(Shade, "M 6 -20 C 9 -29 20 -39 24 -39 C 28 -38 29 -24 26 -10 Z", 2.8f);
            Shape(0xf49075, "M 13 -22 L 23 -33 L 24 -15 Z");
            const string face = "M -29 1 C -30 -14 -22 -25 -4 -26 C 12 -28 24 -22 28 -9 C 30 -2 30 0 34 4 L 31 5 L 34 9 L 28 10 C 24 24 4 26 -12 21 C -22 19 -29 15 -33 9 L -29 8 L -35 3 L -29 3 Z";
            Shape(Fur, face, 2.9f);
            Shape(Light, "M -19 -13 C -8 -30 18 -29 25 -12 C 20 -18 12 -17 7 -13 C 1 -10 -7 -18 -19 -13 Z");
            Shape(Rust, "M -9 -24 C -6 -20 -6 -13 0 -12 L 0 -24 Z M 4 -25 L 8 -14 C 11 -15 12 -22 11 -24 Z M 15 -22 L 16 -14 L 21 -18 Z");
            Shape(Rust, "M -29 -2 C -23 -1 -20 1 -18 4 L -29 3 Z M -30 8 L -19 8 L -25 12 Z M 27 -5 L 22 -1 L 28 -1 Z");
            Shape(Milk, "M -22 10 C -17 7 -10 10 -4 7 C 3 5 4 -3 9 -4 C 15 -4 16 6 23 6 L 29 7 C 26 21 10 24 -6 21 C -16 19 -20 15 -22 10 Z");
            GraphicsState near = At(-17, -14, twitch);
            Shape(Fur, "M -10 10 C -15 5 -17 -21 -12 -24 C -7 -27 6 -16 12 -6 Z");
            Line(Ink, 2.9f, "M -10 10 C -15 5 -17 -21 -12 -24 C -7 -27 6 -16 12 -6");
            Shape(0xf78477, "M -9 3 C -11 0 -12 -13 -10 -18 C -6 -17 2 -11 4 -6 Z");
            Shape(Cream, "M -11 5 L -11 -5 L -6 -2 L -5 -7 L -1 -2 Z");
            g.Restore(near);
            if (shut)
            {
                Line(Ink, 2.8f, "M -14 1 C -11 5 -6 5 -3 1 M 16 0 C 19 4 23 4 25 0");
            }
            else
            {
                for (int side = 0; side < 2; ++side)
                {
                    float ex = side == 0 ? -8 : 20;
                    float r = side == 0 ? 5.3f : 4.25f;
                    Oval(Eye, ex, -.6f, r, 6.6f);
                    Oval(0x8fc590, ex, 1.2f, r-.9f, 3.9f);
                    Oval(Eye, ex + (float)look, -.85f, r*.61f, 5.4f);
                    Oval(0xffffff, ex-1.3f, -3.3f, 1.55f, 1.55f);
                }
            }
            Shape(0xd7635b, "M 5 5 C 6 3 13 3 13 5 C 12 7 10 8 9 8 C 8 8 6 7 5 5 Z", 1.5f);
            Line(Ink, 1.65f, "M 9 8 L 9 11 C 6 14 4 13 2 12 M 9 11 C 11 14 14 13 16 11");
            Line(Ink, 1.25f, "M -12 9 L -33 6 M -11 12 L -32 15 M 22 8 L 36 4 M 23 11 L 36 13");
            g.Restore(start);
        }

        void Collar(double x, double y, double rot)
        {
            var s = At(x, y, rot);
            Shape(0x148e87, "M -22 -5 C -9 -1 11 0 21 -7 L 20 0 C 15 6 -12 8 -22 2 Z", 2);
            Line(0x88ebd6, 1.45f, "M -18 -2 C -11 0 -6 1 -3 1");
            Oval(0xffc341, 9, 7, 5.6f, 5.6f, 1.9f);
            Oval(Milk, 7.4f, 5.4f, 1.6f, 1.5f);
            Line(Ink, 1.45f, "M 9 10 L 9 12");
            g.Restore(s);
        }

        static double S(double a) { return Math.Sin(a); }
        static double Co(double a) { return Math.Cos(a); }

        // Sample a tapered tail along a cubic spine. Coat rings stay attached to the spine.
        void Tail(PointF a, PointF b, PointF c, PointF d)
        {
            const int n = 40;
            PointF[] left = new PointF[n+1], right = new PointF[n+1];
            for (int i = 0; i <= n; ++i)
            {
                double t = i / (double)n, v = 1 - t;
                double x = v*v*v*a.X + 3*v*v*t*b.X + 3*v*t*t*c.X + t*t*t*d.X;
                double y = v*v*v*a.Y + 3*v*v*t*b.Y + 3*v*t*t*c.Y + t*t*t*d.Y;
                double tx = v*v*(b.X-a.X) + 2*v*t*(c.X-b.X) + t*t*(d.X-c.X);
                double ty = v*v*(b.Y-a.Y) + 2*v*t*(c.Y-b.Y) + t*t*(d.Y-c.Y);
                double radius = (7.4 + 3.9*S(t*2.58)) / Math.Max(.05, Math.Sqrt(tx*tx + ty*ty));
                left[i] = P(x+ty*radius, y-tx*radius);
                right[i] = P(x-ty*radius, y+tx*radius);
            }
            PointF[] rim = new PointF[2*n+2];
            for (int i=0;i<=n;i++) { rim[i]=left[i]; rim[2*n+1-i]=right[i]; }
            using (var fill = new SolidBrush(C(Fur))) g.FillPolygon(fill, rim);
            for (int i = 0; i < 4; ++i)
            {
                int j = 6 + i*9, k = i == 3 ? n : j+4;
                using (var band = new SolidBrush(C(i == 3 ? Milk : Rust)))
                    g.FillPolygon(band, new PointF[]{left[j],left[k],right[k],right[j]});
            }
            using (var line = new Pen(C(Ink), 2.7f))
            {
                line.LineJoin = LineJoin.Round;
                g.DrawLines(line, left); g.DrawLines(line, right);
            }
            Oval(Milk, d.X, d.Y, 9.5f, 9.5f, 2.7f);
            using (var fill = new SolidBrush(C(Milk)))
                g.FillPolygon(fill, new PointF[]{left[n-5],left[n],right[n],right[n-5]});
        }

        static PointF P(double x, double y) { return new PointF((float)x, (float)y); }

        void Limb(PointF root, PointF joint, PointF foot, bool far, bool back)
        {
            float thick = back ? 10.5f : 8.8f;
            int coat = far ? 0xc66531 : Fur;
            // Paint the upper and lower leg as a single contour.
            PointF ankle = P(foot.X-2, foot.Y-8);
            for (int pass=0;pass<2;++pass)
            {
                float expand = pass == 0 ? 2.65f : 0;
                int color = pass == 0 ? Ink : coat;
                using (var brush = new SolidBrush(C(color)))
                {
                    Band(brush, root, joint, thick + expand + (back ? 5 : 1), thick - 1 + expand);
                    Band(brush, joint, ankle, thick - 1 + expand, 6.6f + expand);
                    g.FillEllipse(brush, foot.X-9-expand, foot.Y-9-expand, 19+2*expand, 9+2*expand);
                }
            }
            var s = At(foot.X, foot.Y);
            Shape(far ? 0xe6b788 : Milk, "M -8 -10 L 4 -9 C 6 -7 10 -7 10 -4 C 9 1 -4 2 -8 -2 L -8 -10 Z");
            Line(Ink, 1.3f, "M 5 -3 L 6 0");
            g.Restore(s);
        }

        void Band(Brush b, PointF a, PointF z, float ra, float rz)
        {
            double dx=z.X-a.X, dy=z.Y-a.Y, len=Math.Max(.1, Math.Sqrt(dx*dx+dy*dy));
            double u=dy/len, v=-dx/len;
            g.FillPolygon(b, new PointF[]{P(a.X+u*ra,a.Y+v*ra),P(z.X+u*rz,z.Y+v*rz),
                                         P(z.X-u*rz,z.Y-v*rz),P(a.X-u*ra,a.Y-v*ra)});
            g.FillEllipse(b, a.X-ra,a.Y-ra,ra*2,ra*2);
            g.FillEllipse(b, z.X-rz,z.Y-rz,rz*2,rz*2);
        }

        void Leg(bool back, bool far, double stride, double bob, double lift, double stretch)
        {
            double phase = (stride + (far ? .5 : 0) + (back ? .18 : 0)) % 1;
            const double stance = .61;
            double swing = Cat.Limit((phase-stance)/(1-stance), 0, 1);
            // Foot velocity cancels forward travel throughout the stance phase.
            double dx = phase <= stance ? 85 * (stance*.5 - phase) : -85 * stance*.5 * Co(Pi*swing);
            double fx = (back ? 97 : 164) + (far ? 3 : 0) + dx * (1-lift) + stretch*(back ? -1 : 1);
            double fy = 144 - 15 * S(Pi*swing) * (1-lift) - lift * (far ? 15 : 7);
            double rootX = back ? 96 : 158;
            double elbow = back ? -13 : -5;
            double jx = (fx+rootX)*.5 + elbow - (back ? 11 : -6)*S(Pi*swing);
            Limb(P(rootX,95+bob), P(jx,(fy+94+bob)*.5+5), P(fx,fy), far, back);
        }

        void Moving(Pose pose, double t, double age, double stride, double flight, bool blink, double twitch)
        {
            bool walk = pose==Pose.Walk || pose==Pose.Trot || pose==Pose.Climb, carry = pose == Pose.Carry;
            double airborne = pose == Pose.Leap ? S(Pi*flight) : (carry ? 1 : 0);
            double crouch = pose == Pose.Gather ? Math.Min(1,age/.19) :
                             pose == Pose.Land ? S(Pi*Math.Min(1,age/.23)) : 0;
            if (pose==Pose.Wiggle) crouch=.6+.3*S(age*19);
            double bob = walk ? 2.25*S(stride*4*Pi) : crouch*13 - airborne*9;
            double stretch = (carry ? -8 : 27) * airborne;
            if (!walk) stride = .21;
            double wave = S(t*2.4);
            Tail(P(97,81+bob), P(50,83+bob), P(64+wave*9,18+airborne*58),
                 P(27+wave*8,37+12*Co(t*2.4)+airborne*40));
            Leg(true,true,stride,bob,airborne,stretch);
            Leg(false,true,stride,bob,airborne,stretch);
            Leg(true,false,stride,bob,airborne,stretch);
            Leg(false,false,stride,bob,airborne,stretch);
            var body = At(0,bob);
            const string torso = "M 84 103 C 69 78 85 59 105 60 C 124 60 136 69 159 58 C 168 54 184 62 185 79 C 189 98 176 114 157 113 C 137 116 127 122 104 112";
            Shape(Fur, torso);
            Shape(Milk, "M 111 107 C 125 113 145 108 151 100 C 162 90 160 75 179 72 C 193 90 177 114 157 112 C 132 117 124 120 111 107 Z");
            Shape(Light, "M 82 79 C 87 57 108 61 130 65 L 157 61 L 146 72 C 125 79 105 63 82 79 Z");
            Shape(Rust, "M 89 66 L 99 62 C 100 70 107 76 99 85 C 100 77 93 72 89 66 Z M 108 62 L 119 64 C 116 79 125 80 113 91 C 116 78 109 76 108 62 Z M 130 65 L 142 64 C 135 75 146 77 132 87 C 135 77 127 79 130 65 Z");
            Line(Ink, 2.8f, "M 80 93 C 75 73 87 59 105 60 C 124 60 136 69 159 58 C 168 54 184 62 185 79 C 189 93 181 104 171 110 M 147 114 C 134 118 124 119 110 114");
            Line(Shade, 2.5f, "M 104 88 C 116 96 111 106 105 113");
            Line(Rust, 3.5f, "M 81 92 L 92 96 M 80 100 L 89 103");
            Collar(170,76,-26);
            Head(183,58+1.4*S(t*3.1),3+4*wave-9*airborne,blink,1,twitch);
            g.Restore(body);
        }

        void Sitting(Pose pose, double t, double age, bool blink, double twitch)
        {
            bool wash = pose == Pose.Wash, paw = pose == Pose.Paw, happy = pose == Pose.Love;
            double breath = 1.4*S(t*2.6), lick = .5-.5*Co(2*Pi*age/.73);
            double reach = paw ? Math.Pow(Math.Max(0,S(age/.88*Pi)),1.6) : 0;
            Tail(P(105,127),P(65,150),P(15,126),P(34+S(t*2)*12,96+Co(t*2)*12));
            Limb(P(158,88),P(159,117),P(164,144),true,false);
            var s = At(0,breath*.5);
            const string body = "M 85 128 C 80 109 98 96 108 85 C 119 73 119 53 143 53 C 163 53 168 79 167 97 C 167 111 159 128 149 135 C 137 144 97 149 85 128 Z";
            Shape(Fur,body,2.8f);
            Shape(Rust,"M 101 94 C 107 93 113 96 118 104 L 95 102 Z M 111 84 L 116 75 C 119 77 127 83 123 95 Z");
            Shape(Milk,"M 128 72 C 132 99 120 109 130 129 L 140 138 C 159 128 170 104 165 77 L 153 63 Z");
            g.Restore(s);
            Shape(Fur,"M 90 104 C 78 115 80 140 97 143 L 124 144 C 130 144 128 134 120 133 L 116 133 C 126 121 115 106 104 108",2.7f);
            Shape(Milk,"M 109 142 C 110 135 114 133 119 134 C 126 134 129 143 123 143 Z");
            Line(Rust,4,"M 85 116 L 97 118 M 84 124 L 93 127");
            if (!wash && !paw)
                Limb(P(138,97),P(140,122),P(144,144),false,false);
            double tilt = happy ? -12+7*S(age*6) : 3*S(t*1.4);
            if (wash) tilt = 8+lick*13;
            double headY = 52+breath + (wash ? 10+lick*7 : 0) - (happy ? 3 : 0);
            double lean=pose==Pose.Blink?S(Pi*Math.Min(1,age/1.55)):0;
            double recoil=pose==Pose.Flinch?S(Pi*Math.Min(1,age/.82)):0;
            headY+=lean*4+recoil*5;
            Collar(144-recoil*6,headY+21,0);
            Head(145+reach*7+lean*3-recoil*13,headY,tilt+lean*9-recoil*15,
                blink || happy || wash || lean>.75, .65*S(t*1.7),twitch);
            if (paw || wash)
            {
                double fx = wash ? 153+2*lick : 168+46*reach;
                double fy = wash ? 87-5*lick : 102-31*reach;
                Limb(P(134,100),P(141+32*reach,114-21*reach),P(fx,fy),false,false);
                Oval(Milk,(float)fx,(float)fy-5,9,8,2.4f);
                if (wash && lick>.58) Oval(0xf37d7a,151,(float)headY+14,3.4f,4);
                if (paw && reach>.65) Oval(0xf48980,(float)fx+3,(float)fy-5,3,3);
            }
            if (happy)
            {
                var heart = At(193+4*S(age*4),52-age*21,13);
                float scale = (float)Math.Min(1, Math.Min(age*6, Math.Max(0,(1.45-age)*4)));
                if (scale > .01)
                {
                    g.ScaleTransform(scale,scale);
                    Shape(0xff5a69,"M 0 9 C -28 -10 -6 -17 0 -7 C 6 -17 28 -10 0 9 Z",2.2f);
                    Oval(0xffd3bc,-6,-6,2,1.8f);
                }
                g.Restore(heart);
            }
        }

        void Sleeping(double t, double twitch)
        {
            double rise = 1.8*S(t*2);
            var s = At(0,rise);
            Shape(Fur,"M 75 123 C 53 76 134 58 159 97 L 173 123 C 154 142 88 141 75 123 Z",2.8f);
            Shape(Rust,"M 83 93 L 91 88 L 100 107 Z M 101 84 L 112 82 L 115 103 Z M 124 82 L 134 85 L 130 98 Z");
            g.Restore(s);
            Oval(Milk,171,137,18,7,2.5f);
            Oval(Milk,153,137,15,7,2.5f);
            Collar(146,115,55);
            Head(164,113+rise*.35,12,true,0,twitch);
            Tail(P(87,105),P(54,136),P(108,137),P(138+S(t*1.4)*3,133));
        }

        internal static void Draw(Graphics g, double x, double y, double scale, int face, Pose pose,
                                  double clock, double age, double stride, double flight)
        {
            var state = g.Save();
            var art = new Art(g);
            g.TranslateTransform((float)x,(float)y);
            g.ScaleTransform((float)(face*scale),(float)scale);
            g.TranslateTransform(-Pivot,-Floor);
            bool blink = clock % 4.83 > 4.67;
            double twitch = 10*Math.Pow(Math.Max(0,Co(clock*1.8)),36)*S(clock*25);
            if (pose == Pose.Nap) art.Sleeping(clock,twitch);
            else if (pose==Pose.Trot || pose==Pose.Climb || pose==Pose.Wiggle ||
                     pose == Pose.Walk || pose == Pose.Gather || pose == Pose.Leap ||
                     pose == Pose.Land || pose == Pose.Carry) art.Moving(pose,clock,age,stride,flight,blink,twitch);
            else art.Sitting(pose,clock,age,blink,twitch);
            g.Restore(state);
        }

        internal static Bitmap Badge(int size)
        {
            var image=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
            using (var canvas=Graphics.FromImage(image))
            {
                var art=new Art(canvas);
                canvas.ScaleTransform(size/76f,size/76f);
                art.Head(38,44,0,false,.5,0);
            }
            return image;
        }
    }
}
