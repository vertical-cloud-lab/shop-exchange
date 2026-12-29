# Opens Verify if needed and plays it to the end. "-OpenOnly" stops after opening, to set the collision options.
param([int]$Max=60,[double]$Speed=2,[switch]$OpenOnly)
. "$PSScriptRoot\ui.ps1"
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class Mv { [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int c); [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int t,uint f); }'
Close-Done
$e=Get-H '^NET-Script Editor: '; if($e){ [void][Mv]::ShowWindow($e,6); Start-Sleep -Milliseconds 500 }
if(-not (Get-H 'Mastercam Simulator')){
 foreach($p in @(668,48),@(107,289),@(573,88)){ if([Win]::PidAt($p[0],$p[1]) -ne $id){ "covered at $p"; exit 0 }; [Win]::Click($p[0],$p[1]); Start-Sleep -Milliseconds 900 }
}
$w=[Diagnostics.Stopwatch]::StartNew(); while(-not ($h=Get-H 'Mastercam Simulator') -and $w.Elapsed.TotalSeconds -lt 20){ Start-Sleep -Milliseconds 300 }
if(-not $h){ 'Simulator did not open'; Save-Shot 'verify'; exit 0 }
Start-Sleep -Milliseconds 1500; [void][Mv]::ShowWindow($h,9); [void][Mv]::SetWindowPos($h,[IntPtr]::Zero,0,0,1920,1150,0x40); Start-Sleep -Seconds 3
$win=$A::FromHandle($h); function Get-Aid($i){ $win.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,$i))) }
$prog=Get-Aid 'PlaybackControlsProgressSlider'; $rv=$prog.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern); "progress range $($rv.Current.Minimum)..$($rv.Current.Maximum) at $($rv.Current.Value)"
if($OpenOnly){ 'Simulator open'; exit 0 }
(Get-Aid 'PlaybackControlsResetButton').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 1200
(Get-Aid 'PlaybackControlsSpeedSlider').GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern).SetValue($Speed); Start-Sleep -Milliseconds 300
(Get-Aid 'PlaybackControlsPlayStopButton').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
$sw=[Diagnostics.Stopwatch]::StartNew()
while($sw.Elapsed.TotalSeconds -lt $Max){ Start-Sleep -Milliseconds 500; $x=$rv.Current; if($x.Value -ge $x.Maximum -and $x.Maximum -gt 0){ break } }
Start-Sleep -Milliseconds 800; "$([Math]::Round($sw.Elapsed.TotalSeconds,1)) s, progress $($rv.Current.Value) of $($rv.Current.Maximum)"; Save-Shot 'verify-end'; exit 0
