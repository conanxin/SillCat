using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace SillCat
{
    internal enum Temper { Curious, Shy, Sleepy }

    // Compact preferences, not a history. No desktop identifiers, dates or input events.
    internal sealed class Habits
    {
        internal sealed class Spot
        {
            internal int Display, X, Y, Score;
            internal bool Ledge;
            internal bool Pinned { get { return Score==10; } }
            internal Point In(Rectangle area)
            {
                return new Point(area.Left+(int)Math.Round(X*area.Width/10000.0),
                                 area.Top+(int)Math.Round(Y*area.Height/10000.0));
            }
        }

        readonly List<Spot> spots=new List<Spot>();
        readonly int[] rhythm=new int[6];
        internal int Trust { get; private set; }
        internal bool Dirty { get; private set; }
        internal int Bias(int hour) { return rhythm[hour/4]; }
        internal void Choose(int hour,bool rest)
        {
            int i=hour/4;
            int next=Math.Max(-6,Math.Min(6,rhythm[i]+(rest?1:-1)));
            if (next!=rhythm[i]) { rhythm[i]=next; Dirty=true; }
        }
        internal void Bond()
        {
            if (Trust<12) { ++Trust; Dirty=true; }
        }

        // Aggregate three preferences without logging individual actions.
        readonly int[] likes=new int[3];
        internal bool HasRoutine { get { return likes[0]>=6 || likes[1]>=6 || likes[2]>=6; } }
        internal Pose? FavoriteActivity
        {
            get
            {
                int best=0;
                for(int i=1;i<3;i++) if (likes[i]>likes[best]) best=i;
                if (likes[best]==0) return null;
                return best==0?Pose.Eat:best==1?Pose.Wand:Pose.Box;
            }
        }
        internal void Enjoy(Pose action)
        {
            int index=action==Pose.Eat?0:action==Pose.Wand?1:2;
            for(int i=0;i<3;i++)
                likes[i]=i==index?Math.Min(12,likes[i]+3):Math.Max(0,likes[i]-1);
            Dirty=true;
        }

        internal Spot Favorite(int display)
        {
            Spot best=null;
            foreach (Spot s in spots)
                if (s.Display==display && (best==null || s.Score>best.Score)) best=s;
            return best;
        }
        internal void Unpin(int display)
        {
            if (spots.RemoveAll(s=>s.Display==display && s.Pinned)>0) Dirty=true;
        }
        internal void Remember(int display,Rectangle area,double x,double y,bool ledge,bool pin)
        {
            if (area.Width<=0 || area.Height<=0 || display<0 || display>=32) return;
            int u=(int)Math.Round(10000*Cat.Limit((x-area.Left)/area.Width,0,1));
            int v=(int)Math.Round(10000*Cat.Limit((y-area.Top)/area.Height,0,1));
            if (pin) Unpin(display);
            else
            {
                int count=0;
                Spot least=null;
                foreach (Spot s in spots)
                {
                    if (s.Display!=display || s.Pinned) continue;
                    if (s.Ledge==ledge && Math.Abs(s.X-u)<=220 && Math.Abs(s.Y-v)<=220)
                    {
                        // Repeated visits to a new spot can displace even a long-time
                        // favorite. One incidental nap doesn't erase the old preference.
                        foreach (Spot other in spots)
                            if (other!=s && !other.Pinned && other.Display==display && other.Score>1)
                            {
                                other.Score--;
                                Dirty=true;
                            }
                        if (s.Score<9 || s.X!=u || s.Y!=v)
                        {
                            s.Score=Math.Min(9,s.Score+1);
                            s.X=u; s.Y=v; Dirty=true;
                        }
                        return;
                    }
                    count++;
                    if (least==null || s.Score<least.Score) least=s;
                }
                if (count>=4) spots.Remove(least);
            }
            spots.Add(new Spot { Display=display,X=u,Y=v,Ledge=ledge,Score=pin?10:1 });
            Dirty=true;
        }

        internal void Clear()
        {
            spots.Clear();
            Array.Clear(likes,0,likes.Length);
            Array.Clear(rhythm,0,rhythm.Length);
            Trust=0;
            Dirty=true;
        }

        // Parse into a fresh object. A truncated or out-of-range record never sets a destination.
        static int Number(string text,int min,int max)
        {
            int n;
            if (!int.TryParse(text,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out n) ||
                n<min || n>max) throw new FormatException();
            return n;
        }
        internal static Habits Decode(string[] lines)
        {
            var result=new Habits();
            if (lines.Length<1 || lines.Length>161) return result;
            string[] h=lines[0].Split(' ');
            bool activities=h.Length==11 && h[0]=="SC2";
            if (!activities && (h.Length!=8 || h[0]!="SC1")) return result;
            try
            {
                result.Trust=Number(h[1],0,12);
                for (int i=0;i<6;i++) result.rhythm[i]=Number(h[i+2],-6,6);
                if (activities)
                    for (int i=0;i<3;i++) result.likes[i]=Number(h[i+8],0,12);
                for (int i=1;i<lines.Length;i++)
                {
                    string[] p=lines[i].Split(' ');
                    if (p.Length!=5) throw new FormatException();
                    var s=new Spot { Display=Number(p[0],0,31), X=Number(p[1],0,10000),
                        Y=Number(p[2],0,10000), Ledge=Number(p[3],0,1)==1, Score=Number(p[4],1,10) };
                    if (result.spots.FindAll(t=>t.Display==s.Display && t.Pinned==s.Pinned).Count >=
                        (s.Pinned?1:4)) throw new FormatException();
                    result.spots.Add(s);
                }
            }
            catch (FormatException) { return new Habits(); }
            return result;
        }
        internal string[] Encode()
        {
            var inv=CultureInfo.InvariantCulture;
            var lines=new List<string>();
            bool activities=FavoriteActivity.HasValue;
            string h=(activities?"SC2 ":"SC1 ")+Trust.ToString(inv);
            foreach (int b in rhythm) h+=" "+b.ToString(inv);
            if (activities) foreach (int like in likes) h+=" "+like.ToString(inv);
            lines.Add(h);
            foreach (Spot s in spots)
                lines.Add(string.Format(inv,"{0} {1} {2} {3} {4}",s.Display,s.X,s.Y,s.Ledge?1:0,s.Score));
            return lines.ToArray();
        }
        internal static Habits Load(string file)
        {
            try
            {
                if (File.Exists(file) && new FileInfo(file).Length<=8192)
                    return Decode(File.ReadAllLines(file));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Habits();
        }
        internal void Save(string file)
        {
            if (!Dirty) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllLines(file,Encode());
                Dirty=false;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
