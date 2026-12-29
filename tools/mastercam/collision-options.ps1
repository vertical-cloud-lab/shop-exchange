# In the open Simulator: ticks tool vs. fixture, holder, shank, shoulder and cutting length. Off by default, except holder.
. "$PSScriptRoot\ui.ps1"
function Get-Opt { [Win]::Titles($id) | Where-Object { $_ -match 'Collision Detection Options' } | Select-Object -First 1 }
if(-not (Get-Opt)){ if([Win]::PidAt(217,48) -eq $id){ [Win]::Click(217,48); Start-Sleep -Milliseconds 700; [Win]::Click(183,150); Start-Sleep -Milliseconds 1200 } }
$d=Get-Opt; if(-not $d){ 'options did not open'; exit 0 }; $w=$A::FromHandle([IntPtr][int64](($d -split ' \| ')[0]))
function Find-Id($i){ $w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,$i))) }
foreach($i in 'ToolAgainstFixtureCheckBox','StockAgainstMillingHolderCheckBox','StockAgainstMillingShankCheckBox','StockAgainstMillingShoulderCheckBox','StockAgainstMillingCuttingLengthCheckBox'){ $tgl=(Find-Id $i).GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern); if("$($tgl.Current.ToggleState)" -ne 'On'){ $tgl.Toggle(); Start-Sleep -Milliseconds 150 }; "$i $($tgl.Current.ToggleState)" }
(Find-Id 'CollisionDetectionOptionsWindowOKButton').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 800; "closed: $(-not (Get-Opt))"; exit 0
