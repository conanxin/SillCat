using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;

[assembly: AssemblyTitle("SillCat")]
[assembly: AssemblyDescription("A little cat on the Windows desktop")]
[assembly: AssemblyVersion("0.8.0.0")]
[assembly: AssemblyFileVersion("0.8.0.0")]

namespace SillCat
{
    internal static class App
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (var single = new Mutex(true, @"Local\SillCat.Desktop.1", out first))
            {
                if (!first) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var window = new PetWindow()) Application.Run(window);
            }
        }
    }

    internal sealed partial class PetWindow : Form
    {
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly Stopwatch time = Stopwatch.StartNew();
        readonly bool zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        readonly string prefs, habits, buddyHabits;
        readonly Habits buddyMemory;
        Temper buddyTemper;
        Temper personality;
        double nextSave;
        bool sampled, walkWindows, playful=true, noticeIcons=true;
        double nextFrameRead;
        Screen screen;
        Cat cat;
        Icon badge;
        Layer layer;
        bool checkingJump;
        bool hidden, through, top, climbing = true, held, dragged, covered;
        Look coat;
        int size = 1, generation, reading;
        double last, nextCheck, nextRead, downX, downY;
        Point press, previous;
        string T(string chinese,string english) { return zh ? chinese : english; }

        internal PetWindow(string directory=null)
        {
            if (directory==null) directory=Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),"SillCat");
            prefs=Path.Combine(directory,"settings.txt");
            habits=Path.Combine(directory,"habits.txt");
            buddyHabits=Path.Combine(directory,"companion-habits.txt");
            buddyMemory=Habits.Load(buddyHabits);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = MinimizeBox = false;
            Text = "SillCat";
            ReadPreferences();
            screen = Screen.PrimaryScreen;
            cat = new Cat(screen.WorkingArea,Windows.Scale(screen,size),Environment.TickCount);
            cat.ChangeCoat(coat);
            cat.Playful=playful;
            cat.Personality=personality;
            cat.Memory=Habits.Load(habits);
            cat.Display=DisplayIndex(screen);
            cat.Hour=DateTime.Now.Hour;
            cat.FollowEyes=gaze;
            cat.NoticesIcons=noticeIcons;
            cat.DailyRhythm=rhythm;
            layer = new Layer(cat.Scale);
            ConfigureBuddy(companionLook);
            using (var b = Art.Badge(40))
            {
                IntPtr handle = b.GetHicon();
                try { using (var temp = Icon.FromHandle(handle)) badge=(Icon)temp.Clone(); }
                finally { Windows.DestroyIcon(handle); }
            }
            Icon = badge;
            tray.Icon = badge;
            tray.Text = T("窗台猫  ·  右键打开菜单","SillCat  ·  Right-click for controls");
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { if (hidden) Toggle(); else cat.Pet(); }
            };
            menu.Opening += delegate(System.Object sender, System.ComponentModel.CancelEventArgs e)
            {
                MakeMenu();
                e.Cancel = false;
            };
            menu.ShowImageMargin = true;
            timer.Interval = 33;
            timer.Tick += Frame;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p=base.CreateParams;
                p.ExStyle |= Windows.Layered | Windows.Tool | Windows.NoActivate;
                if (through) p.ExStyle |= Windows.Pass;
                return p;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            tray.Visible = true;
            ShowBuddy();
            Windows.Place(Handle,top);
            layer.Present(Handle,cat);
            last=time.Elapsed.TotalSeconds;
            timer.Start();
        }

        void ReadPreferences()
        {
            try
            {
                if (!File.Exists(prefs)) return;
                foreach (string line in File.ReadAllLines(prefs))
                {
                    if (line=="buddy=ginger") companionLook=Look.Ginger;
                    if (line=="buddy=blue") companionLook=Look.Blue;
                    if (line=="buddy=ragdoll") companionLook=Look.Ragdoll;
                    if (line=="gaze=0") gaze=false;
                    if (line=="rhythm=0") rhythm=false;
                    if (line=="windows=1") walkWindows=true;
                    if (line=="noticeIcons=0") noticeIcons=false;
                    if (line=="play=0") playful=false;
                    if (line=="coat=classic") coat=Look.Classic;
                    if (line=="coat=blue") coat=Look.Blue;
                    if (line=="coat=ragdoll") coat=Look.Ragdoll;
                    if (line=="coat=ginger") coat=Look.Ginger;
                    if (line=="buddyTemper=Shy") buddyTemper=Temper.Shy;
                    if (line=="buddyTemper=Sleepy") buddyTemper=Temper.Sleepy;
                    if (line=="temper=Shy") personality=Temper.Shy;
                    if (line=="temper=Sleepy") personality=Temper.Sleepy;
                    if (line=="size=0") size=0;
                    if (line=="size=2") size=2;
                    if (line=="climb=0") climbing=false;
                    if (line=="top=1") top=true;
                    if (line=="through=1") through=true;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(prefs));
                File.WriteAllLines(prefs,new string[]{ "coat="+coat.ToString().ToLowerInvariant(), "size="+size, "climb="+(climbing?1:0),
                    "top="+(top?1:0), "through="+(through?1:0), "temper="+personality,
                    "buddyTemper="+buddyTemper,
                    "buddy="+(companionLook.HasValue?companionLook.Value.ToString().ToLowerInvariant():"off"),
                    "gaze="+(gaze?1:0),"rhythm="+(rhythm?1:0),
                    "noticeIcons="+(noticeIcons?1:0),
                    "windows="+(walkWindows?1:0), "play="+(playful?1:0) });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        ToolStripMenuItem Add(ToolStripItemCollection items, string name, Action action, bool check)
        {
            var item = new ToolStripMenuItem(name);
            if (action!=null) item.Click += delegate { action(); };
            item.Checked=check;
            items.Add(item);
            return item;
        }

        void SelectCoat(Look look)
        {
            if (coat==look) return;
            coat=look;
            cat.ChangeCoat(coat);
            nextRead=0;
            Save();
        }

        void Play(Pose action)
        {
            if (hidden) Toggle();
            cat.Perform(action);
        }

        void MakePlayMenu(ToolStripItemCollection items)
        {
            var sub=Add(items,T("玩耍与窗口","Play and windows"),null,false).DropDownItems;
            Add(sub,T("放一只萤火虫","Release a firefly"),delegate
            {
                if (hidden) Toggle();
                cat.Firefly();
            },false).Enabled=cat.CanPlay;
            Add(sub,T("主动追逐和玩耍","Chase and play on its own"),delegate
            {
                playful=!playful;
                cat.Playful=playful;
                if (!playful) cat.StopPlay();
                if (buddy!=null)
                {
                    buddy.Playful=playful;
                    if (!playful) buddy.StopPlay();
                }
                Save();
            },playful);
            Add(sub,T("留意图标变化","Notice icon changes"),delegate
            {
                noticeIcons=!noticeIcons;
                cat.NoticesIcons=noticeIcons;
                if (buddy!=null) buddy.NoticesIcons=noticeIcons;
                Save();
            },noticeIcons).Enabled=climbing && playful;
            MakeDailyMenu(sub);
            sub.Add(new ToolStripSeparator());
            Add(sub,T("沿窗口散步","Walk on windows"),delegate
            {
                walkWindows=!walkWindows;
                if (!walkWindows) cat.SetWindow(IntPtr.Zero,Rectangle.Empty);
                nextFrameRead=0;
                Save();
            },walkWindows);
            Add(sub,T("现在去窗沿","Climb a window now"),delegate
            {
                if (hidden) Toggle();
                cat.VisitWindow();
            },cat.Visiting).Enabled=walkWindows && cat.CanVisit;
        }

        void ReadFrame()
        {
            Rectangle bounds;
            IntPtr id=Windows.FrontFrame(Handle,cat.Area,out bounds);
            cat.SetWindow(id,bounds);
        }

        void MakeHabitsMenu(ToolStripItemCollection items)
        {
            var choices=Add(items,T("性格","Personality"),null,false).DropDownItems;
            string[] names={ T("好奇","Curious"),T("慢热","Shy"),T("慵懒","Sleepy") };
            for (int i=0;i<names.Length;i++)
            {
                Temper chosen=(Temper)i;
                Add(choices,names[i],delegate { personality=cat.Personality=chosen; Save(); },chosen==personality);
            }

            var sub=Add(items,T("小窝与作息","Home and habits"),null,false).DropDownItems;
            var bed=cat.Bed;
            string home=bed==null ? T("还在挑地方","Still choosing a spot") :
                (bed.Pinned?T("你选的","Pinned"):T("常睡的","Favorite"))+
                (bed.Ledge?T("图标"," ledge"):T("窗台"," floor spot"));
            Add(sub,home,null,false).Enabled=false;
            int start=cat.Hour/4*4, bias=cat.Memory.Bias(cat.Hour);
            string rhythm=bias>0?T("爱打盹","Restful"):bias<0?T("爱走动","Active"):T("随性","No preference");
            string bond=cat.Memory.Trust>=7?T("亲昵","Close"):cat.Memory.Trust>=3?T("熟悉","Familiar"):T("初识","New");
            Add(sub,start.ToString("00")+"–"+(start+4).ToString("00")+"   "+rhythm+"  ·  "+bond,null,false).Enabled=false;
            sub.Add(new ToolStripSeparator());
            Add(sub,T("回窝打盹","Nap at home"),delegate
            {
                if (hidden) Toggle();
                cat.ReturnHome();
            },cat.Returning).Enabled=bed!=null && (cat.CanChooseSpot || cat.OnWindow);
            Add(sub,T("把这里设为小窝","Make this spot home"),delegate { cat.Pin(); },false).Enabled=cat.CanChooseSpot;
            Add(sub,T("让它自己选","Let the cat choose"),delegate
            {
                cat.Memory.Unpin(cat.Display);
            },bed==null || !bed.Pinned).Enabled=bed!=null && bed.Pinned;
            sub.Add(new ToolStripSeparator());
            Add(sub,T("清除所有小窝与习惯","Forget all homes and habits"),delegate
            {
                cat.Forget();
                if (buddy!=null) buddy.Forget();
                else buddyMemory.Clear();
                buddyMemory.Save(buddyHabits);
                cat.Memory.Save(habits);
            },false);
        }

        void MakeMenu()
        {
            while (menu.Items.Count>0) menu.Items[0].Dispose();
            var items = menu.Items;
            Add(items,T("过来走走","Go exploring"), delegate
            {
                if (hidden) Toggle();
                cat.RequestExplore();
            },false);
            Add(items,T("打个盹","Stay asleep"),delegate { cat.RequestRest(!cat.Quiet); },cat.Quiet);
            if (cat.UsesSheets)
            {
                var actions=Add(items,T("小动作","Actions"),null,false);
                actions.Enabled=cat.CanInterrupt;
                Add(actions.DropDownItems,T("打哈欠","Yawn"),delegate { Play(Pose.Yawn); },false);
                Add(actions.DropDownItems,T("挠挠耳朵","Scratch an ear"),delegate { Play(Pose.Scratch); },false);
                Add(actions.DropDownItems,T("晒太阳","Bask in the sun"),delegate { Play(Pose.Bask); },false);
                actions.DropDownItems.Add(new ToolStripSeparator());
                Add(actions.DropDownItems,T("转个身","Turn around"),delegate { Play(Pose.Pivot); },false);
                Add(actions.DropDownItems,T("闻一闻","Sniff the air"),delegate { Play(Pose.Sniff); },false);
                Add(actions.DropDownItems,T("回头看看","Look back"),delegate { Play(Pose.Glance); },false);
                Add(actions.DropDownItems,T("听一听","Listen"),delegate { Play(Pose.Listen); },false);
                Add(actions.DropDownItems,T("侧卧小睡","Nap on one side"),delegate { Play(Pose.Sprawl); },false);
                actions.DropDownItems.Add(new ToolStripSeparator());
                Add(actions.DropDownItems,T("伸个懒腰","Stretch"),delegate { Play(Pose.Stretch); },false);
                Add(actions.DropDownItems,T("翻个身","Roll over"),delegate { Play(Pose.Roll); },false);
                Add(actions.DropDownItems,T("舔舔毛","Groom"),delegate { Play(Pose.Groom); },false);
            }
            if (cat.UsesSheets) MakeCareMenu(items,cat);
            MakeCompanionMenu(items);
            MakePlayMenu(items);
            MakeHabitsMenu(items);
            var coats=Add(items,T("外观","Appearance"),null,false).DropDownItems;
            Add(coats,T("长毛橘猫","Ginger longhair"),delegate { SelectCoat(Look.Ginger); },coat==Look.Ginger);
            Add(coats,T("英短蓝猫","British Blue"),delegate { SelectCoat(Look.Blue); },coat==Look.Blue);
            Add(coats,T("海豹双色布偶","Seal bicolor Ragdoll"),delegate { SelectCoat(Look.Ragdoll); },coat==Look.Ragdoll);
            Add(coats,T("插画猫","Classic illustration"),delegate { SelectCoat(Look.Classic); },coat==Look.Classic);
            items.Add(new ToolStripSeparator());
            Add(items,T("把图标当台阶","Climb desktop icons"),delegate
            {
                climbing=!climbing;
                generation++;
                cat.SetSteps(new Point[0]);
                if (buddy!=null) buddy.SetSteps(new Point[0]);
                nextRead=0;
                Save();
            },climbing);
            Add(items,T("总在最前面","Always on top"),delegate
            {
                top=!top;
                Windows.Place(Handle,top);
                ShowBuddy();
                nextCheck=0;
                Save();
            },top);
            Add(items,T("鼠标穿透","Click through"),delegate
            {
                through=!through;
                PointerLeft();
                sampled=false;
                Windows.ClickThrough(Handle,through);
                if (companion!=null) companion.SetPass(through);
                Save();
            },through);
            var sizes = Add(items,T("大小","Size"),null,false).DropDownItems;
            string[] labels = { T("小","Small"),T("中","Medium"),T("大","Large") };
            for (int i=0;i<3;++i)
            {
                int choice=i;
                Add(sizes,labels[i],delegate { size=choice; MoveTo(screen,cat.X); Save(); },size==choice);
            }
            if (Screen.AllScreens.Length>1)
            {
                var screens = Add(items,T("移到显示器","Move to display"),null,false).DropDownItems;
                int n=0;
                foreach (Screen device in Screen.AllScreens)
                {
                    Screen target=device;
                    string label=(++n)+"   "+target.Bounds.Width+" × "+target.Bounds.Height;
                    Add(screens,label,delegate { MoveTo(target,target.WorkingArea.Left+target.WorkingArea.Width*.4); },
                        target.DeviceName==screen.DeviceName);
                }
            }
            items.Add(new ToolStripSeparator());
            Add(items,hidden?T("显示窗台猫","Show SillCat"):T("暂时隐藏","Hide"),Toggle,false);
            Add(items,T("退出窗台猫","Quit SillCat"),Close,false);
        }

        void Toggle()
        {
            hidden=!hidden;
            PointerLeft();
            nextFrameRead=0;
            if (hidden) { Hide(); ShowBuddy(); }
            else
            {
                Show();
                Windows.Place(Handle,top);
                ShowBuddy();
                nextCheck=0;
                layer.Present(Handle,cat);
            }
        }

        static int DisplayIndex(Screen device)
        {
            return Math.Max(0,Array.FindIndex(Screen.AllScreens,s=>s.DeviceName==device.DeviceName));
        }

        void MoveTo(Screen device,double x)
        {
            screen=device;
            cat.Display=DisplayIndex(screen);
            sampled=false;
            cat.Resize(screen.WorkingArea,Windows.Scale(screen,size),x);
            layer.Dispose();
            layer=new Layer(cat.Scale);
            if (buddy!=null) ResetBuddy();
            generation++;
            nextFrameRead=nextRead=nextCheck=0;
        }

        void RefreshSteps()
        {
            if (Interlocked.CompareExchange(ref reading,1,0)!=0) return;
            int request=generation;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Point[] icons;
                try { icons=Desktop.ReadSteps(); }
                catch (Exception) { icons=new Point[0]; } // Explorer may be rebuilding its view.
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (climbing && request==generation)
                        {
                            cat.SetSteps(icons,true);
                            if (buddy!=null) buddy.SetSteps(icons,true);
                        }
                    });
                }
                catch (InvalidOperationException) { } // Already closing.
                finally { Interlocked.Exchange(ref reading,0); }
            });
        }

        void CheckDisplay()
        {
            Screen current=Array.Find(Screen.AllScreens,s=>s.DeviceName==screen.DeviceName) ?? Screen.PrimaryScreen;
            cat.Hour=DateTime.Now.Hour;
            if (buddy!=null) buddy.Hour=cat.Hour;
            if (screen.DeviceName!=current.DeviceName || cat.Display!=DisplayIndex(current) || cat.Area!=current.WorkingArea ||
                Math.Abs(cat.Scale-Windows.Scale(current,size))>.001)
                MoveTo(current,cat.X);
            bool fullscreen=Windows.Covered(Handle,current.Bounds);
            covered=fullscreen || (!top && Windows.Covered(Handle,current.WorkingArea));
            if (covered && Visible) Hide();
            if (!covered)
            {
                if (WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
                if (!Visible) Show();
                Windows.Place(Handle,top,companion!=null && companion.IsHandleCreated?companion.Handle:IntPtr.Zero);
            }
            ShowBuddy();
        }

        void Frame(object sender, EventArgs args)
        {
            double now=time.Elapsed.TotalSeconds, dt=Cat.Limit(now-last,0,.09);
            last=now;
            if ((cat.Memory.Dirty || buddyMemory.Dirty) && now>=nextSave)
            {
                cat.Memory.Save(habits);
                buddyMemory.Save(buddyHabits);
                nextSave=now+5;
            }
            if (hidden) { sampled=false; timer.Interval=300; return; }
            if (!held && !menu.Visible && now>=nextCheck)
            {
                nextCheck=now+.48;
                CheckDisplay();
            }
            if (covered || menu.Visible)
            {
                PointerLeft();
                sampled=false; nextFrameRead=0; timer.Interval=180;
                return;
            }
            if (walkWindows && !held && now>=nextFrameRead)
            {
                ReadFrame();
                nextFrameRead=now+(cat.Visiting?.08:.48);
            }
            if (climbing && !held && now>=nextRead)
            {
                nextRead=now+7;
                RefreshSteps();
            }
            Point cursor=Cursor.Position;
            if (held)
            {
                sampled=false;
                timer.Interval=24;
                if ((Control.MouseButtons & MouseButtons.Left)==0) FinishDrag(cursor);
                else
                {
                    Track(cursor);
                    if (dragged) heldCat.Tick(dt);
                }
            }
            else
            {
                if (sampled && dt>0 && cursor!=previous && !through)
                {
                    bool close=Nearby(cat,cursor) || (buddy!=null && Nearby(buddy,cursor));
                    bool available=close && Desktop.CanPlay(cursor,Handle,companion==null?IntPtr.Zero:companion.Handle);
                    double dx=cursor.X-previous.X, dy=cursor.Y-previous.Y;
                    double speed=Math.Sqrt(dx*dx+dy*dy)/(cat.Scale*dt);
                    cat.Pointer(cursor,speed,available);
                    if (buddy!=null) buddy.Pointer(cursor,speed,available);
                }
                previous=cursor;
                sampled=true;
                // Refresh once when the cat looks up. Reuse an in-flight geometry read.
                // The animation thread never waits on Explorer.
                bool looking=cat.Looking || (buddy!=null && buddy.Looking);
                if (looking && !checkingJump && climbing)
                {
                    checkingJump=true;
                    RefreshSteps();
                    nextRead=now+7;
                }
                if (!looking) checkingJump=false;
                if (pair==null) cat.Tick(dt);
                else pair.Tick(dt);
                timer.Interval=buddy==null?Interval(cat):Math.Min(Interval(cat),Interval(buddy));
            }
            layer.Present(Handle,cat);
            if (companion!=null) companion.DrawPet(buddy);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            BeginPress(cat,e);
        }

        void BeginPress(Cat pet, MouseEventArgs e)
        {
            if (held) return;
            if (e.Button==MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
                return;
            }
            if (e.Button!=MouseButtons.Left) return;
            press=Cursor.Position;
            heldCat=pet;
            downX=pet.X; downY=pet.Y;
            held=Capture=true;
            dragged=false;
        }

        void Track(Point p)
        {
            int dx=p.X-press.X, dy=p.Y-press.Y;
            dragged=dragged || Math.Abs(dx)+Math.Abs(dy)>=5;
            if (dragged) heldCat.Carry(downX+dx,downY+dy);
        }

        void FinishDrag(Point cursor)
        {
            if (!held) return;
            Track(cursor);
            held=Capture=false;
            Cat pet=heldCat; heldCat=null;
            if (!dragged) pet.Pet();
            else
            {
                Screen next=Screen.FromPoint(cursor);
                if (next.DeviceName!=screen.DeviceName)
                {
                    MoveTo(next,pet==cat ? cursor.X : next.WorkingArea.Left+next.WorkingArea.Width*.4);
                    pet.Carry(cursor.X,cursor.Y+52*pet.Scale);
                }
                if (walkWindows) ReadFrame();
                pet.Release();
            }
            nextCheck=0;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button==MouseButtons.Left) FinishDrag(Cursor.Position);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (companion!=null) companion.Dispose();
                if (cat!=null) cat.Memory.Save(habits);
                if (buddyMemory!=null) buddyMemory.Save(buddyHabits);
                tray.Visible=false;
                tray.Dispose();
                menu.Dispose();
                if (badge!=null) badge.Dispose();
                if (layer!=null) layer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
