// Declarations used only by the Windows cross build (64-bit Darwin ObjC ABI).
// Native builds use Apple headers and the SDK linker stubs directly.
#pragma once
#if !defined(NAIWA_CROSS)
#import <Cocoa/Cocoa.h>
#import <Carbon/Carbon.h>
#else
#include <stdint.h>
#if __arm64__
typedef bool BOOL;
#else
typedef signed char BOOL;
#endif
#define YES ((BOOL)1)
#define NO ((BOOL)0)
#define nil nullptr
typedef unsigned long NSUInteger;
typedef long NSInteger;
typedef double CGFloat;
typedef struct {double x,y;} NSPoint;
typedef struct {double width,height;} NSSize;
typedef struct {NSPoint origin;NSSize size;} NSRect;
typedef struct {NSUInteger location,length;} NSRange;
enum {NSCompositingOperationSourceOver=2,NSBackingStoreBuffered=2,NSWindowStyleMaskBorderless=0,
      NSWindowCollectionBehaviorCanJoinAllSpaces=1,NSWindowCollectionBehaviorStationary=16,
      NSWindowCollectionBehaviorIgnoresCycle=64, NSWindowCollectionBehaviorFullScreenAuxiliary=256,
      NSApplicationActivationPolicyAccessory=1, NSEventTypeLeftMouseDown=1, NSEventTypeLeftMouseUp=2,
      NSEventTypeRightMouseDown=3,NSEventTypeRightMouseUp=4,NSEventTypeScrollWheel=22,
      NSEventModifierFlagShift=1<<17, NSEventModifierFlagCommand=1<<20,NSImageInterpolationHigh=3};
@class NSString,NSArray,NSData,NSDictionary,NSWindow,NSView,NSEvent,NSImage,NSButton,NSScreen,NSNotification,NSTimer;
@protocol NSApplicationDelegate
@end
@protocol NSWindowDelegate
@end
__attribute__((objc_root_class))
@interface NSObject
+(instancetype)alloc;
+(instancetype)new;
-(instancetype)init;
@end
@interface NSString:NSObject
+(instancetype)stringWithFormat:(NSString*)fmt,...;
+(instancetype)stringWithUTF8String:(const char*)s;
-(NSString*)stringByAppendingPathComponent:(NSString*)x;
-(const char*)fileSystemRepresentation;
@end
@interface NSArray:NSObject
-(NSUInteger)count;
-(id)objectAtIndex:(NSUInteger)n;
@end
@interface NSData:NSObject
+(instancetype)dataWithContentsOfFile:(NSString*)path;
-(NSUInteger)length;
-(const void*)bytes;
-(NSData*)subdataWithRange:(NSRange)r;
@end
@interface NSBundle:NSObject
+(instancetype)mainBundle;
-(NSString*)resourcePath;
@end
@interface NSCache:NSObject
-(void)setCountLimit:(NSUInteger)n;
-(void)setObject:(id)obj forKey:(id)key;
-(id)objectForKey:(id)key;
@end
@interface NSUserDefaults:NSObject
+(instancetype)standardUserDefaults;
-(id)objectForKey:(NSString*)name;
-(NSInteger)integerForKey:(NSString*)name;
-(void)setInteger:(NSInteger)v forKey:(NSString*)name;
@end
@interface NSProcessInfo:NSObject
+(instancetype)processInfo;
-(double)systemUptime;
@end
@interface NSTimer:NSObject
+(instancetype)timerWithTimeInterval:(double)t target:(id)a selector:(SEL)s userInfo:(id)i repeats:(BOOL)r;
-(void)setTolerance:(double)t;
-(void)invalidate;
@end
@interface NSRunLoop:NSObject
+(instancetype)mainRunLoop;
-(void)addTimer:(NSTimer*)t forMode:(NSString*)m;
@end
@interface NSGraphicsContext:NSObject
+(instancetype)currentContext;
+(void)saveGraphicsState;
+(void)restoreGraphicsState;
-(void)setImageInterpolation:(NSUInteger)n;
@end
@interface NSAffineTransform:NSObject
+(instancetype)transform;
-(void)translateXBy:(double)x yBy:(double)y;
-(void)scaleXBy:(double)x yBy:(double)y;
-(void)rotateByDegrees:(double)a;
-(void)concat;
@end
@interface NSImageRep:NSObject
-(NSInteger)pixelsWide;
-(NSInteger)pixelsHigh;
@end
@interface NSImage:NSObject
-(NSArray*)representations;
-(instancetype)initWithContentsOfFile:(NSString*)s;
-(instancetype)initWithData:(NSData*)d;
-(NSSize)size;
-(void)setSize:(NSSize)s;
-(BOOL)isValid;
-(void)drawInRect:(NSRect)r fromRect:(NSRect)src operation:(NSUInteger)op fraction:(double)f respectFlipped:(BOOL)flip hints:(NSDictionary*)d;
@end
@interface NSColor:NSObject
+(instancetype)colorWithSRGBRed:(double)r green:(double)g blue:(double)b alpha:(double)a;
+(instancetype)clearColor;
+(instancetype)whiteColor;
-(void)set;
@end
@interface NSGradient:NSObject
-(instancetype)initWithStartingColor:(NSColor*)a endingColor:(NSColor*)b;
-(void)drawInRect:(NSRect)rect relativeCenterPosition:(NSPoint)pt;
@end
@interface NSBezierPath:NSObject
+(instancetype)bezierPath;
+(instancetype)bezierPathWithRoundedRect:(NSRect)r xRadius:(double)x yRadius:(double)y;
+(instancetype)bezierPathWithRect:(NSRect)r;
+(instancetype)bezierPathWithOvalInRect:(NSRect)r;
-(void)moveToPoint:(NSPoint)p;
-(void)lineToPoint:(NSPoint)p;
-(void)closePath;
-(void)setLineWidth:(double)w;
-(void)stroke;
-(void)fill;
-(void)addClip;
@end
@interface NSWorkspace:NSObject
+(instancetype)sharedWorkspace;
-(NSImage*)iconForFileType:(NSString*)ext;
@end
@interface NSCursor:NSObject
+(instancetype)pointingHandCursor;
+(instancetype)resizeLeftRightCursor;
+(instancetype)arrowCursor;
-(void)set;
@end
@interface NSEvent:NSObject
+(NSPoint)mouseLocation;
+(NSUInteger)pressedMouseButtons;
+(double)doubleClickInterval;
+(id)addGlobalMonitorForEventsMatchingMask:(NSUInteger)mask handler:(void(^)(NSEvent*))handler;
+(void)removeMonitor:(id)m;
-(NSUInteger)type;
-(NSUInteger)modifierFlags;
-(unsigned short)keyCode;
-(double)scrollingDeltaY;
-(NSPoint)locationInWindow;
@end
@interface NSResponder:NSObject
-(void)keyDown:(NSEvent*)e;
@end
@interface NSView:NSResponder
-(instancetype)initWithFrame:(NSRect)frame;
-(NSWindow*)window;
-(NSRect)bounds;
-(void)setBounds:(NSRect)b;
-(void)setNeedsDisplay:(BOOL)flag;
-(void)setNeedsDisplayInRect:(NSRect)r;
-(NSPoint)convertPoint:(NSPoint)p fromView:(NSView*)v;
-(void)setToolTip:(NSString*)s;
@end
@interface NSButton:NSView
-(void)setImage:(NSImage*)i;
-(void)setTarget:(id)t;
-(void)setAction:(SEL)s;
-(NSInteger)sendActionOn:(NSUInteger)m;
@end
@interface NSStatusItem:NSObject
-(NSButton*)button;
@end
@interface NSStatusBar:NSObject
+(instancetype)systemStatusBar;
-(NSStatusItem*)statusItemWithLength:(double)w;
@end
@interface NSScreen:NSObject
+(NSArray*)screens;
+(instancetype)mainScreen;
-(NSRect)frame;
-(NSRect)visibleFrame;
@end
@interface NSWindow:NSResponder
-(instancetype)initWithContentRect:(NSRect)r styleMask:(NSUInteger)mask backing:(NSUInteger)backing defer:(BOOL)d;
-(void)setTitle:(NSString*)n;
-(void)setDelegate:(id)d;
-(void)setContentView:(NSView*)v;
-(void)setOpaque:(BOOL)b;
-(void)setBackgroundColor:(NSColor*)c;
-(void)setReleasedWhenClosed:(BOOL)b;
-(void)setCanHide:(BOOL)b;
-(void)setHasShadow:(BOOL)b;
-(void)setIgnoresMouseEvents:(BOOL)b;
-(void)setLevel:(NSInteger)n;
-(void)setCollectionBehavior:(NSUInteger)b;
-(void)setFrameOrigin:(NSPoint)p;
-(void)setFrame:(NSRect)r display:(BOOL)flag;
-(void)orderOut:(id)sender;
-(void)orderFrontRegardless;
-(void)makeKeyAndOrderFront:(id)sender;
-(BOOL)makeFirstResponder:(NSResponder*)r;
-(void)performWindowDragWithEvent:(NSEvent*)e;
-(BOOL)isVisible;
-(BOOL)isKeyWindow;
-(NSPoint)mouseLocationOutsideOfEventStream;
-(NSRect)frame;
-(NSInteger)windowNumber;
+(NSInteger)windowNumberAtPoint:(NSPoint)p belowWindowWithWindowNumber:(NSInteger)win;
@end
@interface NSApplication:NSResponder
+(instancetype)sharedApplication;
-(BOOL)setActivationPolicy:(NSInteger)p;
-(void)setDelegate:(id)d;
-(void)activateIgnoringOtherApps:(BOOL)flag;
-(NSEvent*)currentEvent;
-(void)terminate:(id)sender;
-(void)run;
@end
@interface NSAlert:NSObject
-(void)setMessageText:(NSString*)s;
-(void)setInformativeText:(NSString*)s;
-(NSInteger)runModal;
@end
typedef void* EventHotKeyRef;
typedef void* EventRef;
typedef void* EventHandlerCallRef;
typedef void* EventHandlerRef;
typedef int32_t OSStatus;
typedef struct {uint32_t signature,id;} EventHotKeyID;
typedef struct {uint32_t eventClass,eventKind;} EventTypeSpec;
enum {kEventClassKeyboard=0x6b657962,kEventHotKeyPressed=5,kVK_F8=100,controlKey=1<<12,optionKey=1<<11};
extern "C" {
extern NSString* const NSRunLoopCommonModes;
NSString* NSHomeDirectory(void);
void* GetApplicationEventTarget(void);
OSStatus InstallEventHandler(void*,OSStatus(*)(EventHandlerCallRef,EventRef,void*),uint32_t,const EventTypeSpec*,void*,EventHandlerRef*);
OSStatus RegisterEventHotKey(uint32_t,uint32_t,EventHotKeyID,void*,uint32_t,EventHotKeyRef*);
OSStatus UnregisterEventHotKey(EventHotKeyRef);
OSStatus RemoveEventHandler(EventHandlerRef);
}
#endif
