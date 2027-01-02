using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace SillCat
{
    // The offline renderer produces transparent 304x168 frames, anchored at the paws.
    // Keep two body clips and the current ear and tail sheets.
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
                case Pose.Walk: return 48;
                case Pose.Sniff: return 36;
                case Pose.Glance: case Pose.Trail: return 40;
                case Pose.Yawn: case Pose.Nuzzle: case Pose.Trot: return 32;
                case Pose.Bow: return 28;
                case Pose.Pivot: case Pose.Sprawl: case Pose.Swish: case Pose.Listen:
                case Pose.Climb: case Pose.Watch: case Pose.Wash: case Pose.Groom: return 24;
                case Pose.Wiggle: case Pose.Blink: return 20;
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
                case Pose.Trot: case Pose.Climb: case Pose.Walk: return (int)(c.Stride*n+.5)%n;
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

        // Match the continuous foot contact to the closest sampled pose.
        // This is evaluated in paw coordinates before scale, mirror or rotation.
        internal static double PawOffset(Cat c)
        {
            double stride=c.PoseNow==Pose.Walk?85:c.PoseNow==Pose.Trot?128:c.PoseNow==Pose.Climb?103:0;
            if (stride==0) return 0;
            int n=Count(c.PoseNow);
            double frame=c.Stride*n;
            return (Math.Floor(frame+.5)-frame)*stride/n;
        }

        const int EarWidth=88,EarHeight=76;
        sealed class Sheet : IDisposable
        {
            internal readonly string Clip;
            internal readonly Bitmap Image;
            internal Sheet(string clip, int n,bool pinnae=false)
            {
                Clip=clip;
                string name="SillCat."+clip+".png";
                using (Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (s==null) throw new FileNotFoundException(name);
                    using (var source=new Bitmap(s))
                    {
                        int w=pinnae?EarWidth*8:Width*Math.Min(n,8);
                        int h=pinnae?EarHeight*n:Height*((n+7)/8);
                        if (source.Width!=w || source.Height!=h)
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

        Sheet current, previous, tail, ears;
        Bitmap Load(Pose pose,bool perched,Look look)
        {
            string clip=(pose==Pose.Rise?Pose.Settle:pose==Pose.Wake?Pose.Lie:pose==Pose.CurlBack?Pose.Uncurl:pose).ToString();
            if (perched && (pose==Pose.Aim || pose==Pose.Gather || pose==Pose.Land))
                clip="Perched"+clip;
            clip=look.ToString().ToLowerInvariant()+"."+clip;
            if (pose==Pose.Swish || pose==Pose.Trail)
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

        // The row is indexed by the exact head pose. The columns give
        // each ear four independent positions. Draw the farther ear first.
        void DrawEars(Graphics g,Look look,Pose pose,int frame,int near,int far,bool moving)
        {
            string key=look.ToString().ToLowerInvariant()+"."+pose+"Ears";
            if (ears==null || ears.Clip!=key)
            {
                if (ears!=null) ears.Dispose();
                ears=new Sheet(key,Count(pose),true);
            }
            var bounds=new Rectangle((moving?205:157)-Pivot,(moving?5:0)-Floor,EarWidth,EarHeight);
            bool reverse=pose==Pose.Gaze && frame%9<3;
            int first=reverse?near:far+4, last=reverse?far+4:near;
            g.DrawImage(ears.Image,bounds,first*EarWidth,frame*EarHeight,EarWidth,EarHeight,GraphicsUnit.Pixel);
            g.DrawImage(ears.Image,bounds,last*EarWidth,frame*EarHeight,EarWidth,EarHeight,GraphicsUnit.Pixel);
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
                if (c.UsesSheets) DrawFrame(g,x+face*c.Scale*PawOffset(c),y,c.Scale,face,
                    c.PoseNow,Frame(c),c.Perched,c.Appearance,c.TailFrame,c.TrailFrame,c.EarFrame(true),c.EarFrame(false));
                else Art.Draw(g,x,y,c.Scale,face,c.PoseNow,c.Clock,c.Age,c.Stride,c.Flight);
                if (c.HasProp) Props.Paint(g,x,y,c,true);
                if (c.Toy) Firefly(g,x,y,c);
            }
            finally { g.Restore(state); }
        }

        internal void DrawFrame(Graphics g,double x,double y,double scale,int face,Pose pose,int frame,bool perched=false,
                                Look look=Look.Ginger,int swish=0,int lift=7,int near=0,int far=0)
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
                bool moving=pose==Pose.Walk || pose==Pose.Trot;
                if (moving)
                {
                    bool fast=pose==Pose.Trot;
                    double t=(double)frame/Count(pose);
                    double hip=(fast?5.1:3.3)*Math.Cos(4*Math.PI*(t+(fast?.5:.19)-.06));
                    var trail=new Rectangle(-Pivot,-Floor+(int)Math.Round(hip),Width,Height);
                    g.DrawImage(Load(Pose.Trail,false,look),trail,
                        (lift%8)*Width,(lift/8)*Height,Width,Height,GraphicsUnit.Pixel);
                }
                if (pose==Pose.Watch || pose==Pose.Listen || pose==Pose.Gaze)
                    g.DrawImage(Load(Pose.Swish,false,look),bounds,
                        (swish%8)*Width,(swish/8)*Height,Width,Height,GraphicsUnit.Pixel);
                if (moving || pose==Pose.Watch || pose==Pose.Gaze)
                    DrawEars(g,look,pose,frame,near,far,moving);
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
