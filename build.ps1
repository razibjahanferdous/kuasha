# Builds Kuasha.exe with the C# compiler that ships with Windows. No installs needed.
#   powershell -ExecutionPolicy Bypass -File build.ps1          (build)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Test    (build and run the engine tests)
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'

# app icon: white "ko" on a teal tile, drawn at every size Windows asks for
if (-not (Test-Path 'kuasha.ico')) {
    Add-Type -AssemblyName System.Drawing
    $pngs = @()
    foreach ($s in 256, 64, 48, 32, 24, 16) {
        $bmp = New-Object System.Drawing.Bitmap $s, $s
        $g = [System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'
        $m = [single]($s / 32.0); $w = [single]($s - 2 * $m); $d = [single]($w * 0.44)
        $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
        $tile.AddArc($m, $m, $d, $d, 180, 90); $tile.AddArc($m + $w - $d, $m, $d, $d, 270, 90)
        $tile.AddArc($m + $w - $d, $m + $w - $d, $d, $d, 0, 90); $tile.AddArc($m, $m + $w - $d, $d, $d, 90, 90); $tile.CloseFigure()
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(15, 118, 110))), $tile)
        $ka = New-Object System.Drawing.Drawing2D.GraphicsPath
        $ka.AddString([string][char]0x0995, (New-Object System.Drawing.FontFamily 'Nirmala UI'), 1, 100, (New-Object System.Drawing.PointF 0, 0), [System.Drawing.StringFormat]::GenericTypographic)
        $b = $ka.GetBounds(); $size = if ($s -le 24) { 0.66 } else { 0.58 }      # a little bigger when tiny, so it stays readable
        $k = [single]($s * $size / [Math]::Max($b.Width, $b.Height))
        $mx = New-Object System.Drawing.Drawing2D.Matrix
        $mx.Translate([single](($s - $b.Width * $k) / 2 - $b.X * $k), [single](($s - $b.Height * $k) / 2 - $b.Y * $k)); $mx.Scale($k, $k); $ka.Transform($mx)
        $g.FillPath([System.Drawing.Brushes]::White, $ka); $g.Dispose()
        $ms = New-Object System.IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $pngs += , @($s, $ms.ToArray()); $bmp.Dispose()
    }
    $bw = New-Object System.IO.BinaryWriter ([System.IO.File]::Create((Join-Path $PSScriptRoot 'kuasha.ico')))
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$pngs.Count)
    $offset = 6 + 16 * $pngs.Count
    foreach ($e in $pngs) {
        $dim = [byte]($e[0] % 256)
        $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$e[1].Length); $bw.Write([uint32]$offset); $offset += $e[1].Length
    }
    foreach ($e in $pngs) { $bw.Write([byte[]]$e[1]) }
    $bw.Close()
}

& $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:kuasha.ico /out:Kuasha.exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"$fx\Accessibility.dll" /r:System.Security.dll /r:System.Web.Extensions.dll `
    src\Phonetic.cs src\Dict.cs src\Bijoy.cs src\Ai.cs src\Actions.cs src\App.cs src\Theme.cs src\SettingsForm.cs
if ($LASTEXITCODE -ne 0) { throw 'Kuasha.exe build failed' }
"Built Kuasha.exe"

if ($Test) {
    & $csc /nologo /codepage:65001 /optimize+ /out:KuashaTests.exe /r:System.Security.dll /r:System.Web.Extensions.dll src\Phonetic.cs src\Dict.cs src\Bijoy.cs src\Ai.cs src\Tests.cs
    if ($LASTEXITCODE -ne 0) { throw 'test build failed' }
    & .\KuashaTests.exe
    Get-Content test-results.txt -Encoding UTF8 | Select-Object -Last 1
}
