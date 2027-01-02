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
            c.Explore(); Run(c,8);
            Test(c.PoseNow==Pose.Aim,"look at a higher step before takeoff");
            Run(c,26);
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
            c.Rest(false);
            Test(c.PoseNow==Pose.Stretch,"stretch on waking");
            c.ChangeCoat(false);
            c.Notice(new Point((int)c.X+60,660));
            Test(c.PoseNow==Pose.Paw,"nearby pointer");
            c.ChangeCoat(true);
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

        static void Tricks()
        {
            var c=new Cat(area,1,17);
            Point step=new Point(444,550);
            c.SetSteps(new Point[]{step});
            c.Explore(); Run(c,3);
            Test(c.PoseNow==Pose.Aim,"prepare to climb when already close");
            c.SetSteps(new Point[0]);
            Run(c,15);
            Test(c.Y==area.Bottom && c.PoseNow!=Pose.Aim,"cancel stale aim");
            foreach (Pose action in new Pose[]{Pose.Groom,Pose.Roll,Pose.Stretch})
            {
                c.Resize(area,1,410);
                c.Perform(action);
                Run(c,57);
                Test(c.PoseNow==action,"tray action "+action);
                if (action==Pose.Roll)
                {
                    Run(c,160);
                    Test(c.PoseNow==Pose.Nap,"settle after rolling");
                }
            }
            c.Carry(310,364);
            c.Release();
            c.ChangeCoat(false);
            Test(c.PoseNow==Pose.Leap && !c.LongCoat,"appearance switch preserves flight");
            Run(c,48);
            Test(c.Y==area.Bottom,"land after switching appearance");
            c.Perform(Pose.Roll);
            Test(c.PoseNow!=Pose.Roll,"classic behavior does not enter longhair gestures");
            c.ChangeCoat(true);
            c.SetSteps(new Point[]{step});
            c.Carry(445,556); c.Release(); Run(c,33);
            c.Perform(Pose.Groom); Run(c,35);
            c.SetSteps(new Point[0]); Run(c,32);
            Test(c.Y==area.Bottom,"remove perch during grooming");
        }

        static void NarrowLedges()
        {
            foreach (Pose action in new[]{Pose.Roll,Pose.Stretch})
            {
                var c=new Cat(area,1,1);
                c.SetSteps(new Point[]{new Point(430,500),new Point(548,356)});
                c.Carry(433,503); c.Release(); Run(c,33); c.Rest(true); Run(c,45);
                Test(c.Perched && c.PoseNow==Pose.Nap,"nap on the lower icon");
                c.Perform(action);
                Test(c.PoseNow==Pose.Wake,"wake on narrow icon before "+action);
                bool seen=false;
                for(int i=0;i<215;i++)
                {
                    c.Tick(1.0/60);
                    if(c.PoseNow==action)
                    {
                        seen=true;
                        if(c.Perched || c.Y!=area.Bottom)throw new Exception("action above floor");
                    }
                }
                Test(seen,"return to ground before "+action);
            }
            var a=new Cat(area,1,5);
            Point p=new Point(453,543);
            a.SetSteps(new Point[]{p,new Point(520,365)});
            a.Carry(452,545); a.Release();Run(a,33); a.Explore();
            a.SetSteps(new Point[]{p});
            Test(a.Perched && a.Y==p.Y && a.PoseNow==Pose.Watch,"cancel invalid goal, keep valid perch");
        }

        static void LonghairArtwork()
        {
            int n=0;
            bool boundary=true,contact=true,nonempty=true;
            using (var art=new Longhair())
            using (var image=new Bitmap(Longhair.Width,Longhair.Height))
            using (var g=Graphics.FromImage(image))
            {
                foreach(Pose pose in Enum.GetValues(typeof(Pose)))
                {
                    if(pose==Pose.Rise || pose==Pose.Wake) continue; // reverse Settle or Lie
                    int variants=(pose==Pose.Aim || pose==Pose.Gather || pose==Pose.Land) ? 2 : 1;
                    for (int v=0;v<variants;v++)
                    for(int i=0;i<Longhair.Count(pose);i++)
                    {
                        g.Clear(Color.Transparent);
                        art.DrawFrame(g,Longhair.Pivot,Longhair.Floor,1,1,pose,i,v==1);
                        int filled=0;
                        for(int y=4;y<image.Height;y+=8)
                            for(int x=4;x<image.Width;x+=8)
                                if(image.GetPixel(x,y).A>90) filled++;
                        nonempty &= filled>35;
                        bool grounded=false;
                        for(int x=0;x<image.Width;x++)
                        {
                            if(image.GetPixel(x,Longhair.Floor-1).A>=90)grounded=true;
                            if(image.GetPixel(x,Longhair.Floor+1).A>0)boundary=false;
                        }
                        if(pose==Pose.Walk)contact &= grounded;
                        n++;
                    }
                }
                Test(nonempty && n==302,"decode and draw every longhair frame");
                Test(contact,"walk keeps paws on the baseline");
                Test(boundary,"no fur below the contact plane");
                g.Clear(Color.Transparent);
                art.DrawFrame(g,134,160,1,-1,Pose.Walk,1);
                Test(image.GetPixel(56,55).A>100 && image.GetPixel(250,55).A<100,
                     "left-facing mirror keeps the same anchor");
            }
        }

        static void Artwork()
        {
            bool opaque=false, clear=true, floor=true;
            using (var b=new Bitmap(Art.Width,Art.Height))
            using (var g=Graphics.FromImage(b))
            {
                foreach (Pose pose in Enum.GetValues(typeof(Pose)))
                if ((int)pose<10) for (int i=0;i<40;++i)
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
                Tricks();
                NarrowLedges();
                Artwork();
                LonghairArtwork();
                if (Array.IndexOf(args,"--shell")>=0) Shell();
                Console.WriteLine(passes+" checks passed");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
