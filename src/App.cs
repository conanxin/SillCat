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
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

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

    internal sealed class PetWindow : Form
    {
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly Stopwatch time = Stopwatch.StartNew();
        readonly bool zh = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        readonly string prefs = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "SillCat", "settings.txt");
        Screen screen;
        Cat cat;
        Icon badge;
        Layer layer;
        bool checkingJump;
        bool hidden, through, top, climbing = true, held, dragged, covered, classic;
        int size = 1, generation, reading;
        double last, nextCheck, nextRead, downX, downY;
        Point press, previous;
        string T(string chinese,string english) { return zh ? chinese : english; }

        internal PetWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = MinimizeBox = false;
            Text = "SillCat";
            ReadPreferences();
            screen = Screen.PrimaryScreen;
            cat = new Cat(screen.WorkingArea,Windows.Scale(screen,size),Environment.TickCount);
            cat.LongCoat=!classic;
            layer = new Layer(cat.Scale);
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
                    if (line=="coat=classic") classic=true;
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
                File.WriteAllLines(prefs,new string[]{ "coat="+(classic?"classic":"ginger"), "size="+size, "climb="+(climbing?1:0),
                    "top="+(top?1:0), "through="+(through?1:0) });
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

        void SelectCoat(bool useClassic)
        {
            if (classic==useClassic) return;
            classic=useClassic;
            cat.ChangeCoat(!classic);
            nextRead=0;
            Save();
        }

        void Play(Pose action)
        {
            if (hidden) Toggle();
            cat.Perform(action);
        }

        void MakeMenu()
        {
            while (menu.Items.Count>0) menu.Items[0].Dispose();
            var items = menu.Items;
            Add(items,T("过来走走","Go exploring"), delegate
            {
                if (hidden) Toggle();
                cat.Explore();
            },false);
            Add(items,T("打个盹","Stay asleep"),delegate { cat.Rest(!cat.Quiet); },cat.Quiet);
            if (!classic)
            {
                var actions=Add(items,T("小动作","Actions"),null,false);
                actions.Enabled=cat.PoseNow!=Pose.Leap && cat.PoseNow!=Pose.Carry;
                Add(actions.DropDownItems,T("伸个懒腰","Stretch"),delegate { Play(Pose.Stretch); },false);
                Add(actions.DropDownItems,T("翻个身","Roll over"),delegate { Play(Pose.Roll); },false);
                Add(actions.DropDownItems,T("舔舔毛","Groom"),delegate { Play(Pose.Groom); },false);
            }
            var coats=Add(items,T("外观","Appearance"),null,false).DropDownItems;
            Add(coats,T("长毛橘猫","Ginger longhair"),delegate { SelectCoat(false); },!classic);
            Add(coats,T("插画猫","Classic illustration"),delegate { SelectCoat(true); },classic);
            items.Add(new ToolStripSeparator());
            Add(items,T("把图标当台阶","Climb desktop icons"),delegate
            {
                climbing=!climbing;
                generation++;
                cat.SetSteps(new Point[0]);
                nextRead=0;
                Save();
            },climbing);
            Add(items,T("总在最前面","Always on top"),delegate
            {
                top=!top;
                Windows.Place(Handle,top);
                nextCheck=0;
                Save();
            },top);
            Add(items,T("鼠标穿透","Click through"),delegate
            {
                through=!through;
                Windows.ClickThrough(Handle,through);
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
            if (hidden) Hide();
            else
            {
                Show();
                Windows.Place(Handle,top);
                nextCheck=0;
                layer.Present(Handle,cat);
            }
        }

        void MoveTo(Screen device,double x)
        {
            screen=device;
            cat.Resize(screen.WorkingArea,Windows.Scale(screen,size),x);
            layer.Dispose();
            layer=new Layer(cat.Scale);
            generation++;
            nextRead=nextCheck=0;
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
                        if (climbing && request==generation) cat.SetSteps(icons);
                    });
                }
                catch (InvalidOperationException) { } // Already closing.
                finally { Interlocked.Exchange(ref reading,0); }
            });
        }

        void CheckDisplay()
        {
            Screen current=Array.Find(Screen.AllScreens,s=>s.DeviceName==screen.DeviceName) ?? Screen.PrimaryScreen;
            if (screen.DeviceName!=current.DeviceName || cat.Area!=current.WorkingArea ||
                Math.Abs(cat.Scale-Windows.Scale(current,size))>.001)
                MoveTo(current,cat.X);
            bool fullscreen=Windows.Covered(Handle,current.Bounds);
            covered=fullscreen || (!top && Windows.Covered(Handle,current.WorkingArea));
            if (covered && Visible) Hide();
            if (!covered)
            {
                if (WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
                if (!Visible) Show();
                Windows.Place(Handle,top);
            }
        }

        void Frame(object sender, EventArgs args)
        {
            double now=time.Elapsed.TotalSeconds, dt=Cat.Limit(now-last,0,.09);
            last=now;
            if (hidden) { timer.Interval=300; return; }
            if (!held && !menu.Visible && now>=nextCheck)
            {
                nextCheck=now+.48;
                CheckDisplay();
            }
            if (covered || menu.Visible) { timer.Interval=180; return; }
            if (climbing && !held && now>=nextRead)
            {
                nextRead=now+7;
                RefreshSteps();
            }
            Point cursor=Cursor.Position;
            if (held)
            {
                timer.Interval=24;
                if ((Control.MouseButtons & MouseButtons.Left)==0) FinishDrag(cursor);
                else
                {
                    Track(cursor);
                    if (dragged) cat.Tick(dt);
                }
            }
            else
            {
                if (cursor!=previous && !through && Math.Abs(cursor.X-cat.X)<120*cat.Scale &&
                    Math.Abs(cursor.Y-cat.Y)<120*cat.Scale && Desktop.CanPlay(cursor,Handle))
                    cat.Notice(cursor);
                previous=cursor;
                // Refresh once when the cat looks up. Reuse an in-flight geometry read.
                // The animation thread never waits on Explorer.
                if (cat.Looking && !checkingJump && climbing)
                {
                    checkingJump=true;
                    RefreshSteps();
                    nextRead=now+7;
                }
                if (!cat.Looking) checkingJump=false;
                cat.Tick(dt);
                timer.Interval=cat.PoseNow==Pose.Nap ? 100 : cat.PoseNow==Pose.Watch ? 62 : 31;
            }
            layer.Present(Handle,cat);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button==MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
                return;
            }
            if (e.Button!=MouseButtons.Left) return;
            press=Cursor.Position;
            downX=cat.X; downY=cat.Y;
            held=Capture=true;
            dragged=false;
        }

        void Track(Point p)
        {
            int dx=p.X-press.X, dy=p.Y-press.Y;
            dragged=dragged || Math.Abs(dx)+Math.Abs(dy)>=5;
            if (dragged) cat.Carry(downX+dx,downY+dy);
        }

        void FinishDrag(Point cursor)
        {
            if (!held) return;
            Track(cursor);
            held=Capture=false;
            if (!dragged) cat.Pet();
            else
            {
                Screen next=Screen.FromPoint(cursor);
                if (next.DeviceName!=screen.DeviceName)
                {
                    MoveTo(next,cursor.X);
                    cat.Carry(cursor.X,cursor.Y+52*cat.Scale);
                }
                cat.Release();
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
