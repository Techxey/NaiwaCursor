using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Naiwa {
sealed partial class Studio {
    const int CW=932,CH=596,SX=24,SY=78,SW=404,SH=404,RX=460,RW=448;
    const int RailX=484,RailWidth=398;
    static readonly string[] symbols={"cursor","stars","sleep","egg"};
    static readonly string[] groups={"日常","彩蛋","待机","奶蛋联动"};
    static readonly int[] starts={1,10,16,22,26},sizes={40,56,72,96};
    Bitmap pond;
    void Static(Graphics g){
        Quality(g);g.Clear(Paper);hits.Clear();
        Mark(g,24,14);Label(g,"奶小蛙光标",68,0,210,61,17,Ink,true);
        Label(g,"桌面跟随",567,0,72,61,14,Ink);
        Toggle(g,641,30.5f,enabled,hover==ToggleID);Hit(ToggleID,555,11,137,39,hotkey||demo?"暂停或恢复桌面跟随   Ctrl + Alt + F8":"暂停或恢复桌面跟随");
        if(settings||hover==SettingsID)Box(g,settings?Wash:Tile,701,13,86,35,9);
        IconAt(g,"sliders",722,30.5f,18,settings?Blue:Ink);Label(g,"设置",741,0,44,61,14,settings?Blue:Ink,settings);
        Hit(SettingsID,701,13,86,35,"跟随设置");
        Line(g,Rule,1,803,21,803,40);
        if(hover==TrayID)Box(g,Hover,816,12,45,36,8);
        if(hover==CloseID)Box(g,C("E4444F"),868,12,45,36,8);
        IconAt(g,"min",838.5f,30.5f,17,Ink);Hit(TrayID,816,12,45,36,"收起到托盘   Esc");
        IconAt(g,"close",890.5f,30.5f,17,hover==CloseID?White:Ink);Hit(CloseID,868,12,45,36,"退出奶小蛙");
        Line(g,Rule,1,0,60.5f,CW,60.5f);
        Stage(g);
        if(settings)Settings(g);else Catalog(g);
        var focused=hits.Find(item=>item.Id==keyboard);
        if(focused!=null){
            var r=focused.R;
            Box(g,Color.Transparent,r.X-2,r.Y-2,r.Width+4,r.Height+4,9,C("273659"),1.7f);
        }
    }
    void Stage(Graphics g){
        // Cache the scenic artwork at the current monitor scale.
        int pixels;
        using(var matrix=g.Transform)pixels=(int)Math.Round(SW*matrix.Elements[0]);
        if(pond==null||pond.Width!=pixels){
            if(pond!=null)pond.Dispose();
            pond=new Bitmap(pixels,pixels,PixelFormat.Format32bppPArgb);
            using(var bg=Graphics.FromImage(pond))
            using(var stream=typeof(Studio).Assembly.GetManifestResourceStream("pond"))
            using(var image=new Bitmap(stream)){
                Scene.Quality(bg);bg.DrawImage(image,new Rectangle(0,0,pixels,pixels),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
            }
        }
        var saved=g.Save();g.TranslateTransform(SX,SY);
        using(var brush=new TextureBrush(pond,WrapMode.Clamp))
        using(var frame=Round(0,0,SW,SH,20)){
            brush.ScaleTransform((float)SW/pond.Width,(float)SH/pond.Height);
            g.FillPath(brush,frame);
        }
        Box(g,Alpha(White,188),16,16,78,30,15,Alpha(White,189));
        Label(g,active.ToString("00"),26,15,22,31,14,Ink,true,1,true);
        Label(g,"/",47,15,13,31,13,Soft,false,1,true);
        Label(g,Moves.Count.ToString(),60,15,22,31,14,Sub,false,1,true);
        // Playback controls sit below the lily pad and never cover the character.
        Box(g,Alpha(Ink,13),125,340,154,48,24);
        Box(g,Alpha(White,218),125,338,154,48,24,Alpha(White,225));
        if(hover==PrevID||hover==NextID)Dot(g,White,hover==PrevID?154:250,362,17);
        IconAt(g,"prev",154,362,20,hover==PrevID?Blue:Ink);
        IconAt(g,"next",250,362,20,hover==NextID?Blue:Ink);
        Dot(g,hover==PlayID?Deep:Blue,202,362,18);
        IconAt(g,paused?"play":"pause",202,362,19,White);
        Hit(PrevID,SX+134,SY+343,40,38,"上一个动作   ←");
        Hit(PlayID,SX+182,SY+342,40,40,paused?"继续预览":"暂停预览");
        Hit(NextID,SX+230,SY+343,40,38,"下一个动作   →");
        g.Restore(saved);
        Label(g,Moves.Name[active],SX+2,499,315,36,23,Ink,true);
        if(hover==ReplayID)Box(g,Hover,SX+323,502,81,32,8);
        IconAt(g,"replay",SX+343,518,17,hover==ReplayID?Blue:Sub);
        Label(g,"重播",SX+358,501,45,33,14,hover==ReplayID?Blue:Sub);
        Hit(ReplayID,SX+323,502,81,32,"重新播放   空格");
        IconAt(g,active>=16&&active<=20||active==25?"clock":"mouse",SX+11,557,18,Sub);
        Label(g,Moves.Tip[active],SX+29,540,378,34,15,Sub);
    }
    void Catalog(Graphics g){
        Label(g,"动作库",RX,74,128,40,22,Ink,true);
        if(playlist||hover==ListID)Box(g,Wash,797,78,111,33,9);
        IconAt(g,playlist?"pause":"list",815,94.5f,18,Blue);
        Label(g,playlist?"停止连播":"连续播放",832,77,78,34,14,Blue,true);
        Hit(ListID,797,78,111,33,playlist?"仅循环当前动作":"依次播放全部动作");
        float[] tabs={RX,RX+106,RX+212,RX+318};
        Line(g,Rule,1,RX,158.5f,RX+RW,158.5f);
        for(int i=0;i<4;i++){
            float x=tabs[i],w=i==3?125:80;
            Color color=category==i?Blue:hover==40+i?Ink:Sub;
            IconAt(g,symbols[i],x+11,135,18,color);
            Label(g,groups[i],x+28,118,w-24,34,15,color,i==category);
            Hit(40+i,x,117,w,41);
            if(category==i)Box(g,Blue,x,156,w-16,3,1.5f);
        }
        if(category==1){
            int feast=(int)Act.Feast;
            bool on=active==feast;
            Box(g,on?Wash:hover==feast?Hover:Tile,RX,176,RW,96,13,on?Blue:Color.Transparent,1.8f);
            if(on||hover!=feast)Thumb(g,feast,new RectangleF(RX,176,315,96),-1);
            Label(g,Moves.Name[feast],RX+116,192,145,33,17,on?Deep:Ink,true);
            Label(g,"吃掉桌面文件，变成奶蛋",RX+116,225,212,28,13,Sub);
            Hit(feast,RX,176,315,96,"试放动画，不会删除任何文件");
            Line(g,Alpha(Soft,62),1,RX+315,203,RX+315,245);
            Label(g,"自动触发",RX+327,206,64,36,13,Sub);
            Toggle(g,RX+394,224,Opt.EatFiles,hover==FeastSwitchID);
            Hit(FeastSwitchID,RX+318,186,127,76,"仅在删除桌面文件时触发，可单独关闭");
        }
        int cols=category==3?2:3;
        float tileW=cols==3?142:218,tileH=category==1?106:category==0?124:158;
        for(int i=starts[category];i<starts[category+1];i++){
            int j=i-starts[category];float x=RX+(j%cols)*(tileW+(cols==3?11:12)),y=(category==1?284:176)+(j/cols)*(tileH+12);
            bool on=i==active;
            Box(g,on?Wash:hover==i?Hover:Tile,x,y,tileW,tileH,13,on?Blue:hover==i?C("D9E4FC"):Color.Transparent,on?1.8f:1);
            if(on){
                Dot(g,Blue,x+tileW-18,y+18,8.6f);
                IconAt(g,"check",x+tileW-18,y+18,13,White);
            }
            if(on||hover!=i)Thumb(g,i,new RectangleF(x,y,tileW,tileH),-1);
            Label(g,Moves.Name[i],x+2,y+tileH-(category<=1?36:43),tileW-4,28,14,on?Deep:Ink,on,1);
            Hit(i,x,y,tileW,tileH);
        }
        if(category!=0){
            bool needPair=(category==3||active==19)&&!Opt.Pair;
            bool needSecret=(category==1||active==24)&&!Opt.Secrets;
            string prompt=category==1?"用摇晃、画圈和长按等手势触发彩蛋":category==2?"鼠标静止时进入待机，移动即可唤醒":"快速移动鼠标，奶蛋就会跟上来";
            if(needPair)prompt="开启奶蛋同行后可在桌面触发";
            else if(needSecret)prompt="开启随机彩蛋后可在桌面触发";
            if(active==(int)Act.Feast){
                needSecret=false;
                prompt=Opt.EatFiles?"只播放动画，不会修改文件或清空回收站":"自动触发已关闭，仍可在这里试放";
            }
            Box(g,Tile,RX,520,RW,52,11);
            IconAt(g,"info",RX+25,546,17,Sub);
            Label(g,prompt,RX+43,520,RW-55,52,14,Sub);
            if(needPair||needSecret){
                Label(g,"开启",RX+375,520,57,52,14,Blue,true,1);Hit(needPair?PairID:SecretID,RX+363,525,80,42);
            }
        }
    }
    void Settings(Graphics g){
        if(hover==BackID)Box(g,Tile,RX-3,77,37,34,9);
        IconAt(g,"back",RX+14,94,21,Ink);Hit(BackID,RX-3,77,37,34,"返回动作库");
        Label(g,"跟随设置",RX+42,74,180,40,22,Ink,true);
        Label(g,"恢复默认",798,76,109,36,14,hover==ResetID?Deep:Blue,false,2);
        Hit(ResetID,810,76,98,36,"恢复默认尺寸、延迟和联动选项");
        Box(g,Tile,RX,133,RW,196,14);
        Label(g,"角色尺寸",482,146,150,32,15,Ink,true);
        Label(g,Opt.Size+" px",760,146,123,32,15,Deep,true,2,true);
        Box(g,C("E8EDF5"),482,186,404,40,9);
        for(int i=0;i<4;i++){
            float x=485+99.5f*i;bool on=Opt.Size==sizes[i];
            if(on){Box(g,Alpha(Ink,16),x,190,99.5f,34,7);Box(g,White,x,189,99.5f,34,7);}
            Label(g,sizes[i].ToString(),x,188,99.5f,35,15,on||hover==50+i?Deep:Sub,true,1,true);Hit(50+i,x,189,99.5f,34);
        }
        Label(g,"跟随延迟",482,243,150,32,15,Ink,true);
        Label(g,Opt.Delay+" ms",760,243,123,32,15,Deep,true,2,true);
        float x0=RailX+(Opt.Delay-40)*RailWidth/140f;
        Line(g,C("DCE3EF"),5,RailX,296,RailX+RailWidth,296);
        if(x0>RailX)Line(g,Blue,5,RailX,296,x0,296);
        Dot(g,Alpha(Ink,22),x0,297,11);Dot(g,White,x0,296,10);Dot(g,Blue,x0,296,slider||hover==ScrollID?7:5.5f);
        Hit(ScrollID,RailX-12,280,RailWidth+24,32,"数值越小，跟随越紧");
        Box(g,Tile,RX,344,RW,154,14);Line(g,C("E4E8EF"),1,482,421,886,421);
        string[] names={"随机彩蛋","奶蛋同行"},tips={"摇晃、画圈或长按，解锁隐藏动作","让奶蛋一起奔跑、追尾和休息"};
        for(int i=0;i<2;i++){
            int id=i==0?SecretID:PairID,center=382+i*77;
            Box(g,White,481,center-20,40,40,11);
            IconAt(g,i==0?"stars":"egg",501,center,22,i==0?Blue:C("DA8506"));
            Label(g,names[i],536,center-24,190,24,15,Ink,true);
            Label(g,tips[i],536,center+1,290,24,13,Sub);
            Toggle(g,846,center,i==0?Opt.Secrets:Opt.Pair,hover==id);
            Hit(id,473,center-33,420,66);
        }
        Box(g,Tile,RX,513,RW,59,13);IconAt(g,"keys",493,542,22,Sub);
        Label(g,"暂停或恢复跟随",518,513,182,59,14,Sub);
        if(hotkey||demo){
            string[] keys={"Ctrl","Alt","F8"};
            for(int i=0;i<3;i++){
                int x=757+i*45;
                Box(g,White,x,529,39,27,6,C("DDE3EC"));
                Label(g,keys[i],x,528,39,28,13,Sub,true,1,true);
            }
        }else Label(g,"使用托盘菜单",722,513,162,59,14,Sub,false,2);
    }
    static Act Playback(int id,double elapsed,out double phase){
        var a=(Act)id;
        double length=Moves.Duration[id];
        if(a==Act.Feast){
            double k=elapsed%(length+.87);
            if(k>=length){a=Act.Hop;phase=Math.Min(.999,(k-length)/.60);}
            else phase=k/length;
        }else if(a==Act.Change){
            double k=elapsed%2.62;
            if(k>1.73){a=Act.Hop;phase=Math.Min(1,(k-1.73)/.71);}else phase=Math.Min(.999,k/1.19);
        }else{
            bool cycle=a==Act.Walk||a==Act.Run||a==Act.Pedal||a==Act.Chase||a==Act.Sit||a==Act.Pull||a==Act.Pillow||a==Act.Peek;
            double k=elapsed%(length+(cycle?0:.5));
            phase=k<=length?k/length:0;
            if(!cycle&&k>=length)a=Act.Idle;
        }
        return a;
    }
    void Thumb(Graphics g,int id,RectangleF bounds,double elapsed){
        float size=(category==0?68:category==1?58:category==3?91:85)*(id==21?.84f:1);
        float x=bounds.X+bounds.Width/2+(id>=22&&id<25?size*.13f:0);
        double phase=Moves.Best[id];
        var a=elapsed<0?(Act)id:Playback(id,elapsed,out phase);
        var saved=g.Save();g.SetClip(bounds,CombineMode.Intersect);
        if(id==(int)Act.Feast)scene.Draw(g,a,phase,bounds.X+47,bounds.Bottom-13,64,1,true);
        else scene.Draw(g,a,phase,x,bounds.Bottom-(category<=1?40:48),size,1,true);
        g.Restore(saved);
    }
    void Animated(Graphics g,double elapsed){
        Scene.Quality(g);var save=g.Save();
        if(!settings&&hover>=1&&hover<=Moves.Count&&hover!=active){
            var area=hits.Find(item=>item.Id==hover);
            if(area!=null)Thumb(g,hover,area.R,Math.Max(0,clock.Elapsed.TotalSeconds-hoverSince));
        }
        g.SetClip(new RectangleF(SX+4,SY+8,SW-8,SH-80),CombineMode.Intersect);
        double phase;Act a=Playback(active,elapsed,out phase);
        float size=a==Act.Feast?190:a==Act.Chase||a==Act.Bump||a==Act.Watch?188:211;
        float x=SX+SW*.49f+(a==Act.Chase||a==Act.Watch||a==Act.Bump?22:0),y=SY+SH*.696f;
        if(a==Act.Feast)x-=19*(1-(float)Moves.Ease(.10,.35,phase));
        Scene.Shade(g,x+9,y+2,size*.93f,size*.174f,65);
        scene.Draw(g,a,phase,x,y,size,1,true);
        g.Restore(save);
    }
}
}
