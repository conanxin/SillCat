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
        const double Scale=1.015;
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
            using(var sky=new LinearGradientBrush(area,C(0xffdeb0),C(0xfba580),90))
            {
                sky.InterpolationColors=new ColorBlend {
                    Colors=new[]{C(0xc5e6f4),C(0xfff0d7),C(0xffdeb6),C(0xe2caac)},
                    Positions=new float[]{0,.32f,.58f,1}};
                g.FillRectangle(sky,area);
            }
            for(int i=38;i>0;i--)
                using(var halo=new SolidBrush(Color.FromArgb(4,255,254,207)))
                    g.FillEllipse(halo,112-i*2,68-i*2,96+i*4,96+i*4);
            using(var sun=new SolidBrush(C(0xffffe8)))g.FillEllipse(sun,112,68,96,96);
            using(var mist=new Pen(Color.FromArgb(122,255,239,212),4))
            {
                mist.StartCap=mist.EndCap=LineCap.Round;
                g.DrawLine(mist,24,147,158,147);g.DrawLine(mist,52,155,121,155);
                g.DrawLine(mist,182,132,250,132);g.DrawLine(mist,196,139,283,139);
            }
            using(var wing=new Pen(C(0x735456),2))
            {
                wing.StartCap=wing.EndCap=LineCap.Round;
                int[] x={704,750,781},y={90,61,81};
                for(int i=0;i<3;i++)
                {
                    int span=14-i*3;
                    g.DrawBezier(wing,x[i]-span,y[i]-4,x[i]-6,y[i]-4,x[i]-2,y[i]-1,x[i],y[i]+3);
                    g.DrawBezier(wing,x[i],y[i]+3,x[i]+4,y[i]-3,x[i]+7,y[i]-5,x[i]+span,y[i]-6);
                }
            }
            int[][] levels={
                new int[]{164,197,214,244,236,211,232,196,172,150,137,159,162,132,117,92,97},
                new int[]{210,222,245,262,248,240,254,237,234,207,195,210,198,172,164,147,118},
                new int[]{244,262,273,295,294,285,263,271,249,266,279,274,250,237,209,195,189},
                new int[]{276,301,329,342,355,336,331,302,292,310,312,291,305,290,264,236,223},
                new int[]{367,372,398,394,391,380,374,360,337,351,338,320,322,305,315,308,285}};
            int[] colors={0xe3b999,0xc29586,0x866f79,0x45586b,0x19394c};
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
            Label(g,"10:32",856,393,14,0x203448);
            Label(g,"1/2/2027",856,412,13,0x203448);
        }

        static void Caption(Graphics g,int chapter)
        {
            string[] names={"踩着晨光散步","耳朵先听见了","凑近闻一闻","身后有动静","谁先跑到那边"};
            string[] labels={"FOOTFALL","ATTENTION","SNIFF","GLANCE","TROT"};
            string[] notes={"肩胛一起一落，尾巴慢慢摆。","慢慢移动指针，看两只耳朵先后转动。","把指针轻轻移到鼻尖前方。","附近的图标换了位置，回头看看。","跑起来时，两条尾巴都扬了起来。"};
            using(var f=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var h=new Font("Microsoft YaHei UI",38,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var p=new Font("Microsoft YaHei UI",20,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var amber=new SolidBrush(C(0x13657c)))
            using(var ink=new SolidBrush(C(0x132e41)))
            using(var muted=new SolidBrush(C(0x334b5d)))
            {
                g.DrawString("SILLCAT     0.8       /       0"+(chapter+1)+"    "+labels[chapter],f,amber,321,19);
                g.DrawString(names[chapter],h,ink,318,45);
                g.DrawString(notes[chapter],p,muted,320,101);
                for(int i=0;i<5;i++) Box(g,i==chapter?0x21657d:0xabbcbb,323+35*i,138,28,3,3);
            }
        }
        static void Cursor(Graphics g,Point pos)
        {
            var save=g.Save();
            g.TranslateTransform(pos.X,pos.Y);
            var path=new[]{new Point(0,0),new Point(3,28),new Point(10,20),new Point(17,32),
                new Point(22,29),new Point(15,17),new Point(27,16)};
            g.FillPolygon(Brushes.Black,path);
            using(var edge=new Pen(Color.White,2.1f)) g.DrawPolygon(edge,path);
            g.Restore(save);
        }
        static void Main()
        {
            var cat=new Cat(area,1.42,42);
            cat.Resize(area,1.42,740); cat.Pin();
            cat.Resize(area,1.42,230); cat.ReturnHome();
            var other=new Cat(area,Scale,103);
            Cat.Pair pair=null;
            Point old=new Point(83,300),fresh=new Point(215,349);
            Directory.CreateDirectory("build/frames");
            using(var art=new Longhair())
            using(var second=new Longhair())
            using(var bg=new Bitmap(W,H))
            using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(b))
            {
                using(var gs=Graphics.FromImage(bg)) DesktopScene(gs);
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var seen=new System.Collections.Generic.HashSet<Pose>();
                bool ears=false,raised=false;
                for(int i=0;i<25*Fps;i++)
                {
                    bool showPointer=false;
                    Point cursor=Point.Empty;
                    if(i==115)
                    {
                        cat=new Cat(area,2.04,74);
                        cat.ChangeCoat(Look.Ragdoll);
                        cat.Resize(area,2.04,443);
                    }
                    if(i>=115 && i<240)
                    {
                        double t=(i-115)*.069;
                        cursor=new Point((int)(473+310*Math.Cos(t)),(int)(151+18*Math.Sin(t*1.45)));
                        cat.Pointer(cursor,180,true);
                        showPointer=true;
                    }
                    if(i==240)
                    {
                        cat=new Cat(area,1.91,81);
                        cat.ChangeCoat(Look.Blue);
                        cat.Resize(area,1.91,298);
                    }
                    if(i>=256 && i<311)
                    {
                        cursor=new Point((int)(699-1.6*Math.Min(27,i-256)),(int)(283-13*Math.Sin(.062*(i-256))));
                        cat.Pointer(cursor,50,true);
                        showPointer=true;
                    }
                    if(i==340)
                    {
                        cat=new Cat(area,1.66,67);
                        cat.Resize(area,1.66,415);
                        cat.SetSteps(new[]{old},true);
                    }
                    if(i==360) cat.SetSteps(new[]{fresh},true);
                    if(i==455)
                    {
                        cat=new Cat(area,Scale,42);
                        cat.Resize(area,Scale,170);
                        other.Resize(area,Scale,170+286*Scale);
                        other.ChangeCoat(Look.Ragdoll);
                        cat.Playful=other.Playful=false;
                        pair=new Cat.Pair(cat,other);
                        if (!pair.Chase()) throw new Exception("Cannot start race");
                    }
                    if(pair!=null) pair.Tick(1.0/Fps);
                    else cat.Tick(1.0/Fps);
                    if (seen.Add(cat.PoseNow))
                        Console.WriteLine("{0} {1} ({2:0},{3:0})",i,cat.PoseNow,cat.X,cat.Y);
                    ears |= cat.PoseNow==Pose.Gaze && cat.EarFrame(true)!=cat.EarFrame(false);
                    raised |= cat.PoseNow==Pose.Trot && cat.TrailFrame>=27;
                    g.DrawImageUnscaled(bg,0,0);
                    Caption(g,i<115?0:i<240?1:i<340?2:i<455?3:4);
                    if (i>=340 && i<455)
                    {
                        double k=Cat.Limit((i-344)/16.0,0,1);
                        k=k*k*(3-2*k);
                        int x=(int)(old.X+(fresh.X-old.X)*k),y=(int)(old.Y+(fresh.Y-old.Y)*k);
                        Folder(g,x,y,73);
                        cursor=new Point(x+11,y+32);
                        showPointer=i<362;
                    }
                    art.Draw(g,cat.X,cat.Y,cat);
                    if (pair!=null) second.Draw(g,other.X,other.Y,other);
                    if (showPointer) Cursor(g,cursor);
                    b.Save("build/frames/"+i.ToString("0000")+".png",ImageFormat.Png);
                }
                foreach(Pose expected in new[]{Pose.Walk,Pose.Gaze,Pose.Sniff,Pose.Glance,Pose.Trot,Pose.Pivot})
                    if (!seen.Contains(expected)) throw new Exception("Missing action "+expected);
                if (!ears || !raised || pair.Active) throw new Exception("Story incomplete");
            }
        }
    }
}
