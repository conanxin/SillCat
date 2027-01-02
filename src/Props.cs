using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SillCat
{
    // Hand-drawn props share the cat's scale and paw origin. Paint behind
    // the fur first and then in front of it, so the bowl and box have depth.
    internal static class Props
    {
        static Color C(int rgb) { return Color.FromArgb(unchecked((int)0xff000000)|rgb); }
        static void Oval(Graphics g,int color,float x,float y,float w,float h)
        {
            using (var b=new SolidBrush(C(color))) g.FillEllipse(b,x,y,w,h);
        }
        static void Poly(Graphics g,int color,params int[] coords)
        {
            var p=new Point[coords.Length/2];
            for(int i=0;i<p.Length;++i) p[i]=new Point(coords[i*2],coords[i*2+1]);
            using (var b=new SolidBrush(C(color))) g.FillPolygon(b,p);
        }
        static void Line(Graphics g,int color,float width,int x,int y,int endX,int endY)
        {
            using (var pen=new Pen(C(color),width))
            {
                pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawLine(pen,x,y,endX,endY);
            }
        }
        static void Paw(Graphics g,int color,int x,int y,float s)
        {
            var state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(s,s);g.RotateTransform(-12);
            Oval(g,color,-8,-3,16,12);
            Oval(g,color,-12,-8,5,7);Oval(g,color,7,-8,5,7);
            Oval(g,color,-6,-13,5,8);Oval(g,color,1,-13,5,8);
            g.Restore(state);
        }
        static void Dish(Graphics g,double t,bool front)
        {
            g.TranslateTransform(86,0);
            if (!front)
            {
                Oval(g,0x377d82,-34,-27,68,16);
                Oval(g,0xe3fff0,-33,-27,66,14);
                Oval(g,0x23545e,-30,-25,60,10);
                int count=16-(int)(16*Cat.Limit((t-.22)/.56,0,1));
                for(int i=0;i<count;i++)
                {
                    int x=(i*19)%49-25, y=-25-i/6*3;
                    Oval(g,0x71351e,x,y,8,6);
                    Oval(g,i%2==0?0xea9548:0xfbbc67,x,y,7,4);
                    Oval(g,0xffdf94,x+1,y+.4f,3,1.4f);
                }
                return;
            }
            using (var body=new GraphicsPath())
            using (var glaze=new LinearGradientBrush(new Rectangle(-35,-21,70,21),
                C(0x29999a),C(0x155e72),90))
            {
                body.AddBezier(-34,-20,-32,-3,-21,0,0,0);
                body.AddBezier(0,0,22,0,32,-3,34,-20);
                body.AddBezier(34,-20,20,-12,-20,-12,-34,-20);
                g.FillPath(glaze,body);
            }
            using (var rim=new Pen(C(0xbff4dd),2.8f))
                g.DrawBezier(rim,-33,-20,-24,-13,24,-13,33,-20);
            Oval(g,0xfcf3ce,-6,-12,14,8);
            Poly(g,0xfcf3ce,-5,-8,-11,-12,-11,-4);
            Oval(g,0x195d68,3,-10,2.5f,2.5f);
            Line(g,0x7dd1c8,2,-27,-14,-24,-10);
        }
        static void Carton(Graphics g,bool front)
        {
            if (!front)
            {
                Poly(g,0xbb7545,-71,-65,-56,-84,72,-84,83,-67,79,-4,-63,-4);
                Poly(g,0x865035,-69,-64,-55,-81,69,-81,82,-64);
                Poly(g,0xe3a465,-56,-83,-65,-102,60,-102,72,-83);
                Line(g,0xffdb96,2,-64,-102,60,-102);
                Poly(g,0xdea05c,-69,-64,-55,-83,-83,-91,-101,-70);
                Poly(g,0xd19559,71,-83,82,-66,105,-75,96,-91);
                return;
            }
            using (var kraft=new LinearGradientBrush(new Rectangle(-72,-65,143,66),
                C(0xffcf8e),C(0xd58c50),80))
                g.FillPolygon(kraft,new[]{new Point(-70,-63),new Point(59,-63),new Point(56,0),new Point(-65,0)});
            Poly(g,0xa86539,59,-63,83,-71,79,-9,56,0);
            Poly(g,0xc08447,59,-63,83,-71,82,-57,59,-48);
            Poly(g,0xcd8e51,-69,-63,59,-63,58,-47,-68,-47);
            Poly(g,0xf5be79,-70,-63,59,-63,63,-51,-74,-51);
            Line(g,0xffdea1,2,-69,-63,58,-63);
            Line(g,0xf3c47d,1.7f,59,-63,82,-71);
            Poly(g,0xf9d497,-48,-63,-28,-63,-29,-35,-33,-38,-38,-35,-43,-38,-48,-35);
            Poly(g,0xe2af70,-48,-51,-28,-51,-28,-47,-48,-47);
            Line(g,0x663c2d,6,67,-37,75,-40);
            Paw(g,0x82452e,4,-24,1.28f);
            Line(g,0x965132,2,37,-13,48,-13);
            for(int i=0;i<2;i++)
            {
                int x=39+i*7;
                Line(g,0x965132,2,x,-17,x,-26);
                Poly(g,0x965132,x,-30,x-3,-24,x+3,-24);
            }
        }
        static void Feather(Graphics g,float angle,int color,int sheen,float length)
        {
            var s=g.Save();g.RotateTransform(angle);
            using (var p=new GraphicsPath())
            using (var paint=new LinearGradientBrush(new Rectangle(-8,0,16,(int)length+1),C(sheen),C(color),90))
            {
                p.AddBezier(0,0,-8,7,-7,length-9,0,length);
                p.AddBezier(0,length,6,length-4,9,8,0,0);
                g.FillPath(paint,p);
            }
            using(var rib=new Pen(C(sheen),.9f))
                g.DrawLine(rib,0,2,0,length-4);
            g.Restore(s);
        }
        static void Wand(Graphics g,Cat cat)
        {
            PointF lure=cat.Lure;
            float bend=(float)(4*Math.Sin(cat.Age*4));
            float start=136+bend;
            using (var pole=new Pen(C(0x603a34),4.2f))
                g.DrawBezier(pole,191,-79,177,-125,156,-147,start,-151);
            using (var shine=new Pen(C(0xffce74),2.6f))
                g.DrawBezier(shine,191,-79,177,-125,156,-147,start,-151);
            Line(g,0xcd5247,6,184,-98,191,-79);
            using (var stringPen=new Pen(C(0xffe5b2),1.6f))
                g.DrawBezier(stringPen,start,-151,start-14,-141,lure.X+bend,lure.Y-20,lure.X,lure.Y-9);
            Oval(g,0xffb950,start-3,-154,6,6);
            g.TranslateTransform(lure.X,lure.Y);
            g.RotateTransform((float)(18*Math.Sin(cat.Age*5)-12*cat.Swat));
            Feather(g,32,0x188c9e,0x8dfadd,27);
            Feather(g,-29,0xd85346,0xff9c72,25);
            Feather(g,-2,0xb62d60,0xff8294,32);
            Oval(g,0xab6024,-6,-10,12,12);
            Oval(g,0xffbb39,-5,-10,10,10);
            Oval(g,0xfff3be,-3,-9,4,4);
            Oval(g,0x613a28,-1,-4,3,3);
        }
        internal static void Paint(Graphics g,double x,double y,Cat c,bool front)
        {
            var save=g.Save();
            try
            {
                g.TranslateTransform((float)x,(float)y);
                g.ScaleTransform((float)c.Scale*c.Face,(float)c.Scale);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                float open=(float)Cat.Limit(Math.Min(c.Progress,1-c.Progress)*12,0,1);
                if (open<=0) return;
                g.ScaleTransform(1,open*(2-open));
                if (c.PoseNow==Pose.Eat) Dish(g,c.Progress,front);
                if (c.PoseNow==Pose.Box) Carton(g,front);
                if (c.PlayingWand && front) Wand(g,c);
            }
            finally { g.Restore(save); }
        }
    }
}
