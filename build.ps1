# Builds Kuasha.exe with the C# compiler that ships with Windows. No installs needed.
#   powershell -ExecutionPolicy Bypass -File build.ps1          (build)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Test    (build and run the engine tests)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Setup   (build, then pack dist\KuashaSetup.exe, the installer)
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Store -IdentityName <..> -Publisher <..> -PublisherName <..> -MakeAppx <path to makeappx.exe>
#                                                               (build, then pack dist\Kuasha.msix for the Microsoft Store; the three values are in Partner Center, Product identity)
param([switch]$Test, [switch]$Setup, [switch]$Store, [string]$IdentityName = 'Kuasha.Dev', [string]$Publisher = 'CN=Kuasha Dev', [string]$PublisherName = 'Razib Jahan Ferdous', [string]$MakeAppx = '')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'

# app icon: kuasha.ico is cut from the logo in logo\ and kept in the repo; this only draws a plain stand-in if the file is missing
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

& $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:kuasha.ico /resource:logo\kuasha-mark.png,kuasha-mark.png /out:Kuasha.exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"$fx\Accessibility.dll" /r:System.Security.dll /r:System.Web.Extensions.dll `
    src\Phonetic.cs src\Dict.cs src\Bijoy.cs src\Ai.cs src\Actions.cs src\App.cs src\Theme.cs src\SettingsForm.cs src\Fun.cs
if ($LASTEXITCODE -ne 0) { throw 'Kuasha.exe build failed' }
"Built Kuasha.exe"

if ($Test) {
    & $csc /nologo /codepage:65001 /optimize+ /out:KuashaTests.exe /r:System.Security.dll /r:System.Web.Extensions.dll src\Phonetic.cs src\Dict.cs src\Bijoy.cs src\Ai.cs src\Tests.cs
    if ($LASTEXITCODE -ne 0) { throw 'test build failed' }
    & .\KuashaTests.exe
    Get-Content test-results.txt -Encoding UTF8 | Select-Object -Last 1
}

if ($Setup) {
    # the installer carries the app, its word lists, the style pictures and the fonts with an open licence.
    # Fonts in sub-folders of fonts\ (fetched for one PC, licences forbid passing them on) are never packed.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $stage = Join-Path $PSScriptRoot 'dist\stage'
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Force (Join-Path $stage 'fonts'), (Join-Path $stage 'textures') | Out-Null
    foreach ($f in 'Kuasha.exe', 'words.txt', 'words-big.txt', 'words-verbs.txt', 'english.txt', 'english-big.txt', 'pairs.txt', 'emoji.txt', 'daily.txt', 'LICENSE') { Copy-Item $f $stage }
    Copy-Item 'textures\*.jpg' (Join-Path $stage 'textures')
    Copy-Item 'fonts\*.ttf', 'fonts\OFL-*.txt' (Join-Path $stage 'fonts')
    $zip = Join-Path $PSScriptRoot 'dist\payload.zip'
    if (Test-Path $zip) { Remove-Item $zip -Force }
    [System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    & $csc /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:kuasha.ico /out:dist\KuashaSetup.exe `
        /resource:dist\payload.zip,payload.zip /resource:logo\kuasha-banner.png,kuasha-banner.png `
        /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\Setup.cs
    if ($LASTEXITCODE -ne 0) { throw 'KuashaSetup.exe build failed' }
    Remove-Item $stage -Recurse -Force; Remove-Item $zip -Force
    "Built dist\KuashaSetup.exe ({0:N1} MB)" -f ((Get-Item 'dist\KuashaSetup.exe').Length / 1MB)
}

if ($Store) {
    # the Store package: the same files as the installer, plus the manifest and tile pictures in store\.
    # The Store signs the package itself, so nothing is signed here.
    $pkg = Join-Path $PSScriptRoot 'dist\store'
    if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
    New-Item -ItemType Directory -Force (Join-Path $pkg 'fonts'), (Join-Path $pkg 'textures'), (Join-Path $pkg 'Assets') | Out-Null
    foreach ($f in 'Kuasha.exe', 'words.txt', 'words-big.txt', 'words-verbs.txt', 'english.txt', 'english-big.txt', 'pairs.txt', 'emoji.txt', 'daily.txt', 'LICENSE') { Copy-Item $f $pkg }
    Copy-Item 'textures\*.jpg' (Join-Path $pkg 'textures')
    Copy-Item 'fonts\*.ttf', 'fonts\OFL-*.txt' (Join-Path $pkg 'fonts')
    Copy-Item 'store\Assets\*.png' (Join-Path $pkg 'Assets')
    $esc = { param($v) [System.Security.SecurityElement]::Escape($v) }
    $m = (Get-Content 'store\AppxManifest.xml' -Raw -Encoding UTF8).Replace('{IdentityName}', (& $esc $IdentityName)).Replace('{Publisher}', (& $esc $Publisher)).Replace('{PublisherName}', (& $esc $PublisherName))
    [System.IO.File]::WriteAllText((Join-Path $pkg 'AppxManifest.xml'), $m, (New-Object System.Text.UTF8Encoding $false))
    if (-not $MakeAppx) { $found = Get-Command makeappx.exe -ErrorAction SilentlyContinue; if ($found) { $MakeAppx = $found.Source } }
    if (-not $MakeAppx -or -not (Test-Path $MakeAppx)) { "Package folder is ready in dist\store. makeappx.exe (Windows SDK) was not found; pass its path with -MakeAppx to pack dist\Kuasha.msix."; return }
    $msix = Join-Path $PSScriptRoot 'dist\Kuasha.msix'
    if (Test-Path $msix) { Remove-Item $msix -Force }
    & $MakeAppx pack /d $pkg /p $msix /o | Select-Object -Last 3
    if ($LASTEXITCODE -ne 0) { throw 'makeappx failed' }
    "Built dist\Kuasha.msix ({0:N1} MB)" -f ((Get-Item $msix).Length / 1MB)
}
