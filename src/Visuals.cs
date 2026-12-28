using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Naiwa {
sealed partial class Studio {
    static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
    static Color Alpha(Color c,int a){return Color.FromArgb(a,c);}
    static readonly Color Ink=C("182134"),Sub=C("59667B"),Soft=C("748199"),Rule=C("E8EBF0"),
        Paper=C("FFFFFF"),Blue=C("2966F4"),Deep=C("1955D9"),Wash=C("ECF3FF"),
        Tile=C("F5F7FB"),Hover=C("EDF1F8"),White=Color.White;
    readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr wnd,int attr,ref int value,int size);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr wnd,ref Margins area);
    [StructLayout(LayoutKind.Sequential)]struct Margins{public int l,r,t,b;}
    static bool RoundWindow(IntPtr h,bool shadow) {
        int mode=2; var frame=new Margins{b=1};
        try{
            if(shadow)DwmExtendFrameIntoClientArea(h,ref frame);
            return DwmSetWindowAttribute(h,33,ref mode,4)==0;
        }catch(DllNotFoundException){return false;}
    }
    static GraphicsPath Round(float x,float y,float w,float h,float r){
        var path=new GraphicsPath();float d=Math.Min(Math.Min(w,h),r*2);
        path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
        path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();return path;
    }
    static void Box(Graphics g,Color c,float x,float y,float w,float h,float r,Color edge=default(Color),float thickness=1){
        using(var p=Round(x,y,w,h,r)){
            if(c.A!=0)using(var br=new SolidBrush(c))g.FillPath(br,p);
            if(edge.A!=0)using(var pen=new Pen(edge,thickness))g.DrawPath(pen,p);
        }
    }
    static void Dot(Graphics g,Color c,float x,float y,float r){
        using(var br=new SolidBrush(c))g.FillEllipse(br,x-r,y-r,r*2,r*2);
    }
    static void Line(Graphics g,Color c,float w,params float[] coords){
        using(var p=new Pen(c,w)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            var pts=new PointF[coords.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=new PointF(coords[i*2],coords[i*2+1]);
            g.DrawLines(p,pts);}
    }
    void Label(Graphics g,string msg,float x,float y,float w,float h,int px,Color color,bool bold=false,int align=0,bool western=false){
        int key=(bold?-1:1)*(px+(western?100:0));Font f;
        if(!fonts.TryGetValue(key,out f))fonts[key]=f=new Font(western?(bold?"Segoe UI Semibold":"Segoe UI"):"Microsoft YaHei UI",
            px,!western&&bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        using(var sf=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,Alignment=(StringAlignment)align,
            FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
        using(var b=new SolidBrush(color))g.DrawString(msg,f,b,new RectangleF(x,y,w,h),sf);
    }
    static void Quality(Graphics g){
        Scene.Quality(g);g.PixelOffsetMode=PixelOffsetMode.Default;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    }
    static void Toggle(Graphics g,float x,float y,bool on,bool over){
        Color track=on?(over?Deep:Blue):(over?C("A6B1C2"):C("C1C9D4"));
        Box(g,track,x,y-11,39,22,11);
        float cx=x+(on?28:11);
        Dot(g,Alpha(Ink,26),cx,y+.9f,8.7f);Dot(g,White,cx,y,8.5f);
    }
    static void Spark(Graphics g,float x,float y,float r,Color c){
        using(var p=new GraphicsPath()){
            p.AddBezier(x,y-r,x+.16f*r,y-.3f*r,x+.23f*r,y-.17f*r,x+r,y);
            p.AddBezier(x+r,y,x+.25f*r,y+.17f*r,x+.17f*r,y+.3f*r,x,y+r);
            p.AddBezier(x,y+r,x-.17f*r,y+.3f*r,x-.25f*r,y+.17f*r,x-r,y);
            p.AddBezier(x-r,y,x-.23f*r,y-.17f*r,x-.16f*r,y-.3f*r,x,y-r);
            using(var b=new SolidBrush(c))g.FillPath(b,p);
        }
    }
    static void IconAt(Graphics g,string name,float x,float y,float size,Color color){
        var save=g.Save();g.TranslateTransform(x-size*.5f,y-size*.5f);g.ScaleTransform(size/24f,size/24f);
        using(var p=new Pen(color,1.85f))
        using(var solid=new SolidBrush(color)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            switch(name){
            case "cursor":
                Line(g,color,1.9f,3.5f,3,21,10,13.1f,13,10,21,3.5f,3);break;
            case "egg":
                using(var path=new GraphicsPath()){
                    path.AddBezier(12,2,7,2,4.3f,10,4.3f,14.4f);path.AddBezier(4.3f,14.4f,4.3f,24.7f,19.7f,24.7f,19.7f,14.4f);
                    path.AddBezier(19.7f,14.4f,19.7f,10,17,2,12,2);g.DrawPath(p,path);
                }g.DrawArc(p,8,10,7,8,108,60);break;
            case "stars":
                Line(g,color,1.8f,9.5f,4.4f,12.2f,10.5f,18.2f,13,12.2f,15.5f,9.5f,21.6f,7,15.5f,1.2f,13,7,10.5f,9.5f,4.4f);
                Line(g,color,1.8f,18.5f,1.5f,18.5f,7.5f);Line(g,color,1.8f,15.5f,4.5f,21.5f,4.5f);break;
            case "sleep":
                using(var path=new GraphicsPath()){
                    path.AddBezier(10,3,0,5,1,21,12,21);path.AddBezier(12,21,16.5f,21,20,18,21,14);
                    path.AddBezier(21,14,14,17,7,10,10,3);g.DrawPath(p,path);}
                Spark(g,17,6,3.9f,color);break;
            case "pause":
                Box(g,color,5.4f,4,4.7f,16,1.6f);Box(g,color,13.9f,4,4.7f,16,1.6f);break;
            case "prev": case "next":case "play":
                if(name=="prev"){g.TranslateTransform(24,0);g.ScaleTransform(-1,1);}
                if(name!="play"){Box(g,color,17.4f,4.2f,2.3f,15.6f,1.1f);g.TranslateTransform(-1.6f,0);}
                using(var path=new GraphicsPath()){
                    path.AddBezier(6,5.5f,6,3.7f,7.2f,3.3f,8.7f,4.2f);path.AddLine(8.7f,4.2f,19.4f,10.6f);
                    path.AddBezier(19.4f,10.6f,20.8f,11.4f,20.8f,12.6f,19.4f,13.4f);
                    path.AddLine(19.4f,13.4f,8.7f,19.8f);path.AddBezier(8.7f,19.8f,7.2f,20.7f,6,20.3f,6,18.5f);path.CloseFigure();g.FillPath(solid,path);
                }break;
            case "list":
                Line(g,color,2,3,5,21,5);Line(g,color,2,3,11.8f,12,11.8f);Line(g,color,2,3,18.6f,10,18.6f);
                g.FillPolygon(solid,new[]{new PointF(15,10),new PointF(22.5f,15.3f),new PointF(15,20.6f)});break;
            case "check":Line(g,color,2.7f,4,12.4f,9.5f,17.6f,20,6.6f);break;
            case "sliders":
                Line(g,color,1.9f,3,7.5f,12,7.5f);Line(g,color,1.9f,18,7.5f,21,7.5f);g.DrawEllipse(p,12,4.5f,6,6);
                Line(g,color,1.9f,3,16.5f,6,16.5f);Line(g,color,1.9f,12,16.5f,21,16.5f);g.DrawEllipse(p,6,13.5f,6,6);break;
            case "mouse":
                using(var r=Round(5,2,14,20,7))g.DrawPath(p,r);g.DrawLine(p,12,6,12,10);break;
            case "clock":g.DrawEllipse(p,2.4f,2.4f,19.2f,19.2f);Line(g,color,1.9f,12,6.5f,12,12,16,14.5f);break;
            case "replay":g.DrawArc(p,3.2f,3.2f,17.6f,17.6f,145,305);Line(g,color,1.9f,2.6f,3.3f,2.6f,9.7f,9,9.7f);break;
            case "back":Line(g,color,2,10.5f,5,3.5f,12,10.5f,19);Line(g,color,2,4,12,21,12);break;
            case "min":g.DrawLine(p,4,12,20,12);break;
            case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,19,5,5,19);break;
            case "power":g.DrawArc(p,3,3,18,18,-54,288);g.DrawLine(p,12,1.5f,12,10.5f);break;
            case "grid":
                for(int i=0;i<4;i++)using(var r=Round(3+(i%2)*10.6f,3+(i/2)*10.6f,7.4f,7.4f,1.7f))g.DrawPath(p,r);break;
            case "info":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,11,12,16);Dot(g,color,12,7.3f,1.23f);break;
            case "keys":using(var r=Round(1.6f,5,20.8f,14,2.8f))g.DrawPath(p,r);
                for(int i=0;i<8;i++)Dot(g,color,5.7f+(i%4)*4.25f,8.7f+(i/4)*3.3f,1);g.DrawLine(p,8,15.5f,16,15.5f);break;
            }
        }
        g.Restore(save);
    }
    static void Mark(Graphics g,float x,float y){
        var saved=g.Save();g.TranslateTransform(x,y);
        using(var path=Round(0,0,33,33,10))
        using(var grad=new LinearGradientBrush(new RectangleF(0,0,33,33),C("56A6FF"),C("254BF5"),64f)){
            g.FillPath(grad,path);
        }
        using(var arrow=new GraphicsPath()){
            arrow.AddLines(new[]{new PointF(7.8f,7.4f),new PointF(24.5f,16.25f),new PointF(16.6f,18.4f),new PointF(12.6f,25.7f),new PointF(7.8f,7.4f)});
            using(var pen=new Pen(White,1.6f){LineJoin=LineJoin.Round})g.DrawPath(pen,arrow);g.FillPath(Brushes.White,arrow);
        }
        Spark(g,24f,8.6f,4.6f,C("FFE37A"));g.Restore(saved);
    }
}
}
