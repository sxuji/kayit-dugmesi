# app.ico üretir: krem zemin, mürekkep kontur, kiremit kayıt noktası. 16/24/32/48/64/256 px, PNG gömülü ICO.
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot 'app.ico'
$sizes = 16,24,32,48,64,256
$pngs = @()
foreach ($s in $sizes) {
  $b = New-Object System.Drawing.Bitmap $s,$s
  $g = [System.Drawing.Graphics]::FromImage($b)
  $g.SmoothingMode = 'AntiAlias'; $g.Clear([System.Drawing.Color]::Transparent)
  $k = [Math]::Max(1.0, $s/16.0)
  $m = 0.6*$k; $r = $s*0.26
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath
  $x=$m; $y=$m; $w=$s-2*$m-$k*0.4; $h=$s-2*$m-$k*0.4
  $path.AddArc($x,$y,2*$r,2*$r,180,90); $path.AddArc($x+$w-2*$r*0.9,$y,2*$r*0.9,2*$r*0.9,270,90)
  $path.AddArc($x+$w-2*$r,$y+$h-2*$r,2*$r,2*$r,0,90); $path.AddArc($x,$y+$h-2*$r*0.85,2*$r*0.85,2*$r*0.85,90,90); $path.CloseFigure()
  $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0xF3,0xEA,0xD9))), $path)
  $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x2A,0x21,0x1B)), ([Math]::Max(1.0,1.1*$k))), $path)
  $d = $s*0.46; $c = ($s-$d)/2
  $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0xB8,0x32,0x1C))), $c,$c,$d,$d)
  if ($s -ge 32) { $g.DrawEllipse((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x2A,0x21,0x1B)), (0.8*$k)), $c,$c,$d,$d) }
  $g.Dispose()
  $ms = New-Object System.IO.MemoryStream; $b.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png); $pngs += ,$ms.ToArray(); $b.Dispose()
}
$fs = [System.IO.File]::Create($out); $bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$off = 6 + 16*$sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]; $v = if ($s -ge 256) {0} else {$s}
  $bw.Write([byte]$v); $bw.Write([byte]$v); $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([UInt16]1); $bw.Write([UInt16]32); $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$off)
  $off += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close()
Write-Host "Yazildi: $out"
