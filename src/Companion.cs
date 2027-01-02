using System;
using System.Drawing;
using System.Windows.Forms;

namespace SillCat
{
    // A separate, tightly bounded DIB keeps empty space between the cats free
    // of painting and mouse handling, even on an ultrawide display.
    internal sealed class CompanionWindow : Form
    {
        Layer layer;
        bool through;
        internal CompanionWindow(double scale,bool clickThrough)
        {
            through=clickThrough;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;
            layer=new Layer(scale);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var p=base.CreateParams;
                p.ExStyle |= Windows.Layered | Windows.Tool | Windows.NoActivate;
                if (through) p.ExStyle |= Windows.Pass;
                return p;
            }
        }
        internal void SetPass(bool value)
        {
            through=value;
            if (IsHandleCreated) Windows.ClickThrough(Handle,value);
        }
        internal void ResetScale(double scale)
        {
            layer.Dispose();
            layer=new Layer(scale);
        }
        internal void DrawPet(Cat c) { layer.Present(Handle,c); }
        protected override void Dispose(bool disposing)
        {
            if (disposing && layer!=null) { layer.Dispose(); layer=null; }
            base.Dispose(disposing);
        }
    }

    internal sealed partial class PetWindow
    {
        Cat buddy,heldCat;
        Cat.Pair pair;
        CompanionWindow companion;
        Look? companionLook;
        bool gaze=true,rhythm=true;

        void ConfigureBuddy(Look? choice)
        {
            companionLook=choice;
            if (!choice.HasValue)
            {
                if (pair!=null) pair.Detach();
                buddyMemory.Save(buddyHabits);
                pair=null;
                if (companion!=null) companion.Dispose();
                companion=null; buddy=null;
                return;
            }
            if (buddy==null)
            {
                buddy=new Cat(cat.Area,cat.Scale,Environment.TickCount^0x5038ab9);
                buddy.Personality=buddyTemper;
                buddy.Memory=buddyMemory;
                ResetBuddy();
                buddy.SetSteps(cat.Steps);
                buddy.Playful=playful;
                buddy.FollowEyes=gaze;
                buddy.NoticesIcons=noticeIcons;
                buddy.DailyRhythm=rhythm;
                pair=new Cat.Pair(cat,buddy);
                companion=new CompanionWindow(cat.Scale,through);
                companion.MouseDown+=delegate(object sender,MouseEventArgs e) { BeginPress(buddy,e); };
                companion.MouseUp+=delegate(object sender,MouseEventArgs e)
                {
                    if (e.Button==MouseButtons.Left) FinishDrag(Cursor.Position);
                };
            }
            buddy.ChangeCoat(choice.Value);
            ShowBuddy();
        }
        void ResetBuddy()
        {
            buddy.Display=cat.Display;
            buddy.Hour=cat.Hour;
            double x=cat.X<cat.Area.Left+cat.Area.Width*.5?.74:.26;
            buddy.Resize(cat.Area,cat.Scale,cat.Area.Left+x*cat.Area.Width);
            if (companion!=null) companion.ResetScale(cat.Scale);
        }
        void ShowBuddy()
        {
            if (companion==null) return;
            if (hidden || covered || !Visible) { companion.Hide(); return; }
            if (companion.WindowState==FormWindowState.Minimized) companion.WindowState=FormWindowState.Normal;
            if (!companion.Visible)
            {
                companion.DrawPet(buddy);
                companion.Show();
            }
            Windows.Place(companion.Handle,top,Handle);
        }
        void SelectBuddy(Look? choice)
        {
            ConfigureBuddy(choice);
            Save();
        }
        void Meet(bool sun)
        {
            if (hidden) Toggle();
            if (pair!=null) pair.Meet(sun);
        }

        string ActivityName(Pose action)
        {
            if (action==Pose.Eat) return T("喂点鱼干","Give a treat");
            if (action==Pose.Wand) return T("逗猫棒","Feather wand");
            return T("钻进纸箱","Cardboard box");
        }
        void MakeCareMenu(ToolStripItemCollection items,Cat pet)
        {
            var group=Add(items,T("照料与玩具","Care and toys"),null,false);
            group.Enabled=pet.CanOffer;
            foreach (Pose action in new[]{Pose.Eat,Pose.Wand,Pose.Box})
            {
                Pose pick=action;
                string label=ActivityName(pick);
                if (pet.Memory.FavoriteActivity==pick) label+=T("  ·  最爱","  ·  Favorite");
                Add(group.DropDownItems,label,delegate
                {
                    if (hidden) Toggle();
                    pet.Offer(pick);
                },pet.PoseNow==pick);
            }
        }

        void MakeBuddyHabits(ToolStripItemCollection items)
        {
            var choices=Add(items,T("伙伴的性格","Companion personality"),null,false).DropDownItems;
            string[] names={T("好奇","Curious"),T("慢热","Shy"),T("慵懒","Sleepy")};
            for(int i=0;i<3;i++)
            {
                Temper t=(Temper)i;
                Add(choices,names[i],delegate { buddyTemper=buddy.Personality=t; Save(); },buddyTemper==t);
            }
            var sub=Add(items,T("伙伴的小窝","Companion home"),null,false).DropDownItems;
            var bed=buddy.Bed;
            string place=bed==null?T("还在挑地方","Still choosing a spot"):
                bed.Pinned?T("你选的小窝","Pinned home"):T("常睡的地方","Favorite spot");
            Add(sub,place+T("   ·   熟悉度 ","   ·   Trust ")+buddy.Memory.Trust+"/12",null,false).Enabled=false;
            Add(sub,T("回窝打盹","Nap at home"),delegate
            {
                if (hidden) Toggle();
                buddy.ReturnHome();
            },buddy.Returning).Enabled=bed!=null && buddy.CanChooseSpot;
            Add(sub,T("把这里设为小窝","Make this spot home"),delegate { buddy.Pin(); },false).Enabled=buddy.CanChooseSpot;
            Add(sub,T("让它自己选","Let the cat choose"),delegate { buddy.Memory.Unpin(buddy.Display); },
                bed==null || !bed.Pinned).Enabled=bed!=null && bed.Pinned;
            sub.Add(new ToolStripSeparator());
            Add(sub,T("只清除伙伴的记忆","Forget companion habits only"),delegate
            {
                buddy.Forget();
                buddyMemory.Save(buddyHabits);
            },false);
        }

        void MakeCompanionMenu(ToolStripItemCollection items)
        {
            var sub=Add(items,T("猫伙伴","Companion"),null,false).DropDownItems;
            Add(sub,T("单猫模式","One cat"),delegate { SelectBuddy(null); },buddy==null);
            Add(sub,T("长毛橘猫","Ginger longhair"),delegate { SelectBuddy(Look.Ginger); },companionLook==Look.Ginger);
            Add(sub,T("英短蓝猫","British Blue"),delegate { SelectBuddy(Look.Blue); },companionLook==Look.Blue);
            Add(sub,T("海豹双色布偶","Seal bicolor Ragdoll"),delegate { SelectBuddy(Look.Ragdoll); },companionLook==Look.Ragdoll);
            if (buddy==null) return;
            sub.Add(new ToolStripSeparator());
            if (!cat.UsesSheets) Add(sub,T("主猫换成写实外观后可互动","Pick a rendered main cat to greet"),null,false).Enabled=false;
            Add(sub,T("碰一碰鼻子","Touch noses"),delegate { Meet(false); },false).Enabled=pair.CanMeet;
            Add(sub,T("一起晒太阳","Bask together"),delegate { Meet(true); },false).Enabled=pair.CanMeet;
            Add(sub,T("互相追逐","Chase each other"),delegate
            {
                if (hidden) Toggle();
                pair.Chase();
            },pair.Racing).Enabled=pair.CanChase;
            sub.Add(new ToolStripSeparator());
            MakeCareMenu(sub,buddy);
            MakeBuddyHabits(sub);
            Add(sub,T("让伙伴走走","Let companion explore"),delegate
            {
                if (hidden) Toggle();
                buddy.RequestExplore();
            },false);
            Add(sub,T("让伙伴打盹","Let companion sleep"),delegate { buddy.RequestRest(!buddy.Quiet); },buddy.Quiet);
        }
        void MakeDailyMenu(ToolStripItemCollection items)
        {
            Add(items,T("目光跟随鼠标","Follow pointer with eyes"),delegate
            {
                gaze=!gaze;
                cat.FollowEyes=gaze;
                if (buddy!=null) buddy.FollowEyes=gaze;
                if (!gaze) { cat.EndLook(); if (buddy!=null) buddy.EndLook(); }
                Save();
            },gaze);
            Add(items,T("跟随昼夜作息","Follow local time"),delegate
            {
                rhythm=!rhythm;
                cat.DailyRhythm=rhythm;
                if (buddy!=null) buddy.DailyRhythm=rhythm;
                Save();
            },rhythm);
            string[] labels={T("自由活动","Free"),T("清晨","Morning"),T("白天","Daytime"),
                T("傍晚","Evening"),T("夜间","Night")};
            Add(items,labels[(int)cat.Period]+"   "+cat.Hour.ToString("00")+" h",null,false).Enabled=false;
        }

        static bool Nearby(Cat c,Point p)
        {
            return Math.Abs(p.X-c.X)<425*c.Scale && Math.Abs(p.Y-c.Y)<281*c.Scale;
        }
        void PointerLeft()
        {
            cat.Pointer(Point.Empty,0,false);
            if (buddy!=null) buddy.Pointer(Point.Empty,0,false);
        }
        static int Interval(Cat c)
        {
            return c.Sleeping?100:c.PoseNow==Pose.Watch || c.PoseNow==Pose.Bask?62:31;
        }
    }
}
