#include "Panel.hpp"
using namespace Naiwa;

@interface NaiwaWindow : NSWindow
@end
@implementation NaiwaWindow
-(BOOL)canBecomeKeyWindow{return YES;}
-(BOOL)canBecomeMainWindow{return self==panel;}
@end
@interface NaiwaBoard:NSView
@end
@implementation NaiwaBoard
-(BOOL)isFlipped{return YES;}
-(BOOL)acceptsFirstResponder{return YES;}
-(BOOL)acceptsFirstMouse:(NSEvent*)e{return YES;}
-(void)drawRect:(NSRect)dirty{drawBoard();}
-(void)mouseDown:(NSEvent*)e{
    NSPoint p=[self convertPoint:[e locationInWindow] fromView:nil];focus=-1;
    pressed=Targets().hit(p);
    if(pressed==ScrollID)delayAt(p.x);
    else if(pressed<0&&p.y<60)[panel performWindowDragWithEvent:e];
    [self setNeedsDisplay:YES];
}
-(void)mouseDragged:(NSEvent*)e{
    if(pressed==ScrollID)delayAt([self convertPoint:[e locationInWindow] fromView:nil].x);
}
-(void)mouseUp:(NSEvent*)e{
    NSPoint p=[self convertPoint:[e locationInWindow] fromView:nil];
    int hit=pressed;pressed=-1;
    if(hit==ScrollID){delayAt(p.x);savePrefs();}
    else if(hit>=0&&hit==Targets().hit(p))use(hit);
}
-(void)keyDown:(NSEvent*)e{
    int key=[e keyCode];auto flags=[e modifierFlags];
    if(flags&NSEventModifierFlagCommand){
        if(key==12){use(CloseID);return;}
        if(key==13||key==46){hidePanel();return;}
        if(key==43){openPanel(true);return;}
    }
    switch(key){
        case 53:hidePanel();break;
        case 48:Targets().advance((flags&NSEventModifierFlagShift)?-1:1);[self setNeedsDisplay:YES];break;
        case 123:case 124:
            if(focus==ScrollID){m.Delay=(int)Clamp(m.Delay+(key==123?-5:5),40,180);savePrefs();[self setNeedsDisplay:YES];}
            else {focus=-1;use(key==123?PrevID:NextID);}
            break;
        case 49:case 36:case 76:use(focus>=0?focus:ReplayID);break;
        default:[super keyDown:e];
    }
}
@end
@interface NaiwaMenu:NSView
@end
@implementation NaiwaMenu
-(BOOL)isFlipped{return YES;}
-(BOOL)acceptsFirstResponder{return YES;}
-(void)drawRect:(NSRect)dirty{drawMenu();}
-(void)mouseUp:(NSEvent*)e{pickRow(row([self convertPoint:[e locationInWindow] fromView:nil]));}
-(void)mouseDown:(NSEvent*)e{}
-(void)keyDown:(NSEvent*)e{
    switch([e keyCode]){
        case 53:pickRow(-1);break;
        case 36:case 49:case 76:pickRow(menuHover);break;
        case 125:case 48:menuHover=(menuHover+1)%6;[self setNeedsDisplay:YES];break;
        case 126:menuHover=menuHover<1?5:menuHover-1;[self setNeedsDisplay:YES];break;
        default:[super keyDown:e];
    }
}
@end
static NSRect petClip;
static double anchorX,anchorY;
@interface NaiwaPet:NSView
@end
@implementation NaiwaPet
-(BOOL)isFlipped{return YES;}
-(BOOL)isOpaque{return NO;}
-(void)drawRect:(NSRect)dirty{
    save();clip(petClip);[[NSGraphicsContext currentContext]setImageInterpolation:NSImageInterpolationHigh];
    double h=m.Size;
    if(m.Action==Peek&&m.Edge==2){
        transform(anchorX,anchorY-h*.5,180);draw(m.Action,m.Progress(),0,h*.5,h,m.Facing,false,m.WheelSign);
    }else{
        double phase=m.Action==Feast&&!m.BusyEating()?1+(m.Elapsed-Naiwa::Duration[Feast])/2.8:m.Progress();
        draw(m.Action,phase,anchorX,anchorY,h,m.Facing,false,m.WheelSign,m.Pair,mealIcon,stack);
    }
    restore();
}
@end
static NSWindow *makeWindow(NSView *view,bool overlay){
    NSWindow *w=overlay?[NSWindow alloc]:[NaiwaWindow alloc];
    w=[w initWithContentRect:[view bounds] styleMask:NSWindowStyleMaskBorderless backing:NSBackingStoreBuffered defer:NO];
    [w setReleasedWhenClosed:NO];[w setOpaque:NO];[w setBackgroundColor:[NSColor clearColor]];
    [w setHasShadow:!overlay];[w setContentView:view];[w setTitle:@"奶小蛙光标"];
    if(overlay){
        [w setCanHide:NO];[w setIgnoresMouseEvents:YES];[w setLevel:25];
        [w setCollectionBehavior:NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorStationary|NSWindowCollectionBehaviorIgnoresCycle|NSWindowCollectionBehaviorFullScreenAuxiliary];
    }
    return w;
}
static void paintPet(Reading r,double t){
    static double lastPaint=-1,lastLift=-1;
    static int prevSize=-1,prevX=0,prevY=0;
    static Act prev=Idle;
    m.Update(r,t);
    if(m.Action!=Feast||m.Progress()>=.24)mealIcon=nil;
    bool visible=[pet isVisible],quiet=m.Action==Idle||m.Action==Sleep||m.Action==Sit||m.Action==Pillow||m.Action==Hug||(m.Action==Feast&&!m.BusyEating());
    int x=(int)round(m.X),y=(int)round(m.Y);
    if(visible&&m.Size==prevSize&&prev==m.Action&&prevX==x&&prevY==y&&t-lastPaint<(quiet?.063:.031))return;
    anchorX=ceil(1.28*m.Size);anchorY=ceil(1.42*m.Size);
    double w=anchorX*2,h=anchorY+ceil(.47*m.Size),left=x-anchorX,top=y-anchorY;
    petClip=R(r.Monitor.Left-left,r.Monitor.Top-top,r.Monitor.Right-r.Monitor.Left,r.Monitor.Bottom-r.Monitor.Top);
    if(prevSize!=m.Size)[pet setFrame:R(left,-top-h,w,h) display:NO];
    else if(!visible||x!=prevX||y!=prevY)[pet setFrameOrigin:NSPoint{left,-top-h}];
    [sprite setNeedsDisplay:YES];
    if(!visible||t-lastLift>2.3){[pet orderFrontRegardless];lastLift=t;}
    prevX=x;prevY=y;prevSize=m.Size;prev=m.Action;lastPaint=t;
}
static void hoverBoard(bool over,double t){
    static double nextDraw=0;
    NSPoint pos=[board convertPoint:[panel mouseLocationOutsideOfEventStream] fromView:nil];
    int hit=over?Targets().hit(pos):-1;
    if(pressed==ScrollID)hit=ScrollID;
    if(hit!=hover){
        hover=hit;hoverSince=t;focus=-1;
        NSCursor *cursor=hit==ScrollID?[NSCursor resizeLeftRightCursor]:hit<0?[NSCursor arrowCursor]:[NSCursor pointingHandCursor];
        [cursor set];[board setNeedsDisplay:YES];
        NSString *tip=nil;
        switch(hit){
            case TrayID:tip=@"收起到菜单栏   Esc";break;
            case ToggleID:tip=hotkey?@"暂停或恢复桌面跟随   Control + Option + F8":@"暂停或恢复桌面跟随";break;
            case CloseID:tip=@"退出奶小蛙";break;
            case ReplayID:tip=@"重新播放   空格";break;
            case PlayID:tip=paused?@"继续预览":@"暂停预览";break;
            case NextID:tip=@"下一个动作   →";break;
            case PrevID:tip=@"上一个动作   ←";break;
            case ScrollID:tip=@"数值越小，跟随越紧";break;
            case FeastSwitchID:tip=@"仅在删除桌面文件时触发，可单独关闭";break;
            case Feast:tip=@"试放动画，不会删除任何文件";break;
        }
        [board setToolTip:tip];
    }
    if(t<nextDraw)return;
    nextDraw=t+.030;
    double duration=selected==13?2.62:selected==26?5.07:fmax(1.95,Naiwa::Duration[selected]+.34);
    if(!paused&&playlist&&t-since>=duration)selectAction(selected%26+1);
    if(!paused)[board setNeedsDisplayInRect:R(28,86,396,324)];
    if(!settings&&hover>=1&&hover<=26&&hover!=selected)[board setNeedsDisplayInRect:tile(hover)];
}
static bool feastOnLaunch=false;
static OSStatus handleKey(EventHandlerCallRef,EventRef,void*){use(ToggleID);return 0;}
static id monitor;
static NSTimer *timer;
static Reading events;
static bool lastDown,lastRight;
@interface NaiwaHost:NSObject<NSApplicationDelegate,NSWindowDelegate>
@end
@implementation NaiwaHost
-(void)applicationDidFinishLaunching:(NSNotification*)note{
    if(!loadArt()||!ui(@"base")){
        alert(@"无法载入动画资源",@"请将整个 NaiwaCursor.app 解压到同一目录，保持应用包完整。");[app terminate:nil];return;
    }
    srand(arc4random());loadPrefs();m.DoubleTime=[NSEvent doubleClickInterval];
    board=[[NaiwaBoard alloc]initWithFrame:R(0,0,932,596)];panel=makeWindow(board,false);
    quick=[[NaiwaMenu alloc]initWithFrame:R(0,0,258,300)];popup=makeWindow(quick,false);
    [popup setLevel:26];[popup setDelegate:self];
    sprite=[[NaiwaPet alloc]initWithFrame:R(0,0,152,108)];pet=makeWindow(sprite,true);
    statusItem=[[NSStatusBar systemStatusBar]statusItemWithLength:27];
    NSImage *icon=ui(@"status");[icon setSize:NSSize{19,19}];
    [[statusItem button]setImage:icon];[[statusItem button]setToolTip:@"奶小蛙光标 · 单击打开动作库"];
    [[statusItem button]setTarget:self];[[statusItem button]setAction:@selector(bar:)];
    [[statusItem button]sendActionOn:(1UL<<NSEventTypeLeftMouseUp)|(1UL<<NSEventTypeRightMouseUp)];
    EventTypeSpec type={kEventClassKeyboard,kEventHotKeyPressed};
    if(!InstallEventHandler(GetApplicationEventTarget(),handleKey,1,&type,nullptr,&handlerRef)){
        EventHotKeyID key={0x4e616977,1};
        RegisterEventHotKey(kVK_F8,controlKey|optionKey,key,GetApplicationEventTarget(),0,&hotkey);
    }
    // No key logging, accessibility control, mouse interception, or screen recording.
    monitor=[NSEvent addGlobalMonitorForEventsMatchingMask:((1UL<<NSEventTypeLeftMouseDown)|(1UL<<NSEventTypeLeftMouseUp)|(1UL<<NSEventTypeRightMouseDown)|(1UL<<NSEventTypeScrollWheel)) handler:^(NSEvent* e){
        if(!enabled)return;
        switch([e type]){
            case NSEventTypeLeftMouseDown:if(!lastDown)events.Press=true;break;
            case NSEventTypeLeftMouseUp:events.Up=true;break;
            case NSEventTypeRightMouseDown:if(!lastRight)events.Right=true;break;
            case NSEventTypeScrollWheel:{double dy=[e scrollingDeltaY];if(dy!=0)events.Wheel=dy>0?1:-1;break;}
            default:break;
        }
    }];
    openPanel(false);if(feastOnLaunch)selectAction(26);
    syncMeals();
    timer=[NSTimer timerWithTimeInterval:1./60 target:self selector:@selector(tick:) userInfo:nil repeats:YES];
    [timer setTolerance:.001];[[NSRunLoop mainRunLoop]addTimer:timer forMode:NSRunLoopCommonModes];
}
-(void)tick:(NSTimer*)unused{
    @autoreleasepool{
        double t=now();NSPoint p=[NSEvent mouseLocation];
        bool menu=[popup isVisible],over=false;
        if([panel isVisible]){
            over=!menu&&inside([panel frame],p)&&[NSWindow windowNumberAtPoint:p belowWindowWithWindowNumber:0]==[panel windowNumber];
            hoverBoard(over,t);
        }
        if(menu){
            static NSPoint previous={-1,-1};
            if(previous.x!=p.x||previous.y!=p.y){
                previous=p;int i=row([quick convertPoint:[popup mouseLocationOutsideOfEventStream] fromView:nil]);
                if(i!=menuHover){menuHover=i;[quick setNeedsDisplay:YES];}
            }
        }
        Reading r=events;events=Reading();
        NSUInteger buttons=[NSEvent pressedMouseButtons];
        r.Down=buttons&1;r.Right=r.Right||((buttons&2)&&!lastRight);
        lastDown=r.Down;lastRight=buttons&2;
        if(!enabled){hidePet();return;}
        r.X=p.x;r.Y=-p.y;
        NSRect b=[atScreen(p)frame];r.Monitor={b.origin.x,-b.origin.y-b.size.height,b.origin.x+b.size.width,-b.origin.y};
        if(meals.poll(t,m.BusyEating())){
            stack=meals.pending;meals.pending=0;r.Meal=true;
            mealIcon=meals.ext[0]?[[NSWorkspace sharedWorkspace]iconForFileType:[NSString stringWithUTF8String:meals.ext]]:nil;
        }
        if((over||menu)&&!r.Meal&&!m.BusyEating())hidePet();else paintPet(r,t);
    }
}
-(void)bar:(id)sender{
    if([popup isVisible]){pickRow(-1);return;}
    if([[app currentEvent]type]!=NSEventTypeRightMouseUp){openPanel(false);return;}
    NSPoint p=[NSEvent mouseLocation];NSRect v=[atScreen(p)visibleFrame];
    double x=Clamp(p.x-129,v.origin.x+4,v.origin.x+v.size.width-262);
    [popup setFrameOrigin:NSPoint{x,v.origin.y+v.size.height-305}];menuHover=-1;
    [app activateIgnoringOtherApps:YES];[popup makeKeyAndOrderFront:nil];[popup makeFirstResponder:quick];[quick setNeedsDisplay:YES];
}
-(void)windowDidResignKey:(NSNotification*)note{[popup orderOut:nil];menuHover=-1;}
-(BOOL)applicationShouldHandleReopen:(NSApplication*)sender hasVisibleWindows:(BOOL)visible{openPanel(false);return NO;}
-(void)applicationWillTerminate:(NSNotification*)note{
    [timer invalidate];if(monitor)[NSEvent removeMonitor:monitor];
    if(hotkey)UnregisterEventHotKey(hotkey);if(handlerRef)RemoveEventHandler(handlerRef);
    meals.stop();savePrefs();
}
@end
static NaiwaHost *host;
int main(int argc,char**argv){
    @autoreleasepool{
        app=[NSApplication sharedApplication];[app setActivationPolicy:NSApplicationActivationPolicyAccessory];
        if(argc>1&&!strcmp(argv[1],"--check")){
            if(!loadArt())return 2;
            int frames=0;
            for(auto &track:art)for(int i=0;i<track.n;i++)@autoreleasepool{
                if(![fetch(track.frames[i])isValid])return 3;frames++;
            }
            if(![ui(@"base")isValid]||![ui(@"status")isValid])return 4;
            for(int i=1;i<=26;i++)if(![ui([NSString stringWithFormat:@"grid%d",i])isValid])return 5;
            printf("OK: %d animation frames, 26 actions, AppKit image decoding\n",frames);return 0;
        }
        feastOnLaunch=argc>1&&!strcmp(argv[1],"--feast");
        host=[NaiwaHost new];[app setDelegate:host];[app run];
    }
    return 0;
}
