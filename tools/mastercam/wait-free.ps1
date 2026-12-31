# Waits until nobody has touched the mouse or keyboard for a while and no window covers Mastercam. Run it before taking the screen.
param([int]$Quiet=15,[int]$Max=100)
. "$PSScriptRoot\ui.ps1"
Add-Type 'using System; using System.Runtime.InteropServices; public static class Quiet { [StructLayout(LayoutKind.Sequential)] struct L { public uint cb; public uint t; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref L l); public static double S(){ var l=new L(); l.cb=8; GetLastInputInfo(ref l); return (Environment.TickCount-(int)l.t)/1000.0; } }'
$sw=[Diagnostics.Stopwatch]::StartNew()
while($sw.Elapsed.TotalSeconds -lt $Max){ if([Quiet]::S() -ge $Quiet -and [Win]::PidAt(668,48) -eq $id -and [Win]::PidAt(60,357) -eq $id -and [Win]::PidAt(1200,600) -eq $id){ "free after $([int]$sw.Elapsed.TotalSeconds) s"; exit 0 }; Start-Sleep 1 }
"NOT free: idle $([int][Quiet]::S()) s"; exit 0
