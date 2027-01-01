using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;

namespace SillCat
{
    class Checks
    {
        static int passes;
        static readonly Rectangle area=new Rectangle(0,0,1280,720);
        static void Test(bool ok, string label)
        {
            if (!ok) throw new Exception(label);
            ++passes;
            Console.WriteLine("PASS " + label);
        }
        static void Run(Cat cat, int frames)
        {
            for (int i=0;i<frames;++i) cat.Tick(1.0/60);
        }
        static void Behavior()
        {
            var c=new Cat(area,1,101);
            c.SetSteps(new Point[]{new Point(70,30),new Point(-10,590),new Point(300,715),new Point(36,600)});
            Test(c.Steps.Length==1,"reject offscreen / low / no headroom, keep first icon column");
            c.Explore();
            bool jumped=false, arrived=false;
            for (int i=0;i<450;++i)
            {
                c.Tick(1.0/60);
                if (c.PoseNow==Pose.Leap) jumped=true;
                if (c.Y==600 && c.PoseNow==Pose.Land) { arrived=true; break; }
            }
            Test(jumped && arrived && c.X==36 && c.Face==1,"approach, jump and face inwards at the edge");
            c.SetSteps(new Point[0]);
            Test(c.PoseNow==Pose.Leap,"lose perch when icon moves");
            Run(c,40);
            Test(c.Y==area.Bottom,"return to work-area baseline");
            c.SetSteps(new Point[]{new Point(455,530),new Point(545,394),new Point(600,190)});
            c.Carry(460,535); c.Release(); Run(c,32);
            Test(c.PoseNow==Pose.Land && c.X==455 && c.Y==530,"snap to a nearby perch on drop");
            c.Explore(); Run(c,15);
            Test(c.PoseNow==Pose.Leap,"use the next step");
            c.SetSteps(new Point[0]); Run(c,48);
            Test(c.Y==area.Bottom,"destination removed during flight");
            c.Carry(400,500); c.Release(); Run(c,40);
            Test(c.Y==area.Bottom,"empty desktop drag and drop");
            c.Rest(true); Run(c,6000);
            Test(c.Quiet && c.PoseNow==Pose.Nap,"forced nap survives timeout");
            c.Pet(); Test(c.PoseNow==Pose.Love,"pet reaction");
            Run(c,120);
            Test(c.PoseNow==Pose.Nap,"return to nap");
            c.Rest(false); c.Notice(new Point((int)c.X+60,660));
            Test(c.PoseNow==Pose.Paw,"nearby pointer");
            var neg=new Rectangle(-1600,-120,1600,1010);
            c.Resize(neg,1.5,-450);
            Test(c.Y==890 && c.Steps.Length==0 && c.X<0,"secondary monitor, negative origin, 150 percent");
            c.SetSteps(new Point[]{new Point(-400,660),new Point(-610,420),new Point(-670,170)});
            bool valid=true;
            for(int i=0;i<36000;++i)
            {
                if (i%451==0) c.Explore();
                c.Tick(.033);
                if (!(c.X>=neg.Left && c.X<neg.Right && c.Y>=neg.Top && c.Y<=neg.Bottom+.001))
                    valid=false;
            }
            Test(valid,"36000 simulation steps stay in bounds");
        }

        static void Artwork()
        {
            bool opaque=false, clear=true, floor=true;
            using (var b=new Bitmap(Art.Width,Art.Height))
            using (var g=Graphics.FromImage(b))
            {
                foreach (Pose pose in Enum.GetValues(typeof(Pose)))
                for (int i=0;i<40;++i)
                {
                    g.Clear(Color.Transparent);
                    double phase=i/40.0;
                    Art.Draw(g,132,146,1,1,pose,i*.17,phase,phase,phase);
                    if (b.GetPixel(135,108).A>0) opaque=true;
                    if (b.GetPixel(0,0).A!=0) clear=false;
                    if (pose==Pose.Walk)
                    {
                        bool hit=false;
                        for (int x=0;x<b.Width;++x)
                            if (b.GetPixel(x,145).A>90) hit=true;
                        if(!hit) floor=false;
                    }
                }
            }
            Test(opaque && clear,"render all 10 poses with per-pixel alpha");
            Test(floor,"paw contact across 40 walk phases");
        }

        static void Shell()
        {
            bool found=false;
            var worker=new Thread(new ThreadStart(delegate
            {
                var pts=Desktop.ReadSteps();
                Console.WriteLine("Desktop rectangles (count only): " + pts.Length);
                found=Desktop.ListWindow()!=IntPtr.Zero;
            }));
            worker.IsBackground=true;
            worker.Start();
            Test(worker.Join(12000),"desktop geometry worker completed");
            Console.WriteLine(found ? "Explorer desktop present" : "No visible desktop list, using floor only");
            Application.EnableVisualStyles();
            using (var form=new PetWindow())
            using (var layer=new Layer(.72))
            {
                var h=form.Handle;
                var cat=new Cat(area,.72,1);
                Windows.Place(h,false);
                Windows.ClickThrough(h,true);
                Test(Windows.Passes(h),"enable click-through");
                Windows.ClickThrough(h,false);
                Test(!Windows.Passes(h),"disable click-through");
                var method=typeof(PetWindow).GetMethod("MakeMenu",BindingFlags.NonPublic|BindingFlags.Instance);
                method.Invoke(form,null); method.Invoke(form,null);
                Test(!form.Visible,"rebuild tray menu twice without showing UI");
                for(int i=0;i<90;i++) { cat.Tick(.033); layer.Present(h,cat); }
                Test(!form.Visible,"90 hidden UpdateLayeredWindow frames");
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Behavior();
                Artwork();
                if (Array.IndexOf(args,"--shell")>=0) Shell();
                Console.WriteLine(passes+" checks passed");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
