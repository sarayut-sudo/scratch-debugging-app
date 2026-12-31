# สร้างไอคอน โปรแกรม และตัวติดตั้ง ด้วยตัวแปลภาษา C# ที่มากับ Windows
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = "$here\release"; $tmp = "$here\obj"
New-Item -ItemType Directory -Force $out, $tmp, "$here\assets" | Out-Null

# --- ไอคอน: ชิ้นบล็อกสีทองกับแว่นขยาย บนพื้นน้ำเงิน ---
Add-Type -AssemblyName System.Drawing
function New-Logo([int]$n) {
  $b = New-Object Drawing.Bitmap $n, $n
  $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
  $g.ScaleTransform($n / 48.0, $n / 48.0)
  $navy = [Drawing.Color]::FromArgb(18, 41, 92); $gold = [Drawing.Color]::FromArgb(242, 166, 0)
  $p = New-Object Drawing.Drawing2D.GraphicsPath
  $p.AddArc(0, 0, 20, 20, 180, 90); $p.AddArc(28, 0, 20, 20, 270, 90); $p.AddArc(28, 28, 20, 20, 0, 90); $p.AddArc(0, 28, 20, 20, 90, 90); $p.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush $navy), $p)
  # บล็อกอยู่กลางภาพ
  $g.TranslateTransform(4.1, 5.0); $g.ScaleTransform(0.83, 0.83)
  $q = New-Object Drawing.Drawing2D.GraphicsPath
  $q.AddBezier([single]4, [single]12, [single]9.333, [single]6, [single]14.667, [single]6, [single]20, [single]12); $q.AddLine(20, 12, 44, 12); $q.AddLine(44, 12, 44, 36); $q.AddLine(44, 36, 22, 36)
  $q.AddBezier([single]22, [single]36, [single]22, [single]39.333, [single]20.333, [single]41, [single]17, [single]41); $q.AddBezier([single]17, [single]41, [single]13.667, [single]41, [single]12, [single]39.333, [single]12, [single]36); $q.AddLine(12, 36, 4, 36); $q.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush $gold), $q)
  $h = New-Object Drawing.Pen $navy, 4.5; $h.StartCap = 'Round'; $h.EndCap = 'Round'
  $g.DrawLine($h, [single]32, [single]29, [single]36.5, [single]32.5)
  $g.FillEllipse([Drawing.Brushes]::White, 17, 14, 18, 18)
  $g.DrawEllipse((New-Object Drawing.Pen $navy, 3), 17, 14, 18, 18)
  $g.FillEllipse((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(179, 38, 30))), [single]22.5, [single]19.5, [single]7, [single]7)
  $g.Dispose(); $b
}
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$png = foreach ($n in $sizes) { $b = New-Logo $n; $m = New-Object IO.MemoryStream; $b.Save($m, 'Png'); $b.Dispose(); , $m.ToArray() }
$f = [IO.File]::Create("$here\assets\icon.ico"); $w = New-Object IO.BinaryWriter $f
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i] % 256; $w.Write([byte]$s); $w.Write([byte]$s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$png[$i].Length); $w.Write([uint32]$at); $at += $png[$i].Length
}
foreach ($x in $png) { $w.Write([byte[]]$x) }; $w.Close()
$b = New-Logo 512; $b.Save("$here\assets\icon.png", 'Png'); $b.Dispose()

# --- โปรแกรม ---
$common = '/nologo', '/codepage:65001', '/optimize+', '/target:winexe', '/platform:anycpu', "/win32icon:$here\assets\icon.ico"
& $csc $common "/out:$tmp\ScratchDebugging.exe" "/r:$here\lib\Microsoft.Web.WebView2.Core.dll" "/r:$here\lib\Microsoft.Web.WebView2.WinForms.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$here\src\App.cs"
if ($LASTEXITCODE) { throw 'build App' }

# --- ตัวติดตั้งไฟล์เดียว ---
$res = @("/res:$tmp\ScratchDebugging.exe,app", "/res:$here\lib\Microsoft.Web.WebView2.Core.dll,core", "/res:$here\lib\Microsoft.Web.WebView2.WinForms.dll,forms",
  "/res:$here\lib\WebView2Loader.x64.dll,x64", "/res:$here\lib\WebView2Loader.x86.dll,x86", "/res:$here\lib\WebView2-LICENSE.txt,license", "/res:$here\assets\icon.png,logo")
& $csc $common "/out:$out\ScratchDebugging-Setup.exe" $res /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll "$here\src\Setup.cs"
if ($LASTEXITCODE) { throw 'build Setup' }
Get-FileHash "$out\ScratchDebugging-Setup.exe" | Select-Object Hash
Get-ChildItem $out | Select-Object Name, Length
