param([Parameter(Mandatory=$true)][string]$Scratch)
$ErrorActionPreference='Stop'
$Scratch=[IO.Path]::GetFullPath($Scratch)
$null=New-Item -ItemType Directory -Force -Path "$Scratch\panel-src"
Push-Location "$PSScriptRoot\.."
try{
    foreach($file in (Get-ChildItem src -Filter '*.cs')){
        $body=[IO.File]::ReadAllText($file.FullName).Replace('void DrawRow(','public void DrawRow(').Replace('"Alt"','"Opt"').Replace('Ctrl + Alt','Ctrl + Opt').Replace('回收站','废纸篓').Replace('托盘','菜单栏')
        $body=$body.Replace('host.hotkey||host.demo','host.hotkey').Replace('hotkey||demo','hotkey')
        [IO.File]::WriteAllText("$Scratch\panel-src\$($file.Name)",$body)
    }
    $env:TMP=$env:TEMP=$Scratch
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:Naiwa.Studio.Bake /platform:x64 /optimize+ /codepage:65001 /win32icon:art\frog.ico /resource:art\poses.pak,poses /resource:art\pond.png,pond /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/out:$Scratch\Bake.exe" "$Scratch\panel-src\*.cs" macOS\Bake.cs
    if($LASTEXITCODE){throw 'Control exporter build failed'}
    & "$Scratch\Bake.exe" "$PSScriptRoot\UI"
    if($LASTEXITCODE){throw 'Control export failed'}
}finally {Pop-Location}
