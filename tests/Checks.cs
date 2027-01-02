using System;
using System.Drawing;
using System.IO;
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

        static Cat Nest(Habits memory,params Point[] steps)
        {
            var c=new Cat(area,1,21);
            c.Memory=memory;
            c.Resize(area,1,150);
            c.SetSteps(steps);
            c.ReturnHome();
            return c;
        }

        static bool Until(Cat c,Pose pose,int frames=1200)
        {
            for (int i=0;i<frames && c.PoseNow!=pose;i++) c.Tick(1.0/60);
            return c.PoseNow==pose;
        }

        static void Homes()
        {
            Point low=new Point(440,574), middle=new Point(580,398), top=new Point(717,226);
            var c=new Cat(area,1,9);
            c.SetSteps(new Point[]{low,middle,top});
            c.Carry(top.X,top.Y); c.Release();
            c.Pin();
            Test(c.Bed==null,"never pin during flight");
            Until(c,Pose.Land);
            c.RequestRest(true); Until(c,Pose.Nap); Run(c,470);
            Test(c.Bed==null,"brief naps leave no location");
            Run(c,3500);
            Test(c.Bed!=null && c.Bed.Ledge && c.Bed.Score==1 && c.Bed.In(area)==top,
                 "one vote per sustained nap, even during forced rest");
            var learned=Habits.Decode(c.Memory.Encode());
            c=Nest(learned,top,middle,low,new Point(180,561));
            bool foundLow=false,foundMiddle=false;
            for (int i=0;i<1200 && c.PoseNow!=Pose.Nap;i++)
            {
                c.Tick(1.0/60);
                if (c.Perched && c.Y==low.Y) foundLow=true;
                if (c.Perched && c.Y==middle.Y) foundMiddle=true;
            }
            Test(foundLow && foundMiddle && c.X==top.X && c.Y==top.Y && c.PoseNow==Pose.Nap &&
                 !c.Quiet && !c.Returning,"reloaded memory guides three real jumps past a dead end");
            c.Pin();
            Test(c.Bed.Pinned,"manual choice takes precedence");
            var moved=new Point(729,221);
            c=Nest(learned,low,middle,moved);
            Test(Until(c,Pose.Nap) && c.X==moved.X && c.Y==moved.Y,"resolve a nearby moved icon");
            c=Nest(learned,top,middle,low);
            Until(c,Pose.Aim);
            var other=new Point(472,560);
            c.SetSteps(new Point[]{other,middle,top});
            Test(Until(c,Pose.Land) && c.X==other.X && Until(c,Pose.Nap) && c.Y==top.Y,
                 "replan on losing the first step during aim");
            c=Nest(learned,top,middle,low);
            Until(c,Pose.Leap);
            string before=string.Join("|",learned.Encode());
            c.SetSteps(new Point[]{top});
            Test(Until(c,Pose.Nap) && !c.Perched && c.X==top.X && c.Y==area.Bottom,
                 "missing lower steps during flight lead to floor below home");
            Run(c,500);
            Test(string.Join("|",learned.Encode())==before,"temporary fallback cannot train away the real spot");
            c=Nest(learned);
            Test(Until(c,Pose.Nap) && !c.Perched && c.Bed.Pinned,"no invisible icon after climbing is disabled");
            c.Memory.Unpin(0);
            Test(c.Bed!=null && !c.Bed.Pinned && c.Bed.In(area)==top,"unpin restores learned favorite");
            c=Nest(learned,low,middle,top);
            c.Carry(250,area.Bottom);
            Test(!c.Returning && c.PoseNow==Pose.Carry,"drag cancels trip");
            c.Release(); Until(c,Pose.Land); c.Pin();
            var wide=new Rectangle(-1920,-100,1920,1080);
            c.Resize(wide,1.5,-550);
            c.ReturnHome();
            Test(Until(c,Pose.Nap) && Math.Abs(c.X+1545)<=1 && c.Y==wide.Bottom,
                 "floor home follows work-area origin and resolution");
            c.Display=1;
            Test(c.Bed==null,"display slots have independent favorites");
            c.Pin(); c.Display=0;
            Test(c.Bed.In(area).X==250,"second pin leaves first display unchanged");
            c.ChangeCoat(false); c.Memory.Unpin(0); c.Resize(area,1,250); c.SetSteps(new[]{top,middle,low});
            c.ReturnHome();
            Test(Until(c,Pose.Nap) && c.Perched && c.Y==top.Y,"classic cat can go home too");
            c.Forget(); Run(c,500);
            Test(c.Bed==null && c.Memory.Favorite(1)==null && c.Memory.Bias(10)==0,
                 "forget clears all homes and does not relearn ongoing nap");

            var m=new Habits();
            for (int i=0;i<8;i++) m.Remember(0,area,160+i*120,720,false,false);
            m.Remember(0,area,1001,720,false,false);
            Test(m.Encode().Length==5 && m.Favorite(0).Score==2 && m.Favorite(0).In(area).X==1001,
                 "merge nearby places and keep four learned spots per display");
            for (int i=0;i<10;i++) m.Remember(0,area,1001,720,false,false);
            m.Remember(0,area,155,720,false,false);
            Test(m.Favorite(0).In(area).X==1001,"one visit cannot replace an established bed");
            for (int i=0;i<6;i++) m.Remember(0,area,155,720,false,false);
            Test(m.Favorite(0).In(area).X==155,"repeated visits can replace even a saturated favorite");
        }

        static void Personality()
        {
            var c=new Cat(area,1,50);
            int day=c.SleepChance;
            c.Hour=23;
            int night=c.SleepChance;
            Test(night>day,"time of day changes baseline sleep probability");
            for (int i=0;i<12;i++) c.RequestExplore();
            Test(c.SleepChance<night && c.Memory.Bias(20)==-6 && c.Memory.Bias(0)==0,
                "explicit play reshapes one time slot and stops at the lower bound");
            c.Hour=10;
            Test(c.SleepChance==day,"evening choices leave daytime unchanged");
            c.RequestRest(true);
            int after=c.SleepChance;
            c.Rest(false); Run(c,36000);
            Test(after>day && c.SleepChance==after,"autonomous choices do not reinforce the sleep schedule");
            c=new Cat(area,1,3);
            var lazy=new Cat(area,1,3);
            lazy.Personality=Temper.Sleepy;
            Run(c,60); Run(lazy,60);
            Test(c.X>lazy.X && lazy.SleepChance>c.SleepChance,"sleepy gait and resting preference");
            Point hand=new Point(520,650);
            c=new Cat(area,1,1); c.Notice(hand,510);
            Test(c.PoseNow==Pose.Paw,"curious response to a playful approach");
            c=new Cat(area,1,1); c.Personality=Temper.Shy; c.Notice(hand,510);
            Test(c.PoseNow==Pose.Flinch,"shy cat recoils from the same movement");
            c.Pet(); c.Pet(); c.Pet();
            Test(c.Memory.Trust==1,"repeated clicks in one burst count once");
            for (int i=0;i<2;i++) { Run(c,186); c.Pet(); }
            c.Resize(area,1,470); c.Notice(hand,510);
            Test(c.Memory.Trust==3 && c.PoseNow==Pose.Paw,"spaced pets build familiarity and reduce alarm");
            c=new Cat(area,1,1); c.Notice(hand,90);
            Test(Until(c,Pose.Blink,40),"slow movement invites a slow blink");
            c.Rest(true); Until(c,Pose.Nap); Run(c,300); c.Notice(hand,1600);
            Test(c.Quiet && c.PoseNow==Pose.Nap,"pointer cannot break forced rest");
            c.Forget();
            Test(c.Memory.Trust==0 && c.Memory.Bias(10)==0,"cleared affinity and routine");

            var m=new Habits();
            for (int i=0;i<20;i++) { m.Choose(0,true); m.Bond(); }
            m.Remember(1,area,720,450,true,true);
            string file=Path.Combine("build","test-"+Guid.NewGuid().ToString("N")+".txt");
            try
            {
                m.Save(file);
                var loaded=Habits.Load(file);
                Test(!m.Dirty && !loaded.Dirty && loaded.Trust==12 && loaded.Bias(3)==6 &&
                    loaded.Favorite(1).Pinned && loaded.Favorite(1).In(area)==new Point(720,450),
                    "save and reload bounded habits without user preferences");
                loaded.Clear(); loaded.Save(file);
                Test(Habits.Load(file).Encode()[0]=="SC1 0 0 0 0 0 0 0" && Habits.Load(file).Favorite(1)==null,
                    "cleared memory stays cleared after restart");
            }
            finally { File.Delete(file); }
            Test(Habits.Decode(new[]{"SC1 1 0 0 0 0 0 1","0 20001 8 1 10"}).Trust==0 &&
                Habits.Decode(new[]{"SC1 5 -1"}).Trust==0,"reject malformed memory safely");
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
                Test(nonempty && n==338,"decode and draw every longhair frame");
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
                if ((int)pose<10 || pose==Pose.Blink || pose==Pose.Flinch) for (int i=0;i<40;++i)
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
            Test(opaque && clear,"render all 12 classic poses with per-pixel alpha");
            Test(floor,"paw contact across 40 walk phases");
        }

        static ToolStripMenuItem Entry(ToolStripItemCollection items,string zh,string en)
        {
            foreach (ToolStripItem item in items)
                if (item.Text==zh || item.Text==en) return (ToolStripMenuItem)item;
            throw new Exception("Missing menu item "+en);
        }

        static void TrayHabits()
        {
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var rebuild=typeof(PetWindow).GetMethod("MakeMenu",flags);
            var tray=typeof(PetWindow).GetField("menu",flags);
            string root=Path.Combine("build","tray-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string prefs=Path.Combine(root,"settings.txt"), habits=Path.Combine(root,"habits.txt");
            try
            {
                File.WriteAllLines(prefs,new[]{"coat=classic","size=0","climb=0","top=1","through=1"});
                using (var form=new PetWindow(root))
                {
                    rebuild.Invoke(form,null);
                    var menu=((ContextMenuStrip)tray.GetValue(form)).Items;
                    var choices=Entry(menu,"性格","Personality").DropDownItems;
                    var home=Entry(menu,"小窝与作息","Home and habits").DropDownItems;
                    Test(Entry(choices,"好奇","Curious").Checked && !Entry(home,"回窝打盹","Nap at home").Enabled,
                         "old preferences start with a curious cat and no pinned home");
                    Entry(choices,"慢热","Shy").PerformClick();
                    Entry(home,"把这里设为小窝","Make this spot home").PerformClick();
                }
                string[] saved=File.ReadAllLines(prefs);
                Test(Array.TrueForAll(new[]{"coat=classic","size=0","climb=0","top=1","through=1","temper=Shy"},
                    s=>Array.IndexOf(saved,s)>=0),"changing personality preserves all 0.2 settings");
                using (var form=new PetWindow(root))
                {
                    rebuild.Invoke(form,null);
                    var menu=((ContextMenuStrip)tray.GetValue(form)).Items;
                    var home=Entry(menu,"小窝与作息","Home and habits").DropDownItems;
                    var choices=Entry(menu,"性格","Personality").DropDownItems;
                    Test(Entry(choices,"慢热","Shy").Checked && Entry(home,"回窝打盹","Nap at home").Enabled,
                         "tray restores personality and saved home after reopening");
                    Entry(home,"清除所有小窝与习惯","Forget all homes and habits").PerformClick();
                    Test(!form.Visible && Habits.Load(habits).Encode().Length==1 &&
                        Array.IndexOf(File.ReadAllLines(prefs),"temper=Shy")>=0,
                        "forget in tray keeps appearance and temperament");
                }
            }
            finally { Directory.Delete(root,true); }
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
            TrayHabits();
            using (var form=new PetWindow(Path.Combine("build","test-"+Guid.NewGuid().ToString("N"))))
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
                Homes();
                Personality();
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
