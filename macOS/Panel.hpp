#pragma once
#include "Scene.hpp"
#include "Meals.hpp"
namespace Naiwa {
enum Control {
    ToggleID=101,TrayID,PairID,SecretID,ScrollID,NextID=107,PrevID,ReplayID,PlayID,ListID,
    CloseID,SettingsID,BackID,ResetID,FeastSwitchID
};
static const int sizes[]={40,56,72,96},starts[]={1,10,16,22,26};
static const int menuIDs[]={ToggleID,0,SettingsID,SecretID,PairID,CloseID};
static const int rowY[]={6,77,118,159,200,241,294};
static NSWindow *panel,*popup,*pet;
static NSView *board,*quick,*sprite;
static NSStatusItem *statusItem;
static NSImage *mealIcon;
static int stack=1;
static NSApplication *app;
static Motion m;
static Meals meals;
static EventHotKeyRef hotkey;
static EventHandlerRef handlerRef;
static bool enabled=true,settings=false,paused=false,playlist=false;
static int selected=1,group=0,hover=-1,pressed=-1,focus=-1,menuHover=-1;
static double since=0,hoverSince=0,frozen=0,hiddenAt=-1;
static NSScreen* atScreen(NSPoint p){
    NSArray* screens=[NSScreen screens];
    for(NSUInteger i=0;i<[screens count];i++){
        NSScreen* s=[screens objectAtIndex:i];if(inside([s frame],p))return s;
    }
    return [NSScreen mainScreen];
}
static void alert(NSString *message,NSString *detail){
    NSAlert *box=[NSAlert new];[box setMessageText:message];[box setInformativeText:detail];[box runModal];
}
static int pref(NSString *key,int fallback){
    NSUserDefaults *d=[NSUserDefaults standardUserDefaults];return [d objectForKey:key]?(int)[d integerForKey:key]:fallback;
}
static void loadPrefs(){
    int size=pref(@"Size",56);for(int s:sizes)if(s==size)m.Size=s;
    m.Delay=(int)(5*round(Clamp(pref(@"Delay",100),40,180)/5));
    m.Pair=pref(@"Pair",1);m.Secrets=pref(@"Secrets",1);m.EatFiles=pref(@"EatFiles",1);
}
static void savePrefs(){
    NSUserDefaults *d=[NSUserDefaults standardUserDefaults];
    [d setInteger:m.Size forKey:@"Size"];[d setInteger:m.Delay forKey:@"Delay"];
    [d setInteger:m.Pair forKey:@"Pair"];[d setInteger:m.Secrets forKey:@"Secrets"];[d setInteger:m.EatFiles forKey:@"EatFiles"];
}
static void syncMeals(){
    if(!enabled||!m.EatFiles){meals.stop();return;}
    if(meals.queue<0){
        meals.start([[NSHomeDirectory() stringByAppendingPathComponent:@"Desktop"]fileSystemRepresentation]);
        if(meals.failed){
            m.EatFiles=false;savePrefs();
            alert(@"文件大餐已暂停",@"无法访问桌面。你仍然可以预览所有动作。若要自动触发，请在系统设置的「隐私与安全性」中允许访问桌面文件夹，然后在彩蛋页重新开启。");
        }
    }
}
static void hidePet(){
    if([pet isVisible])[pet orderOut:nil];
    if(!m.first)m.Reset();mealIcon=nil;
}
static void selectAction(int i){
    selected=i;group=i==26?1:i>=22?3:i>=16?2:i>=10?1:0;
    since=now();paused=false;focus=-1;hover=-1;
    [board setNeedsDisplay:YES];
}
static void hidePanel(){
    if([panel isVisible])hiddenAt=now();
    [panel orderOut:nil];hover=pressed=focus=-1;[[NSCursor arrowCursor]set];
}
static void openPanel(bool prefs){
    NSRect v=[atScreen([NSEvent mouseLocation])visibleFrame];
    double scale=Clamp(fmin((v.size.width-32)/932,(v.size.height-36)/596),.5,1);
    double w=932*scale,h=596*scale;
    NSPoint pos=[panel frame].origin;
    if(!since||pos.x<v.origin.x||pos.y<v.origin.y||pos.x+w>v.origin.x+v.size.width||pos.y+h>v.origin.y+v.size.height)
        pos={round(v.origin.x+(v.size.width-w)/2),round(v.origin.y+(v.size.height-h)/2)};
    [panel setFrame:R(pos.x,pos.y,w,h) display:NO];[board setBounds:R(0,0,932,596)];
    if(hiddenAt>=0){since+=now()-hiddenAt;hiddenAt=-1;}
    if(!since)since=now();
    settings=prefs;if(prefs)playlist=false;
    hover=pressed=focus=-1;
    [app activateIgnoringOtherApps:YES];[panel makeKeyAndOrderFront:nil];[panel makeFirstResponder:board];[board setNeedsDisplay:YES];
}
static void use(int actionID){
    switch(actionID){
        case CloseID:[app terminate:nil];break;
        case TrayID:hidePanel();break;
        case ToggleID:
            enabled=!enabled;hidePet();syncMeals();
            [[statusItem button]setToolTip:enabled?@"奶小蛙光标 · 单击打开动作库":@"奶小蛙光标 · 已暂停"];break;
        case SettingsID:case BackID:
            settings=actionID==SettingsID&&!settings;if(settings)playlist=false;
            if(focus>=0)focus=settings?BackID:SettingsID;hover=-1;break;
        case PlayID:if(paused)since=now()-frozen;else frozen=now()-since;paused=!paused;break;
        case ListID:playlist=!playlist;if(playlist)selectAction(selected);break;
        case NextID:case PrevID:selectAction((selected+(actionID==NextID?26:24))%26+1);break;
        case ReplayID:selectAction(selected);break;
        case PairID:m.Pair=!m.Pair;savePrefs();break;
        case SecretID:m.Secrets=!m.Secrets;savePrefs();break;
        case FeastSwitchID:m.EatFiles=!m.EatFiles;syncMeals();savePrefs();break;
        case ResetID:m.Size=56;m.Delay=100;m.Pair=m.Secrets=m.EatFiles=true;syncMeals();savePrefs();break;
        default:
            if(actionID>=1&&actionID<=26){playlist=false;selectAction(actionID);}
            if(actionID>=40&&actionID<=43){playlist=false;selectAction(actionID==41?26:starts[actionID-40]);}
            if(actionID>=50&&actionID<=53){m.Size=sizes[actionID-50];savePrefs();}
    }
    [board setNeedsDisplay:YES];[quick setNeedsDisplay:YES];
}
static int hint(){
    if(selected==26)return 0;
    if(!m.Pair&&(group==3||selected==19))return selected==19?19:22;
    if(!m.Secrets&&(group==1||selected==24))return selected==24?24:10;
    return 0;
}
static NSRect tile(int i){
    if(i==26)return R(460,176,315,96);
    int j=i-starts[group],cols=group==3?2:3;
    int w=cols==3?142:218,h=group==1?106:group==0?124:158;
    return R(460+j%cols*(w+(cols==3?11:12)),(group==1?284:176)+j/cols*(h+12),w,h);
}
struct Targets {
    NSRect rect[120]={};int ids[40]={},n=0;
    void add(int id,NSRect value){rect[id]=value;ids[n++]=id;}
    Targets(){
        add(ToggleID,R(555,11,137,39));add(SettingsID,R(701,13,86,35));
        add(TrayID,R(816,12,45,36));add(CloseID,R(868,12,45,36));
        add(PrevID,R(158,421,40,38));add(PlayID,R(206,420,40,40));add(NextID,R(254,421,40,38));add(ReplayID,R(347,502,81,32));
        if(settings){
            add(BackID,R(457,77,37,34));add(ResetID,R(810,76,98,36));
            for(int i=0;i<4;i++)add(50+i,R(485+99.5*i,189,99.5,34));
            add(ScrollID,R(472,280,422,32));add(SecretID,R(473,349,420,66));add(PairID,R(473,426,420,66));
        }else{
            add(ListID,R(797,78,111,33));
            for(int i=0;i<4;i++)add(40+i,R(460+i*106,117,i==3?125:80,41));
            if(group==1){add(26,tile(26));add(FeastSwitchID,R(778,186,127,76));}
            for(int i=starts[group];i<starts[group+1];i++)add(i,tile(i));
            int h=hint();if(h)add(h==19||h==22?PairID:SecretID,R(823,525,80,42));
        }
    }
    int hit(NSPoint p)const{for(int j=0;j<n;j++)if(inside(rect[ids[j]],p))return ids[j];return -1;}
    void advance(int dir)const{
        int j=0;while(j<n&&ids[j]!=focus)j++;
        focus=ids[j==n?(dir>0?0:n-1):(j+dir+n)%n];
    }
};
static void delayAt(double x){m.Delay=(int)(5*round(Clamp(40+(x-484)*140/398,40,180)/5));[board setNeedsDisplay:YES];}
static void animateThumb(int i,double t){
    NSRect r=tile(i);double l=r.origin.x,y=r.origin.y,w=r.size.width,h=r.size.height;
    put(@"hot",l-2,y-2,i);
    double s=(group==0?68:group==1?58:group==3?91:85)*(i==21?.84:1),p;
    Act a=playback(i,fmax(0,t-hoverSince),p);
    save();clip(r);
    if(i==26)draw(a,p,l+47,y+h-13,64);
    else draw(a,p,l+w/2+(i>=22&&i<25?s*.13:0),y+h-(group<=1?40:48),s);
    restore();
}
static void drawBoard(){
    double t=now();
    save();[[NSGraphicsContext currentContext]setImageInterpolation:NSImageInterpolationHigh];
    [[NSBezierPath bezierPathWithRoundedRect:R(0,0,932,596) xRadius:16 yRadius:16]addClip];
    put(@"base",0,0);
    put(@"switch",630,12,enabled+2*(hover==ToggleID));
    if(settings)put(@"settingsOn",697,10);else if(hover==SettingsID)put(@"settingsHot",697,10);
    if(hover==TrayID)put(@"hide",813,9);if(hover==CloseID)put(@"close",865,9);
    if(hover==PrevID)put(@"prev",159,421);if(hover==NextID)put(@"next",255,421);
    if(hover==ReplayID)put(@"replay",344,499);
    put(@"player",206,420,paused+2*(hover==PlayID));
    put(@"index",43,97,selected);put(@"title",20,493,selected);
    if(settings){
        put(@"prefs",452,68);if(hover==BackID)put(@"back",454,74);if(hover==ResetID)put(@"reset",793,74);
        if(!hotkey)put(@"noKey",711,516);
        for(int i=0;i<4;i++)if(sizes[i]==m.Size){
            if(hover>=50&&hover<=53&&hover!=50+i)put(@"sizeHot",474,141,i*4+hover-50);
            else put(@"size",474,141,i);
        }
        put(@"delay",469,237,m.Delay);put(@"secret",838,365,m.Secrets+2*(hover==SecretID));put(@"pair",838,442,m.Pair+2*(hover==PairID));
        if(hover==ScrollID||pressed==ScrollID){[color(0x2966f4)set];[[NSBezierPath bezierPathWithOvalInRect:R(477+(m.Delay-40)*398./140,289,14,14)]fill];}
    }else{
        put(@"grid",452,68,selected);
        if(playlist)put(@"stop",793,75);else if(hover==ListID)put(@"list",793,75);
        if(hover>=40&&hover<=43&&hover!=40+group)put(@"tab",460+106*(hover-40),116,hover-40);
        if(hover>=1&&hover<=26&&hover!=selected)animateThumb(hover,t);
        if(group==1)put(@"meal",846,205,(selected==26)*4+m.EatFiles+2*(hover==FeastSwitchID));
        if(selected==26)put(@"mealTip",457,517,m.EatFiles);
        if(hint())put(@"hint",457,517,hint());
    }
    save();clip(R(28,86,396,324));
    double p;Act a=playback(selected,paused?frozen:fmax(0,t-since),p);
    bool pair=a==Chase||a==Watch||a==Bump;double h=a==Feast?190:pair?188:211,x=24+404*.49+(pair?22:0),y=78+404*.696;
    if(a==Feast)x-=19*(1-Ease(.10,.35,p));
    oval(x+9,y+2,h*.93,h*.174,0x3e2c17,65);draw(a,p,x,y,h);restore();
    if(focus>=0){
        NSRect b=Targets().rect[focus];if(b.size.width){
            auto path=[NSBezierPath bezierPathWithRoundedRect:R(b.origin.x-2,b.origin.y-2,b.size.width+4,b.size.height+4) xRadius:9 yRadius:9];
            [color(0x273659)set];[path setLineWidth:1.7];[path stroke];
        }
    }
    restore();
}
static int row(NSPoint p){
    if(p.x>=6&&p.x<252)for(int i=0;i<6;i++)if(p.y>=rowY[i]&&p.y<rowY[i+1])return i;
    return -1;
}
static void pickRow(int i){
    [popup orderOut:nil];menuHover=-1;
    if(i<0||i>=6)return;
    if(i==1||i==2)openPanel(i==2);else use(menuIDs[i]);
}
static void drawMenu(){
    auto outline=[NSBezierPath bezierPathWithRoundedRect:R(.5,.5,257,299) xRadius:9 yRadius:9];
    [[NSColor whiteColor]set];[outline fill];[color(0xdbe1ea)set];[outline stroke];
    for(int i=0;i<6;i++){
        bool on=i==0?enabled:i==3?m.Secrets:m.Pair;
        if(!i&&!hotkey)put(@"menuNoKey",6,rowY[i],on+2*(menuHover==i));
        else put([NSString stringWithFormat:@"menu%d%d",i,on+2*(menuHover==i)],6,rowY[i]);
    }
}
}
