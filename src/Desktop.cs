using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.ComponentModel;

namespace Naiwa {
static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct P {public int x,y; public P(int a,int b){x=a;y=b;}}
    [StructLayout(LayoutKind.Sequential)] public struct CursorInfo {public int size,flags;public IntPtr handle;public P pos;}
    [StructLayout(LayoutKind.Sequential)] public struct Blend {public byte op,flags,alpha,format;}
    [StructLayout(LayoutKind.Sequential)] public struct Dib {
        public int size,w,h; public ushort planes,bpp;public int compression,imageSize,xppm,yppm,colors,important;
    }
    [StructLayout(LayoutKind.Sequential)] public struct Device {
        public ushort page,usage;public uint flags;public IntPtr hwnd;
    }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(P p,int flags);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(P p);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr h,int t,out uint x,out uint y);
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CursorInfo c);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out P p);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] public static extern bool RegisterRawInputDevices([In] Device[] devices,uint count,uint size);
    [DllImport("user32.dll")] public static extern uint GetRawInputData(IntPtr h,uint cmd,IntPtr data,ref uint len,uint header);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
    [DllImport("user32.dll",SetLastError=true)]public static extern bool UpdateLayeredWindow(IntPtr wnd,IntPtr dst,ref P at,ref P size,IntPtr src,ref P origin,int key,ref Blend mix,int flags);
    [DllImport("gdi32.dll")]public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]public static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
    [DllImport("gdi32.dll",SetLastError=true)]public static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,int mode,out IntPtr data,IntPtr section,int offset);
    [DllImport("gdi32.dll")]public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")]public static extern bool DeleteDC(IntPtr dc);
    public static float Scale(){
        P p;GetCursorPos(out p);return Scale(MonitorFromPoint(p,2));
    }
    public static float Scale(IntPtr monitor){
        try {uint x,y;if(GetDpiForMonitor(monitor,0,out x,out y)==0)return x/96f;}catch(EntryPointNotFoundException){}
        return 1f;
    }
}
sealed class MouseReader : IDisposable {
    readonly IntPtr input=Marshal.AllocHGlobal(160);
    readonly uint header=(uint)(8+2*IntPtr.Size);
    bool leftDown,leftUp,rightDown,rightLevel;
    int wheel;
    IntPtr monitor;
    double scale=1,check;
    Rectangle bounds;
    public bool Raw;
    public void Start(IntPtr hwnd){
        var dev=new Native.Device{page=1,usage=2,flags=0x100,hwnd=hwnd};
        Raw=Native.RegisterRawInputDevices(new[]{dev},1,(uint)Marshal.SizeOf(typeof(Native.Device)));
    }
    public void Read(IntPtr data){
        uint n=160;
        uint read=Native.GetRawInputData(data,0x10000003,input,ref n,header);
        if(read< header+12 || read>160 || Marshal.ReadInt32(input)!=0)return;
        int flags=(ushort)Marshal.ReadInt16(input,(int)header+4);
        int primary=SystemInformation.MouseButtonsSwapped?4:1,secondary=primary==1?4:1;
        leftDown|=(flags&primary)!=0;leftUp|=(flags&(primary*2))!=0;
        rightDown|=(flags&secondary)!=0;
        if((flags&0xC00)!=0)wheel+=Marshal.ReadInt16(input,(int)header+6);
    }
    public bool Sample(double time,out Reading m) {
        m=new Reading();
        var ci=new Native.CursorInfo{size=Marshal.SizeOf(typeof(Native.CursorInfo))};
        bool ok=Native.GetCursorInfo(ref ci);
        Native.P p=ci.pos;
        if(!ok&&!Native.GetCursorPos(out p))return false;
        var h=Native.MonitorFromPoint(p,2);
        if(h!=monitor||time>=check){
            monitor=h;scale=Native.Scale(h);check=time+2;
            bounds=Screen.FromPoint(new Point(p.x,p.y)).Bounds;
        }
        bool swap=SystemInformation.MouseButtonsSwapped;
        bool l=Native.GetAsyncKeyState(swap?2:1)<0, r=Native.GetAsyncKeyState(swap?1:2)<0;
        m.X=p.x;m.Y=p.y;m.Scale=scale;m.Monitor=bounds;
        m.Press=leftDown;m.Up=leftUp;m.Down=l;m.Right=rightDown||(r&&!rightLevel);m.Wheel=wheel;
        leftDown=leftUp=rightDown=false;rightLevel=r;wheel=0;
        return !ok||ci.flags==1;
    }
    public void Dispose(){if(Raw){
        var d=new Native.Device{page=1,usage=2,flags=1};
        Native.RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(d));}
        Marshal.FreeHGlobal(input);
    }
}
// Small, mouse-transparent ARGB surface; never seizes focus or changes the system cursor.
sealed class Companion : NativeWindow,IDisposable {
    readonly Scene scene;
    public readonly Motion M=new Motion();
    IntPtr dc,dib,previous;
    Bitmap frame;
    Graphics canvas;
    int w,h,lastX,lastY;
    bool showing;
    double liftTime,lastPaint;
    Act lastAct;
    MealIcon meal;
    public void Feed(string extension,int count){
        ClearMeal();meal=new MealIcon(extension,count);
    }
    void ClearMeal(){if(meal!=null){meal.Dispose();meal=null;}}
    public Companion(Scene animator){
        scene=animator;
        M.DoubleTime=SystemInformation.DoubleClickTime*.001;
        M.DoubleRadius=Math.Max(5,SystemInformation.DoubleClickSize.Width);
        CreateHandle(new CreateParams{Caption="Naiwa.Companion",Style=unchecked((int)0x80000000),
          ExStyle=0x00080000|0x20|0x80|8|0x08000000});
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;}
        base.WndProc(ref m);
    }
    void Free(){
        if(dc==IntPtr.Zero)return;
        if(canvas!=null)canvas.Dispose();if(frame!=null)frame.Dispose();
        Native.SelectObject(dc,previous);Native.DeleteObject(dib);Native.DeleteDC(dc);dc=IntPtr.Zero;
    }
    void Allocate(int wid,int ht){
        Free();w=wid;h=ht;dc=Native.CreateCompatibleDC(IntPtr.Zero);
        var data=new Native.Dib{size=40,w=w,h=-h,planes=1,bpp=32};
        IntPtr pixels;dib=Native.CreateDIBSection(dc,ref data,0,out pixels,IntPtr.Zero,0);
        if(dib==IntPtr.Zero)throw new Win32Exception();
        previous=Native.SelectObject(dc,dib);
        frame=new Bitmap(w,h,4*w,PixelFormat.Format32bppPArgb,pixels);
        canvas=Graphics.FromImage(frame);Scene.Quality(canvas);
    }
    public void HidePet(){ClearMeal();if(showing){Native.ShowWindow(Handle,0);showing=false;M.Reset();}}
    public void Tick(double time,Reading m){
        M.Update(m,time);
        float size=(float)(M.Size*m.Scale);
        int half=(int)Math.Ceiling(size*1.28),floor=(int)Math.Ceiling(size*1.42);
        if(w!=half*2)Allocate(half*2,floor+(int)Math.Ceiling(.47*size));
        int x=(int)Math.Round(M.X)-half,y=(int)Math.Round(M.Y)-floor;
        var a=M.Action;
        if(meal!=null&&(a!=Act.Feast||M.Progress>=.24))ClearMeal();
        bool quiet=a==Act.Idle||a==Act.Sleep||a==Act.Sit||a==Act.Pillow||a==Act.Hug||a==Act.Feast&&!M.BusyEating;
        if(showing&&lastAct==a&&x==lastX&&y==lastY&&time-lastPaint<(quiet?.063:.031))return;
        lastX=x;lastY=y;lastPaint=time;lastAct=a;
        canvas.Clear(Color.Transparent);
        var clip=canvas.Save();
        canvas.SetClip(new Rectangle(m.Monitor.Left-x,m.Monitor.Top-y,m.Monitor.Width,m.Monitor.Height));
        if(a==Act.Peek&&M.Edge==2){
            canvas.TranslateTransform(half,floor-size*.50f);
            canvas.RotateTransform(180);
            scene.Draw(canvas,a,M.Progress,0,size*.50f,size,M.Facing,false,M.WheelSign);
        }else{
            double phase=a==Act.Feast&&!M.BusyEating?1+(M.Elapsed-Moves.Duration[(int)Act.Feast])/2.8:M.Progress;
            scene.Draw(canvas,a,phase,half,floor,size,M.Facing,false,M.WheelSign,M.Pair,meal);
        }
        canvas.Restore(clip);canvas.Flush();
        var pos=new Native.P(x,y);var sz=new Native.P(w,h);var origin=new Native.P(0,0);
        var blend=new Native.Blend{alpha=255,format=1};
        if(!Native.UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref sz,dc,ref origin,0,ref blend,2)){HidePet();return;}
        if(!showing){Native.ShowWindow(Handle,4);showing=true;}
        if(time>liftTime){Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);liftTime=time+2.3;}
    }
    internal bool IsShown {get{return showing;}}
    internal bool HasInk {
        get {
            if(frame==null)return false;
            for(int i=0;i<w;i+=4)for(int j=0;j<h;j+=4)if(frame.GetPixel(i,j).A>190)return true;
            return false;
        }
    }
    public void Dispose(){HidePet();Free();DestroyHandle();}
}
}
