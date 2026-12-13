# KAYDI-DURDUR.cmd tarafindan cagrilir. Kaydi durdurma kisayolunu (Ctrl+Alt+Shift+F10, YZ-Kanal profilinde tanimli)
# gonderir, dosyanin kapanmasini bekler, sonra OBS'e kapanma mesaji yollar. 30 sn icinde kapanmazsa zorla kapatir.
$ErrorActionPreference = 'SilentlyContinue'
$recDir = Join-Path $PSScriptRoot '..\cekim\radar'
$obs = Get-Process obs64
if (-not $obs) { Write-Host 'OBS acik degil, durdurulacak kayit yok.'; exit 0 }
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Collections.Generic;
public class W {
  public delegate bool EnumProc(IntPtr h, IntPtr p);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr e);
  public static List<IntPtr> Of(uint pid) { var r = new List<IntPtr>();
    EnumWindows((h,p)=>{ uint q; GetWindowThreadProcessId(h, out q); if (q==pid) r.Add(h); return true; }, IntPtr.Zero); return r; }
}
"@
function Send-StopKey {
  $keys = 0x11,0x12,0x10   # Ctrl, Alt, Shift
  foreach ($k in $keys) { [W]::keybd_event($k,0,0,[UIntPtr]::Zero) }
  [W]::keybd_event(0x79,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 150   # F10
  [W]::keybd_event(0x79,0,2,[UIntPtr]::Zero)
  foreach ($k in $keys) { [W]::keybd_event($k,0,2,[UIntPtr]::Zero) }
}
function Test-Locked($f) { try { $s=[IO.File]::Open($f,'Open','ReadWrite','None'); $s.Close(); return $false } catch { return $true } }
$last = Get-ChildItem $recDir -Filter *.mkv | Sort-Object LastWriteTime | Select-Object -Last 1
Write-Host 'Kayit durduruluyor...'
Send-StopKey
if ($last) {
  for ($i=0; $i -lt 30 -and (Test-Locked $last.FullName); $i++) { Start-Sleep -Milliseconds 500 }
  if (Test-Locked $last.FullName) { Write-Host 'Kayit hala acik; bir kez daha deneniyor.'; Send-StopKey; Start-Sleep 3 }
}
Start-Sleep -Seconds 1
Write-Host 'OBS kapatiliyor...'
foreach ($h in [W]::Of([uint32]$obs.Id)) { [W]::PostMessage($h,0x0010,[IntPtr]::Zero,[IntPtr]::Zero) | Out-Null }
if (-not $obs.WaitForExit(30000)) {
  Write-Host 'OBS 30 sn icinde kapanmadi, zorla kapatiliyor (mkv dosyasi bozulmaz).'
  Stop-Process -Id $obs.Id -Force
}
if ($last) { Write-Host ("Kayit: " + $last.FullName) }
Write-Host 'Tamam.'