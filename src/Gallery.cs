using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;

namespace Naiwa {
// Uses the desktop animator so exported previews match what users see.
static class Gallery {
    static readonly int[] highlights={1,10,13,22,24,19};
    public static void Save(Scene scene,string dir,bool animated) {
        const int W=236,H=213;
        int cols=animated?3:5,rows=animated?2:5;
        int width=cols*W+12,height=rows*H+12+(animated?0:H);
        using(var bg=new Bitmap(width,height,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(bg))
        using(var f=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var align=new StringFormat{Alignment=StringAlignment.Center})
        using(var ink=new SolidBrush(Color.FromArgb(24,85,71)))
        using(var ring=new Pen(Color.FromArgb(186,255,255,255),1.4f))
        using(var fill=new LinearGradientBrush(new Rectangle(0,0,1,H),Color.FromArgb(211,238,230),Color.FromArgb(239,247,218),90)){
            Scene.Quality(g);g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(251,252,248));
            for(int i=0;i<rows*cols;i++){
                int idx=animated?highlights[i]:i+1;
                var state=g.Save();g.TranslateTransform(12+W*(i%cols),12+H*(i/cols));
                using(var p=new GraphicsPath()){
                    p.AddArc(0,0,32,32,180,90);p.AddArc(W-44,0,32,32,270,90);
                    p.AddArc(W-44,H-44,32,32,0,90);p.AddArc(0,H-44,32,32,90,90);p.CloseFigure();
                    g.FillPath(fill,p);g.SetClip(p);
                }
                using(var lake=new SolidBrush(Color.FromArgb(195,231,216)))g.FillEllipse(lake,-56,139,340,126);
                g.DrawEllipse(ring,33,144,158,22);g.DrawArc(ring,19,141,186,28,9,130);
                g.FillEllipse(Brushes.White,22,46,6,6);g.FillEllipse(Brushes.White,30,38,3,3);
                string label=(animated?"":idx.ToString("00")+"   ")+Moves.Name[idx];
                g.DrawString(label,f,ink,112,170,align);
                g.Restore(state);
            }
            if(!animated){
                var strip=g.Save();g.TranslateTransform(12,12+H*rows);
                using(var path=new GraphicsPath()){
                    int right=width-56;
                    path.AddArc(0,0,32,32,180,90);path.AddArc(right,0,32,32,270,90);
                    path.AddArc(right,H-44,32,32,0,90);path.AddArc(0,H-44,32,32,90,90);path.CloseFigure();
                    g.FillPath(fill,path);
                }
                using(var big=new Font("Microsoft YaHei UI",25,FontStyle.Bold,GraphicsUnit.Pixel))
                    g.DrawString("26   文件大餐",big,ink,41,60);
                g.DrawString("删除桌面文件时触发",f,ink,43,106);
                double[] times={.12,.292,.572,.787,.929};
                for(int i=0;i<times.Length;i++)
                    scene.Draw(g,Act.Feast,times[i],304+i*186,164,119,1,true);
                g.Restore(strip);
            }
            for(int k=0;k<(animated?60:1);k++){
                using(var sheet=bg.Clone(new Rectangle(0,0,width,height),PixelFormat.Format32bppPArgb))
                using(var frame=Graphics.FromImage(sheet)){
                    Scene.Quality(frame);
                    for(int i=0;i<cols*rows;i++){
                        int idx=animated?highlights[i]:i+1;
                        float x=124+W*(i%cols)+(idx>=22&&idx<=24?16:0),y=166+H*(i/cols);
                        var a=(Act)idx;double p=Moves.Best[idx],s=k/20.0;
                        if(animated){
                            if(a==Act.Change){
                                if(s<1.98)p=Math.Min(.999,s/1.38);
                                else if(s<2.7){a=Act.Hop;p=(s-1.98)/.72;}
                                else {a=Act.Idle;p=(s-2.7)/3;}
                            }else if(a==Act.Walk||a==Act.Chase){
                                p=(s*(a==Act.Walk?4:6)/3+.12)%1;
                            }else if(a==Act.Hug){
                                p=s<2.22?s/2.22*.72:.72+.08*Math.Sin((s-2.22)*3.5);
                            }else{
                                p=s/2.58;
                                if(p>1){a=Act.Idle;p=(s-2.58)/3;}
                            }
                        }
                        scene.Draw(frame,a,p,x,y,idx==21?112:119,1,true);
                    }
                    sheet.Save(Path.Combine(dir,animated?"frame"+k.ToString("00")+".png":"actions.png"),ImageFormat.Png);
                }
            }
        }
    }
}
}
