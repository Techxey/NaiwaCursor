using System;
using System.Drawing;
using System.Collections.Generic;

namespace Naiwa {
enum Act {
    Idle,Walk,Run,Stop,Turn,Tap,Right,Clap,Pull,Pedal,
    Laugh,Dizzy,Trip,Change,Wall,Peek,Look,Pat,Sit,Hug,Sleep,Wake,
    Chase,Bump,Watch,Pillow,Feast,Hop,Ready,Egg,Solo
}
class Moves {
    public const int Count=(int)Act.Feast;
    public static readonly string[] Name = {
        "自在站立","企鹅散步","疯狂倒腾","紧急刹车","惯性甩头","伸手拍点","疑惑歪头","开心拍手","努力搬运","空中蹬腿",
        "捧腹大笑","晕头转向","摔倒装没事","变成奶蛋","撞墙反弹","探头偷窥",
        "左顾右盼","拍拍肚皮","坐下晃脚","抱住奶蛋","打哈欠入睡","突然惊醒",
        "奶蛋跟跑","追尾碰撞","围观摔跤","奶蛋枕头","文件大餐","弹跳","坐下" };
    public static readonly string[] Tip = {
        "移动鼠标，带奶小蛙散散步","慢慢移动鼠标","快速移动鼠标","快跑后突然停住","快速横移后马上反向","单击鼠标左键","单击鼠标右键","快速双击左键","按住左键拖动","上下滚动鼠标滚轮",
        "在短距离内快速左右摇动五次","连续画两个圈，尽量保持同一个方向","独自快跑后急停，偶尔会摔一跤","按住左键不移动，变成奶蛋后松开","快速移到屏幕边缘","在屏幕边缘停留两秒",
        "静止 5 秒，眨眨眼看看四周","静止 10 秒，低头拍肚皮","静止 20 秒，坐下来晃脚","静止 30 秒，把奶蛋抱在怀里","静止 60 秒，打哈欠睡觉","睡着后重新移动鼠标",
        "开启奶蛋同行，持续快跑一小段","奶蛋跟上后突然刹车","奶蛋跟跑时急停，有时会摔跤","开启同行，睡着 8 秒后枕着奶蛋","删除桌面文件，变身后移动鼠标即可恢复","松开左键","休息一下" };
    public static readonly double[] Duration = {
        2.8,.77,.47,.66,.50,.39,.91,.84,.76,.58,2.46,2.22,2.08,1.07,.77,1.23,2.32,2.04,1.85,2.37,2.85,.88,.49,.86,2.06,2.56,4.2,.54,.49
    };
    public static readonly string[] Key = "idle walk run stop turn click right clap pull pedal laugh dizzy trip change wall peek look pat sit hug sleep wake chase bump watch pillow feast hop ready egg solo".Split(' ');
    public static readonly float[] Best = {0,.19f,.08f,.22f,.47f,.24f,.49f,.29f,.38f,.1f,.32f,.2f,.47f,.87f,.285f,.28f,.32f,.46f,.19f,.56f,.47f,.36f,.23f,.32f,.63f,.28f,.125f,.3f,.5f};
    public static double Clamp(double a, double l, double h){return Math.Max(l,Math.Min(h,a));}
    public static double Hypot(double a,double b){return Math.Sqrt(a*a+b*b);}
    public static double Ease(double a,double b,double x){double t=Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
}
struct Reading {
    public int X,Y,Wheel;
    public bool Down,Press,Up,Right,Meal;
    public Rectangle Monitor;
    public double Scale;
}
class Motion : Moves {
    public Act Action=Act.Idle;
    public double Elapsed, X,Y, Speed;
    public int Facing=1, Edge=-1, WheelSign=1;
    public bool Pair=true, Secrets=true, EatFiles=true;
    public bool BusyEating {get{return Action==Act.Feast&&Elapsed<Duration[(int)Act.Feast];}}
    public int Size=56, Delay=100;
    public double DoubleTime=.47, DoubleRadius=6;
    public int Choice=-1;
    public double Progress {
        get {double q=Elapsed/Duration[(int)Action];
            if(Action==Act.Feast)return Math.Min(1,q);
            if(Action==Act.Change)return Math.Min(1,Elapsed/.73);
            if(Action==Act.Hug && q>=1)return .56+.11*Math.Sin(Elapsed*3);
            if(Action==Act.Sleep && q>=1)return .57+.12*Math.Sin(Elapsed*2.5);
            return q-Math.Floor(q);
        }
    }
    double prevT,stillAt,started,until=-1,pressedAt=-1,clickAt=-10,scrolled=-1,edgeLock=-1,gestureLock=-1,turnLock=-1;
    double prevX,prevY,downX,downY,clickX,clickY,stroke,fastAt=-1,lastFast=-1,tripAt=-10,lastMoved=-5,brakeAt=-1;
    int lastEdge=-1,moveDir=1;
    bool first=true,dragged,charging,running,chasing,wasLeft,canBrake;
    readonly Random rnd = new Random();
    readonly Queue<double> swaps=new Queue<double>();
    readonly List<PointF> trail=new List<PointF>();
    readonly List<double> times=new List<double>();

    public void Reset(){
        first=true;prevT=0;lastEdge=-1;Edge=-1;pressedAt=until=fastAt=lastFast=scrolled=turnLock=gestureLock=edgeLock=-1;
        dragged=charging=chasing=running=wasLeft=canBrake=false;stroke=Speed=0;clickAt=tripAt=lastMoved=brakeAt=-10;
        swaps.Clear();trail.Clear();times.Clear();Action=Act.Idle;Elapsed=0;
    }
    void Play(Act act,double t,bool once=false,bool restart=false){
        if(act!=Action||restart){started=t;Action=act;}
        until=once?started+Duration[(int)act]:-1;
    }
    bool Circles(double t,double x,double y){
        if(trail.Count>0&&Hypot(x-trail[trail.Count-1].X,y-trail[trail.Count-1].Y)<5)return false;
        while(times.Count>0 && t-times[0]>2.6){times.RemoveAt(0);trail.RemoveAt(0);}
        times.Add(t);trail.Add(new PointF((float)x,(float)y));
        if(trail.Count<14)return false;
        double x0=x,x1=x,y0=y,y1=y;
        foreach(PointF p in trail){x0=Math.Min(x0,p.X);x1=Math.Max(x1,p.X);y0=Math.Min(y0,p.Y);y1=Math.Max(y1,p.Y);}
        if(x1-x0<42||y1-y0<42||Math.Abs(Math.Log((x1-x0)/(y1-y0)))>1.1)return false;
        double sum=0,last=0,dist=0;
        for(int i=0;i<trail.Count;i++){
            PointF p=trail[i];double a=Math.Atan2(p.Y-(y0+y1)*.5,p.X-(x0+x1)*.5);
            if(i>0){double d=a-last;if(d>Math.PI)d-=2*Math.PI;if(d<-Math.PI)d+=2*Math.PI;sum+=d;dist+=Math.Abs(d);}
            last=a;
        }
        return Math.Abs(sum)>Math.PI*3.35 && Math.Abs(sum)>.73*dist;
    }
    public void Update(Reading m,double t) {
        if(m.Scale<=0)m.Scale=1;
        double sc=m.Scale,h=Size*sc;
        var bounds=m.Monitor;
        double dt=Clamp(t-prevT,.002,.09);
        if(first){
            prevX=m.X;prevY=m.Y;stillAt=prevT=started=t;
            X=m.X-.58*h;Y=m.Y+.53*h;first=false;Facing=moveDir=1;
        }
        double dx=(m.X-prevX)/sc,dy=(m.Y-prevY)/sc,dist=Hypot(dx,dy),spd=dist/dt;
        prevX=m.X;prevY=m.Y;prevT=t;
        Speed+=(spd-Speed)*(1-Math.Exp(-dt*18));
        bool move=dist>.34,press=m.Press||(m.Down&&!wasLeft),up=m.Up||(!m.Down&&wasLeft);
        wasLeft=m.Down;
        bool input=move||press||m.Right||m.Wheel!=0||m.Down||up;
        if(m.Meal&&EatFiles){
            Play(Act.Feast,t,true,true);
            swaps.Clear();times.Clear();trail.Clear();running=chasing=canBrake=dragged=charging=false;
            clickAt=pressedAt=scrolled=lastFast=fastAt=lastMoved=-10;stroke=Speed=0;
            Facing=m.X-bounds.Left<1.36*h?-1:1;
        }
        if(Action==Act.Feast){
            stillAt=t;
            if(EatFiles&&(t<until||!input)){
                Elapsed=t-started;
                // Keep the flight, bite and transformation uninterrupted even when the pointer is moving.
                if(m.X-bounds.Left<1.22*h)Facing=-1;
                else if(bounds.Right-m.X<1.22*h)Facing=1;
                double fx=Clamp(m.X-Facing*.735*h,bounds.Left+h*.77,bounds.Right-h*.77);
                double fy=Clamp(m.Y+.68*h,bounds.Top+1.31*h,bounds.Bottom-.13*h);
                double f=Hypot(fx-X,fy-Y)>13*h?1:1-Math.Exp(-dt*1450/Delay);
                X=Clamp(X+(fx-X)*f,bounds.Left+.72*h,bounds.Right-.72*h);
                Y=Clamp(Y+(fy-Y)*f,bounds.Top+1.30*h,bounds.Bottom-.13*h);
                return;
            }
            Play(Act.Hop,t,true,true);
        }
        if(input)stillAt=t;
        double idle=t-stillAt;
        if(move)lastMoved=t;
        double[] sides={m.X-bounds.Left,bounds.Right-1-m.X,m.Y-bounds.Top,bounds.Bottom-1-m.Y};
        int edge=0;for(int i=1;i<4;i++)if(sides[i]<sides[edge])edge=i;
        if(sides[edge]>4*sc)edge=-1;
        bool collision=Secrets && edge>=0 && edge!=lastEdge && t>edgeLock && Math.Max(Speed,spd)>760;
        lastEdge=edge;
        if(edge>=0)Edge=edge;
        bool reverse=false,laugh=false,dizzy=false;
        if(move&&!m.Down&&!press){
            if(Secrets&&t>gestureLock)dizzy=Circles(t,m.X/sc,m.Y/sc);
            if(Math.Abs(dx)>1.1&&Math.Abs(dx)>.75*Math.Abs(dy)){
                if(dx*stroke<0){
                    if(Math.Abs(stroke)>15 && spd>105 && t>gestureLock)swaps.Enqueue(t);
                    reverse=Math.Abs(stroke)>24 && t>turnLock && Speed>285;stroke=0;
                }
                stroke+=dx;
                if(Math.Abs(stroke)>6)moveDir=Math.Sign(dx);
            }
            while(swaps.Count>0&&t-swaps.Peek()>1.45)swaps.Dequeue();
            if(Secrets&&swaps.Count>=5&&t>gestureLock){
                float lo=m.Y,hi=m.Y;
                for(int i=trail.Count-1;i>=0&&times[i]>t-1.0;i--){lo=Math.Min(lo,trail[i].Y* (float)sc);hi=Math.Max(hi,trail[i].Y*(float)sc);}
                laugh=(hi-lo)<86*sc;
            }
        }
        if(dizzy||laugh){trail.Clear();times.Clear();swaps.Clear();gestureLock=t+3.35;}
        if(move&&Speed>545&&!m.Down){
            if(fastAt<0||t-lastFast>.19)fastAt=t;
            lastFast=t;running=true;
            if(t-fastAt>.068)canBrake=true;
            if(Pair&&t-fastAt>.39)chasing=true;
        }
        bool stopped=canBrake&&t-lastMoved>.061&&t-lastFast<.34&&t>brakeAt;
        bool egg=chasing&&Pair;
        if(t-lastFast>.22||stopped||m.Down||press||m.Right||m.Wheel!=0){running=chasing=canBrake=false;fastAt=-1;}
        if(m.Wheel!=0){scrolled=t;WheelSign=Math.Sign(m.Wheel);}
        if(press){
            bool twice=t-clickAt<=DoubleTime&&Hypot(m.X-clickX,m.Y-clickY)<=DoubleRadius*sc;
            downX=clickX=m.X;downY=clickY=m.Y;pressedAt=t;clickAt=twice?-10:t;
            dragged=charging=false;Play(twice?Act.Clap:Act.Tap,t,true,true);
        }
        if(m.Down&&pressedAt>=0&&Hypot(m.X-downX,m.Y-downY)>6*sc){dragged=true;charging=false;clickAt=-10;}
        if(m.Down&&!dragged&&pressedAt>=0&&t-pressedAt>.43&&Secrets)charging=true;
        if(m.Right)Play(Act.Right,t,true,true);
        else if(m.Down&&dragged)Play(Act.Pull,t);
        else if(m.Down&&charging)Play(Act.Change,t);
        else if(up&&charging){Play(Act.Hop,t,true,true);charging=false;}
        else if(press){}
        else if(t-scrolled<.32)Play(Act.Pedal,t);
        else if(dizzy||laugh)Play(dizzy?Act.Dizzy:Act.Laugh,t,true,true);
        else if(move&&(Action==Act.Pillow||Action==Act.Sleep))Play(Act.Wake,t,true,true);
        else if(t<until&&(Action==Act.Laugh||Action==Act.Dizzy||Action==Act.Trip||Action==Act.Watch||Action==Act.Wake)){}
        else if(collision){edgeLock=t+.9;Play(Act.Wall,t,true,true);canBrake=false;}
        else if(t<until&&(Action!=Act.Tap||!move)){}
        else if(stopped){
            bool trip=Secrets&&t-tripAt>5&&rnd.Next(5)==0;
            if(Choice>=0)trip=Choice==1;
            if(trip)tripAt=t;brakeAt=t+.65;
            Play(trip?(egg?Act.Watch:Act.Trip):(egg?Act.Bump:Act.Stop),t,true,true);
        }
        else if(reverse){turnLock=t+.47;Play(Act.Turn,t,true,true);}
        else if(move||t-lastMoved<.07)Play(chasing&&Pair?Act.Chase:running?Act.Run:Act.Walk,t);
        else if(idle>=68&&Pair)Play(Act.Pillow,t);
        else if(idle>=60)Play(Act.Sleep,t);
        else if(idle>=30&&Pair)Play(Act.Hug,t);
        else if(idle>=20.49)Play(Act.Sit,t);
        else if(idle>=20)Play(Act.Ready,t);
        else if(idle>=10&&idle<12.1)Play(Act.Pat,t);
        else if(idle>=5&&idle<7.32)Play(Act.Look,t);
        else if(edge>=0&&idle>=2&&idle<4.9&&Secrets)Play(Act.Peek,t);
        else Play(Act.Idle,t);
        if(up||!m.Down){pressedAt=-1;dragged=false;charging=false;}
        Elapsed=Math.Max(0,t-started);
        if(Action==Act.Turn||Action==Act.Run||Action==Act.Walk||Action==Act.Chase)Facing=moveDir;
        if(sides[0]<h*1.19)Facing=-1;
        else if(sides[1]<h*1.19)Facing=1;
        if(Action==Act.Wall&&Edge<2)Facing=Edge==0?-1:1;
        double targetX=m.X-Facing*h*((Action==Act.Tap||Action==Act.Pull)?.445:.59);
        double targetY=m.Y+h*.527;
        targetX=Clamp(targetX,bounds.Left+h*.57,bounds.Right-h*.57);
        targetY=Clamp(targetY,bounds.Top+h*1.18,bounds.Bottom-h*.14);
        if(Action==Act.Peek){
            if(Edge==0){Facing=1;targetX=bounds.Left-h*.064;}
            if(Edge==1){Facing=-1;targetX=bounds.Right+h*.064;}
            if(Edge==2)targetY=bounds.Top+h*.51;
            if(Edge==3)targetY=bounds.Bottom+h*.47;
        }
        double gap=Hypot(X-targetX,Y-targetY);
        double lag=m.Down?Delay*.53:Delay;
        double damp=gap>h*13?1:1-Math.Exp(-dt*1000/lag);
        X+=(targetX-X)*damp;Y+=(targetY-Y)*damp;
    }
}
}
