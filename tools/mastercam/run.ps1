# Runs one .csx in Mastercam's NET-Script Editor, waits for RESULT in its log and prints the log.
# Open the editor first (File > NET-Script Editor). Declines the save prompt only for jobs under shop-exchange-setup\mastercam\runs.
param([Parameter(Mandatory)][string]$Script,[int]$Max=60)
. "$PSScriptRoot\ui.ps1"
$runs=Join-Path (Split-Path $Script) 'runs'
function Push-Wpf($win,$aid){ $b=$win.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,$aid))); $p=$null; if($b -and $b.Current.IsEnabled -and $b.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern,[ref]$p)){ try{$p.Invoke()}catch{}; $true } }
function Wait-H($pat,$sec){ $w=[Diagnostics.Stopwatch]::StartNew(); while($w.Elapsed.TotalSeconds -lt $sec){ $h=Get-H $pat; if($h){ return $h }; Start-Sleep -Milliseconds 200 } }
Close-Done
$m=Get-H '^NET-Script Editor$'; if($m -and (([Dlg]::Kids($m) -join ' ') -match 'being used by another process')){ [void](Push-Button $m '.*OK'); Start-Sleep -Milliseconds 700 }
$ed=$A::FromHandle((Get-H '^NET-Script Editor: '))
if(-not (Push-Wpf $ed 'OpenButton')){ 'could not press Open'; Get-Wins; Save-Shot 'run'; exit 0 }
$d=Wait-H '^Open$' 6; if(-not $d){ 'no Open dialog'; Get-Wins; Save-Shot 'run'; exit 0 }
Start-Sleep -Milliseconds 800
$e=@([Dlg]::Kids($d) | Where-Object { $_ -match '^\d+\|Edit\|' }); if($e.Count -ne 1){ "edit boxes: $($e.Count)"; Save-Shot 'run'; exit 0 }
$eh=[IntPtr][int64](($e[0] -split '\|')[0]); [void][Dlg]::SendMessage($eh,0x000C,[IntPtr]::Zero,$Script); if([Dlg]::Text($eh) -ne $Script){ 'path not accepted'; exit 0 }
[void](Push-Button $d '1\|'); Start-Sleep -Milliseconds 1500
$start=Get-Date; $ed=$A::FromHandle((Get-H '^NET-Script Editor'))
if(-not (Push-Wpf $ed 'RunButton')){ 'could not press Run'; Get-Wins; Save-Shot 'run'; exit 0 }
$sw=[Diagnostics.Stopwatch]::StartNew(); $log=$null
while($sw.Elapsed.TotalSeconds -lt $Max){ Start-Sleep -Milliseconds 400
 $r=Get-ChildItem $runs -Directory -ErrorAction SilentlyContinue | Where-Object { $_.CreationTime -ge $start } | Select-Object -Last 1
 if($r){ $log=Join-Path $r.FullName 'log.txt'; if((Test-Path $log) -and (Select-String -Path $log -Pattern '^RESULT' -Quiet -ErrorAction SilentlyContinue)){ break } }
 $sv=Get-Wins | Where-Object { $_ -match '\| Mastercam( Mill| Design)?( 2026)?$' } | Select-Object -First 1
 if($sv){ $sh=[IntPtr][int64](($sv -split ' \| ')[0]); $kt=[Dlg]::Kids($sh); if(($kt -join ' ') -match '(?i)save' -and ((Get-Wins) -join ' ') -match 'shop-exchange-setup\\mastercam\\runs\\'){ "save prompt for my own job: $(($kt | ForEach-Object { ($_ -split '\|')[3] }) -join ' / ')"; if(-not (Push-Button $sh '\d+\|(&?No$|(&?Do)n.t|&?Don)')){ 'no decline button'; break }; Start-Sleep -Milliseconds 800; continue } }
 $ce=Get-H '^NET-Script Editor$'; if($ce -and (([Dlg]::Kids($ce) -join ' ') -match 'prevents compilation')){ 'could not compile'; [void](Push-Button $ce '.*OK'); break }
 $odd=Get-Wins | Where-Object { $_ -notmatch 'NET-Script Editor|Mastercam (Mill|Design) 2026|\| Setup script$' }; if($odd -and $sw.Elapsed.TotalSeconds -gt 8){ "unexpected window: $odd"; break } }
Start-Sleep -Milliseconds 500
"ran $([Math]::Round($sw.Elapsed.TotalSeconds,1)) s"; Get-Wins; Save-Shot 'run'
if($r){ Get-Content $log; Add-Type -AssemblyName System.Drawing; Get-ChildItem $r.FullName -Filter *.bmp | ForEach-Object { $i=[Drawing.Image]::FromFile($_.FullName); $i.Save("$Shots\last-$($_.BaseName.ToLower()).png",[Drawing.Imaging.ImageFormat]::Png); $i.Dispose() } } else { 'no run folder' }
exit 0
