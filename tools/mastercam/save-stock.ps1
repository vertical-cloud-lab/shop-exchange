# Saves the part Verify just cut as an STL: save-stock.ps1 -Out <file.stl>. The Simulator must be open on its Verify tab, at the last move.
param([Parameter(Mandatory)][string]$Out)
. "$PSScriptRoot\ui.ps1"
function Find-Save { [Win]::Titles($id) | Where-Object { $_ -match '\| Store STL model$' } | Select-Object -First 1 }
if(Test-Path $Out){ 'file already exists'; exit 0 }
if(-not (Find-Save)){ if([Win]::PidAt(217,48) -ne $id){ 'covered'; exit 0 }; [Win]::Click(217,48); Start-Sleep -Milliseconds 600; [Win]::Click(1138,100) }
$w=[Diagnostics.Stopwatch]::StartNew(); while(-not ($l=Find-Save) -and $w.Elapsed.TotalSeconds -lt 10){ Start-Sleep -Milliseconds 300 }
if(-not $l){ 'no save window'; [Win]::Titles($id); Save-Shot 'save-stock'; exit 0 }
$d=[IntPtr][int64](($l -split ' \| ')[0]); Start-Sleep -Milliseconds 700
$e=@([Dlg]::Kids($d) | Where-Object { $_ -match '^\d+\|Edit\|' })[0]; $x=[IntPtr][int64](($e -split '\|')[0]); [void][Dlg]::SendMessage($x,0x000C,[IntPtr]::Zero,$Out)
if([Dlg]::Text($x) -ne $Out){ 'path not accepted'; Save-Shot 'save-stock'; exit 0 }
[void](Push-Button $d '1\|'); $w.Restart(); while(-not (Test-Path $Out) -and $w.Elapsed.TotalSeconds -lt 20){ Start-Sleep -Milliseconds 300 }; Start-Sleep -Milliseconds 1500
if(Test-Path $Out){ "saved $((Get-Item $Out).Length) bytes" } else { 'not saved' }; Save-Shot 'save-stock'; exit 0
