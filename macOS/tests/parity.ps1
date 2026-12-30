param([Parameter(Mandatory=$true)][string]$Scratch,[string]$Zig="zig")
$ErrorActionPreference="Stop"
Push-Location "$PSScriptRoot\..\.."
try{
    $env:TEMP=$env:TMP=$Scratch
    $cs=[IO.File]::ReadAllText("$pwd\src\Checks.cs")
    $cs=$cs.Substring(0,$cs.IndexOf("    static void CheckNotifications"))
    $cs=$cs.Replace("motion=new Motion();","fresh=true;motion=new Motion();").Replace("Seen.Add(motion.Action);",@'
        var m=motion;var b=data.Monitor;
        Console.WriteLine(string.Join(" ",new object[]{fresh?1:0,time.ToString("R"),x,y,wheel,down?1:0,data.Press?1:0,data.Up?1:0,right?1:0,data.Meal?1:0,m.Pair?1:0,m.Secrets?1:0,m.EatFiles?1:0,m.Choice,m.Size,m.Delay,data.Scale,b.Left,b.Top,b.Right,b.Bottom,(int)m.Action,m.X.ToString("R"),m.Y.ToString("R"),m.Progress.ToString("R"),m.Facing,m.Edge,m.WheelSign}));
        fresh=false;Seen.Add(m.Action);
'@)
    $cs+=@'
    static bool fresh;
    static void Main(){
        System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        TestLogic();
        var rand=new Random(42);
        foreach(int sz in new[]{40,56,72,96})foreach(int delay in new[]{40,100,180})foreach(double sc in new[]{1,1.5,2}){
            fresh=true;motion=new Motion{Size=sz,Delay=delay,Choice=0};time=10;
            data=new Reading{Monitor=new Rectangle(-2400,-1600,2400,1600),Scale=sc};
            Tick(.016,-760,-440);
            foreach(Point p in new[]{new Point(-1,-50),new Point(-500,-1),new Point(-2400,-980),new Point(-500,-1600)}){
                Tick(.02,p.X,p.Y);Tick(2.3,p.X,p.Y);
            }
            for(int i=0;i<540;i++){
                data.Meal=i==260;
                Tick(.016,-1-rand.Next(2399),-1-rand.Next(1599),i%57<5,i%131==0,i%97==0?120:0);
            }
        }
    }
}}
'@
    [IO.File]::WriteAllText("$Scratch\trace.cs",$cs)
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$Scratch\trace.exe" src\Motion.cs "$Scratch\trace.cs"
    if($LASTEXITCODE){throw 'reference build failed'}
    & "$Scratch\trace.exe" | Set-Content -Encoding ascii "$Scratch\trace.txt"
    if($LASTEXITCODE){throw 'reference tests failed'}
    & $Zig cc -std=c++17 -O2 -fno-exceptions -fno-rtti macOS\tests\compare.cpp -o "$Scratch\compare.exe"
    if($LASTEXITCODE){throw 'test build failed'}
    & "$Scratch\compare.exe" "$Scratch\trace.txt"
    if($LASTEXITCODE){throw 'comparison failed'}
}finally{Pop-Location}
