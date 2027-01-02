using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SillCat
{
    internal static class Windows
    {
        internal const int Layered=0x80000, Tool=0x80, Pass=0x20, NoActivate=0x08000000;
        const int Style=-20;
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int command);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after,
            int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, int flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Bounds rect);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr icon);
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds { internal int left,top,right,bottom; }

        delegate bool Visit(IntPtr h,IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out Bounds value,int size);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out int value,int size);

        // Pick the frontmost ordinary window on this display. Skip shell surfaces,
        // tools and hidden desktops. No title, process name or client pixels are read.
        internal static IntPtr FrontFrame(IntPtr self,Rectangle area,out Rectangle bounds)
        {
            IntPtr chosen=IntPtr.Zero;
            Rectangle visible=Rectangle.Empty;
            EnumWindows(delegate(IntPtr h,IntPtr ignored)
            {
                const int caption=0xc00000, resize=0x40000;
                if (h==self || !IsWindowVisible(h) || IsIconic(h) ||
                    (GetWindowLong(h,Style)&(Tool|NoActivate|Pass))!=0) return true;
                int style=GetWindowLong(h,-16);
                if ((style&caption)!=caption && (style&resize)==0) return true;
                if (Desktop.IsShell(h)) return true;
                int cloaked;
                if (DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0) return true;
                Bounds r;
                if (DwmGetWindowAttribute(h,9,out r,16)!=0 && !GetWindowRect(h,out r)) return true;
                var rect=Rectangle.FromLTRB(r.left,r.top,r.right,r.bottom);
                var overlap=Rectangle.Intersect(area,rect);
                if (overlap.Width<90 || overlap.Height<32) return true;
                if (IsZoomed(h)) return false;
                chosen=h;
                visible=rect;
                return false;
            },IntPtr.Zero);
            bounds=visible;
            return chosen;
        }

        internal static void ClickThrough(IntPtr h, bool enabled)
        {
            int style = GetWindowLong(h,Style);
            SetWindowLong(h,Style, enabled ? style | Pass : style & ~Pass);
        }
        internal static bool Passes(IntPtr h) { return (GetWindowLong(h,Style) & Pass)!=0; }

        // Insert just above the desktop icon host, below normal application windows.
        // Re-resolve after Win+D and shell restarts. Never reparent into Explorer.
        internal static void Place(IntPtr h, bool top, IntPtr companion=default(IntPtr))
        {
            const uint flags = 0x0013; // SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE
            bool above = (GetWindowLong(h,Style) & 8) != 0;
            if (top)
            {
                if (!above) SetWindowPos(h,new IntPtr(-1),0,0,0,0,flags);
                return;
            }
            if (above) SetWindowPos(h,new IntPtr(-2),0,0,0,0,flags);
            IntPtr list = Desktop.ListWindow();
            IntPtr root = list == IntPtr.Zero ? GetShellWindow() : GetAncestor(list,2);
            if (root == IntPtr.Zero) return;
            IntPtr before = GetWindow(root,3); // GW_HWNDPREV
            if (before == h || (companion!=IntPtr.Zero && before==companion && GetWindow(companion,3)==h)) return;
            if (before != IntPtr.Zero && (GetWindowLong(before,Style) & 8) != 0) before=IntPtr.Zero;
            SetWindowPos(h,before,0,0,0,0,flags);
        }

        internal static double Scale(Screen screen, int size)
        {
            var p=new Point(screen.Bounds.Left+5,screen.Bounds.Top+5);
            uint x,y;
            if (GetDpiForMonitor(MonitorFromPoint(p,2),0,out x,out y) != 0) x=96;
            return Cat.Limit(x/96.0, .75, 4.0) * new double[]{.51,.72,.99}[size];
        }

        internal static bool Covered(IntPtr cat, Rectangle area)
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero || h == cat || Desktop.IsShell(h)) return false;
            Bounds r;
            return GetWindowRect(h,out r) && r.left <= area.Left && r.top <= area.Top &&
                   r.right >= area.Right && r.bottom >= area.Bottom;
        }
    }
}
