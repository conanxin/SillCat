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
        const double Scale=1.56;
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

        static void Caption(Graphics g,int chapter)
        {
            string[] names={"长毛橘猫","英短蓝猫","海豹双色布偶","海豹双色布偶"};
            string[] labels={"01    GINGER LONGHAIR","02    BRITISH BLUE","03    BICOLOR RAGDOLL"};
            string[] notes={"先转头，再换脚，尾巴最后跟上。","听见什么了？耳朵动了动，尾巴还在轻摆。",
                "蜷一会儿，再侧过身，把爪子伸开。","睡醒了，先伸个懒腰。"};
            using(var f=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var h=new Font("Microsoft YaHei UI",38,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var p=new Font("Microsoft YaHei UI",21,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var gold=new SolidBrush(C(0xffdf9e)))
            using(var paper=new SolidBrush(C(0xf3f7ff)))
            using(var shade=new SolidBrush(Color.FromArgb(160,20,32,52)))
            {
                g.DrawString("SILLCAT     0.5      /      "+labels[Math.Min(chapter,2)],f,gold,325,32);
                g.DrawString(names[chapter],h,shade,322,60);
                g.DrawString(names[chapter],h,Brushes.White,322,58);
                g.DrawString(notes[chapter],p,shade,324,118);
                g.DrawString(notes[chapter],p,paper,324,117);
                for (int i=0;i<3;i++)
                    Box(g,i==Math.Min(chapter,2)?0xffdf9e:0x7891ac,328+i*47,166,40,3,3);
            }
        }

        static void Main()
        {
            var cat=new Cat(area,Scale,1);
            cat.Resize(area,Scale,455);
            cat.Playful=false;
            Directory.CreateDirectory("build/frames");
            using(var art=new Longhair())
            using(var bg=new Bitmap(W,H))
            using(var b=new Bitmap(W,H,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(b))
            {
                using(var gs=Graphics.FromImage(bg)) DesktopScene(gs);
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Pose last=Pose.Carry;
                var seen=new System.Collections.Generic.HashSet<Pose>();
                for(int i=0;i<20*Fps;i++)
                {
                    // One cat throughout. Change appearance as in the tray menu.
                    if (i==30 || i==190 || i==384) cat.Perform(Pose.Pivot);
                    if (i==84 || i==142) cat.Perform(Pose.Listen);
                    if (i==94) cat.ChangeCoat(Look.Blue);
                    if (i==214) cat.ChangeCoat(Look.Ragdoll);
                    if (i==236) cat.Perform(Pose.Sprawl);
                    cat.Tick(1.0/Fps);
                    if(last!=cat.PoseNow)
                    {
                        last=cat.PoseNow;
                        seen.Add(last);
                        Console.WriteLine("{0} {1} ({2:0},{3:0})",i,last,cat.X,cat.Y);
                    }
                    g.DrawImageUnscaled(bg,0,0);
                    Caption(g,i>=384?3:(int)cat.Appearance);
                    art.Draw(g,cat.X,cat.Y,cat);
                    b.Save("build/frames/"+i.ToString("0000")+".png",ImageFormat.Png);
                }
                foreach(Pose expected in new[]{Pose.Walk,Pose.Pivot,Pose.Listen,Pose.Rise,Pose.Settle,
                    Pose.Lie,Pose.Uncurl,Pose.Sprawl,Pose.CurlBack,Pose.Stretch})
                    if (!seen.Contains(expected))throw new Exception("Missing action "+expected);
                if (cat.PoseNow!=Pose.Walk || cat.Face!=-1) throw new Exception("Story incomplete");
            }
        }
    }
}
