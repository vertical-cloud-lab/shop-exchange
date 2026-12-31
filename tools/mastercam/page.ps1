# Sets fields on the open toolpath dialog and reads them back: page.ps1 -Dialog '2D High Speed' -Page 110,342 -Set '615=0.05','10385=on'
# Page is where the page's name sits on the screen. Numbers are control IDs (list them with -List). Typing goes in only while Mastercam is in front.
param([string]$Dialog='Toolpath',[int[]]$Page,[string[]]$Set=@(),[switch]$List,[string]$Shot='page')
. "$PSScriptRoot\ui.ps1"
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class Pg { [StructLayout(LayoutKind.Sequential)] public struct R { public int L,T,Rt,B; } [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out R r); [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h); }'
$h=Get-H $Dialog; if(-not $h){ 'dialog not open'; exit 0 }
function Get-Ctl($cid,$cls){ [Dlg]::Kids($h) | Where-Object { $_ -match "^\d+\|$cls\|$cid\|" -and [Pg]::IsWindowEnabled([IntPtr][int64](($_ -split '\|')[0])) } | Select-Object -Last 1 }
function Read-Ctl($l){ $p=$l -split '\|',4; $x=[IntPtr][int64]$p[0]; if($p[1] -eq 'Button'){ $s=[Dlg]::SendMessage($x,0x00F0,[IntPtr]::Zero,[string]$null).ToInt64(); if($s -eq 1){'on'}else{'off'} } else { [Dlg]::Text($x) } }
if($Page){ if([Win]::PidAt($Page[0],$Page[1]) -ne $id){ 'covered'; exit 0 }; [Win]::Click($Page[0],$Page[1]); Start-Sleep -Milliseconds 800 }
foreach($s in $Set){ $cid,$val=$s -split '=',2
 if($val -in 'on','off'){ $c=Get-Ctl $cid 'Button'; if(-not $c){ "$cid missing"; continue }; if((Read-Ctl $c) -ne $val){ [void][Dlg]::PostMessage([IntPtr][int64](($c -split '\|')[0]),0x00F5,[IntPtr]::Zero,[IntPtr]::Zero); Start-Sleep -Milliseconds 400 } }
 else { $c=Get-Ctl $cid 'Edit'; if(-not $c){ "$cid missing or disabled"; continue }; $x=[IntPtr][int64](($c -split '\|')[0]); $r=New-Object Pg+R; [void][Pg]::GetWindowRect($x,[ref]$r)
  if([Win]::PidAt([int](($r.L+$r.Rt)/2),[int](($r.T+$r.B)/2)) -ne $id){ 'covered'; exit 0 }; [Win]::Click([int](($r.L+$r.Rt)/2),[int](($r.T+$r.B)/2)); Start-Sleep -Milliseconds 200
  [void][Dlg]::PostMessage($x,0x00B1,[IntPtr]::Zero,[IntPtr](-1)); Start-Sleep -Milliseconds 120
  $fp=[uint32]0; [void][Win]::GetWindowThreadProcessId([Pg]::GetForegroundWindow(),[ref]$fp); if($fp -ne $id){ 'Mastercam is not in front'; exit 0 }
  [Windows.Forms.SendKeys]::SendWait("$val{TAB}"); Start-Sleep -Milliseconds 250 } }
foreach($s in $Set){ $cid,$val=$s -split '=',2; $c=Get-Ctl $cid $(if($val -in 'on','off'){'Button'}else{'Edit'}); if($c){ "$cid wanted $val, reads $(Read-Ctl $c)" } }
if($List){ [Dlg]::Kids($h) | Where-Object { $_ -match '\|(Edit|Button|ComboBox)\|' } | ForEach-Object { $p=$_ -split '\|'; "$($p[1]) $($p[2]) $($p[3]) = $(Read-Ctl $_)" } }
Save-Shot $Shot; Start-Sleep -Milliseconds 200; exit 0
