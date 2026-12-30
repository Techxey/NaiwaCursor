// Build-time exporter. Use the very same Windows controls and 2x artwork on both platforms.
// Only crops background / control states. The Mac app positions and animates poses at runtime.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
namespace Naiwa {
sealed partial class Studio {
    sealed class Bake {
        [STAThread] public static void Main(string[] args) {
            Application.EnableVisualStyles();
            using(var atlas=new Atlas())
            using(var studio=new Studio(new Scene(atlas),true)) studio.Export(args[0]);
        }
    }
    Bitmap surface;
    Graphics paint;
    string destination;
    void Write(string name, int x,int y,int w,int h) {
        using(var b=surface.Clone(new Rectangle(x*2,y*2,w*2,h*2),PixelFormat.Format32bppArgb))
            b.Save(Path.Combine(destination,name+".png"),ImageFormat.Png);
    }
    void Render(int over=-1){hover=over; Static(paint);}
    void Export(string dir) {
        destination=dir;Directory.CreateDirectory(dir);
        using(surface=new Bitmap(CW*2,CH*2))
        using(paint=Graphics.FromImage(surface)){
            paint.ScaleTransform(2,2);hotkey=true;Choose(1);Render();
            Write("base",0,0,CW,CH);
            for(int i=1;i<=26;i++) {
                Choose(i);Render();
                Write("title"+i,20,493,323,88);
                Write("index"+i,43,97,39,23);
                Write("grid"+i,452,68,469,514);
                var rect=hits.Find(t=>t.Id==i).R;
                int other=i==26?10:i==1?2:i==10?11:i==16?17:i==22?23:i-1;
                Choose(other);Render(i);
                Write("hot"+i,(int)rect.X-2,(int)rect.Y-2,(int)rect.Width+4,(int)rect.Height+4);
            }
            for(int i=0;i<4;i++){
                Choose(i==0?10:1);Render(40+i);
                Write("tab"+i,RX+106*i,116,i==3?125:80,37);
            }
            for(int i=0;i<2;i++){
                Choose(i==0?10:26);
                for(int j=0;j<4;j++){
                    Opt.EatFiles=j%2==1;Render(j>=2?FeastSwitchID:-1);
                    Write("meal"+(4*i+j),846,205,57,38);
                    if(i==1&&j<2)Write("mealTip"+j,457,517,454,58);
                }
            }
            Opt.EatFiles=true;Opt.Pair=Opt.Secrets=false;
            foreach(int i in new int[]{10,19,22,24}){
                Choose(i);
                Opt.Pair=i==24;Render();Write("hint"+i,457,517,454,58);
            }
            Choose(1);
            for(int i=0;i<4;i++){
                enabled=i%2==1;paused=i%2==1;
                Render(i>=2?ToggleID:-1);Write("switch"+i,630,12,65,37);
                Render(i>=2?PlayID:-1);Write("player"+i,206,420,40,40);
            }
            enabled=true;paused=false;
            Render(TrayID);Write("hide",813,9,51,42);
            Render(CloseID);Write("close",865,9,51,42);
            Render(PrevID);Write("prev",159,421,38,38);
            Render(NextID);Write("next",255,421,38,38);
            Render(ReplayID);Write("replay",344,499,87,38);
            Render(ListID);Write("list",793,75,119,39);
            playlist=true;Render();Write("stop",793,75,119,39);
            playlist=false;Render(SettingsID);Write("settingsHot",697,10,94,41);
            settings=true;Render();Write("settingsOn",697,10,94,41);
            Write("prefs",452,68,469,514);
            hotkey=false;Render();Write("noKey",711,516,183,52);hotkey=true;
            Render(BackID);Write("back",454,74,43,40);
            Render(ResetID);Write("reset",793,74,119,40);
            for(int i=0;i<4;i++){
                Opt.Size=sizes[i];Render();Write("size"+i,474,141,423,91);
                for(int j=0;j<4;j++)if(j!=i){
                    Render(50+j);Write("sizeHot"+(4*i+j),474,141,423,91);
                }
                Opt.Secrets=Opt.Pair=i%2==1;
                Render(i>=2?SecretID:-1);Write("secret"+i,838,365,57,34);
                Render(i>=2?PairID:-1);Write("pair"+i,838,442,57,34);
            }
            for(int i=40;i<=180;i+=5){
                Opt.Delay=i;Render();Write("delay"+i,469,237,428,80);
            }
            using(var quick=new QuickMenu(this)){
                for(int i=0;i<6;i++)for(int j=0;j<4;j++){
                    enabled=Opt.Pair=Opt.Secrets=j%2==1;
                    paint.Clear(Paper);Quality(paint);int height=i==0?71:i==5?53:41;
                    quick.DrawRow(paint,i,246,height,j>=2);
                    Write("menu"+i+j,0,0,246,height);
                    if(i==0){
                        hotkey=false;paint.Clear(Paper);quick.DrawRow(paint,i,246,height,j>=2);
                        Write("menuNoKey"+j,0,0,246,height);hotkey=true;
                    }
                }
            }
        }
    }
}
}
