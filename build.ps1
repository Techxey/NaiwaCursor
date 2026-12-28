param([switch]$RebuildArt, [switch]$Check)
$ErrorActionPreference = 'Stop'
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
Push-Location -LiteralPath $PSScriptRoot
try {
  $env:TEMP = $env:TMP = Join-Path $PSScriptRoot '.work'
  [void][IO.Directory]::CreateDirectory($env:TEMP)
  [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'bin'))
  $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
  if (!(Test-Path -LiteralPath $compiler)) { throw '.NET Framework x64 C# compiler not found.' }
  if ($RebuildArt -or !(Test-Path art\poses.pak) -or !(Test-Path art\frog.ico)) {
    if (!(Test-Path node_modules\sharp)) { throw 'Run npm ci before building the artwork.' }
    node art\bake.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Animation render failed' }
  }
  $outFile = Join-Path $PSScriptRoot 'bin\NaiwaCursor.exe'
  & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:art\frog.ico /resource:art\poses.pak,poses /resource:art\pond.png,pond /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/out:$outFile" src\*.cs
  if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
  Get-Item -LiteralPath $outFile | Select-Object FullName, Length
  if ($Check) {
    $folder = Join-Path $env:TEMP ('check-' + [guid]::NewGuid().ToString('N'))
    $proc = Start-Process -FilePath $outFile -ArgumentList ('--check "' + $folder + '"') -PassThru -Wait -WindowStyle Hidden
    if ($proc.ExitCode -ne 0) { throw "Self-test failed. Check $folder\failure.txt" }
    Get-Content -LiteralPath "$folder\results.txt"
  }
} finally {
  Pop-Location
  $env:TEMP = $oldTemp
  $env:TMP = $oldTmp
}
