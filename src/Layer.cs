using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SillCat
{
    // One reusable, top-down, premultiplied BGRA surface. No screen capture.
    internal sealed class Layer : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Header
        {
            internal int size, width, height;
            internal ushort planes, bpp;
            internal int compression, bytes, xppm, yppm, colors, important;
        }
        [StructLayout(LayoutKind.Sequential, Pack=1)]
        struct Blend { internal byte op, flags, opacity, alpha; }
        [DllImport("gdi32.dll", SetLastError=true)]
        static extern IntPtr CreateCompatibleDC(IntPtr src);
        [DllImport("gdi32.dll", SetLastError=true)]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref Header info, uint usage,
                                             out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr item);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dest, ref Point p, ref Size size,
                                               IntPtr src, ref Point zero, int key, ref Blend b, int mode);
        IntPtr dc, dib, old;
        Bitmap pixels;
        Graphics graphics;
        Size size;
        double scale;
        readonly Longhair art=new Longhair();
        internal Layer(double scale)
        {
            this.scale = scale;
            // Allocate the maximum rotated span once, but present only the used rectangle.
            int span=(int)Math.Ceiling(Math.Sqrt(Longhair.Width*Longhair.Width+Longhair.Height*Longhair.Height)*scale)+4;
            size = new Size(Math.Max(span,(int)Math.Ceiling(Longhair.ToyWidth*scale)+4),span);
            var header = new Header { size = 40, width = size.Width, height = -size.Height, planes = 1, bpp = 32 };
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) throw new Win32Exception();
                IntPtr bits;
                dib = CreateDIBSection(dc, ref header, 0, out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero) throw new Win32Exception();
                old = SelectObject(dc,dib);
                if (old == IntPtr.Zero) throw new Win32Exception();
                pixels = new Bitmap(size.Width, size.Height, size.Width*4, PixelFormat.Format32bppPArgb, bits);
                graphics = Graphics.FromImage(pixels);
            }
            catch { Dispose(); throw; }
        }

        internal void Present(IntPtr handle, Cat cat)
        {
            double angle=cat.Turn*Math.PI*.5;
            double cos=Math.Cos(angle), sin=Math.Sin(angle);
            int w=cat.Wide?Longhair.ToyWidth:Longhair.Width, h=Longhair.Height, px=Longhair.Pivot, py=Longhair.Floor;
            double pivot=cat.DrawingFace>0 ? px*cos+py*sin : (w-px)*cos+(h-py)*sin;
            int x=(int)Math.Round(pivot*scale)+1, y=(int)Math.Round(((w-px)*sin+py*cos)*scale)+1;
            var used=new Size((int)Math.Ceiling((w*cos+h*sin)*scale)+2,
                              (int)Math.Ceiling((h*cos+w*sin)*scale)+2);
            var dest = new Point((int)Math.Round(cat.X)-x,(int)Math.Round(cat.Y)-y);
            graphics.Clear(Color.Transparent);
            art.Draw(graphics,x,y,cat);
            graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            Point zero=Point.Empty;
            var blend=new Blend { opacity=255, alpha=1 };
            if (!UpdateLayeredWindow(handle,IntPtr.Zero,ref dest,ref used,dc,ref zero,0,ref blend,2))
                throw new Win32Exception();
        }

        public void Dispose()
        {
            art.Dispose();
            if (graphics != null) { graphics.Dispose(); graphics=null; }
            if (pixels != null) { pixels.Dispose(); pixels=null; }
            if (old != IntPtr.Zero) { SelectObject(dc,old); old=IntPtr.Zero; }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib=IntPtr.Zero; }
            if (dc != IntPtr.Zero) { DeleteDC(dc); dc=IntPtr.Zero; }
        }
    }
}
