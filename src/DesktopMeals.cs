using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32.SafeHandles;

namespace Naiwa {
sealed class MealSource:IDisposable {
    readonly List<DesktopMeals> watchers=new List<DesktopMeals>();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly object gate=new object();
    long first,last;
    int count;
    string extension;
    public MealSource(params string[] directories){
        foreach(string directory in directories)if(!String.IsNullOrEmpty(directory)&&Directory.Exists(directory))
            watchers.Add(new DesktopMeals(directory,Offer));
    }
    internal bool Ready {get{return watchers.Exists(w=>w.Listening);}}
    internal void Offer(string type){
        lock(gate){
            last=clock.ElapsedMilliseconds;
            if(count==0){first=last;extension=type;}
            if(count<3)count++;
        }
    }
    public bool Take(out string type,out int stack){
        lock(gate){
            long now=clock.ElapsedMilliseconds;
            type=null;stack=0;
            if(count==0||now-last<108&&now-first<380)return false;
            if(now-last<6500){type=extension;stack=count;}
            count=0;extension=null;
            return stack>0;
        }
    }
    public void Dispose(){foreach(var watch in watchers)watch.Dispose();watchers.Clear();}
}

// Directory notifications only, no file content access and no scan of the Desktop.
// On NTFS the removal record carries an ID, so a file still on the same volume
// can be distinguished from one recycled or permanently deleted.
sealed class DesktopMeals : IDisposable {
    const uint Shared=7, Folder=0x02000000, Async=0x40000000, NoFollow=0x00200000;
    [StructLayout(LayoutKind.Sequential)] struct FileID { public uint Size,Kind;public long Index,Extra; }
    [StructLayout(LayoutKind.Sequential)] struct Op {public IntPtr status,count;public uint offset,high;public IntPtr signal;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool ReadDirectoryChangesExW(SafeFileHandle dir,IntPtr buf,int len,bool recurse,uint filter,
        IntPtr bytes,IntPtr overlap,IntPtr callback,int format);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetOverlappedResult(SafeFileHandle dir,IntPtr overlap,out uint bytes,bool wait);
    [DllImport("kernel32.dll")]static extern bool CancelIoEx(SafeFileHandle dir,IntPtr overlap);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern SafeFileHandle OpenFileById(SafeFileHandle hint,ref FileID id,uint access,uint share,IntPtr security,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle file,StringBuilder dest,uint capacity,uint flags);

    readonly string folder;
    readonly Action<string> offer;
    readonly ManualResetEvent stop=new ManualResetEvent(false);
    readonly Thread worker;
    internal volatile bool Listening,Extended;
    internal DesktopMeals(string root,Action<string> callback){
        folder=root;offer=callback;
        worker=new Thread(Observe){IsBackground=true,Name="Naiwa desktop notification"};
        worker.Start();
    }
    public static string[] Roots(){
        var home=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var common=Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        return String.Equals(home,common,StringComparison.OrdinalIgnoreCase)?new[]{home}:new[]{home,common};
    }
    internal static string Badge(string name){
        if(String.IsNullOrEmpty(name)||name[0]=='~'||name.StartsWith(".~")||name.IndexOfAny(new[]{'\\','/'})>=0)return null;
        string ext=Path.GetExtension(name).ToLowerInvariant();
        switch(ext){
            case ".tmp":case ".temp":case ".part":case ".crdownload":case ".download":case ".partial":return null;
        }
        if(name.Equals("desktop.ini",StringComparison.OrdinalIgnoreCase)||name.Equals("thumbs.db",StringComparison.OrdinalIgnoreCase))return null;
        if(ext.Length>12||ext.Length<2)return "";
        for(int j=1;j<ext.Length;j++)if(!Char.IsLetterOrDigit(ext[j]))return "";
        return ext;
    }
    static bool Gone(SafeFileHandle root,long index){
        if(index==0)return true;
        var id=new FileID{Size=24,Index=index};
        using(var target=OpenFileById(root,ref id,0,Shared,IntPtr.Zero,Folder|NoFollow)){
            if(target.IsInvalid)return true;
            var path=new StringBuilder(1024);
            uint n=GetFinalPathNameByHandle(target,path,1024,0);
            if(n==0||n>=1024)return true;
            var value=path.ToString();
            return value.IndexOf(@"\$Recycle.Bin\",StringComparison.OrdinalIgnoreCase)>=0;
        }
    }
    void Decode(SafeFileHandle root,IntPtr buffer,int total){
        const int Header=84;
        for(int offset=0;offset<=total-Header;){
            var at=IntPtr.Add(buffer,offset);
            int next=Marshal.ReadInt32(at),action=Marshal.ReadInt32(at,4),len=Marshal.ReadInt32(at,80);
            if(len<0||(len&1)!=0||len>total-offset-Header)return;
            if(action==2&&(Marshal.ReadInt32(at,56)&0x10)==0){
                string name=Marshal.PtrToStringUni(IntPtr.Add(at,Header),len/2);
                string ext=Badge(name);
                if(ext!=null&&!File.Exists(Path.Combine(folder,name))&&Gone(root,Marshal.ReadInt64(at,64)))offer(ext);
            }
            if(next<Header||next>total-offset)return;
            offset+=next;
        }
    }
    bool WatchNTFS(){
        using(var dir=CreateFile(folder,1,Shared,IntPtr.Zero,3,Folder|Async,IntPtr.Zero))
        using(var signal=new ManualResetEvent(false)){
            if(dir.IsInvalid)return false;
            const int capacity=65536;
            var buf=Marshal.AllocHGlobal(capacity);
            var op=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Op)));
            try{
                var waits=new WaitHandle[]{stop,signal};
                while(!stop.WaitOne(0)){
                    signal.Reset();
                    Marshal.StructureToPtr(new Op{signal=signal.SafeWaitHandle.DangerousGetHandle()},op,false);
                    if(!ReadDirectoryChangesExW(dir,buf,capacity,false,1,IntPtr.Zero,op,IntPtr.Zero,2)
                        &&Marshal.GetLastWin32Error()!=997)return false;
                    Extended=Listening=true;
                    uint n;
                    if(WaitHandle.WaitAny(waits)==0){
                        CancelIoEx(dir,op);GetOverlappedResult(dir,op,out n,true);return true;
                    }
                    if(!GetOverlappedResult(dir,op,out n,true))return false;
                    if(n==0||n>capacity)continue;
                    // Let Explorer finish its rename into the recycle directory.
                    if(stop.WaitOne(55))return true;
                    Decode(dir,buf,(int)n);
                }
                return true;
            }finally{Marshal.FreeHGlobal(op);Marshal.FreeHGlobal(buf);}
        }
    }
    void Observe(){
        try{
            try{ if(WatchNTFS())return; }catch(EntryPointNotFoundException){}
            Extended=Listening=false;
            using(var fallback=new FileSystemWatcher(folder)){
                fallback.IncludeSubdirectories=false;fallback.NotifyFilter=NotifyFilters.FileName;
                fallback.Deleted+=delegate(object sender,FileSystemEventArgs e){
                    var badge=Badge(e.Name);if(badge!=null&&!File.Exists(e.FullPath))offer(badge);
                };
                fallback.EnableRaisingEvents=true;Listening=true;stop.WaitOne();
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
         catch(System.ComponentModel.Win32Exception){}finally{Listening=false;stop.Dispose();}
    }
    public void Dispose(){
        try{stop.Set();}catch(ObjectDisposedException){}
        worker.Join(250);
    }
}

// Ask the Windows shell for the type's standard icon using only a placeholder extension.
sealed class MealIcon : IDisposable {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Info{
        public IntPtr icon;public int index;public uint attrs;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string display;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path,uint attrs,ref Info info,uint cb,uint flags);
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
    public readonly int Count;
    public readonly Bitmap Image;
    public MealIcon(string ext,int count){
        Count=Math.Min(3,count);
        var info=new Info();
        if(!String.IsNullOrEmpty(ext)){
            try{
                SHGetFileInfo("file"+ext,128,ref info,(uint)Marshal.SizeOf(info),0x110);
                if(info.icon!=IntPtr.Zero)using(var ico=Icon.FromHandle(info.icon))Image=ico.ToBitmap();
            }catch(ArgumentException){}catch(ExternalException){}
            finally{if(info.icon!=IntPtr.Zero)DestroyIcon(info.icon);}
        }
    }
    public void Dispose(){if(Image!=null)Image.Dispose();}
}
}
