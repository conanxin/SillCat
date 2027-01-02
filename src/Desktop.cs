using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;

namespace SillCat
{
    // Only the shell's desktop list is eligible. Never walk Explorer folder windows.
    internal static class Desktop
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr previous, string name, string title);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr h, StringBuilder b, int n);

        internal static string Class(IntPtr h)
        {
            var b = new StringBuilder(80);
            GetClassName(h, b, b.Capacity);
            return b.ToString();
        }

        internal static bool IsShell(IntPtr window)
        {
            string name = Class(window);
            return name == "WorkerW" || name == "Progman";
        }

        internal static bool CanPlay(Point p, IntPtr cat, IntPtr companion=default(IntPtr))
        {
            IntPtr h = GetAncestor(WindowFromPoint(p), 2); // GA_ROOT
            return h == cat || (companion!=IntPtr.Zero && h==companion) || IsShell(h);
        }

        internal static IntPtr ListWindow()
        {
            foreach (string kind in new string[] { "Progman", "WorkerW" })
            {
                IntPtr host = IntPtr.Zero;
                while ((host = FindWindowEx(IntPtr.Zero, host, kind, null)) != IntPtr.Zero)
                {
                    IntPtr view = FindWindowEx(host, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (view == IntPtr.Zero) continue;
                    IntPtr list = FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
                    if (list != IntPtr.Zero && IsWindowVisible(list)) return list;
                }
            }
            return IntPtr.Zero;
        }

        // Invoke from an MTA worker. Only cache screen rectangles, never item names or paths.
        internal static Point[] ReadSteps()
        {
            IntPtr handle = ListWindow();
            if (handle == IntPtr.Zero) return new Point[0];
            AutomationElement list = AutomationElement.FromHandle(handle);
            var request = new CacheRequest();
            request.AutomationElementMode = AutomationElementMode.None;
            request.Add(AutomationElement.BoundingRectangleProperty);
            var onDesktop = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem);
            var points = new List<Point>();
            using (request.Activate())
            {
                foreach (AutomationElement item in list.FindAll(TreeScope.Children, onDesktop))
                {
                    var rect = item.Cached.BoundingRectangle;
                    if (rect.IsEmpty || rect.Width < 10 || rect.Height < 10 || rect.Width > 640) continue;
                    points.Add(new Point((int)Math.Round(rect.Left + rect.Width / 2),
                                         (int)Math.Round(rect.Top + 2)));
                }
            }
            return points.ToArray();
        }
    }
}
