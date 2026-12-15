$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out=if ($args -contains "-stage") {"tests\Fishing-next.exe"} else {"Fishing.exe"}
$res=Get-ChildItem .\art -File | Where-Object { $_.Extension -in '.txt','.png','.jpg','.dat' } | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
& $compiler /nologo /unsafe /target:winexe /platform:anycpu /optimize+ /codepage:65001 /win32icon:art\game.ico "/out:$out" /r:System.Windows.Forms.dll /r:System.Drawing.dll $res src\*.cs
if ($LASTEXITCODE) {throw "Compile failed"}
if ($args -contains '-test') {
    New-Item tests -ItemType Directory -Force | Out-Null
    $p=Start-Process -FilePath (Join-Path $PSScriptRoot $out) -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
    Get-Content tests\report.txt -Encoding UTF8 | Select-Object -Last 16
    if($p.ExitCode){throw "Check failed"}
}
