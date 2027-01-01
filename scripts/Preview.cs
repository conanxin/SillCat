// Renders a synthetic desktop using the application physics and the same vector rig.
// No screen capture. Optional build tool only.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace SillCat
{
    class Preview
    {
        const int W=880,H=440,Floor=382,Fps=25;
        static readonly Point first = new Point(414,261), second = new Point(604,146);
        static readonly Rectangle area = new Rectangle(0,0,W,Floor);
        static Color C(int rgb) { return Color.FromArgb(unchecked((int)0xff000000)|rgb); }
        static void Box(Graphics g,int rgb,int x,int y,int w,int h,int r)
        {
            using (var path=new GraphicsPath())
            using (var fill=new SolidBrush(C(rgb)))
            {
                path.AddArc(x,y,r,r,180,90); path.AddArc(x+w-r,y,r,r,270,90);
                path.AddArc(x+w-r,y+h-r,r,r,0,90); path.AddArc(x,y+h-r,r,r,90,90);
                path.CloseFigure(); g.FillPath(fill,path);
            }
        }
        static void Folder(Graphics g,int x,int y,int size)
        {
            var s=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(size/64f,size/64f);
            Box(g,0xde882c,-32,2,64,45,8); Box(g,0xf5ad35,-32,0,29,15,8);
            Box(g,0xffde75,-32,5,64,38,8); Box(g,0xfff4c5,-29,10,58,30,4);
            Box(g,0xffbf32,-32,15,64,34,7); Box(g,0xffdb56,-32,14,64,31,7);
            Box(g,0xffec9d,-31,14,62,3,3);
            g.Restore(s);
        }
        static void Label(Graphics g,string title,int x,int y,float size,int rgb)
        {
            using(var font=new Font("Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(C(rgb)))
            using(var fmt=new StringFormat{ Alignment=StringAlignment.Center })
                g.DrawString(title,font,brush,x,y,fmt);
        }
        static void DesktopScene(Graphics g)
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            using(var sky=new LinearGradientBrush(area,C(0x77bbdc),C(0xffe6bc),90))
                g.FillRectangle(sky,area);
            using(var sun=new SolidBrush(C(0xfff7cb))) g.FillEllipse(sun,130,104,94,94);
            using(var mist=new Pen(Color.FromArgb(105,255,254,242),4))
            {
                mist.StartCap=mist.EndCap=LineCap.Round;
                g.DrawLine(mist,24,151,158,151); g.DrawLine(mist,35,160,92,160);
                g.DrawLine(mist,208,172,277,172); g.DrawLine(mist,338,97,405,97);
                g.DrawLine(mist,290,104,364,104); g.DrawLine(mist,757,78,918,78);
            }
            using(var wing=new Pen(C(0x426582),2))
            {
                for (int i=0;i<3;++i)
                {
                    int x=230+33*i, y=i==1?57:75+i*4;
                    g.DrawBezier(wing,x-9,y-4,x-2,y-2,x-2,y,x,y+2);
                    g.DrawBezier(wing,x,y+2,x+3,y-3,x+5,y-3,x+9,y-4);
                }
            }
            int[][] levels={
                new int[]{164,197,214,244,236,211,232,196,172,150,137,159,162,132,117,92,97},
                new int[]{210,222,245,262,248,240,254,237,234,207,195,210,198,172,164,147,118},
                new int[]{244,262,273,295,294,285,263,271,249,266,279,274,250,237,209,195,189},
                new int[]{276,301,329,342,355,336,331,302,292,310,312,291,305,290,264,236,223},
                new int[]{367,372,398,394,391,380,374,360,337,351,338,320,322,305,315,308,285}};
            int[] colors={0x95b9ca,0x739dad,0x4c8493,0x316579,0x254d65};
            for(int j=0;j<levels.Length;j++)
            {
                Point[] ridge=new Point[17];
                for(int i=0;i<17;++i) ridge[i]=new Point(i*55,levels[j][i]);
                using(var path=new GraphicsPath())
                using(var fill=new SolidBrush(C(colors[j])))
                {
                    path.AddCurve(ridge,.47f);
                    path.AddLine(W,H,0,H); path.CloseFigure();
                    g.FillPath(fill,path);
                }
            }
            foreach (Point p in new Point[]{first,second})
            {
                Folder(g,p.X,p.Y,62);
                string label=p==first?"Sketches":"Photos";
                Label(g,label,p.X+1,p.Y+52,15,0x345068);
                Label(g,label,p.X,p.Y+51,15,0xffffff);
            }
            Box(g,0xe9f1f7,-2,Floor,W+4,H-Floor+4,2);
            g.DrawLine(Pens.White,0,Floor,W,Floor);
            int left=301;
            for(int i=0;i<4;i++)
                Box(g,0x187ae0,left+i%2*14,398+i/2*14,12,12,1);
            using (var outline=new Pen(C(0x364968),2.6f))
            {
                g.DrawEllipse(outline,355,398,18,18);
                g.DrawLine(outline,370,413,380,424);
            }
            Folder(g,420,399,33);
            Box(g,0x3884bd,457,396,32,30,7);
            using(var light=new SolidBrush(C(0xcaf1fc)))
                g.FillPolygon(light,new Point[]{new Point(459,420),new Point(470,406),
                   new Point(475,413),new Point(480,409),new Point(487,420)});
            g.FillEllipse(Brushes.Gold,478,400,6,6);
            Box(g,0x207e83,514,396,26,30,5); Box(g,0xfdfbf4,517,397,22,25,4);
            for(int i=0;i<3;i++)Box(g,0x7ea7b1,521,403+i*6,13,2,2);
            using(var face=Art.Badge(35))g.DrawImageUnscaled(face,564,393);
            Box(g,0x2187dd,574,431,16,3,3);
            using(var pen=new Pen(C(0x344d60),1.8f))
            {
                g.DrawLines(pen,new Point[]{new Point(734,415),new Point(740,409),new Point(746,415)});
                g.DrawArc(pen,760,405,20,20,218,104);g.DrawArc(pen,764,410,12,12,218,104);
            }
            g.FillEllipse(Brushes.DarkSlateGray,768,415,4,4);
            Label(g,"10:24",826,393,14,0x203448); Label(g,"1/1/2027",826,412,13,0x203448);
        }
        static void Cursor(Graphics g,double t)
        {
            if(t<0 || t>2.45) return;
            double u=Math.Min(1,t/.62), v=Math.Max(0,Math.Min(1,(t-1.08)/.48));
            double outwards=Math.Max(0,(t-1.75)/.7);
            var s=g.Save();
            g.TranslateTransform((float)(897-222*u-49*v+275*outwards),
                                 (float)(69+5*u+21*v+54*outwards));
            var p=new Point[]{new Point(0,0),new Point(0,23),new Point(6,17),
                new Point(11,26),new Point(15,24),new Point(10,15),new Point(18,15)};
            using(var pen=new Pen(Color.White,3))g.DrawPolygon(pen,p);
            g.FillPolygon(Brushes.Black,p);
            g.Restore(s);
        }
        static Cat Story(int seed)
        {
            var c=new Cat(area,.88,seed);
            c.Resize(area,.88,102);
            c.SetSteps(new Point[]{first,second});
            c.Explore();
            return c;
        }
        static void Main()
        {
            // Choose a deterministic run with two consecutive jumps and a wash.
            int seed=0;
            for(;seed<1000;seed++)
            {
                Cat trial=Story(seed);
                for(int i=0;i<6*Fps;i++)trial.Tick(1.0/Fps);
                if(trial.Y==second.Y && trial.PoseNow==Pose.Wash) break;
            }
            if(seed==1000)throw new Exception("No matching route");
            var cat=Story(seed);
            Directory.CreateDirectory("build/frames");
            using(var bg=new Bitmap(W,H))
            using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(b))
            {
                using(var gs=Graphics.FromImage(bg))DesktopScene(gs);
                Pose last=Pose.Carry;
                for(int i=0;i<15*Fps;i++)
                {
                    double t=i/(double)Fps;
                    if(i==164)cat.Notice(new Point(672,75));
                    if(i==183)cat.Pet();
                    if(i==218)cat.Rest(true);
                    if(i==290)cat.Explore();
                    cat.Tick(1.0/Fps);
                    if(last!=cat.PoseNow)
                    {
                        last=cat.PoseNow;
                        Console.WriteLine("{0} {1} ({2:0},{3:0})",i,last,cat.X,cat.Y);
                    }
                    g.DrawImageUnscaled(bg,0,0);
                    Art.Draw(g,cat.X,cat.Y,cat.Scale,cat.Face,cat.PoseNow,cat.Clock,cat.Age,cat.Stride,cat.Flight);
                    Cursor(g,t-5.92);
                    b.Save("build/frames/"+i.ToString("0000")+".png",ImageFormat.Png);
                }
            }
        }
    }
}
