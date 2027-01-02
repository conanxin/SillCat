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
            c.ChangeCoat(Look.Classic);
            c.Notice(new Point((int)c.X+60,660));
            Test(c.PoseNow==Pose.Paw,"nearby pointer");
            c.ChangeCoat(Look.Ginger);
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
            c.ChangeCoat(Look.Classic);
            Test(c.PoseNow==Pose.Leap && !c.UsesSheets,"appearance switch preserves flight");
            Run(c,48);
            Test(c.Y==area.Bottom,"land after switching appearance");
            c.Perform(Pose.Roll);
            Test(c.PoseNow!=Pose.Roll,"classic behavior does not enter longhair gestures");
            c.ChangeCoat(Look.Ginger);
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
            c.ChangeCoat(Look.Classic); c.Memory.Unpin(0); c.Resize(area,1,250); c.SetSteps(new[]{top,middle,low});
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

        static readonly Rectangle panel=new Rectangle(350,240,550,452);
        static readonly IntPtr firstWindow=new IntPtr(123);
        static Cat AtWindow(int x=210,bool start=true)
        {
            var c=new Cat(area,1,9);
            c.Resize(area,1,x);
            c.SetWindow(firstWindow,panel);
            if (start) c.VisitWindow();
            return c;
        }

        static void WindowWalk()
        {
            var c=AtWindow();
            Test(Until(c,Pose.Climb) && c.X==panel.Left && c.Face==1 && c.Turn==1,"grip left side after takeoff");
            double y=c.Y;
            Run(c,20);
            Test(c.X==panel.Left && c.Y<y && c.Stride>0,"scaled vertical stride advances along the edge");
            Test(Until(c,Pose.Land) && c.OnWindow && c.Turn==0 && c.Y==panel.Top,"pull up onto visible window frame");
            Run(c,30);
            double x=c.X;
            Run(c,20);
            Test(c.X>x && c.Y==panel.Top && c.PoseNow==Pose.Walk,"walk along window independently of icons");
            var moved=new Rectangle(404,287,550,411);
            x=c.X;
            c.SetWindow(firstWindow,moved);
            Test(c.X==x+54 && c.Y==287,"attached paws follow translation of the same frame");
            c.SetWindow(firstWindow,new Rectangle(400,280,320,410));
            Run(c,120);
            Test(c.OnWindow && c.X<=610 && c.X>=510 && c.Y==280,"resizing clamps both feet and walking destination");
            c.Rest(true); Run(c,620); c.Pin();
            Test(c.PoseNow==Pose.Nap && c.Bed==null && !c.CanChooseSpot,"transient window cannot teach or pin a bed");
            c.SetWindow(IntPtr.Zero,Rectangle.Empty);
            Test(Until(c,Pose.Land) && !c.Visiting && c.Y==area.Bottom,"minimizing or closing releases support");
            c=AtWindow(1080);
            Test(Until(c,Pose.Climb) && c.X==panel.Right && c.Face==-1,"right edge uses a mirrored climb");
            c.SetWindow(new IntPtr(321),panel);
            Test(Until(c,Pose.Land) && !c.Visiting && c.Y==area.Bottom,"same rectangle with different window never inherits rider");
            c=AtWindow();
            c.SetWindow(firstWindow,moved);
            Test(!c.Visiting && c.Y==area.Bottom && c.PoseNow==Pose.Watch,"cancel approach on frame change");
            c=AtWindow(); Until(c,Pose.Leap);
            c.SetWindow(IntPtr.Zero,Rectangle.Empty);
            Test(Until(c,Pose.Land) && c.Turn==0 && c.Y==area.Bottom,"lost support during spring disarms rotation");
            c=AtWindow(280,false);
            c.SetWindow(firstWindow,new Rectangle(410,540,460,170));
            c.VisitWindow();
            Test(Until(c,Pose.Land) && c.OnWindow && c.Y==540,"jump straight onto low sill");
            c=AtWindow(180,false);
            c.SetWindow(firstWindow,new Rectangle(280,50,360,600));
            Test(!c.HasWindow,"reject a window with no headroom");
            c.SetWindow(firstWindow,new Rectangle(250,215,100,380));
            Test(!c.HasWindow,"ignore narrow and partial edges");
            c.SetWindow(firstWindow,new Rectangle(390,191,460,110));
            Test(!c.CanVisit,"cannot cling to empty space below a floating window");
            c.SetWindow(firstWindow,panel);
            c.Carry(680,235); c.Release();
            Test(Until(c,Pose.Land) && c.Y==panel.Top && c.X==680 && c.OnWindow,"drag a cat onto the top border");
            c.Carry(176,644); c.Release();
            Test(Until(c,Pose.Land) && c.Y==area.Bottom && !c.Visiting,"dragging away detaches");
            c=AtWindow(180,false); c.Pin(); c.VisitWindow();
            Until(c,Pose.Land); c.ReturnHome();
            Test(Until(c,Pose.Nap) && c.X==180 && c.Y==area.Bottom && !c.OnWindow,"leave a window to return to a saved floor bed");
            c=AtWindow(200,false); c.ChangeCoat(Look.Classic); c.VisitWindow();
            Test(Until(c,Pose.Climb) && Until(c,Pose.Land) && c.OnWindow,"classic illustration climbs too");
            c=AtWindow(230,false); Run(c,45);
            Test(!c.Visiting && Until(c,Pose.Climb,350),"automatic exploration waits for a stable frame");
            var monitor=new Rectangle(-1920,-220,1920,1080);
            c.Resize(monitor,1.5,-1550);
            c.SetWindow(firstWindow,new Rectangle(-1300,150,790,610)); c.VisitWindow();
            Test(Until(c,Pose.Climb) && c.X==-1300 && Until(c,Pose.Land) && c.Y==150 && c.OnWindow,
                "climb on negative-origin display at 150 percent");
            c.Resize(area,1,350);
            Test(!c.HasWindow && !c.OnWindow && c.Y==area.Bottom,"switching displays releases all window state");
        }

        static void Playtime()
        {
            var c=new Cat(area,1,2);
            Point moving=new Point(710,655);
            c.Pointer(moving,420,true);
            Test(!c.Chasing,"single pointer sample does not trigger a chase");
            c.Pointer(new Point(720,655),420,true);
            double x=c.X;
            Run(c,11);
            Test(c.Chasing && c.PoseNow==Pose.Trot && c.X>x,"two nearby movements invite a trot");
            c.Pointer(moving,420,false);
            Test(!c.Chasing && c.PoseNow==Pose.Watch,"stop when pointer enters another application");
            c=new Cat(area,1,2);
            c.Pointer(moving,420,true); c.Pointer(moving,420,true); Run(c,31);
            Test(!c.Chasing && c.PoseNow==Pose.Watch,"stationary pointer times out");
            c=new Cat(area,1,2); c.Playful=false;
            c.Pointer(moving,420,true); c.Pointer(moving,420,true);
            Test(!c.Chasing,"respect disabled autonomous play");
            c.Playful=true;
            c.Pointer(moving,420,true); c.Pointer(moving,420,true);
            c.Pointer(new Point(568,660),350,true);
            Test(Until(c,Pose.Paw,22) && c.X<568 && !c.Chasing,"reach toward the pointer and stop short");
            c=new Cat(area,1,2); c.Rest(true); c.Firefly();
            c.Pointer(moving,320,true); c.Pointer(moving,320,true);
            Test(!c.Chasing && !c.Toy && c.Quiet,"voluntary play cannot wake a sleeping cat");
            c=new Cat(area,1,2); c.Firefly();
            Test(c.Toy && c.PoseNow==Pose.Wiggle && c.Light.X>0,"firefly starts with a crouch and tail wiggle");
            bool visible=true;
            for (int i=0;i<45;i++)
            {
                if (c.Light.X<=120 || c.Light.X+23>Longhair.ToyWidth-Longhair.Pivot) visible=false;
                c.Tick(1.0/60);
            }
            Test(visible,"light clears the muzzle and stays inside the animation surface");
            Test(Until(c,Pose.Trot) && Until(c,Pose.Leap) && Until(c,Pose.Paw) &&
                c.Toy && c.Y==area.Bottom,"chase, pounce and reach after landing");
            Run(c,60);
            Test(!c.Toy && !c.Chasing,"firefly fades and ordinary behavior resumes");
            c=new Cat(area,1,2); c.Resize(area,1,1050); c.Firefly();
            Test(c.Face==-1 && c.Light.X<0,"firefly leads toward the open side");
            c.Carry(1020,600);
            Test(!c.Toy && c.PoseNow==Pose.Carry,"drag cancels play");
            c=new Cat(area,1,2); c.Firefly(); c.StopPlay();
            Test(!c.Toy && c.PoseNow!=Pose.Wiggle,"cancel autonomous play immediately");
            c=new Cat(area,1,8);
            bool bow=false,toy=false,inside=true;
            for(int i=0;i<42000;i++)
            {
                c.Tick(.033);
                if (c.PoseNow==Pose.Bow) bow=true;
                if (c.Toy) toy=true;
                if (c.X<area.Left || c.X>=area.Right || c.Y<area.Top || c.Y>area.Bottom+.01) inside=false;
            }
            Test(bow && toy && inside,"standing stretches and spontaneous play occur without input");
        }

        static void NewMoves()
        {
            var c=new Cat(area,1,14);
            c.Playful=false;
            double x=c.X;
            c.Perform(Pose.Pivot);
            Run(c,24);
            Test(c.PoseNow==Pose.Pivot && c.DrawingFace==1 && c.X==x,"turn begins on the same spot");
            Run(c,4);
            double age=c.Age;
            c.ChangeCoat(Look.Blue);
            Test(c.PoseNow==Pose.Pivot && c.DrawingFace==-1 && c.Age==age && c.X==x,
                "changing coat preserves the turn at its midpoint");
            Run(c,30);
            Test(c.PoseNow==Pose.Walk && c.Face==-1 && c.X<x,"walk away in the new direction");
            c.Perform(Pose.Listen);
            Test(Until(c,Pose.Listen,30),"sit before listening");
            int beforeListen=c.TailFrame;
            Run(c,48);
            int phase=c.TailFrame;
            c.Perform(Pose.Listen);
            Test(phase!=beforeListen && c.TailFrame==phase && c.Age==0,"the ear clip does not restart the tail");
            c.Perform(Pose.Sprawl);
            Test(Until(c,Pose.Lie,5) && Until(c,Pose.Uncurl,40) && Until(c,Pose.Sprawl,60),
                "lie down and uncurl before a side nap");
            Run(c,500);
            c.ChangeCoat(Look.Ragdoll);
            Test(c.Bed!=null && c.PoseNow==Pose.Sprawl && c.Age>8,"remember side naps and keep sleeping across coats");
            c.Forget();
            c.Rest(true);
            Run(c,1400);
            Test(c.Bed==null && c.Quiet && c.PoseNow==Pose.Sprawl,"forget remains effective during a held side nap");
            c.RequestExplore();
            Test(c.PoseNow==Pose.CurlBack && Longhair.Frame(c)==15 && Until(c,Pose.Stretch,50),
                "curl back before waking");
            c.Resize(area,1,820);
            c.SetSteps(new[]{new Point(320,562)});
            c.Explore();
            Test(c.PoseNow==Pose.Pivot && Until(c,Pose.Land,430) && c.Perched && c.X==320,
                "turn automatically without losing the intended icon");
            c.Perform(Pose.Sprawl);
            Test(Until(c,Pose.Sprawl,240) && !c.Perched && c.Y==area.Bottom,"side naps need room on the floor");
            c.Perform(Pose.Pivot);
            Test(Until(c,Pose.Pivot,180),"wake up before turning");
            c.Carry(562,280);
            c.Release();
            Run(c,7);
            double progress=c.Flight;
            c.ChangeCoat(Look.Ginger);
            Test(c.PoseNow==Pose.Leap && c.Flight==progress && c.Appearance==Look.Ginger,"coat change during a drop");
            c=AtWindow();
            Until(c,Pose.Land);
            c.Perform(Pose.Pivot);
            Test(Until(c,Pose.Pivot,150) && !c.Visiting && c.Y==area.Bottom,"get off the window before turning");
            c=new Cat(area,1,21);
            c.Playful=false;
            bool heard=false,sprawled=false;
            for (int i=0;i<30000 && !(heard && sprawled);i++)
            {
                c.Tick(.05);
                heard |= c.PoseNow==Pose.Listen;
                sprawled |= c.PoseNow==Pose.Sprawl;
            }
            Test(heard && sprawled,"listen and nap on the side without tray input");
        }

        static void Daily()
        {
            var c=new Cat(area,1,41);
            c.Resize(area,1,600);
            c.Pointer(new Point(360,483),125,true);
            Test(Until(c,Pose.Gaze,28),"sit and follow a high pointer with head and eyes");
            Run(c,30);
            Test(c.GazeFrame==0,"look up and left");
            c.Pointer(new Point(864,694),60,true);
            Run(c,31);
            Test(c.GazeFrame==44 && !c.Chasing,"look down and right without a chase");
            c.Pointer(Point.Empty,0,false);
            Test(c.PoseNow==Pose.Watch && c.GazeFrame==22,"release the gaze over another application");
            c.Face=-1;
            c.Pointer(new Point(358,480),145,true);
            Run(c,25);
            Test(c.PoseNow==Pose.Gaze && c.GazeFrame==8,"mirror gaze in a left-facing body");
            Run(c,125);
            Test(c.PoseNow==Pose.Watch,"stop studying a stationary pointer");
            c.FollowEyes=false;
            c.Pointer(new Point(358,480),100,true);
            Test(c.PoseNow!=Pose.Gaze,"respect gaze opt-out");
            c.FollowEyes=true;
            c.RequestRest(true); Until(c,Pose.Nap);
            c.Pointer(new Point(358,480),150,true);
            Test(c.PoseNow==Pose.Nap,"gaze never disturbs forced sleep");
            c=new Cat(area,1,32);
            c.Pointer(new Point(241,510),350,true);
            c.Pointer(Point.Empty,0,false);
            Run(c,25);
            Test(c.PoseNow==Pose.Watch,"moving away while sitting cancels pending gaze");
            c.ChangeCoat(Look.Classic);
            c.Pointer(new Point(241,510),40,true);
            Test(c.PoseNow!=Pose.Gaze,"classic body never requests a gaze sheet");
            c=new Cat(area,1,12);
            foreach (Pose action in new[]{Pose.Yawn,Pose.Scratch,Pose.Bask})
            {
                c.Resize(area,1,450);
                c.Perform(action);
                Test(Until(c,action,32) && Until(c,Pose.Rise,470),"start and end "+action);
            }
            c.Hour=5;
            Test(c.Period==DayPart.Night && c.PlayChance==0,"night suppresses automatic toys");
            c.Hour=6; int morning=c.PlayChance;
            Test(c.Period==DayPart.Dawn,"daybreak at six");
            c.Hour=9;
            Test(c.Period==DayPart.Sunny && c.PlayChance<morning,"daylight at nine");
            c.Hour=17;
            Test(c.Period==DayPart.Evening && c.PlayChance==morning,"evening activity at seventeen");
            c.Hour=22;
            Test(c.Period==DayPart.Night,"night starts at twenty-two");
            var other=new Cat(area,1,12);
            c.Resize(area,1,400); other.Resize(area,1,400);
            Run(c,60); Run(other,60);
            Test(c.X<other.X && c.SleepChance>other.SleepChance,"slower walking and more rest at night");
            c.DailyRhythm=false;
            Test(c.Period==DayPart.Free && c.PlayChance==other.PlayChance && c.SleepChance==other.SleepChance,
                 "disable time-of-day changes");
            bool yawn=false,scratch=false,bask=false;
            c=new Cat(area,1,5);
            for (int i=0;i<32000;i++)
            {
                c.Tick(.05);
                yawn|=c.PoseNow==Pose.Yawn;
                scratch|=c.PoseNow==Pose.Scratch;
                bask|=c.PoseNow==Pose.Bask;
            }
            Test(yawn && scratch && bask,"all three daytime gestures can occur spontaneously");
            c=new Cat(area,1,93); c.Hour=23;
            bool calm=true;
            for(int i=0;i<12000;i++) { c.Tick(.05); calm &= !c.Toy && c.PoseNow!=Pose.Bask; }
            Test(calm,"no spontaneous sunbathing or fireflies overnight");
            c.Resize(area,1,400);
            c.Firefly();
            Test(c.Toy,"manual play is still available after dark");
        }

        static bool Together(Cat.Pair pair,Cat a,Cat b)
        {
            for(int i=0;i<1500 && pair.Active;i++)
            {
                pair.Tick(1.0/60);
                if (a.PoseNow==Pose.Nuzzle && b.PoseNow==Pose.Nuzzle && a.Progress>.43)
                    return Math.Abs(a.Progress-b.Progress)<.001 && a.Y==a.Area.Bottom && a.Y==b.Y &&
                        a.Face==-b.Face && (b.X-a.X)*a.Face>0;
            }
            return false;
        }
        static void Friends()
        {
            bool all=true;
            foreach (Look first in new[]{Look.Ginger,Look.Blue,Look.Ragdoll})
            foreach (Look second in new[]{Look.Ginger,Look.Blue,Look.Ragdoll})
            {
                var l=new Cat(area,1,8);
                var r=new Cat(area,1,63);
                l.Resize(area,1,260); r.Resize(area,1,1010);
                l.ChangeCoat(first); r.ChangeCoat(second);
                var duo=new Cat.Pair(l,r);
                double gap=226-(first==Look.Blue?3:0)-(second==Look.Blue?3:0);
                all &= duo.Meet(true) && Together(duo,l,r) && Math.Abs(r.X-l.X-gap)<.01;
                for (int i=0;i<115;i++) duo.Tick(1.0/60);
                all &= !duo.Active && l.PoseNow==Pose.Bask && r.PoseNow==Pose.Bask;
            }
            Test(all,"synchronized nose touch and sunbathing in all nine coat combinations");
            var a=new Cat(area,1,111);
            var b=new Cat(area,1,2);
            b.Resize(area,1,495);
            var pair=new Cat.Pair(a,b);
            Test(pair.Meet(false) && Together(pair,a,b),"make room and pivot when starting too close");
            a.Pet();
            Test(!pair.Active && !b.Meeting && a.PoseNow==Pose.Love && b.PoseNow!=Pose.Nuzzle,
                "petting one ends contact for both");
            Test(a.Memory.Trust==1 && b.Memory.Trust==0,"a pet belongs to the cat that received it");
            a.Resize(area,1,127); b.Resize(area,1,1096);
            pair.Meet(false);
            for (int i=0;i<30;i++) pair.Tick(.04);
            b.Carry(568,417);
            Test(!a.Meeting && !b.Meeting && b.PoseNow==Pose.Carry,"dragging cancels an approach");
            b.Release();
            Test(!pair.CanMeet,"cannot redirect a flying cat");
            Until(b,Pose.Land);
            a.Rest(true); Until(a,Pose.Nap);
            Test(!pair.Meet(true) && a.Quiet,"respect a sleeping partner");
            a.Rest(false);
            a.ChangeCoat(Look.Classic);
            Test(!pair.CanMeet,"no unsupported greeting with the illustration");
            a.ChangeCoat(Look.Ginger);
            var neg=new Rectangle(-1920,-100,1920,1080);
            a.Resize(neg,1.5,-275); b.Resize(neg,1.5,-1560);
            Test(pair.Meet(false) && Together(pair,a,b) && a.Face==-1 && a.X-b.X==339,
                "mirror the rendezvous on a negative-origin 150 percent screen");
            b.Resize(area,1,350);
            Test(!pair.Active && !pair.CanMeet,"a display change releases both cats");
            a=AtWindow();
            Until(a,Pose.Land);
            b=new Cat(area,1,9);
            b.SetSteps(new[]{new Point(729,550)});
            b.Carry(729,550); b.Release(); Until(b,Pose.Land);
            pair=new Cat.Pair(a,b);
            Test(a.OnWindow && b.Perched && pair.Meet(false) && Together(pair,a,b),
                "dismount from a window and an icon before meeting");
            for(int i=0;i<100;i++) pair.Tick(1.0/60);
            Test(a.PoseNow==Pose.Yawn && b.PoseNow==Pose.Groom,"each partner resumes a different gesture");
            a=new Cat(area,1,822); b=new Cat(area,1,522);
            pair=new Cat.Pair(a,b);
            bool met=false;
            for(int i=0;i<6400 && !met;i++) { pair.Tick(.05); met=pair.Active; }
            Test(met,"an unprompted visit can happen in daylight");
            pair.Stop(); a.Playful=false; met=false;
            for(int i=0;i<5000;i++) { pair.Tick(.05); met|=pair.Active; }
            Test(!met,"disable automatic visits with autonomous play");
            a=new Cat(new Rectangle(0,0,424,500),1,2); b=new Cat(a.Area,1,44);
            Test(!new Cat.Pair(a,b).CanMeet,"insufficient horizontal room disables the greeting");
        }

        static void Toys()
        {
            var c=new Cat(area,1,12);
            c.Offer(Pose.Eat);
            Test(Until(c,Pose.Eat,36) && c.HasProp && !c.CanPlay,"bring a bowl after sitting down");
            c.Firefly(); c.Pointer(new Point(573,664),320,true);
            Test(c.PoseNow==Pose.Eat && !c.Toy,"the bowl cannot be interrupted by automatic play");
            Run(c,110);
            c.ChangeCoat(Look.Ragdoll);
            Test(c.PoseNow==Pose.Eat && c.Progress>.46 && c.Progress<.56,"keep a half-eaten meal through a coat change");
            Test(Until(c,Pose.Rise,130) && !c.HasProp,"put away the bowl after eating");
            c.Offer(Pose.Wand);
            Test(Until(c,Pose.Wand,40) && c.Wide,"reserve the feather wand surface");
            bool inside=true;
            for(int i=0;i<300;i++)
            {
                c.Tick(.016);
                inside &= c.Lure.X>=60 && c.Lure.X<=159 && c.Lure.Y>=-122 && c.Lure.Y<=-51;
            }
            Test(inside && c.Hits>0,"a swat hits the free-swinging feather inside the drawing surface");
            c.Face=-1;
            for(int i=0;i<50;i++)
            {
                c.Pointer(new Point((int)c.X-146,645),212,true);
                c.Tick(.02);
            }
            Test(c.Lure.X>141 && c.Lure.Y> -79,"guide the toy with a mirrored pointer");
            c.Pointer(Point.Empty,0,false);
            Run(c,260);
            Test(!c.Wide && !c.HasProp,"put the wand away on timeout");
            c.Resize(area,1,1148);
            c.Offer(Pose.Wand);
            Test(Until(c,Pose.Wand,30) && c.Face==-1,"face the open side for the wand");
            c.Carry(502,413);
            Test(!c.Wide && c.PoseNow==Pose.Carry,"drag clears the toy surface");
            c.Resize(area,1,460);
            c.Offer(Pose.Box);
            Test(Until(c,Pose.Box,30),"climb into the box");
            Run(c,238);
            c.Pet();
            Test(c.PoseNow==Pose.Box && Math.Abs(c.Progress-.55)<.01,"click a box to make the cat peek again");
            Test(Until(c,Pose.Rise,175) && !c.HasProp,"leave the box");
            c.Rest(true); Until(c,Pose.Nap); c.Offer(Pose.Wand);
            Test(c.Quiet && c.Sleeping,"toys respect stay-asleep");
            c.Rest(false); c.ChangeCoat(Look.Classic); c.Offer(Pose.Box);
            Test(!c.HasProp && !c.CanOffer,"illustration does not request an unsupported toy");
            c=AtWindow();
            Until(c,Pose.Land);
            c.Offer(Pose.Eat);
            Test(Until(c,Pose.Eat,250) && c.Y==area.Bottom && !c.Visiting,"descend from a window for a meal");
            c.Resize(area,1,500);
            c.SetSteps(new[]{new Point(500,536)});
            c.Carry(500,536); c.Release(); Until(c,Pose.Land); c.Offer(Pose.Box);
            Test(Until(c,Pose.Box,230) && !c.Perched,"leave the icon before unfolding the box");
            var old=Habits.Decode(new[]{"SC1 6 1 0 0 0 0 -1","0 4500 10000 0 10"});
            old.Enjoy(Pose.Box); old.Enjoy(Pose.Box); old.Enjoy(Pose.Eat);
            var saved=Habits.Decode(old.Encode());
            Test(saved.Trust==6 && saved.Favorite(0).Pinned && saved.Bias(23)==-1 && saved.FavoriteActivity==Pose.Box,
                "old habits retain home, trust and hourly bias with a new favorite");
            for(int i=0;i<10;i++) saved.Enjoy(Pose.Wand);
            Test(Habits.Decode(saved.Encode()).FavoriteActivity==Pose.Wand,"new choices can change a favorite");
            saved.Clear();
            Test(!saved.FavoriteActivity.HasValue && saved.Encode()[0].StartsWith("SC1 ") &&
                !Habits.Decode(new[]{"SC2 3 0 0 0 0 0 0 0 13 0"}).FavoriteActivity.HasValue,
                "reset preferences and reject corrupt toy scores");
            c=new Cat(area,1,77);
            c.Memory.Enjoy(Pose.Box);
            c.Rest(true); Run(c,5500); c.Rest(false);
            Test(!c.RevisitFavorite(),"one request cannot trigger autonomous play");
            c.Memory.Enjoy(Pose.Box);
            string before=c.Memory.Encode()[0];
            c.Hour=23;
            Test(!c.RevisitFavorite(),"quiet hours suppress favorite activities");
            c.Hour=10; c.Playful=false;
            Test(!c.RevisitFavorite(),"respect the automatic play switch");
            c.Playful=true;
            Test(c.RevisitFavorite() && Until(c,Pose.Box,40) && c.Memory.Encode()[0]==before,
                "revisit a favorite without teaching it back to the cat");
            c.Resize(area,1,480);
            Test(!c.RevisitFavorite(),"favorite activity has its own cooldown");
            bool spontaneous=false;
            for (int i=0;i<18000 && !spontaneous;i++)
            {
                c.Tick(.05);
                spontaneous=c.PoseNow==Pose.Box;
            }
            Test(spontaneous,"daytime play sometimes repeats a learned activity");
        }

        static void Footpaths()
        {
            var a=new Cat(area,1,18);
            var b=new Cat(area,1,87);
            a.Playful=b.Playful=false;
            a.Resize(area,1,368); b.Resize(area,1,770);
            b.Perform(Pose.Pivot);
            var duo=new Cat.Pair(a,b);
            double least=area.Width;
            bool turned=false;
            for(int i=0;i<150;i++)
            {
                duo.Tick(.033);
                least=Math.Min(least,b.X-a.X);
                turned |= a.PoseNow==Pose.Pivot;
            }
            Console.WriteLine("Minimum walk separation {0:0.0}, turned {1}",least,turned);
            Test(least>=306 && turned,"opposing walkers turn before they cross");
            a.Resize(area,1,253);b.Resize(area,1,661);
            b.Rest(true);
            for(int i=0;i<120;i++) duo.Tick(.03);
            Test(b.X==661 && b.Quiet && a.X<357,"yield without shifting a sleeping partner");
            a.Resize(area,1,1050); a.Pin(); a.Resize(area,1,190); a.ReturnHome();
            bool over=false;
            for(int i=0;i<950 && a.PoseNow!=Pose.Nap;i++)
            {
                duo.Tick(.03);
                if (a.PoseNow==Pose.Leap && Math.Abs(a.X-b.X)<24 && a.Y<area.Bottom-160) over=true;
            }
            Test(over && b.Quiet && a.Sleeping && Math.Abs(a.X-1050)<=1,"vault the sleeper and still reach a distant home");
            a.Rest(false); b.Rest(false);
            a.Resize(area,1,380); b.Resize(area,1,859);
            var step=new Point(703,542);
            a.SetSteps(new[]{step}); b.SetSteps(new[]{step});
            b.Carry(step.X,step.Y); b.Release(); Until(b,Pose.Land); b.Rest(true);
            a.Explore();
            bool shared=false;
            for (int i=0;i<480;i++) { duo.Tick(.035); shared |= a.Perched; }
            Test(!shared && b.Perched,"skip an occupied icon during free exploration");
            var upper=new Point(738,377);
            a.Resize(area,1,814); a.SetSteps(new[]{upper});
            b.Rest(false); b.SetSteps(new[]{step,upper}); b.Explore();
            a.Explore();
            Test(b.Looking && !Until(a,Pose.Aim,5),"reserve a landing ledge while crouching on another icon");
            duo.Detach();
            a.Resize(area,1,400); a.SetSteps(new[]{step}); a.Explore();
            Test(Until(a,Pose.Land,470) && a.Perched,"removing the buddy also releases its icon");
            bool directions=true;
            var neg=new Rectangle(-1880,-45,1880,1090);
            foreach (double scale in new[]{.72,1.0,1.5})
            foreach (bool reverse in new[]{false,true})
            {
                a=new Cat(neg,scale,11); b=new Cat(neg,scale,97);
                a.Resize(neg,scale,reverse?-292:-1550);
                b.Resize(neg,scale,reverse?-864:-983);
                b.ChangeCoat(Look.Blue);
                duo=new Cat.Pair(a,b);
                bool right=false,left=false,pivot=false;
                double sign=Math.Sign(b.X-a.X);
                directions &= duo.Chase();
                for(int i=0;i<1100 && duo.Active;i++)
                {
                    duo.Tick(.033);
                    if(a.PoseNow==Pose.Trot)
                    {
                        left |= a.Face==-1; right |= a.Face==1;
                        directions &= b.PoseNow==Pose.Trot && a.Face==b.Face &&
                            (b.X-a.X)*sign>=285*scale && !a.Toy && !b.Toy;
                    }
                    pivot |= a.PoseNow==Pose.Pivot;
                    directions &= a.X>=neg.Left && a.X<neg.Right && b.X>=neg.Left && b.X<neg.Right;
                }
                directions &= !duo.Active && left && right && pivot;
            }
            Test(directions,"both coats take the lead over two legs at three scales on a negative-origin screen");
            a.Resize(area,1,235); b.Resize(area,1,550);
            duo.Chase();
            for (int i=0;i<330 && a.PoseNow!=Pose.Trot;i++) duo.Tick(.02);
            Test(a.PoseNow==Pose.Trot && duo.Racing,"synchronized start for a chase");
            a.Carry(400,320);
            Test(!duo.Active && b.PoseNow!=Pose.Trot && !b.Meeting,"drag stops both runners without a stranded trot");
            a.Resize(area,1,293); b.Resize(area,1,950);
            a.Offer(Pose.Box); a.Firefly();
            Test(a.BusyWithProp && !a.Toy && !duo.CanChase,"reserve a requested activity during the sit transition");
            Until(a,Pose.Box);
            Test(!duo.Chase(),"wait until the box is put away");
            var small=new Rectangle(0,0,610,600);
            a.Resize(small,1,200); b.Resize(small,1,410);
            Test(duo.CanMeet && !duo.CanChase && !duo.Chase(),"short runway permits greetings only");
        }

        static Cat AtEase()
        {
            var c=new Cat(area,1,49);
            c.Resize(area,1,550);
            c.SetSteps(new[]{new Point(80,502)},true);
            return c;
        }
        static void Attention()
        {
            var c=AtEase();
            c.Pointer(new Point(685,615),80,true);
            Test(c.PoseNow==Pose.Sniff && c.X==550,"pause by a gently approaching pointer");
            Run(c,40);
            double t=c.Progress;
            c.ChangeCoat(Look.Blue);
            Test(c.Progress==t && c.PoseNow==Pose.Sniff,"keep the sniff through a coat change");
            Test(Until(c,Pose.Walk,115) && c.X==550,"finish sniffing where the walk paused");
            Run(c,12);
            double x=c.X;
            c.Pointer(new Point((int)x+130,610),100,true);
            Test(x>550 && !c.Inspecting,"resume the route without a second immediate inspection");
            foreach(int speed in new[]{76,141})
            {
                c=AtEase();
                for (int i=0;i<100 && !c.Inspecting;i++)
                {
                    c.Pointer(new Point(880-i*speed/30,624),speed,true);
                    c.Tick(1.0/30);
                }
                Test(c.PoseNow==Pose.Sniff && !c.Chasing,"approach from outside the gaze range at speed "+speed);
            }
            c=AtEase();
            for(int i=0;i<43 && !c.Inspecting;i++)
            {
                c.Pointer(new Point(288+i*5,610),150,true);
                c.Tick(1.0/30);
            }
            Test(c.PoseNow==Pose.Glance && !c.Chasing,"approach from behind without an early chase");
            c=AtEase();
            c.Pointer(new Point(391,621),103,true);
            Test(c.PoseNow==Pose.Glance && c.Face==1,"look back without reversing the walk");
            Test(Until(c,Pose.Walk,151) && c.Face==1,"continue forward after looking behind");
            c=AtEase();
            c.Pointer(new Point(688,615),85,false);
            Test(!c.Inspecting,"ignore a pointer over another app");
            c.FollowEyes=false;
            c.Pointer(new Point(688,615),85,true);
            Test(!c.Inspecting,"pointer inspections respect gaze opt-out");
            c=AtEase();
            c.Playful=false;
            c.Pointer(new Point(688,615),115,true);
            Test(!c.Inspecting,"disabling play suppresses pointer inspections");
            c.Perform(Pose.Sniff);
            Test(c.PoseNow==Pose.Sniff,"manual inspection works in quiet play mode");
            c=AtEase();
            c.ChangeCoat(Look.Classic);
            c.Perform(Pose.Glance);
            c.Pointer(new Point(688,615),83,true);
            Test(!c.Inspecting,"classic coat never calls an inspection clip");

            Point front=new Point(708,600),behind=new Point(397,576);
            c=new Cat(area,1,63);
            c.SetSteps(new[]{front},true);
            Test(!c.Inspecting,"first icon scan is silent");
            c=AtEase();
            c.SetSteps(new[]{new Point(86,509)},true);
            Test(!c.Inspecting,"distant changes do not interrupt the walk");
            c.SetSteps(new[]{front},true);
            Test(c.PoseNow==Pose.Sniff,"respond to a newly nearby ledge");
            c=AtEase();
            c.SetSteps(new[]{behind},true);
            Test(c.PoseNow==Pose.Glance,"turn the head toward a change behind the cat");
            c=new Cat(area,1,63);
            c.SetSteps(new[]{front},true);
            c.SetSteps(new[]{new Point(710,607)},true);
            Test(!c.Inspecting,"filter tiny shifts of an existing icon");
            c=AtEase();
            c.SetSteps(new[]{front,behind,new Point(345,526),new Point(860,510)},true);
            Test(!c.Inspecting,"skip mass realignment");
            c=AtEase(); c.Hour=23;
            c.SetSteps(new[]{behind},true);
            Test(!c.Inspecting,"ignore icon changes during quiet hours");
            c=AtEase(); c.NoticesIcons=false;
            c.SetSteps(new[]{front},true);
            Test(!c.Inspecting,"independent switch silences icon changes");
            c=AtEase(); c.Rest(true); Until(c,Pose.Nap);
            c.Pointer(new Point(682,616),110,true);
            c.SetSteps(new[]{front},true);
            Test(c.Sleeping && c.Quiet,"neither pointer nor icon changes wake a resting cat");
            c=AtEase(); c.Pin(); c.Resize(area,1,200); c.ReturnHome();
            c.SetSteps(new[]{behind},true);
            c.SetSteps(new[]{new Point(330,586)},true);
            c.Pointer(new Point(334,610),75,true);
            Test(c.Returning && !c.Inspecting,"a saved route takes priority");
            c=AtEase();
            var b=new Cat(area,1,33);
            b.Resize(area,1,932);
            var duo=new Cat.Pair(c,b);
            duo.Chase();
            c.SetSteps(new[]{behind},true);
            c.Pointer(new Point(680,620),66,true);
            Test(duo.Racing && !c.Inspecting,"inspections never commandeer a joint chase");

            c=AtEase(); c.Playful=false;
            int low=c.TrailFrame;
            c.Pointer(new Point(707,594),215,true);
            Run(c,5);
            Test(c.EarFrame(true)>0 && c.EarFrame(false)==0,"near ear reacts before the far ear");
            Run(c,8);
            Test(c.EarFrame(false)>0 && c.TrailFrame>low,"second ear follows while tail lifts");
            c.ChangeCoat(Look.Ragdoll);
            Run(c,30);
            Test(c.EarFrame(false)==0 && c.EarFrame(true)==0 && c.TrailFrame>=25,
                "ear flick ends independently of alert tail");
            c=AtEase(); c.Playful=false;
            c.Pointer(new Point(392,594),218,true); Run(c,5);
            Test(c.EarFrame(false)>0 && c.EarFrame(true)==0,"rear cue reverses ear order");
            double start=c.X;
            Run(c,5); double first=c.X-start;
            Run(c,16); start=c.X; Run(c,5);
            Test(first>0 && first<c.X-start,"ease into the first step");
            bool planted=true;
            for(int i=0;i<=240;i++)
            {
                c.Stride=i/240.0;
                double phase=Longhair.Frame(c)/48.0;
                double delta=c.Stride-phase;
                delta-=Math.Round(delta);
                planted &= Math.Abs(delta*85+Longhair.PawOffset(c))<.00001;
            }
            Test(planted,"subframe foot correction includes the loop seam");

            c=new Cat(new Rectangle(-2100,0,2100,960),1.5,74);
            c.Resize(c.Area,1.5,-1220);
            c.Perform(Pose.Pivot);
            Until(c,Pose.Walk,70);
            c.Pointer(new Point(-1420,804),92,true);
            Test(c.Face<0 && c.PoseNow==Pose.Sniff,"mirror the nose on a scaled negative-origin display");
        }

        static void EarArtwork()
        {
            int checkedTiles=0;
            bool complete=true;
            foreach (string look in new[]{"ginger","blue","ragdoll"})
            foreach (Pose pose in new[]{Pose.Walk,Pose.Trot,Pose.Watch,Pose.Gaze})
            using (var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "SillCat."+look+"."+pose+"Ears.png"))
            using (var b=new Bitmap(source))
            {
                int h=b.Height/Longhair.Count(pose),w=b.Width/8;
                for(int row=0;row<Longhair.Count(pose);row++)
                for(int col=0;col<8;col++)
                {
                    bool found=false;
                    for(int y=1;y<h && !found;y+=3)
                    for(int x=1;x<w;x+=3)
                        if(b.GetPixel(col*w+x,row*h+y).A>96){ found=true; break; }
                    complete &= found;
                    ++checkedTiles;
                }
            }
            Test(complete && checkedTiles==3576,"all 3576 ear tiles contain opaque artwork");
            using (var art=new Longhair())
            using (var a=new Bitmap(304,168))
            using (var b=new Bitmap(304,168))
            using (var ga=Graphics.FromImage(a))
            using (var gb=Graphics.FromImage(b))
            {
                art.DrawFrame(ga,170,160,1,1,Pose.Gaze,22);
                art.DrawFrame(gb,170,160,1,1,Pose.Gaze,22,false,Look.Ginger,0,7,3,0);
                int changed=0;
                bool isolated=true;
                for(int y=0;y<a.Height;y++)
                for(int x=0;x<a.Width;x++)
                    if(a.GetPixel(x,y)!=b.GetPixel(x,y)){ ++changed; isolated &= y<65 && x>154; }
                Test(changed>20 && isolated,"moving one ear leaves the body and paws still");
            }
        }

        static void LonghairArtwork()
        {
            int n=0;
            bool boundary=true,contact=true,turnContact=true,softEdge=false;
            using (var art=new Longhair())
            using (var image=new Bitmap(Longhair.Width,Longhair.Height))
            using (var g=Graphics.FromImage(image))
            {
                foreach (Look look in new[]{Look.Ginger,Look.Blue,Look.Ragdoll})
                foreach(Pose pose in Enum.GetValues(typeof(Pose)))
                {
                    if(pose==Pose.Rise || pose==Pose.Wake || pose==Pose.CurlBack) continue; // reverse clips
                    int variants=(pose==Pose.Aim || pose==Pose.Gather || pose==Pose.Land) ? 2 : 1;
                    for (int v=0;v<variants;v++)
                    for(int i=0;i<Longhair.Count(pose);i++)
                    {
                        g.Clear(Color.Transparent);
                        art.DrawFrame(g,Longhair.Pivot,Longhair.Floor,1,1,pose,i,v==1,look,i%24);
                        int filled=0;
                        for(int y=4;y<image.Height;y+=8)
                            for(int x=4;x<image.Width;x+=8)
                            {
                                int a=image.GetPixel(x,y).A;
                                if (a>90) filled++;
                                if (a>0 && a<255) softEdge=true;
                            }
                        if (filled<=(pose==Pose.Swish || pose==Pose.Trail?6:35))
                            throw new Exception("Sparse frame "+look+" "+pose+" "+i+" "+filled);
                        bool grounded=false;
                        for(int x=0;x<image.Width;x++)
                        {
                            if(image.GetPixel(x,Longhair.Floor-1).A>=90)grounded=true;
                            if(image.GetPixel(x,Longhair.Floor+1).A>0)boundary=false;
                        }
                        if(pose==Pose.Walk)contact &= grounded;
                        if(pose==Pose.Pivot)turnContact &= grounded;
                        n++;
                    }
                }
                Test(n==3081,"decode and draw all 3081 frames across three coats");
                Test(contact,"walk keeps paws on the baseline");
                Test(turnContact,"a paw stays planted throughout each turn");
                Test(softEdge,"indexed sheets retain translucent fur edges");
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
                if ((int)pose<10 || pose==Pose.Blink || pose==Pose.Flinch ||
                    pose==Pose.Trot || pose==Pose.Climb || pose==Pose.Wiggle) for (int i=0;i<40;++i)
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
            Test(opaque && clear,"render all 15 classic poses with per-pixel alpha");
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
                    var play=Entry(menu,"玩耍与窗口","Play and windows").DropDownItems;
                    Test(!Entry(play,"沿窗口散步","Walk on windows").Checked &&
                        Entry(play,"主动追逐和玩耍","Chase and play on its own").Checked,"new defaults leave window walking off");
                    Entry(play,"沿窗口散步","Walk on windows").PerformClick();
                    Entry(play,"主动追逐和玩耍","Chase and play on its own").PerformClick();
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
                    var play=Entry(menu,"玩耍与窗口","Play and windows").DropDownItems;
                    Test(Entry(play,"沿窗口散步","Walk on windows").Checked &&
                        !Entry(play,"主动追逐和玩耍","Chase and play on its own").Checked,"restore independent play and window settings");
                    var coats=Entry(menu,"外观","Appearance").DropDownItems;
                    Test(coats.Count==4 && Entry(coats,"插画猫","Classic illustration").Checked,"keep the legacy classic coat");
                    Entry(coats,"英短蓝猫","British Blue").PerformClick();
                    Test(Array.IndexOf(File.ReadAllLines(prefs),"coat=blue")>=0,"save blue coat");
                    Entry(coats,"海豹双色布偶","Seal bicolor Ragdoll").PerformClick();
                    Entry(home,"清除所有小窝与习惯","Forget all homes and habits").PerformClick();
                    Test(!form.Visible && Habits.Load(habits).Encode().Length==1 &&
                        Array.IndexOf(File.ReadAllLines(prefs),"temper=Shy")>=0,
                        "forget in tray keeps appearance and temperament");
                }
                using (var form=new PetWindow(root))
                {
                    rebuild.Invoke(form,null);
                    var menu=((ContextMenuStrip)tray.GetValue(form)).Items;
                    var coats=Entry(menu,"外观","Appearance").DropDownItems;
                    Test(Entry(coats,"海豹双色布偶","Seal bicolor Ragdoll").Checked,"reload the Ragdoll coat");
                    var actions=Entry(menu,"小动作","Actions").DropDownItems;
                    Entry(actions,"闻一闻","Sniff the air").PerformClick();
                    Entry(actions,"回头看看","Look back").PerformClick();
                    Entry(actions,"听一听","Listen").PerformClick();
                    Entry(actions,"转个身","Turn around").PerformClick();
                    Entry(actions,"侧卧小睡","Nap on one side").PerformClick();
                    Test(!form.Visible,"new tray actions work in the hidden window");
                    var controls=Entry(menu,"玩耍与窗口","Play and windows").DropDownItems;
                    Test(!Entry(controls,"留意图标变化","Notice icon changes").Enabled,"hide automatic icon reactions when climbing is off");
                    Entry(menu,"把图标当台阶","Climb desktop icons").PerformClick();
                    Entry(controls,"主动追逐和玩耍","Chase and play on its own").PerformClick();
                    rebuild.Invoke(form,null);
                    controls=Entry(menu,"玩耍与窗口","Play and windows").DropDownItems;
                    Entry(controls,"留意图标变化","Notice icon changes").PerformClick();
                    var friends=Entry(menu,"猫伙伴","Companion").DropDownItems;
                    Test(Entry(friends,"单猫模式","One cat").Checked,"upgrading starts with a single cat");
                    Entry(friends,"英短蓝猫","British Blue").PerformClick();
                    var play=Entry(menu,"玩耍与窗口","Play and windows").DropDownItems;
                    Entry(play,"跟随昼夜作息","Follow local time").PerformClick();
                    Entry(play,"目光跟随鼠标","Follow pointer with eyes").PerformClick();
                    Test(Array.TrueForAll(new[]{"buddy=blue","gaze=0","rhythm=0","coat=ragdoll"},
                        s=>Array.IndexOf(File.ReadAllLines(prefs),s)>=0),"save companion, gaze and daily settings");
                }
                using (var form=new PetWindow(root))
                {
                    var win=(CompanionWindow)typeof(PetWindow).GetField("companion",flags).GetValue(form);
                    var c=(Cat)typeof(PetWindow).GetField("buddy",flags).GetValue(form);
                    var a=(Cat)typeof(PetWindow).GetField("cat",flags).GetValue(form);
                    var pair=(Cat.Pair)typeof(PetWindow).GetField("pair",flags).GetValue(form);
                    Test(!a.NoticesIcons && !c.NoticesIcons,"restore icon preferences for both cats");
                    Test(c.Appearance==Look.Blue && !a.FollowEyes && !c.DailyRhythm && !win.Visible,
                        "restore a second cat without showing the test windows");
                    rebuild.Invoke(form,null);
                    var menu=((ContextMenuStrip)tray.GetValue(form)).Items;
                    var friends=Entry(menu,"猫伙伴","Companion").DropDownItems;
                    Test(Windows.Passes(win.Handle),"companion inherits click-through");
                    Entry(menu,"鼠标穿透","Click through").PerformClick();
                    Test(!Windows.Passes(win.Handle),"turn off click-through on both windows");
                    Entry(friends,"碰一碰鼻子","Touch noses").PerformClick();
                    using (var layer=new Layer(a.Scale))
                    {
                        bool touch=false;
                        for(int i=0;i<350 && pair.Active;i++)
                        {
                            pair.Tick(.04);
                            layer.Present(form.Handle,a);
                            win.DrawPet(c);
                            if (a.PoseNow==Pose.Nuzzle && c.PoseNow==Pose.Nuzzle && a.Progress>.4) touch=true;
                        }
                        Test(touch && !win.Visible && !form.Visible,"touch noses in two hidden layered windows");
                    }
                    var personality=Entry(friends,"伙伴的性格","Companion personality").DropDownItems;
                    Entry(personality,"慵懒","Sleepy").PerformClick();
                    var bed=Entry(friends,"伙伴的小窝","Companion home").DropDownItems;
                    Entry(bed,"把这里设为小窝","Make this spot home").PerformClick();
                    var toys=Entry(friends,"照料与玩具","Care and toys").DropDownItems;
                    Entry(toys,"钻进纸箱","Cardboard box").PerformClick();
                    Test(c.Personality==Temper.Sleepy && a.Personality==Temper.Shy && c.Bed!=null &&
                        a.Bed==null && c.Memory.FavoriteActivity==Pose.Box && a.Memory.FavoriteActivity==null,
                        "different personalities, toys and homes for both cats");
                    for (int i=0;i<105;i++) { pair.Tick(.033); win.DrawPet(c); }
                    Test(!win.Visible && c.PoseNow==Pose.Box,"render box and cat on a hidden companion surface");
                    c.Pet();
                    Entry(friends,"单猫模式","One cat").PerformClick();
                    Test(win.IsDisposed && Array.IndexOf(File.ReadAllLines(prefs),"buddy=off")>=0,
                        "return to one cat and release the companion window");
                }
                using (var form=new PetWindow(root))
                {
                    rebuild.Invoke(form,null);
                    var menu=((ContextMenuStrip)tray.GetValue(form)).Items;
                    var friends=Entry(menu,"猫伙伴","Companion").DropDownItems;
                    Entry(friends,"长毛橘猫","Ginger longhair").PerformClick();
                    var c=(Cat)typeof(PetWindow).GetField("buddy",flags).GetValue(form);
                    var a=(Cat)typeof(PetWindow).GetField("cat",flags).GetValue(form);
                    Test(c.Personality==Temper.Sleepy && c.Bed!=null && c.Bed.Pinned && c.Memory.Trust==1 &&
                        c.Memory.FavoriteActivity==Pose.Box && a.Memory.Trust==0 && a.Bed==null,
                        "restore companion after quitting in single mode and changing its coat");
                    a.Pin(); a.Pet();
                    rebuild.Invoke(form,null);
                    friends=Entry(menu,"猫伙伴","Companion").DropDownItems;
                    var home=Entry(friends,"伙伴的小窝","Companion home").DropDownItems;
                    Entry(home,"只清除伙伴的记忆","Forget companion habits only").PerformClick();
                    Test(c.Bed==null && !c.Memory.FavoriteActivity.HasValue && a.Bed.Pinned && a.Memory.Trust==1,
                        "clear companion without touching primary habits");
                    c.Pin();
                    Entry(friends,"单猫模式","One cat").PerformClick();
                    var primary=Entry(menu,"小窝与作息","Home and habits").DropDownItems;
                    Entry(primary,"清除所有小窝与习惯","Forget all homes and habits").PerformClick();
                    Test(Habits.Load(Path.Combine(root,"companion-habits.txt")).Favorite(0)==null && a.Bed==null,
                        "forget all also clears a dismissed companion");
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
                Rectangle bounds;
                IntPtr id=Windows.FrontFrame(h,Screen.PrimaryScreen.WorkingArea,out bounds);
                Test(id!=h && (id==IntPtr.Zero || !bounds.IsEmpty),"native frame probe returns bounds or no eligible window");
                bool upright=false,across=false;
                cat.Resize(area,.72,254); cat.SetWindow(firstWindow,panel); cat.VisitWindow();
                for(int i=0;i<200;i++)
                {
                    cat.Tick(.033); layer.Present(h,cat);
                    if (cat.PoseNow==Pose.Climb) upright=true;
                    if (cat.OnWindow && cat.PoseNow==Pose.Walk) across=true;
                }
                Test(!form.Visible && upright && across,"present rotated and horizontal frames on a hidden layered window");
                cat.Resize(area,.72,1100);
                cat.Firefly();
                bool pounced=false;
                for(int i=0;i<135;i++)
                {
                    cat.Tick(.033); layer.Present(h,cat);
                    if (cat.Toy && cat.PoseNow==Pose.Leap) pounced=true;
                }
                Test(!form.Visible && pounced && !cat.Toy,"left-facing toy expands and releases its transparent surface");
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
                WindowWalk();
                Playtime();
                Artwork();
                NewMoves();
                Daily();
                Friends();
                Toys();
                Footpaths();
                Attention();
                EarArtwork();
                LonghairArtwork();
                if (Array.IndexOf(args,"--shell")>=0) Shell();
                Console.WriteLine(passes+" checks passed");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
