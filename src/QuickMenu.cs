using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.ComponentModel;
using System.IO;

namespace Naiwa {
sealed partial class Studio {
    // Standard menu behavior (keyboard navigation, dismissal and screen placement)
    // with the same glyphs, text and switches as the main panel.
    sealed class QuickMenu:ContextMenuStrip {
        readonly Studio host;
        float factor;
        const int WidthD=258;
        static readonly string[] titles={"桌面跟随","打开动作库","跟随设置","随机彩蛋","奶蛋同行","退出奶小蛙"};
        static readonly string[] icons={"","grid","sliders","stars","egg","power"};
        static readonly int[] ids={ToggleID,0,SettingsID,SecretID,PairID,CloseID};
        sealed class Row:ToolStripMenuItem {
            readonly int index;
            readonly QuickMenu popup;
            public Row(QuickMenu parent,int i):base(titles[i]){
                popup=parent;index=i;AutoSize=false;Margin=Padding.Empty;Padding=Padding.Empty;
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;var save=g.Save();Quality(g);
                g.ScaleTransform(popup.factor,popup.factor);
                popup.DrawRow(g,index,Width/popup.factor,Height/popup.factor,Selected||Pressed);
                g.Restore(save);
            }
            protected override void OnClick(EventArgs e){
                base.OnClick(e);popup.Dismiss(index);
            }
        }
        public QuickMenu(Studio parent){
            host=parent;ShowCheckMargin=false;ShowImageMargin=false;AutoSize=false;
            DropShadowEnabled=true;BackColor=Paper;
            Renderer=new FlatMenu();
            for(int i=0;i<titles.Length;i++)Items.Add(new Row(this,i));
            SetScale(Native.Scale());
        }
        sealed class FlatMenu:ToolStripRenderer {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Paper);}
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                Box(g,Color.Transparent,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1,8,C("DBE1EA"));
            }
        }
        void Dismiss(int index){
            Close(ToolStripDropDownCloseReason.ItemClicked);
            if(index==1||index==2)host.OpenStudio(index==2);
            else if(index==5)host.BeginInvoke(new Action(host.Close));
            else host.UseButton(ids[index]);
        }
        void SetScale(float v){
            factor=v;SuspendLayout();
            int pad=(int)Math.Round(6*v),w=(int)Math.Round(WidthD*v);
            Padding=new Padding(pad);
            int height=pad*2;
            for(int i=0;i<Items.Count;i++){
                int h=(int)Math.Round((i==0?71:i==5?53:41)*v);
                Items[i].Size=new Size(w-2*pad,h);height+=h;
            }
            Size=new Size(w,height);ResumeLayout(true);
        }
        protected override void OnOpening(CancelEventArgs e){
            if(!host.demo)host.pet.HidePet();SetScale(Native.Scale());base.OnOpening(e);
        }
        protected override void OnOpened(EventArgs e){
            base.OnOpened(e);RoundWindow(Handle,false);
        }
        void DrawRow(Graphics g,int i,float w,float h,bool over){
            float y=i==0?(h-10)/2:i==5?(h+10)/2:h/2;
            bool isOn=i==0?host.enabled:i==3?host.Opt.Secrets:host.Opt.Pair;
            if(over)Box(g,i==5?C("FFF1F1"):Tile,1,i==0?1:y-19,w-2,i==0?h-12:38,7);
            if(i==0){
                Box(g,Wash,10,9,42,42,12);
                host.scene.Art.Draw(g,Act.Idle,.2,31,47,35);
                host.Label(g,titles[i],64,6,w-114,26,15,Ink,true);
                host.Label(g,host.hotkey||host.demo?"Ctrl + Alt + F8":isOn?"正在跟随":"已暂停",64,30,w-114,22,12,Sub,false,0,host.hotkey||host.demo);
                Line(g,Rule,1,9,h-5,w-9,h-5);
            }else{
                if(i==5)Line(g,Rule,1,9,5,w-9,5);
                var color=i==5&&over?C("C73A41"):Ink;
                IconAt(g,icons[i],27,y,18,i==5&&over?color:Sub);
                host.Label(g,titles[i],51,y-15,w-106,30,14,color);
            }
            if(i==0||i==3||i==4)Toggle(g,w-51,y,isOn,over);
        }
        public void Proof(string dir){
            SetScale(2);PerformLayout();
            using(var bmp=new Bitmap(Width,Height)){
                DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));
                bmp.Save(Path.Combine(dir,"menu.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            for(int i=0;i<Items.Count;i++)if(Items[i].Bounds.Bottom>Height||Items[i].Bounds.Width<Width-45)
                throw new Exception("Menu size failed "+i+" "+Items[i].Bounds+" "+Size);
            Items[0].PerformClick();Items[3].PerformClick();Items[4].PerformClick();
            if(host.enabled||host.Opt.Secrets||host.Opt.Pair)throw new Exception("Menu toggle failure");
            Items[0].PerformClick();Items[3].PerformClick();Items[4].PerformClick();
            if(!host.enabled||!host.Opt.Secrets||!host.Opt.Pair)throw new Exception("Menu toggle failure");
        }
    }
}
}
