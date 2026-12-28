using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Collections.Generic;

namespace Naiwa {
sealed class Atlas : IDisposable {
    class Tile {
        public int Offset, Length;
        public float X,Y,W,H;
        public Bitmap Image;
    }
    readonly Dictionary<string,Tile[]> frames=new Dictionary<string,Tile[]>();
    readonly Queue<Tile> queue=new Queue<Tile>();
    readonly Stream file;
    public int Count;
    public Atlas() {
        file=Assembly.GetExecutingAssembly().GetManifestResourceStream("poses");
        var b=new BinaryReader(file);
        if(new string(b.ReadChars(4))!="NAI2")throw new InvalidDataException();
        int clips=b.ReadInt32();
        for(int c=0;c<clips;c++){
            string key=new string(b.ReadChars(b.ReadInt32()));
            Tile[] row=new Tile[b.ReadInt32()];frames.Add(key,row);Count+=row.Length;
            for(int i=0;i<row.Length;i++){
                int x=b.ReadInt32(),y=b.ReadInt32(),scale=b.ReadInt32(),len=b.ReadInt32();
                row[i]=new Tile{X=(float)x/scale,Y=(float)y/scale,W=2f/scale,H=2f/scale,Offset=(int)file.Position,Length=len};
                file.Seek(len,SeekOrigin.Current);
            }
        }
        if(file.Position!=file.Length)throw new InvalidDataException();
        foreach(string key in Moves.Key)if(!frames.ContainsKey(key))throw new Exception("Missing clip "+key);
    }
    Bitmap Fetch(Tile f){
        if(f.Image!=null)return f.Image;
        file.Position=f.Offset;var bytes=new byte[f.Length];
        int off=0;while(off<bytes.Length){int n=file.Read(bytes,off,bytes.Length-off);if(n<=0)throw new EndOfStreamException();off+=n;}
        using(var s=new MemoryStream(bytes,false))
        using(var png=new Bitmap(s)){
            var pic=new Bitmap(png.Width,png.Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(pic)){
                g.CompositingMode=CompositingMode.SourceCopy;
                g.DrawImage(png,new Rectangle(0,0,png.Width,png.Height),0,0,png.Width,png.Height,GraphicsUnit.Pixel);
            }
            f.Image=pic;
        }
        queue.Enqueue(f);
        if(queue.Count>108){var old=queue.Dequeue();old.Image.Dispose();old.Image=null;}
        return f.Image;
    }
    public void Verify(){foreach(Tile[] row in frames.Values)foreach(Tile f in row)Fetch(f);}
    public void Draw(Graphics g,Act a,double progress,float x,float y,float h){
        Tile[] row=frames[Moves.Key[(int)a]];int k=(int)(progress*row.Length);
        var f=row[Math.Max(0,Math.Min(k,row.Length-1))];var im=Fetch(f);
        g.DrawImage(im,x+f.X*h,y+f.Y*h,im.Width*f.W*h,im.Height*f.H*h);
    }
    public void Dispose(){foreach(Tile f in queue)f.Image.Dispose();file.Dispose();}
}

sealed class Scene : Moves {
    public readonly Atlas Art;
    public Scene(Atlas art){Art=art;}
    static float Wave(double p){return (float)Math.Sin(2*Math.PI*p);}
    static float Cos(double p){return (float)Math.Cos(2*Math.PI*p);}
    static float S(double a,double b,double t){return (float)Ease(a,b,t);}
    public static void Quality(Graphics g){
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.SmoothingMode=SmoothingMode.AntiAlias;
    }
    public static void Shade(Graphics g,float x,float y,float width,float h,int opacity){
        using(var path=new GraphicsPath()){
            path.AddEllipse(x-width/2,y-h/2,width,h);
            using(var b=new PathGradientBrush(path)){
                b.CenterColor=Color.FromArgb(opacity,62,44,23);
                b.SurroundColors=new[]{Color.FromArgb(0,48,41,30)};
                g.FillPath(b,path);
            }
        }
    }
    void Egg(Graphics g,float x,float y,float h,float rotation,double p){
        var saved=g.Save();
        g.TranslateTransform(x,y-h*.5f);
        g.RotateTransform(rotation);
        Art.Draw(g,Act.Egg,p,0,h*.5f,h);
        g.Restore(saved);
    }
    static void Star(Graphics g,float x,float y,float r,Color col){
        PointF[] p=new PointF[8];
        for(int i=0;i<8;i++){
            float k=i%2==0?r:r*.32f;
            p[i]=new PointF(x+Cos(i/8.0)*k,y+Wave(i/8.0)*k);
        }
        using(var pen=new Pen(Color.FromArgb(200,255,255,244),Math.Max(1,r*.22f)))g.DrawPolygon(pen,p);
        using(var b=new SolidBrush(col))g.FillPolygon(b,p);
    }
    static void Z(Graphics g,float x,float y,float r){
        var pts=new[]{new PointF(x-r,y-r),new PointF(x+r,y-r),new PointF(x-r,y+r),new PointF(x+r,y+r)};
        using(var p=new Pen(Color.FromArgb(231,255,255,253),Math.Max(2,r*.86f)))g.DrawLines(p,pts);
        using(var p=new Pen(Color.FromArgb(69,104,124),Math.Max(1.2f,r*.5f)))g.DrawLines(p,pts);
    }
    static void Page(Graphics g,float d){
        var page=new[]{new PointF(-.37f*d,-.47f*d),new PointF(.104f*d,-.47f*d),new PointF(.37f*d,-.2f*d),
            new PointF(.37f*d,.47f*d),new PointF(-.37f*d,.47f*d)};
        g.FillPolygon(Brushes.White,page);
        using(var pen=new Pen(Color.FromArgb(36,98,236),.052f*d)){
            pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawPolygon(pen,page);g.DrawLines(pen,new[]{page[1],new PointF(.104f*d,-.2f*d),page[2]});
            for(int j=0;j<3;j++)g.DrawLine(pen,-.21f*d,d*(j*.16f-.06f),d*(j==2?.04f:.19f),d*(j*.16f-.06f));
        }
    }
    static void Bite(Graphics g,double t,float h,int facing,MealIcon meal){
        if(t<.235){
            float u=S(.049,.229,t),arch=Wave(.5*u);
            float x=h*(.704f*(float)Math.Pow(1-u,1.18)+.022f*u),y=-h*(.671f+.335f*arch*(1-S(.43,.74,u)));
            float d=h*.316f*S(0,.054,t)*(1-S(.146,.235,t));
            if(d>1){
                float angle=17-55*arch+18*u;
                for(int j=(meal==null?0:meal.Count-1);j>=0;j--){
                    var card=g.Save();g.TranslateTransform(x+d*.13f*j,y-d*.085f*j);g.RotateTransform(angle+9*j);
                    g.ScaleTransform(facing,1);
                    if(meal==null||meal.Image==null)Page(g,d);
                    else g.DrawImage(meal.Image,-d*.5f,-d*.5f,d,d);
                    g.Restore(card);
                }
                if(arch>.19f)for(int i=0;i<3;i++){
                    float xx=x+d*.76f+h*.035f*i,yy=y+h*(i-1)*.073f;
                    using(var pen=new Pen(Color.FromArgb(222,250,253,255),Math.Max(1.4f,.019f*h))){
                        pen.StartCap=pen.EndCap=LineCap.Round;
                        g.DrawLine(pen,xx,yy,xx+arch*h*.112f,yy+.028f*h);
                    }
                }
            }
        }
        float crunch=S(.218,.25,t)*S(.345,.25,t);
        if(crunch>0)for(int i=-1;i<=1;i+=2)Star(g,i*h*(.208f+.1f*crunch),-.686f*h,.056f*h*crunch,Color.FromArgb(255,164,28));
        float pop=S(.642,.679,t)*S(.732,.685,t);
        if(pop>0){
            using(var path=new GraphicsPath()){
                path.AddEllipse(-.66f*h,-1.2f*h,1.32f*h,1.35f*h);
                using(var brush=new PathGradientBrush(path)){
                    brush.CenterColor=Color.FromArgb((int)(216*pop),255,252,197);
                    brush.SurroundColors=new[]{Color.FromArgb(0,255,237,122)};
                    g.FillPath(brush,path);
                }
            }
        }
        float burst=S(.628,.695,t)*S(.829,.706,t);
        if(burst>0){
            float spread=S(.628,.836,t);
            for(int i=0;i<9;i++){
                double a=i/9.0+.063;float r=h*(.397f+.337f*spread);
                Star(g,r*Cos(a),-.54f*h+r*Wave(a)*.87f,(i%2==0?.081f:.051f)*h*burst,
                    i%3==0?Color.FromArgb(65,150,252):Color.FromArgb(255,168,25));
            }
        }
    }
    public void Draw(Graphics g,Act a,double t,float x,float y,float h,int facing,bool preview,int wheel=1,bool pair=true,MealIcon meal=null){
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(facing,1);
        float k=(float)t,x0=0,y0=0;
        Act anim=a==Act.Sleep&&!pair?Act.Solo:a;double phase=t;
        if(a==Act.Feast&&t>=1){anim=Act.Egg;phase=t%1;h*=1.055f;}
        if(a==Act.Pedal&&wheel<0)phase=1-t;
        if(a==Act.Change){
            anim=k<.79f?Act.Change:Act.Egg;
            phase=k<.79f?k/.79:(k-.79)*4;
            h*=1-S(.2,.84,t)*.24f;
        }
        if(a==Act.Stop)x0=h*.15f*Wave(.85*t)*(1-k);
        if(a==Act.Bump)x0=.2f*h*Wave(.5*t);
        if(a==Act.Wall)x0=h*(.29f*S(0,.13,t)*S(.46,.17,t)-.16f*S(.24,.51,t)*S(.91,.57,t));
        if(preview && (a==Act.Walk||a==Act.Run||a==Act.Chase||a==Act.Pull))x0+=.13f*h*Wave(t);
        if(a==Act.Peek&&preview){
            float edge=-.07f*h;
            using(var pen=new Pen(Color.FromArgb(150,55,114,107),Math.Max(h*.014f,2)))g.DrawLine(pen,edge,-h*1.12f,edge,h*.1f);
            g.SetClip(new RectangleF(edge,-2*h,2*h,3*h),CombineMode.Intersect);
            x0=edge-h*(.015f+.061f*Wave(t));
        }
        if(a==Act.Stop||a==Act.Wall||a==Act.Run||a==Act.Chase){
            using(var pen=new Pen(Color.FromArgb(158,255,255,255),Math.Max(h*.018f,1.25f))){
                pen.StartCap=pen.EndCap=LineCap.Round;
                for(int i=0;i<3;i++){
                    float r=Wave(t+i*.28)*.06f;
                    g.DrawLine(pen,x0+h*(-.50f-r),h*(-.33f-.105f*i),x0+h*(-.63f-r-(i%2)*.09f),h*(-.33f-.105f*i));
                }
            }
        }
        if(a==Act.Chase||a==Act.Bump||a==Act.Watch||a==Act.Pillow){
            float ex=-.641f*h,ey=0,eh=.36f*h,roll=9*Wave(t);
            if(a==Act.Chase){ex+=x0;ey=-Math.Abs(Wave(t))*.064f*h;roll=360*k;}
            if(a==Act.Bump){
                float j=S(0,.31,t)*S(.82,.32,t);
                ex+=h*(.418f*j-.076f*S(.32,.5,t));ey=-h*.16f*j;roll=285*j;
            }
            if(a==Act.Watch){roll=17*Wave(t);ex-=.074f*h;}
            if(a==Act.Pillow){ex=.32f*h;eh=.41f*h;ey=-.005f*h;roll=68; y0=-.087f*h;}
            Shade(g,ex,.007f*h,eh,eh*.185f,61);
            Egg(g,ex,ey,eh,roll,a==Act.Pillow?.61:t);
        }
        if(a!=Act.Peek)Shade(g,x0,.002f*h,.82f*h,.143f*h,77);
        Art.Draw(g,anim,phase,x0,y0,h);
        if(a==Act.Feast)Bite(g,t,h,facing,meal);
        if(a==Act.Change&&t>.60&&t<.98){
            float pop=S(.60,.8,t)*S(.98,.82,t);
            for(int i=0;i<6;i++){
                double dir=i/6.0+.035;
                float r=h*(.38f+.21f*pop);
                Star(g,Cos(dir)*r,Wave(dir)*r-h*.48f,h*(i%2==0?.088f:.055f)*pop,Color.FromArgb(255,169,32));
            }
        }
        if(a==Act.Clap||a==Act.Tap||a==Act.Wake||a==Act.Hop||a==Act.Right){
            float v=a==Act.Clap?Math.Abs(Wave(t)):Wave(t*.5);
            if(v>.22){
                float rx=(a==Act.Tap?.55f:.42f)*h,ry=(a==Act.Tap?-.63f:-.858f)*h;
                Star(g,rx,ry-h*v*.07f,h*.067f*v,Color.FromArgb(255,144,44));
                Star(g,rx+.095f*h,ry-.09f*h,h*.031f*v,Color.FromArgb(254,187,47));
            }
        }
        if(a==Act.Dizzy||a==Act.Trip||a==Act.Watch){
            if(a==Act.Dizzy||t>.16&&t<.7)for(int i=0;i<3;i++){
                double j=t*3+i/3.0;float dy=a==Act.Dizzy?-.987f:-.65f;
                Star(g,h*(Cos(j)*.325f+(a==Act.Dizzy?0:.25f)),h*(dy+.082f*Wave(j)),.055f*h,Color.FromArgb(248,147,39));
            }
        }
        if(a==Act.Sleep||a==Act.Pillow){
            float dx=(a==Act.Sleep?.33f:.46f)*h,dy=(a==Act.Sleep?-.7f:-.63f)*h;
            for(int i=0;i<2;i++)Z(g,dx+i*.12f*h,dy-.12f*h*i+Wave(t)*.034f*h,h*(.035f+.016f*i));
        }
        g.Restore(state);
    }
}
}
