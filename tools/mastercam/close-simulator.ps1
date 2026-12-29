. "$PSScriptRoot\ui.ps1"
$l=[Win]::Titles($id) | Where-Object { $_ -match 'Mastercam Simulator' } | Select-Object -First 1
if($l){ $w=$A::FromHandle([IntPtr][int64](($l -split ' \| ')[0])); $w.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close(); Start-Sleep -Milliseconds 1500 }
[Win]::Titles($id) | Where-Object { $_ -notmatch '\| $' }; exit 0
