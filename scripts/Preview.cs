// Renders a synthetic desktop using the application physics and the production renderer.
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
        const int W=960,H=540,Floor=482,Fps=25;
        const double Scale=.86;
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
            using(var sky=new LinearGradientBrush(area,C(0x17294c),C(0xc9cbd8),90))
                g.FillRectangle(sky,area);
            var stars=new Random(38);
            for(int i=0;i<93;i++)
            {
                float x=stars.Next(W), y=stars.Next(170), r=i%9==0?1.85f:1.05f;
                using(var dot=new SolidBrush(Color.FromArgb(stars.Next(70,210),250,247,225)))
                    g.FillEllipse(dot,x,y,r,r);
            }
            for(int i=30;i>0;i--)
                using(var halo=new SolidBrush(Color.FromArgb(3,255,231,176)))
                    g.FillEllipse(halo,111-i*2,60-i*2,82+i*4,82+i*4);
            using(var moon=new SolidBrush(C(0xffebc0)))g.FillEllipse(moon,111,60,82,82);
            using(var mist=new Pen(Color.FromArgb(53,218,227,236),3))
            {
                mist.StartCap=mist.EndCap=LineCap.Round;
                g.DrawLine(mist,28,135,169,135);g.DrawLine(mist,52,143,125,143);
                g.DrawLine(mist,168,152,253,152);g.DrawLine(mist,182,158,308,158);
            }
            int[][] levels={
                new int[]{164,197,214,244,236,211,232,196,172,150,137,159,162,132,117,92,97},
                new int[]{210,222,245,262,248,240,254,237,234,207,195,210,198,172,164,147,118},
                new int[]{244,262,273,295,294,285,263,271,249,266,279,274,250,237,209,195,189},
                new int[]{276,301,329,342,355,336,331,302,292,310,312,291,305,290,264,236,223},
                new int[]{367,372,398,394,391,380,374,360,337,351,338,320,322,305,315,308,285}};
            int[] colors={0x49668c,0x365174,0x2c4668,0x193956,0x112942};
            for(int j=0;j<levels.Length;j++)
            {
                Point[] ridge=new Point[17];
                for(int i=0;i<17;++i) ridge[i]=new Point(i*60,levels[j][i]+j*21);
                using(var path=new GraphicsPath())
                using(var fill=new SolidBrush(C(colors[j])))
                {
                    path.AddCurve(ridge,.47f);
                    path.AddLine(W,H,0,H); path.CloseFigure();
                    g.FillPath(fill,path);
                }
            }
            Box(g,0xe9f1f7,-2,Floor,W+4,H-Floor+4,2);
            g.DrawLine(Pens.White,0,Floor,W,Floor);
            g.TranslateTransform(40,100);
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
            Label(g,"20:24",856,393,14,0x203448);
            Label(g,"1/2/2027",856,412,13,0x203448);
        }

        static void Silhouette(Graphics g,int color,int level,params int[] heights)
        {
            var points=new Point[heights.Length+2];
            points[0]=new Point(0,level);
            for(int i=0;i<heights.Length;i++)
                points[i+1]=new Point(i*365/(heights.Length-1),heights[i]);
            points[points.Length-1]=new Point(365,level);
            using(var b=new SolidBrush(C(color)))g.FillPolygon(b,points);
        }

        static void Picture(Graphics g)
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Box(g,0xf0f3f5,0,0,365,295,16);
            Box(g,0x475b73,13,11,16,14,4);
            g.FillEllipse(Brushes.Gold,22,13,4,4);
            Label(g,"Sunset.png",78,8,13,0x293c50);
            using(var line=new Pen(C(0x394959),1.15f))
            {
                g.DrawLine(line,260,17,270,17);
                g.DrawRectangle(line,300,12,10,10);
                g.DrawLine(line,340,12,350,22);g.DrawLine(line,340,22,350,12);
            }
            var clip=g.Save();
            var canvas=new Rectangle(5,35,355,255);
            g.SetClip(canvas);
            using(var sky=new LinearGradientBrush(canvas,C(0xb16a74),C(0xffdfa0),90))
            {
                sky.InterpolationColors=new ColorBlend {
                    Colors=new[]{C(0x685a89),C(0xe18379),C(0xffca8b),C(0xfee2ad)},
                    Positions=new[]{0f,.38f,.67f,1f}};
                g.FillRectangle(sky,canvas);
            }
            using(var sun=new SolidBrush(C(0xffebad)))g.FillEllipse(sun,211,103,55,55);
            Silhouette(g,0xce746d,208,136,125,121,143,149,166,148,144,161,160,140,110,119);
            Silhouette(g,0x935266,213,149,145,153,165,169,180,171,165,180,166,146,133,110);
            Silhouette(g,0x624362,212,173,157,179,187,194,181,175,186,190,182,161,168,155);
            using(var sea=new LinearGradientBrush(new Rectangle(0,200,365,94),C(0xffc085),C(0xa74c67),90))
                g.FillRectangle(sea,0,200,365,94);
            var random=new Random(89);
            using(var sun=new Pen(C(0xffdf9e),1.6f))
                for(int i=0;i<45;i++)
                {
                    int y=200+random.Next(90),x=238+random.Next(-23,24);
                    g.DrawLine(sun,x-random.Next(1,21),y,x+random.Next(1,16),y);
                }
            Silhouette(g,0x433556,214,107,146,170,193,203,205,206,204,204,203,201,187,177);
            Silhouette(g,0x262742,294,225,232,238,251,264,275,272,279,252,251,236,229,213);
            using(var bird=new Pen(C(0x423553),1.5f))
                for(int i=0;i<3;i++)
                {
                    int x=115+21*i,y=94-(i==1?12:i);
                    g.DrawBezier(bird,x-8,y-3,x-3,y-4,x,y+1,x,y+1);
                    g.DrawBezier(bird,x,y+1,x+1,y-2,x+5,y-4,x+8,y-3);
                }
            g.Restore(clip);
        }

        static void Caption(Graphics g,int chapter)
        {
            string[] titles={"窗沿散步","跟着窗子走","追上你的鼠标","扑一只萤火虫","玩累了"};
            string[] notes={"先跳起来，再攀上窗沿。","挪动窗口，脚下的路也会变。","在桌面上晃一晃指针。","压低身子，瞄准，再扑！","就在这里睡一会儿。"};
            using(var f=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var h=new Font("Microsoft YaHei UI",26,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var p=new Font("Microsoft YaHei UI",15,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var gold=new SolidBrush(C(0xffdb93)))
            using(var paper=new SolidBrush(C(0xf3f7ff)))
            using(var shade=new SolidBrush(Color.FromArgb(160,20,32,52)))
            {
                g.DrawString("SILLCAT     /     0.4",f,shade,33,213);
                g.DrawString("SILLCAT     /     0.4",f,gold,33,212);
                g.DrawString(titles[chapter],h,shade,31,240);
                g.DrawString(titles[chapter],h,Brushes.White,31,239);
                g.DrawString(notes[chapter],p,shade,33,284);
                g.DrawString(notes[chapter],p,paper,33,283);
            }
        }

        static void Cursor(Graphics g,Point pos)
        {
            var s=g.Save();
            g.TranslateTransform(pos.X,pos.Y);
            var p=new Point[]{new Point(0,0),new Point(0,23),new Point(6,17),
                new Point(11,26),new Point(15,24),new Point(10,15),new Point(18,15)};
            using(var pen=new Pen(Color.White,3))g.DrawPolygon(pen,p);
            g.FillPolygon(Brushes.Black,p);
            g.Restore(s);
        }
        static Rectangle Panel(int i)
        {
            double u=Cat.Limit((i-102)/39.0,0,1);
            double f=u*u*(3-2*u);
            return new Rectangle(390+(int)Math.Round(32*f),150+(int)Math.Round(17*f),365,295);
        }
        static void Main()
        {
            var cat=new Cat(area,Scale,1);
            cat.Resize(area,Scale,122);
            cat.SetWindow(new IntPtr(101),Panel(0));
            cat.VisitWindow();
            Directory.CreateDirectory("build/frames");
            using(var art=new Longhair())
            using(var bg=new Bitmap(W,H))
            using(var photo=new Bitmap(365,295))
            using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(b))
            {
                using(var gs=Graphics.FromImage(bg)) DesktopScene(gs);
                using(var gs=Graphics.FromImage(photo)) Picture(gs);
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Pose last=Pose.Carry;
                var seen=new System.Collections.Generic.HashSet<Pose>();
                int exit=-1, chase=-1, caught=-1, toy=-1, touch=-1;
                Point cursor=Point.Empty;
                for(int i=0;i<20*Fps;i++)
                {
                    Rectangle r=Panel(i);
                    if (exit<0 && !cat.Visiting)
                    {
                        exit=i;
                        cat.SetWindow(IntPtr.Zero,Rectangle.Empty);
                    }
                    if (exit<0) cat.SetWindow(new IntPtr(101),r);
                    if (exit>=0 && chase<0 && cat.PoseNow==Pose.Land && cat.Y==Floor)
                    {
                        chase=i;
                        cat.Rest(false);
                    }
                    if (chase>=0 && caught<0)
                    {
                        int n=i-chase;
                        cursor=new Point(775-n*7,Floor-75);
                        if (n>=6) cat.Pointer(cursor,7*Fps/Scale,true);
                        if (cat.PoseNow==Pose.Paw) caught=i;
                    }
                    if (caught>=0)
                    {
                        int n=i-caught;
                        if(n==20) cat.Pet();
                        if(n==53) cat.Perform(Pose.Groom);
                        if(n==98) { cat.Firefly(); toy=i; }
                        if(n>20) cursor.Offset(-10,-13);
                    }
                    if (toy>=0 && touch<0 && cat.PoseNow==Pose.Paw) touch=i;
                    if (touch>=0 && i==touch+21) cat.RequestRest(true);
                    cat.Tick(1.0/Fps);
                    if(last!=cat.PoseNow)
                    {
                        last=cat.PoseNow;
                        seen.Add(last);
                        Console.WriteLine("{0} {1} ({2:0},{3:0})",i,last,cat.X,cat.Y);
                    }
                    g.DrawImageUnscaled(bg,0,0);
                    int chapter=touch>=0 && i>touch+20 ? 4 : toy>=0 ? 3 : chase>=0 ? 2 : i>=96 ? 1 : 0;
                    Caption(g,chapter);
                    art.Draw(g,cat.X,cat.Y,cat);
                    if(exit<0) g.DrawImageUnscaled(photo,r.X,r.Y);
                    else if(i-exit<12)
                    {
                        float f=(i-exit)/12f;
                        g.DrawImage(photo,r.X+(500-r.X)*f,r.Y+(510-r.Y)*f,365*(1-f),295*(1-f));
                    }
                    if (chase>=0 && toy<0) Cursor(g,cursor);
                    b.Save("build/frames/"+i.ToString("0000")+".png",ImageFormat.Png);
                }
                foreach(Pose expected in new Pose[]{Pose.Walk,Pose.Climb,Pose.Bow,Pose.Paw,Pose.Love,
                    Pose.Trot,Pose.Wiggle,Pose.Nap,Pose.Leap,Pose.Land,Pose.Groom})
                    if (!seen.Contains(expected))throw new Exception("Missing action "+expected);
                if (cat.PoseNow!=Pose.Nap || touch<0) throw new Exception("Story incomplete");
            }
        }
    }
}
