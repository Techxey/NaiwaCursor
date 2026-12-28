using System;
using System.Drawing;
using System.IO;
using System.Drawing.Imaging;

namespace Naiwa {
sealed partial class Studio {
    void RenderSample(string folder,string name,float scale){
        using(var bmp=new Bitmap((int)Math.Round(CW*scale),(int)Math.Round(CH*scale)))
        using(var g=Graphics.FromImage(bmp)){
            g.ScaleTransform(scale,scale);Static(g);Animated(g,Moves.Best[active]*Moves.Duration[active]);
            bmp.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            foreach(var hit in hits){
                if(hit.R.X<0||hit.R.Y<0||hit.R.Right>CW||hit.R.Bottom>CH)throw new Exception("Control clipped "+hit.Id);
                if(HitAt(new Point((int)((hit.R.X+hit.R.Width/2)*dpi),(int)((hit.R.Y+hit.R.Height/2)*dpi)))!=hit.Id)
                    throw new Exception("Unreachable "+hit.Id);
            }
        }
    }
    public void Snapshot(string folder){
        Directory.CreateDirectory(folder);
        foreach(int selected in new[]{1,10,19,22,25,(int)Act.Feast}){
            Choose(selected);RenderSample(folder,"panel"+selected,2);
        }
        UseButton(FeastSwitchID);
        if(Opt.EatFiles||!Opt.Secrets)throw new Exception("Separate desktop toggle");
        UseButton(FeastSwitchID);UseButton(41);
        if(active!=(int)Act.Feast||!Opt.EatFiles)throw new Exception("Meal preview");
        UseButton(PlayID);if(!paused)throw new Exception("Pause");
        UseButton(PlayID);UseButton(NextID);if(active!=1||paused)throw new Exception("Restart");
        UseButton(ListID);if(!playlist)throw new Exception("Playlist");
        UseButton(42);if(active!=16||playlist)throw new Exception("Selecting a tab");
        UseButton(19);UseButton(SettingsID);RenderSample(folder,"settings",2);
        UseButton(50);SetDelay(RailX);UseButton(PairID);UseButton(SecretID);
        if(Opt.Size!=40||Opt.Delay!=40||Opt.Pair||Opt.Secrets)throw new Exception("Settings");
        UseButton(ToggleID);RenderSample(folder,"paused",1.25f);UseButton(BackID);RenderSample(folder,"disabled",1.5f);
        UseButton(SettingsID);UseButton(ResetID);if(!Opt.Pair||!Opt.Secrets||Opt.Size!=56||Opt.Delay!=100)throw new Exception("Reset");
        UseButton(BackID);UseButton(ToggleID);UseButton(1);RenderSample(folder,"small",1);
        using(var popup=new QuickMenu(this))popup.Proof(folder);
    }
}
}
