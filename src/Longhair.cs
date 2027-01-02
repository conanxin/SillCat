using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace SillCat
{
    // The offline renderer produces transparent 304x168 frames, anchored at the paws.
    // Keep two body clips and a separate, independently timed seated tail.
    internal sealed class Longhair : IDisposable
    {
        internal const int Width=304, Height=168, Pivot=170, Floor=160;
        internal const int ToyWidth=Pivot+200;
        internal static int Count(Pose pose)
        {
            switch (pose)
            {
                case Pose.Box: return 64;
                case Pose.Eat: return 48;
                case Pose.Wand: return 32;
                case Pose.Gaze: return 45;
                case Pose.Yawn: case Pose.Nuzzle: case Pose.Walk: return 32;
                case Pose.Bow: return 28;
                case Pose.Pivot: case Pose.Sprawl: case Pose.Swish: case Pose.Listen:
                case Pose.Climb: case Pose.Watch: case Pose.Wash: case Pose.Groom: return 24;
                case Pose.Trot: case Pose.Wiggle: case Pose.Blink: return 20;
                case Pose.Uncurl: case Pose.CurlBack:
                case Pose.Flinch: case Pose.Nap: case Pose.Paw: case Pose.Love: case Pose.Leap: return 16;
                case Pose.Aim: case Pose.Settle: case Pose.Rise: return 8;
                case Pose.Gather: case Pose.Land: return 6;
                case Pose.Carry: return 12;
                case Pose.Stretch: return 32;
                case Pose.Bask: case Pose.Scratch: case Pose.Roll: return 40;
                case Pose.Lie: case Pose.Wake: return 10;
                default: throw new ArgumentOutOfRangeException("pose");
            }
        }
        internal static int Frame(Cat c)
        {
            int n=Count(c.PoseNow);
            switch (c.PoseNow)
            {
                case Pose.Trot: case Pose.Climb: case Pose.Walk: return (int)(c.Stride*n)%n;
                case Pose.Wand: return (int)(c.Swat*(n-1)+.5);
                case Pose.Gaze: return c.GazeFrame;
                case Pose.Watch: return (int)(c.Age*8)%n;
                case Pose.Sprawl: return (int)(c.Age*6)%n;
                case Pose.Nap: return (int)(c.Age*5)%n;
                case Pose.Carry: return (int)(c.Age*11)%n;
                case Pose.Leap: return (int)Math.Round(c.Flight*(n-1));
                case Pose.CurlBack: case Pose.Wake: case Pose.Rise: return n-1-(int)(c.Progress*(n-1)+.5);
                default: return (int)(c.Progress*(n-1)+.5);
            }
        }

        sealed class Sheet : IDisposable
        {
            internal readonly string Clip;
            internal readonly Bitmap Image;
            internal Sheet(string clip, int n)
            {
                Clip=clip;
                string name="SillCat."+clip+".png";
                using (Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (s==null) throw new FileNotFoundException(name);
                    using (var source=new Bitmap(s))
                    {
                        if (source.Width!=Width*Math.Min(n,8) || source.Height!=Height*((n+7)/8))
                            throw new InvalidDataException(name);
                        // Decode eagerly, detach from the manifest stream and premultiply once.
                        Image=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppPArgb);
                        using (Graphics pixels=Graphics.FromImage(Image))
                        {
                            pixels.CompositingMode=CompositingMode.SourceCopy;
                            pixels.DrawImageUnscaled(source,0,0);
                        }
                    }
                }
            }
            public void Dispose() { Image.Dispose(); }
        }

        Sheet current, previous, tail;
        Bitmap Load(Pose pose,bool perched,Look look)
        {
            string clip=(pose==Pose.Rise?Pose.Settle:pose==Pose.Wake?Pose.Lie:pose==Pose.CurlBack?Pose.Uncurl:pose).ToString();
            if (perched && (pose==Pose.Aim || pose==Pose.Gather || pose==Pose.Land))
                clip="Perched"+clip;
            clip=look.ToString().ToLowerInvariant()+"."+clip;
            if (pose==Pose.Swish)
            {
                if (tail!=null && tail.Clip!=clip) { tail.Dispose(); tail=null; }
                if (tail==null) tail=new Sheet(clip,Count(pose));
                return tail.Image;
            }
            if (current!=null && current.Clip==clip) return current.Image;
            if (previous!=null && previous.Clip!=clip) { previous.Dispose(); previous=null; }
            var next=previous ?? new Sheet(clip,Count(pose));
            previous=current;
            current=next;
            return current.Image;
        }

        static void Firefly(Graphics g,double x,double y,Cat c)
        {
            var state=g.Save();
            PointF pos=c.Light;
            g.TranslateTransform((float)x+pos.X,(float)y+pos.Y);
            g.ScaleTransform((float)c.Scale,(float)c.Scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float glow=(float)(.87+.13*Math.Sin(c.Clock*11));
            if (c.PoseNow==Pose.Paw) glow*=(float)(1-c.Progress);
            float wing=(float)(2.2+4*Math.Abs(Math.Cos(c.Clock*32)));
            for (int r=23;r>=5;r-=3)
                using (var halo=new SolidBrush(Color.FromArgb((int)(glow*(30-r)),210,255,124)))
                    g.FillEllipse(halo,-r,-r,r*2,r*2);
            using (var wings=new SolidBrush(Color.FromArgb((int)(glow*210),202,250,255)))
            using (var core=new SolidBrush(Color.FromArgb((int)(glow*255),250,255,168)))
            using (var body=new SolidBrush(Color.FromArgb((int)(glow*245),47,84,79)))
            {
                g.FillEllipse(wings,-10,-wing-3,10,wing);
                g.FillEllipse(wings,0,-wing-3,10,wing);
                g.FillEllipse(body,-3,-5,6,9);
                g.FillEllipse(core,-4,-1,8,8);
            }
            g.Restore(state);
        }

        internal void Draw(Graphics g,double x,double y,Cat c)
        {
            int face=c.DrawingFace;
            var state=g.Save();
            try
            {
                if (c.Turn>0)
                {
                    g.TranslateTransform((float)x,(float)y);
                    g.ScaleTransform(face,1);
                    g.RotateTransform((float)(-90*c.Turn));
                    face=1; x=y=0;
                }
                if (c.HasProp) Props.Paint(g,x,y,c,false);
                if (c.UsesSheets) DrawFrame(g,x,y,c.Scale,face,c.PoseNow,Frame(c),c.Perched,c.Appearance,c.TailFrame);
                else Art.Draw(g,x,y,c.Scale,face,c.PoseNow,c.Clock,c.Age,c.Stride,c.Flight);
                if (c.HasProp) Props.Paint(g,x,y,c,true);
                if (c.Toy) Firefly(g,x,y,c);
            }
            finally { g.Restore(state); }
        }

        internal void DrawFrame(Graphics g,double x,double y,double scale,int face,Pose pose,int frame,bool perched=false,
                                Look look=Look.Ginger,int swish=0)
        {
            var sheet=Load(pose,perched,look);
            var state=g.Save();
            try
            {
                g.TranslateTransform((float)x,(float)y);
                g.ScaleTransform((float)scale*face,(float)scale);
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                var bounds=new Rectangle(-Pivot,-Floor,Width,Height);
                if (pose==Pose.Watch || pose==Pose.Listen || pose==Pose.Gaze)
                    g.DrawImage(Load(Pose.Swish,false,look),bounds,
                        (swish%8)*Width,(swish/8)*Height,Width,Height,GraphicsUnit.Pixel);
                g.DrawImage(sheet,bounds,
                    (frame%8)*Width,(frame/8)*Height,Width,Height,GraphicsUnit.Pixel);
            }
            finally { g.Restore(state); }
        }
        public void Dispose()
        {
            if (tail!=null) { tail.Dispose(); tail=null; }
            if (current!=null) { current.Dispose(); current=null; }
            if (previous!=null) { previous.Dispose(); previous=null; }
        }
    }
}
