using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Naiwa {
sealed partial class Studio : Form {
    readonly Scene scene;
    readonly Companion pet;
    readonly MouseReader mouse;
    readonly Stopwatch clock=new Stopwatch();
    readonly Timer loop=new Timer();
    readonly ToolTip tips=new ToolTip{InitialDelay=430,ReshowDelay=100,AutoPopDelay=3300,ShowAlways=true};
    readonly string location=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Naiwa.settings");
    readonly bool demo;
    NotifyIcon tray;
    QuickMenu menu;
    MealSource meals;
    float dpi;
    bool hotkey,enabled=true,slider,exit,initialized,settings,paused,playlist;
    int active=1,category,hover=-1,keyboard=-1,pressed=-1;
    double since,nextFrame,frozen,hiddenAt=-1,hoverSince;
    Bitmap back;
    const int ToggleID=101,TrayID=102,PairID=103,SecretID=104,ScrollID=105,
        NextID=107,PrevID=108,ReplayID=109,PlayID=110,ListID=111,CloseID=112,SettingsID=113,BackID=114,ResetID=115,FeastSwitchID=116;
    class Target {
        public RectangleF R;
        public int Id;
        public string Tip;
    }
    readonly List<Target> hits=new List<Target>();
    void Hit(int id,float x,float y,float w,float h,string tip=null){hits.Add(new Target{Id=id,R=new RectangleF(x,y,w,h),Tip=tip});}
    public Studio(Scene art,bool preview) {
        scene=art;demo=preview;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;MaximizeBox=false;
        ShowIcon=true;Text="奶小蛙光标";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Paper;DoubleBuffered=true;KeyPreview=true;
        SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.AllPaintingInWmPaint,true);
        SetBoundsForScreen(Screen.FromPoint(Cursor.Position).WorkingArea,Native.Scale(),true);
        if(!demo){
            pet=new Companion(scene);mouse=new MouseReader();mouse.Start(Handle);
            RoundWindow(Handle,true);hotkey=Native.RegisterHotKey(Handle,4,0x4003,0x77);
            LoadOptions();SyncWatcher();CreateTray();loop.Interval=15;loop.Tick+=OnTick;
        }
        clock.Start();initialized=true;if(!demo)loop.Start();
    }
    void SetBoundsForScreen(Rectangle work,float scale,bool center){
        dpi=Math.Max(.5f,Math.Min(scale,Math.Min((work.Width-32f)/CW,(work.Height-36f)/CH)));
        ClientSize=new Size((int)Math.Round(CW*dpi),(int)Math.Round(CH*dpi));
        Location=center?new Point(work.X+(work.Width-Width)/2,work.Y+(work.Height-Height)/2):
            new Point(Math.Max(work.X,Math.Min(work.Right-Width,Left)),Math.Max(work.Y,Math.Min(work.Bottom-Height,Top)));
        RefreshLayout();
    }
    readonly Motion dummy=new Motion();
    Motion Opt{get{return demo?dummy:pet.M;}}
    void LoadOptions(){
        try{
            if(!File.Exists(location))return;
            string[] str=File.ReadAllLines(location);
            if(str.Length<4)return;
            int a,b;if(int.TryParse(str[0],out a)&&Array.IndexOf(sizes,a)>=0)Opt.Size=a;
            if(int.TryParse(str[1],out b))Opt.Delay=(int)Moves.Clamp(b,40,180);
            Opt.Pair=str[2]!="0";Opt.Secrets=str[3]!="0";
            Opt.EatFiles=str.Length<5||str[4]!="0";
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void SaveOptions(){
        if(demo)return;
        try{File.WriteAllLines(location,new[]{Opt.Size.ToString(),Opt.Delay.ToString(),Opt.Pair?"1":"0",Opt.Secrets?"1":"0",Opt.EatFiles?"1":"0"});}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void SyncWatcher(){
        if(demo)return;
        if(enabled&&Opt.EatFiles){if(meals==null)meals=new MealSource(DesktopMeals.Roots());}
        else if(meals!=null){meals.Dispose();meals=null;}
    }
    void CreateTray(){
        menu=new QuickMenu(this);
        tray=new NotifyIcon{Icon=Icon,Text="奶小蛙光标 · 单击打开动作库",ContextMenuStrip=menu,Visible=true};
        tray.MouseClick+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left)OpenStudio(false);};
    }
    void OpenStudio(bool showSettings){
        if(!Visible){
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;
            SetBoundsForScreen(work,Native.Scale(),!work.Contains(Bounds));
        }
        settings=showSettings;ClearHover();keyboard=-1;
        Show();WindowState=FormWindowState.Normal;Activate();RefreshLayout();
    }
    void SetActive(bool on){
        enabled=on;
        SyncWatcher();
        if(!demo){
            if(!enabled)pet.HidePet();else pet.M.Reset();
            tray.Text=enabled?"奶小蛙光标 · 单击打开动作库":"奶小蛙光标 · 已暂停";
            if(menu.Visible)menu.Invalidate();
        }
        RefreshLayout();
    }
    protected override void WndProc(ref Message msg){
        if(msg.Msg==0xFF&&mouse!=null&&!exit)mouse.Read(msg.LParam);
        if(initialized&&!demo&&!exit){
            if(msg.Msg==0x312&&msg.WParam.ToInt32()==4){SetActive(!enabled);return;}
            if(msg.Msg==0x8034){OpenStudio(false);if(msg.WParam==(IntPtr)1)Choose((int)Act.Feast);return;}
            if(msg.Msg==0x0112&&(msg.WParam.ToInt64()&0xfff0)==0xf020){Hide();return;}
            if(msg.Msg==0x84){
                base.WndProc(ref msg);
                var position=PointToClient(new Point(unchecked((int)msg.LParam.ToInt64())));
                if(msg.Result==(IntPtr)1&&position.Y<60*dpi&&HitAt(position)==-1)msg.Result=(IntPtr)2;
                return;
            }
            if(msg.Msg==0x2e0){
                base.WndProc(ref msg);
                SetBoundsForScreen(Screen.FromHandle(Handle).WorkingArea,(msg.WParam.ToInt64()&65535)/96f,false);
                return;
            }
        }
        base.WndProc(ref msg);
    }
    protected override void OnVisibleChanged(EventArgs e){
        base.OnVisibleChanged(e);if(!initialized)return;
        if(!Visible){ClearHover();hiddenAt=clock.Elapsed.TotalSeconds;}
        else if(hiddenAt>=0){since+=clock.Elapsed.TotalSeconds-hiddenAt;hiddenAt=-1;}
    }
    double Interval {get{
        if(active==13)return 2.62;
        if(active==(int)Act.Feast)return Moves.Duration[active]+.87;
        var duration=Moves.Duration[active];return Math.Max(1.95,duration+.34);
    }}
    void OnTick(object sender,EventArgs e){
        double t=clock.Elapsed.TotalSeconds;
        bool open=Visible&&WindowState!=FormWindowState.Minimized;
        Reading r;
        if(!mouse.Sample(t,out r)||!enabled)pet.HidePet();
        else{
            string type;int stack;
            if(meals!=null&&!Opt.BusyEating&&meals.Take(out type,out stack)){
                r.Meal=true;pet.Feed(type,stack);
            }
            bool inside=menu.Visible&&menu.Bounds.Contains(r.X,r.Y)||
                open&&Bounds.Contains(r.X,r.Y)&&Native.WindowFromPoint(new Native.P(r.X,r.Y))==Handle;
            if(inside&&!r.Meal&&!Opt.BusyEating)pet.HidePet();
            else pet.Tick(t,r);
        }
        if(!open||t<nextFrame)return;
        if(!paused&&playlist&&t-since>=Interval)Choose(active%Moves.Count+1);
        nextFrame=t+.031;
        if(!paused)Invalidate(new Rectangle((int)(dpi*SX),(int)(dpi*SY),(int)(SW*dpi)+2,(int)(SH*dpi)+2));
        if(!settings&&hover>=1&&hover<=Moves.Count&&hover!=active){
            var h=hits.Find(item=>item.Id==hover);
            if(h!=null)Invalidate(new Rectangle((int)(dpi*h.R.X),(int)(dpi*h.R.Y),(int)(dpi*h.R.Width)+2,(int)(dpi*h.R.Height)+2));
        }
    }
    protected override void OnResize(EventArgs e){
        base.OnResize(e);
        if(initialized&&!demo&&WindowState==FormWindowState.Minimized){Hide();WindowState=FormWindowState.Normal;}
    }
    protected override void OnFormClosing(FormClosingEventArgs e){exit=true;loop.Stop();base.OnFormClosing(e);}
    protected override void Dispose(bool disposing){
        if(disposing&&initialized){
            exit=true;initialized=false;loop.Dispose();tips.Dispose();
            if(hotkey)Native.UnregisterHotKey(Handle,4);
            if(meals!=null)meals.Dispose();
            if(tray!=null){tray.Visible=false;tray.Dispose();menu.Dispose();}
            if(mouse!=null)mouse.Dispose();if(pet!=null)pet.Dispose();
            foreach(Font f in fonts.Values)f.Dispose();if(back!=null)back.Dispose();if(pond!=null)pond.Dispose();
        }
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e){
        if(!initialized)return;
        if(back==null||back.Size!=ClientSize){
            if(back!=null)back.Dispose();
            back=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(back)){g.ScaleTransform(dpi,dpi);Static(g);}
        }
        var clip=e.ClipRectangle;e.Graphics.DrawImage(back,clip,clip,GraphicsUnit.Pixel);
        e.Graphics.ScaleTransform(dpi,dpi);
        Animated(e.Graphics,paused?frozen:clock.Elapsed.TotalSeconds-since);
    }
    void RefreshLayout(){if(back!=null){back.Dispose();back=null;}if(initialized)Invalidate();}
    void Choose(int n){
        active=n;category=0;
        if(active==(int)Act.Feast)category=1;
        else while(active>=starts[category+1])category++;
        since=clock.Elapsed.TotalSeconds;paused=false;RefreshLayout();
    }
    int HitAt(Point p){foreach(var h in hits)if(h.R.Contains(p.X/dpi,p.Y/dpi))return h.Id;return -1;}
    void SetDelay(float x){
        int value=(int)(5*Math.Round(Moves.Clamp(40+(x-RailX)*140/RailWidth,40,180)/5));
        if(value!=Opt.Delay){Opt.Delay=value;RefreshLayout();}
    }
    void ClearHover(){hover=pressed=-1;Cursor=Cursors.Default;tips.SetToolTip(this,null);}
    protected override void OnMouseMove(MouseEventArgs e){
        if(slider){SetDelay(e.X/dpi);return;}
        int now=HitAt(e.Location);
        if(hover!=now){
            hover=now;hoverSince=clock.Elapsed.TotalSeconds;keyboard=-1;Cursor=now==ScrollID?Cursors.SizeWE:now<0?Cursors.Default:Cursors.Hand;
            var item=hits.Find(h=>h.Id==now);
            tips.SetToolTip(this,item==null?null:item.Tip);RefreshLayout();
        }
    }
    protected override void OnMouseLeave(EventArgs e){if(!slider){ClearHover();RefreshLayout();}}
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        pressed=HitAt(e.Location);keyboard=-1;tips.Hide(this);
        if(pressed==ScrollID){slider=true;Capture=true;SetDelay(e.X/dpi);}
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        int hit=pressed;pressed=-1;
        if(slider){slider=false;Capture=false;SaveOptions();return;}
        if(hit>=0&&HitAt(e.Location)==hit){UseButton(hit);return;}
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(slider&&!Capture){slider=false;SaveOptions();}base.OnMouseCaptureChanged(e);
    }
    void UseButton(int id){
        if(id==CloseID){Close();return;}
        if(id==ToggleID){SetActive(!enabled);return;}
        if(id==TrayID){Hide();return;}
        if(id==SettingsID||id==BackID){
            settings=id==SettingsID&&!settings;
            if(settings)playlist=false;
            keyboard=keyboard==-1?-1:(settings?BackID:SettingsID);RefreshLayout();return;
        }
        if(id==PlayID){
            if(paused)since=clock.Elapsed.TotalSeconds-frozen;
            else frozen=clock.Elapsed.TotalSeconds-since;
            paused=!paused;tips.SetToolTip(this,paused?"继续预览":"暂停预览");RefreshLayout();return;
        }
        if(id==ListID){playlist=!playlist;tips.SetToolTip(this,playlist?"仅循环当前动作":"依次播放全部动作");if(playlist)Choose(active);else RefreshLayout();return;}
        if(id==PrevID||id==NextID){Choose((active+Moves.Count+(id==PrevID?-2:0))%Moves.Count+1);return;}
        if(id==ReplayID){Choose(active);return;}
        if(id>=1&&id<=Moves.Count){playlist=false;Choose(id);return;}
        if(id>=40&&id<=43){playlist=false;Choose(id==41?(int)Act.Feast:starts[id-40]);return;}
        if(id>=50&&id<=53)Opt.Size=sizes[id-50];
        else if(id==PairID)Opt.Pair=!Opt.Pair;
        else if(id==SecretID)Opt.Secrets=!Opt.Secrets;
        else if(id==FeastSwitchID){Opt.EatFiles=!Opt.EatFiles;SyncWatcher();}
        else if(id==ResetID){var defaults=new Motion();Opt.Size=defaults.Size;Opt.Delay=defaults.Delay;Opt.Secrets=defaults.Secrets;Opt.Pair=defaults.Pair;Opt.EatFiles=true;SyncWatcher();}
        else return;
        SaveOptions();RefreshLayout();
    }
    internal void PreviewFeast(){Choose((int)Act.Feast);}
    protected override bool ProcessCmdKey(ref Message m,Keys key){
        if(key==Keys.Escape){Hide();return true;}
        if((key==Keys.Tab||key==(Keys.Tab|Keys.Shift))&&hits.Count>0){
            int i=hits.FindIndex(h=>h.Id==keyboard),dir=key==Keys.Tab?1:-1;
            keyboard=hits[(i<0?(dir>0?0:hits.Count-1):(i+dir+hits.Count)%hits.Count)].Id;
            RefreshLayout();return true;
        }
        if(key==Keys.Left||key==Keys.Right){
            if(keyboard==ScrollID){
                Opt.Delay=(int)Moves.Clamp(Opt.Delay+(key==Keys.Left?-5:5),40,180);SaveOptions();RefreshLayout();
            }else{keyboard=-1;UseButton(key==Keys.Left?PrevID:NextID);}
            return true;
        }
        if(key==Keys.Space||key==Keys.Enter){UseButton(keyboard>=0?keyboard:ReplayID);return true;}
        return base.ProcessCmdKey(ref m,key);
    }
}
}
