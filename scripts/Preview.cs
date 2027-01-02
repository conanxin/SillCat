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
        static void DesktopScene(Graphics g,int chapter)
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
            Label(g,chapter==2?"23:10":"20:24",826,393,14,0x203448);
            Label(g,chapter==0?"1/2/2027":"1/5/2027",826,412,13,0x203448);
        }
        static void Caption(Graphics g,int i)
        {
            string eyebrow=i<140?"DAY  01     /     20:24":i<303?"DAY  04     /     20:24":"DAY  04     /     23:10";
            string title=i<71?"第一次见面":i<140?"它喜欢睡在这儿":i<216?"多摸几次，它不躲了":
                i<303?"慢慢靠近，眨眨眼":"该回窝了";
            string text=i<71?"指针一晃，它缩了缩脖子。":i<140?"睡熟了，就记住这个位置。":
                i<216?"同样的速度，这次换它伸爪。":i<303?"它也会慢慢闭上眼睛。":"沿着台阶，回到老地方。";
            using(var f=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var h=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var p=new Font("Microsoft YaHei UI",15,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var gold=new SolidBrush(C(0xffdfa0)))
            using(var paper=new SolidBrush(C(0xf3f7ff)))
            using(var shadow=new SolidBrush(Color.FromArgb(130,15,30,60)))
            {
                g.DrawString(eyebrow,f,shadow,35,183);
                g.DrawString(eyebrow,f,gold,35,182);
                g.DrawString(title,h,shadow,33,209);
                g.DrawString(title,h,Brushes.White,33,208);
                g.DrawString(text,p,shadow,35,247);
                g.DrawString(text,p,paper,35,246);
            }
        }

        static Point Pointer(int i)
        {
            int n=i<140?i:i-140;
            if (n>=5 && n<=57)
            {
                double x=697+Math.Max(0,18-n)*(.88*510/Fps);
                x-=Math.Min(1,Math.Max(0,(n-25)/12.0))*70;
                x+=Math.Max(0,n-43)*20;
                return new Point((int)Math.Round(x),n<25?70:70+Math.Min(5,n-25));
            }
            if (i>=242 && i<304)
            {
                int x=700+(int)Math.Round((265-i)*(.88*90/Fps));
                if (i>275) x=668+Math.Max(0,i-284)*14;
                return new Point(x,77);
            }
            return new Point(910,40);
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
        static Cat Story(Habits memory,bool onLedge)
        {
            var c=new Cat(area,.88,37);
            c.Personality=Temper.Shy;
            c.Hour=onLedge?20:23;
            c.Memory=Habits.Decode(memory.Encode());
            c.Resize(area,.88,140);
            c.SetSteps(new Point[]{first,second});
            if (onLedge)
            {
                c.Carry(second.X,second.Y); c.Release();
                while(c.PoseNow==Pose.Leap) c.Tick(1.0/Fps);
                c.Rest(false);
            }
            else c.ReturnHome();
            return c;
        }
        static void Main()
        {
            var cat=Story(new Habits(),true);
            Directory.CreateDirectory("build/frames");
            using(var art=new Longhair())
            using(var bg=new Bitmap(W,H))
            using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(b))
            {
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Pose last=Pose.Carry;
                var seen=new System.Collections.Generic.HashSet<Pose>();
                for(int i=0;i<21*Fps;i++)
                {
                    if (i==0 || i==140 || i==303)
                        using(var gs=Graphics.FromImage(bg)) DesktopScene(gs,i==0?0:i==140?1:2);
                    if (i==140)
                    {
                        // Compress a long nap and the two intervening visits.
                        for(int j=0;j<8*Fps;j++) cat.Tick(1.0/Fps);
                        if (cat.Bed==null || cat.Bed.In(area)!=second) throw new Exception("Missing memory");
                        for(int visit=0;visit<2;visit++)
                        {
                            cat=Story(cat.Memory,true);
                            cat.Pet();
                        }
                        cat=Story(cat.Memory,true);
                    }
                    Point cursor=Pointer(i);
                    if(i==18 || i==158 || i==265)
                    {
                        double speed=(Pointer(i-1).X-cursor.X)*Fps/cat.Scale;
                        cat.Notice(cursor,speed);
                    }
                    if(i==37 || i==177)cat.Pet();
                    if(i==72)cat.RequestRest(true);
                    if(i==211)cat.Perform(Pose.Groom);
                    if(i==255)cat.Rest(false);
                    if(i==303)cat=Story(cat.Memory,false);
                    cat.Tick(1.0/Fps);
                    if(last!=cat.PoseNow)
                    {
                        last=cat.PoseNow;
                        seen.Add(last);
                        Console.WriteLine("{0} {1} ({2:0},{3:0})",i,last,cat.X,cat.Y);
                    }
                    g.DrawImageUnscaled(bg,0,0);
                    Caption(g,i);
                    art.Draw(g,cat.X,cat.Y,cat);
                    Cursor(g,cursor);
                    b.Save("build/frames/"+i.ToString("0000")+".png",ImageFormat.Png);
                }
                foreach(Pose expected in new Pose[]{Pose.Flinch,Pose.Blink,Pose.Aim,Pose.Paw,Pose.Love,
                    Pose.Groom,Pose.Nap,Pose.Leap,Pose.Land})
                    if (!seen.Contains(expected))throw new Exception("Missing action "+expected);
                if (cat.PoseNow!=Pose.Nap || cat.Y!=second.Y || cat.X!=second.X)
                    throw new Exception("Did not return to the learned spot");
            }
        }
    }
}
