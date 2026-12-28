using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;

[assembly: AssemblyTitle("奶小蛙光标")]
[assembly: AssemblyProduct("奶小蛙光标")]
[assembly: AssemblyDescription("奶小蛙与奶蛋的桌面动态光标")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace Naiwa {
static class Program {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string caption);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr wnd,int msg,IntPtr a,IntPtr b);
    [STAThread] static int Main(string[] args) {
        try{Native.SetProcessDpiAwarenessContext((IntPtr)(-4));}catch(EntryPointNotFoundException){Native.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        bool test=args.Length==2&&(args[0]=="--check"||args[0]=="--preview");
        bool feast=args.Length==1&&args[0]=="--feast";
        try{
            if(test&&args[0]=="--preview"){
                Directory.CreateDirectory(args[1]);
                using(var atlas=new Atlas())Gallery.Save(new Scene(atlas),args[1],true);
                return 0;
            }
            if(test){Checks.Run(args[1]);return 0;}
            bool first;
            using(var lockFile=new Mutex(true,@"Local\NaiwaCursor.Desk.v1",out first)){
                if(!first){
                    IntPtr h=FindWindow(null,"奶小蛙光标");if(h!=IntPtr.Zero)PostMessage(h,0x8034,feast?(IntPtr)1:IntPtr.Zero,IntPtr.Zero);return 0;
                }
                using(var atlas=new Atlas())
                using(var studio=new Studio(new Scene(atlas),false)){
                    if(feast)studio.PreviewFeast();
                    Application.Run(studio);
                }
            }
            return 0;
        }catch(Exception ex){
            if(test){Directory.CreateDirectory(args[1]);File.WriteAllText(Path.Combine(args[1],"failure.txt"),ex.ToString());}
            else MessageBox.Show(ex.Message,"奶小蛙光标",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
}
