# Prints the collision report of the open Simulator. Only trust an empty one after collision-options.ps1 and a crash test.
. "$PSScriptRoot\ui.ps1"
$l=[Win]::Titles($id) | Where-Object { $_ -match 'Mastercam Simulator' } | Select-Object -First 1; $win=$A::FromHandle([IntPtr][int64](($l -split ' \| ')[0]))
if([Win]::PidAt(1836,1108) -eq $id){ [Win]::Click(1836,1108); Start-Sleep -Milliseconds 800 }
$g=$win.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,'CollisionsToolWindowList'))); $gp=$g.GetCurrentPattern([Windows.Automation.GridPattern]::Pattern); $n=$gp.Current.RowCount; "report rows: $n"
for($i=0;$i -lt [Math]::Min($n,60);$i++){ $r=@(); for($c=0;$c -lt $gp.Current.ColumnCount;$c++){ try{ $x=$gp.GetItem($i,$c); $tx=@($x.FindAll($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::ControlTypeProperty,[Windows.Automation.ControlType]::Text))) | ForEach-Object { $_.Current.Name }); if($tx.Count){$r+=($tx -join " + ")}else{$r+=$x.Current.Name} }catch{} }; $r -join ' | ' }
if([Win]::PidAt(217,48) -eq $id){ [Win]::Click(217,48); Start-Sleep -Milliseconds 800 }
Save-Shot 'report'; exit 0
