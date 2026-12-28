using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Naiwa {
static class Checks {
    static readonly HashSet<Act> Seen=new HashSet<Act>();
    static readonly List<string> report=new List<string>();
    static Motion motion;
    static double time;
    static Reading data;
    static void Tick(double dt,int x=760,int y=440,bool down=false,bool right=false,int wheel=0){
        time+=dt;data.X=x;data.Y=y;data.Down=down;data.Right=right;data.Wheel=wheel;
        motion.Update(data,time);
        Seen.Add(motion.Action);
        if(Double.IsNaN(motion.X)||motion.Progress<0||motion.Progress>1)throw new Exception("invalid frame");
    }
    static void Init(){motion=new Motion();time=10;data=new Reading{Monitor=new Rectangle(0,0,2400,1600),Scale=1};Tick(.02);}
    static void Is(Act a){
        if(motion.Action!=a)throw new Exception("Expected "+a+", got "+motion.Action+" at "+time);
        report.Add("OK "+a);
    }
    static void Sprint(int n,bool companion,bool trip){
        Init();motion.Pair=companion;motion.Choice=trip?1:0;
        for(int i=1;i<=n;i++)Tick(.02,760+i*28);
        if(n>22)Is(Act.Chase);else Is(Act.Run);
        Tick(.075,760+n*28);
    }
    static void TestLogic(){
        Init();Tick(.02,765);Is(Act.Walk);
        Sprint(13,false,false);Is(Act.Stop);
        Sprint(12,false,true);Is(Act.Trip);
        Sprint(27,true,false);Is(Act.Bump);
        Sprint(27,true,true);Is(Act.Watch);
        Init();Tick(.02,809);Tick(.02,874);Tick(.02,800);Is(Act.Turn);
        Init();Tick(.01,760,440,true);Is(Act.Tap);Tick(.05);Tick(.08,760,440,true);Is(Act.Clap);
        Init();Tick(.02,760,440,false,true);Is(Act.Right);
        Init();Tick(.02,760,440,true);Tick(.04,803,420,true);Is(Act.Pull);
        Init();Tick(.02,760,440,false,false,-120);Is(Act.Pedal);
        Init();Tick(.02,760,440,true);Tick(.56,760,440,true);Is(Act.Change);
        Tick(.88,760,440,true);Tick(.04);Is(Act.Hop);
        Init();for(int i=0;i<8;i++)Tick(.08,760+(i%2==0?62:-62));Is(Act.Laugh);
        Init();for(int i=0;i<68;i++){double a=i*Math.PI/16;Tick(.022,760+(int)(Math.Cos(a)*89),440+(int)(Math.Sin(a)*89));}Is(Act.Dizzy);
        Init();Tick(.025,2399);Is(Act.Wall);Tick(2.16,2399);Is(Act.Peek);
        Init();Tick(5.1);Is(Act.Look);Tick(5.1);Is(Act.Pat);Tick(10.7);Is(Act.Sit);Tick(10.2);Is(Act.Hug);
        Tick(29.7);Is(Act.Sleep);Tick(8.4);Is(Act.Pillow);Tick(.014,763);Is(Act.Wake);
        Init();motion.Pair=false;motion.Secrets=false;Tick(1.2,1);Tick(2.1,1);Is(Act.Idle);Tick(38,1);Is(Act.Sit);Tick(30,1);Is(Act.Sleep);
        Init();data.Press=true;data.Up=true;Tick(.018);Is(Act.Tap);
        data.Press=false;data.Up=false;Tick(.2);data.Press=true;data.Up=true;Tick(.01);Is(Act.Clap);
        Init();Tick(.01,760,440,true);Tick(.6,760,440,true);Is(Act.Change);
        Tick(.025,780,440,true);Is(Act.Pull);Tick(.02,780,440);
        if(motion.Action==Act.Hop)throw new Exception("Canceled charge still hopped");
        Init();motion.Secrets=false;Tick(.01,760,440,true);Tick(1.3,760,440,true);Is(Act.Idle);
        Init();motion.EatFiles=false;data.Meal=true;Tick(.02);Is(Act.Idle);
        motion.Secrets=false;motion.Pair=false;motion.EatFiles=true;
        Tick(.02);Is(Act.Feast);data.Meal=false;
        Tick(.43,790,440,true);Is(Act.Feast);Tick(.7,960);Is(Act.Feast);
        Tick(1.05,961,440,false,true,-120);Is(Act.Feast);Tick(1.1);Is(Act.Feast);
        Tick(1.3);Tick(4.5);Is(Act.Feast);
        if(motion.Progress!=1||motion.BusyEating)throw new Exception("Egg did not settle");
        Tick(.02,773);Is(Act.Hop);
        Tick(.75,773);Is(Act.Idle);
        for(int n=1;n<=Moves.Count;n++)if(!Seen.Contains((Act)n))throw new Exception("untested: "+n);
    }
    static void CheckNotifications(string dir){
        var root=Directory.CreateDirectory(Path.Combine(dir,"meals-"+Guid.NewGuid().ToString("N"))).FullName;
        var child=Directory.CreateDirectory(Path.Combine(root,"sub")).FullName;
        using(var source=new MealSource(root)){
            if(!System.Threading.SpinWait.SpinUntil(()=>source.Ready,3000))throw new Exception("Watcher did not start");
            var before=Path.Combine(root,"change.txt");
            var after=Path.Combine(root,"change.md");
            using(File.Open(before,FileMode.CreateNew)){}
            File.Move(before,after);
            using(new FileStream(Path.Combine(child,"nested.txt"),FileMode.CreateNew,FileAccess.Write,FileShare.Delete,256,FileOptions.DeleteOnClose)){}
            using(new FileStream(Path.Combine(root,"cache.tmp"),FileMode.CreateNew,FileAccess.Write,FileShare.Delete,256,FileOptions.DeleteOnClose)){}
            System.Threading.Thread.Sleep(380);string type;int count;
            if(source.Take(out type,out count))throw new Exception("Unexpected meal");
            for(int i=0;i<4;i++)using(new FileStream(Path.Combine(root,"probe"+i+".txt"),FileMode.CreateNew,FileAccess.Write,FileShare.Delete,256,FileOptions.DeleteOnClose)){}
            System.Threading.Thread.Sleep(630);
            if(!source.Take(out type,out count)||count!=3||type!=".txt")throw new Exception("Removal batch not recognised");
            using(var icon=new MealIcon(type,count)){
                if(icon.Image==null)throw new Exception("No text file icon");
            }
            if(source.Take(out type,out count))throw new Exception("Unexpected duplicate");
            report.Add("OK desktop notification, subfolder and rename exclusions, grouped file icons");
        }
    }
    public static void Run(string dir){
        Directory.CreateDirectory(dir);
        TestLogic();
        CheckNotifications(dir);
        using(var atlas=new Atlas()){
            var scene=new Scene(atlas);atlas.Verify();
            report.Add("Decoded all "+atlas.Count+" frames");
            using(var studio=new Studio(scene,true))studio.Snapshot(dir);
            report.Add("OK preview controls, settings, hit targets and tray switches");
            Gallery.Save(scene,dir,false);
            // Exercise a native layered window outside the visible monitor without sending input.
            using(var window=new Companion(scene)){
                data=new Reading{Monitor=new Rectangle(-24000,-24000,2400,1600),X=-23000,Y=-23000,Scale=1};
                window.Tick(0,data);window.Tick(.02,data);
                if(!window.IsShown||!window.HasInk)throw new Exception("Desktop overlay empty");
                window.HidePet();
                if(window.IsShown)throw new Exception("Desktop overlay did not hide");
                foreach(var edge in new[]{new Point(-24000,-23000),new Point(-21601,-23000),new Point(-23000,-24000),new Point(-23000,-22401)}){
                    data.X=edge.X;data.Y=edge.Y;data.Scale=1.5;
                    for(int i=0;i<65;i++)window.Tick(i*.04,data);
                    if(window.M.Action!=Act.Peek||!window.IsShown||!window.HasInk)throw new Exception("Edge peek failed at "+edge);
                    window.HidePet();
                }
                report.Add("OK layered window, visibility and all four monitor edges");
                data.X=-23996;data.Y=-23993;data.Meal=true;
                window.Feed(".txt",3);window.Tick(4,data);data.Meal=false;
                foreach(double t in new[]{4.43,4.81,5.5,6.4,6.93,7.4,8.6,12.5}){
                    window.Tick(t,data);
                    if(!window.IsShown||!window.HasInk||window.M.Action!=Act.Feast)throw new Exception("Meal missing at "+t);
                }
                window.HidePet();
                report.Add("OK file flight, belly, transformation and persistent egg on overlay");
                using(var reader=new MouseReader()){
                    reader.Start(window.Handle);
                    if(!reader.Raw)throw new Exception("Raw mouse input registration failed");
                    report.Add("OK raw mouse input registration");
                }
            }
        }
        report.Add(Moves.Count+" / "+Moves.Count+" actions reached from input sequences.");
        File.WriteAllLines(Path.Combine(dir,"results.txt"),report);
    }
}
}
