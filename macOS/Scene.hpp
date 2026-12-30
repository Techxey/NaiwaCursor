#pragma once
#include "AppKitABI.h"
#include "Motion.hpp"
#include <stdint.h>
#include <stdio.h>
namespace Naiwa {
static NSRect R(double x,double y,double w,double h){return {{x,y},{w,h}};}
static bool inside(NSRect r,NSPoint p){return p.x>=r.origin.x&&p.x<r.origin.x+r.size.width&&p.y>=r.origin.y&&p.y<r.origin.y+r.size.height;}
static double now(){return [[NSProcessInfo processInfo]systemUptime];}
static NSString* resource(NSString* name){return [[[NSBundle mainBundle]resourcePath]stringByAppendingPathComponent:name];}
static void save(){[NSGraphicsContext saveGraphicsState];}
static void restore(){[NSGraphicsContext restoreGraphicsState];}
static void transform(double x,double y,double angle=0,double sx=1,double sy=1){
    NSAffineTransform *a=[NSAffineTransform transform];[a translateXBy:x yBy:y];
    if(angle)[a rotateByDegrees:angle];[a scaleXBy:sx yBy:sy];[a concat];
}
static void clip(NSRect r){[[NSBezierPath bezierPathWithRect:r]addClip];}
static void blit(NSImage* im, NSRect r){
    [im drawInRect:r fromRect:R(0,0,0,0) operation:NSCompositingOperationSourceOver fraction:1 respectFlipped:YES hints:nil];
}
static NSData *atlas;
static NSCache *cache;
struct Frame {int x,y,unit,offset,bytes;};
struct Track {Frame frames[256];int n;};
static Track art[31];
static bool loadArt(){
    cache=[NSCache new];[cache setCountLimit:132];
    atlas=[NSData dataWithContentsOfFile:resource(@"poses.pak")];
    const auto *p=(const unsigned char*)[atlas bytes];
    size_t len=[atlas length],off=4;
    if(len<8||memcmp(p,"NAI2",4))return false;
    auto take=[&](){int v=-1;if(off+4<=len){memcpy(&v,p+off,4);off+=4;}return v;};
    if(take()!=31)return false;
    for(int k=0;k<31;k++){
        int n=take(),id=-1;if(n<=0||n>32||off+n>len)return false;
        for(int i=0;i<31;i++)if(strlen(Key[i])==(unsigned)n&&!memcmp(p+off,Key[i],n))id=i;
        if(id==-1||art[id].n)return false;
        off+=n; Track &a=art[id];a.n=take();if(a.n<1||a.n>256)return false;
        for(int i=0;i<a.n;i++){
            Frame &f=a.frames[i];f.x=take();f.y=take();f.unit=take();f.bytes=take();f.offset=(int)off;
            if(f.unit<=0||f.bytes<24||off+f.bytes>len||memcmp(p+off,"\x89PNG\r\n\x1a\n",8))return false;
            off+=f.bytes;
        }
    }
    return off==len;
}
// PNG pHYs varies between the WebGL renderer and System.Drawing. The atlas offsets
// and UI crop coordinates refer to pixels, irrespective of the monitor's scale.
static NSImage* pixels(NSImage *im){
    NSArray *reps=[im representations];if(![reps count])return nil;
    NSImageRep *rep=[reps objectAtIndex:0];
    NSSize wh={(double)[rep pixelsWide],(double)[rep pixelsHigh]};
    if(wh.width<1||wh.height<1)return nil;
    [im setSize:wh];return im;
}
static NSImage* fetch(Frame f){
    NSString *key=[NSString stringWithFormat:@"f%d",f.offset];NSImage *im=[cache objectForKey:key];
    if(!im){
        NSRange range={(NSUInteger)f.offset,(NSUInteger)f.bytes};
        im=pixels([[NSImage alloc]initWithData:[atlas subdataWithRange:range]]);
        if(im)[cache setObject:im forKey:key];
    }
    return im;
}
static void pose(Act a,double t,double x,double y,double h){
    Track &tr=art[a];Frame f=tr.frames[(int)Clamp(t*tr.n,0,tr.n-1)];
    NSImage *im=fetch(f);NSSize s=[im size];double k=h/f.unit;
    blit(im,R(x+k*f.x,y+k*f.y,2*s.width*k,2*s.height*k));
}
static NSImage* ui(NSString* name){
    NSImage *im=[cache objectForKey:name];
    if(!im){im=pixels([[NSImage alloc]initWithContentsOfFile:resource([NSString stringWithFormat:@"UI/%@.png",name])]);if(im)[cache setObject:im forKey:name];}
    return im;
}
static void put(NSString* name,double x,double y,int variant=-1){
    if(variant>=0)name=[NSString stringWithFormat:@"%@%d",name,variant];
    NSImage *im=ui(name);NSSize s=[im size];blit(im,R(x,y,s.width*.5,s.height*.5));
}
static NSColor* color(unsigned c,int alpha=255){
    return [NSColor colorWithSRGBRed:((c>>16)&255)/255. green:((c>>8)&255)/255. blue:(c&255)/255. alpha:alpha/255.];
}
static void oval(double x,double y,double w,double h,unsigned c,int alpha){
    save();NSRect box=R(x-w/2,y-h/2,w,h);
    [[NSBezierPath bezierPathWithOvalInRect:box]addClip];
    NSGradient* gradient=[[NSGradient alloc]initWithStartingColor:color(c,alpha) endingColor:color(c,0)];
    [gradient drawInRect:box relativeCenterPosition:NSPoint{0,0}];restore();
}
static void path(NSPoint *v,int n,NSColor* stroke,double width,NSColor *fill=nil){
    NSBezierPath *p=[NSBezierPath bezierPath];[p moveToPoint:v[0]];
    for(int i=1;i<n;i++)[p lineToPoint:v[i]];
    if(fill)[p closePath];[stroke set];[p setLineWidth:width];[p stroke];
    if(fill){[fill set];[p fill];}
}
static void line(double x,double y,double x1,double y1,double w,NSColor *c){
    NSPoint v[]={{x,y},{x1,y1}};path(v,2,c,w);
}
static double wave(double t){return sin(6.283185307179586*t);}
static double cs(double t){return cos(6.283185307179586*t);}
static void star(double x,double y,double r,unsigned c){
    NSPoint v[8];for(int i=0;i<8;i++){double s=i%2?r*.32:r;v[i]={x+cs(i/8.)*s,y+wave(i/8.)*s};}
    path(v,8,color(0xfffff4,200),fmax(1,r*.22),color(c));
}
static void bite(double t,double h,int facing,NSImage* icon,int count){
    if(t<.235){
        double u=Ease(.049,.229,t),arch=wave(u*.5),d=h*.316*Ease(0,.054,t)*(1-Ease(.146,.235,t));
        double x=h*(.704*pow(1-u,1.18)+.022*u),y=-h*(.671+.335*arch*(1-Ease(.43,.74,u)));
        if(d>1){
            for(int j=count-1;j>=0;j--){
                save();transform(x+d*.13*j,y-d*.085*j,17-55*arch+18*u+9*j,facing);
                if(icon)blit(icon,R(-d*.5,-d*.5,d,d));
                else{
                    NSPoint v[]={{-.37*d,-.47*d},{.104*d,-.47*d},{.37*d,-.2*d},{.37*d,.47*d},{-.37*d,.47*d}};
                    NSColor* c=color(0x2462ec);path(v,5,c,.052*d,[NSColor whiteColor]);
                    NSPoint fold[]={v[1],{.104*d,-.2*d},v[2]};path(fold,3,c,.052*d);
                    for(int k=0;k<3;k++)line(-.21*d,d*(k*.16-.06),d*(k==2?.04:.19),d*(k*.16-.06),d*.052,c);
                }
                restore();
            }
            if(arch>.19)for(int i=0;i<3;i++){
                double xx=x+d*.76+h*.035*i,yy=y+h*(i-1)*.073;
                line(xx,yy,xx+arch*h*.112,yy+.028*h,fmax(1.4,.019*h),color(0xfafdff,222));
            }
        }
    }
    double crunch=Ease(.218,.25,t)*Ease(.345,.25,t),pop=Ease(.642,.679,t)*Ease(.732,.685,t);
    if(crunch>0)for(int i=-1;i<=1;i+=2)star(i*h*(.208+.1*crunch),-.686*h,.056*h*crunch,0xffa41c);
    if(pop>0)oval(0,-.525*h,1.32*h,1.35*h,0xfffcc5,(int)(216*pop));
    double burst=Ease(.628,.695,t)*Ease(.829,.706,t);
    if(burst>0)for(int i=0;i<9;i++){
        double a=i/9.+.063,r=h*(.397+.337*Ease(.628,.836,t));
        star(r*cs(a),-.54*h+r*wave(a)*.87,(i%2?.051:.081)*h*burst,i%3?0xffa819:0x4196fc);
    }
}
// Same anchors, effect tracks, and timing as src/Scene.cs, in a flipped AppKit view.
static void draw(Act a,double t,double x,double y,double h,int facing=1,bool preview=true,int wheel=1,bool pair=true,NSImage* icon=nil,int count=1){
    save();transform(x,y,0,facing);double x0=0,y0=0,phase=t;
    Act anim=a==Sleep&&!pair?Solo:a;
    if(a==Feast&&t>=1){anim=Egg;phase=t-floor(t);h*=1.055;}
    if(a==Pedal&&wheel<0)phase=1-t;
    if(a==Change){anim=t<.79?Change:Egg;phase=t<.79?t/.79:(t-.79)*4;h*=1-Ease(.2,.84,t)*.24;}
    if(a==Stop)x0=h*.15*wave(.85*t)*(1-t);
    if(a==Bump)x0=.2*h*wave(.5*t);
    if(a==Wall)x0=h*(.29*Ease(0,.13,t)*Ease(.46,.17,t)-.16*Ease(.24,.51,t)*Ease(.91,.57,t));
    if(preview&&(a==Walk||a==Run||a==Chase||a==Pull))x0+=.13*h*wave(t);
    if(a==Peek&&preview){
        double edge=-.07*h;line(edge,-1.12*h,edge,.1*h,fmax(h*.014,2),color(0x37726b,150));
        clip(R(edge,-2*h,2*h,3*h));x0=edge-h*(.015+.061*wave(t));
    }
    if(a==Stop||a==Wall||a==Run||a==Chase)for(int i=0;i<3;i++){
        double r=wave(t+i*.28)*.06,sy=h*(-.33-.105*i);
        line(x0+h*(-.50-r),sy,x0+h*(-.63-r-(i%2)*.09),sy,fmax(h*.018,1.25),color(0xffffff,158));
    }
    if(a==Chase||a==Bump||a==Watch||a==Pillow){
        double ex=-.641*h,ey=0,eh=.36*h,roll=9*wave(t);
        if(a==Chase){ex+=x0;ey=-fabs(wave(t))*.064*h;roll=360*t;}
        if(a==Bump){double j=Ease(0,.31,t)*Ease(.82,.32,t);ex+=h*(.418*j-.076*Ease(.32,.5,t));ey=-h*.16*j;roll=285*j;}
        if(a==Watch){roll=17*wave(t);ex-=.074*h;}
        if(a==Pillow){ex=.32*h;eh=.41*h;ey=-.005*h;roll=68;y0=-.087*h;}
        oval(ex,.007*h,eh,eh*.185,0x3e2c17,61);
        save();transform(ex,ey-eh*.5,roll);pose(Egg,a==Pillow?.61:t,0,eh*.5,eh);restore();
    }
    if(a!=Peek)oval(x0,.002*h,.82*h,.143*h,0x3e2c17,77);
    pose(anim,phase,x0,y0,h);
    if(a==Feast)bite(t,h,facing,icon,count);
    if(a==Change&&t>.60&&t<.98){
        double pop=Ease(.60,.8,t)*Ease(.98,.82,t),r=h*(.38+.21*pop);
        for(int i=0;i<6;i++){double q=i/6.+.035;star(cs(q)*r,wave(q)*r-.48*h,h*(i%2?.055:.088)*pop,0xffa920);}
    }
    if(a==Clap||a==Tap||a==Wake||a==Hop||a==Right){
        double v=a==Clap?fabs(wave(t)):wave(t*.5);
        if(v>.22){
            double xx=(a==Tap?.55:.42)*h,yy=(a==Tap?-.63:-.858)*h;
            star(xx,yy-h*v*.07,h*.067*v,0xff902c);star(xx+.095*h,yy-.09*h,h*.031*v,0xfebb2f);
        }
    }
    if(a==Dizzy||((a==Trip||a==Watch)&&t>.16&&t<.7))for(int i=0;i<3;i++){
        double j=t*3+i/3.;star(h*(cs(j)*.325+(a==Dizzy?0:.25)),h*((a==Dizzy?-.987:-.65)+.082*wave(j)),.055*h,0xf89327);
    }
    if(a==Sleep||a==Pillow)for(int i=0;i<2;i++){
        double xx=((a==Sleep?.33:.46)+i*.12)*h,yy=((a==Sleep?-.7:-.63)-.12*i+wave(t)*.034)*h,r=h*(.035+.016*i);
        NSPoint v[]={{xx-r,yy-r},{xx+r,yy-r},{xx-r,yy+r},{xx+r,yy+r}};
        path(v,4,color(0xfffffd,231),fmax(2,r*.86));path(v,4,color(0x45687c),fmax(1.2,r*.5));
    }
    restore();
}
static Act playback(int id,double elapsed,double& phase){
    Act a=(Act)id;double length=Duration[id];
    if(a==Feast){
        double k=fmod(elapsed,length+.87);
        if(k>=length){a=Hop;phase=fmin(.999,(k-length)/.60);}else phase=k/length;
    }else if(a==Change){
        double k=fmod(elapsed,2.62);
        if(k>1.73){a=Hop;phase=fmin(1,(k-1.73)/.71);}else phase=fmin(.999,k/1.19);
    }else{
        bool cycle=a==Walk||a==Run||a==Pedal||a==Chase||a==Sit||a==Pull||a==Pillow||a==Peek;
        double k=fmod(elapsed,length+(cycle?0:.5));phase=k<=length?k/length:0;
        if(!cycle&&k>=length)a=Idle;
    }
    return a;
}
}
