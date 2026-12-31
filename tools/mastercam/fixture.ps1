# Attaches the solids on a level as the job's fixture (the script API can't): Machine Group Setup > Workholding.
param([string]$Level='120')
. "$PSScriptRoot\ui.ps1"
function Push-Id($h,$pat){ $b=[Dlg]::Kids($h) | Where-Object { $_ -match $pat } | Select-Object -First 1; [void][Dlg]::PostMessage([IntPtr][int64](($b -split '\|')[0]),0x00F5,[IntPtr]::Zero,[IntPtr]::Zero) }
Close-Done
$mh=Get-H 'Mastercam Mill 2026'
if([Win]::PidAt(668,48) -ne $id){ 'covered'; exit 0 }; [Win]::Click(668,48); Start-Sleep -Milliseconds 700
$o=New-Object Win+PT; [void][Win]::GetCursorPos([ref]$o); [void][Win]::SetCursorPos(638,146); Start-Sleep -Milliseconds 700; [Win]::mouse_event(2,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 150; [Win]::mouse_event(4,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 2000; [void][Win]::SetCursorPos($o.X,$o.Y)
$sw=[Diagnostics.Stopwatch]::StartNew(); do { Start-Sleep -Milliseconds 400; $h=[Dlg]::Kids($mh) | Where-Object { $_ -match "HwndWrapper" } | Select-Object -First 1; $tabOk=$false; if($h){ $tabOk=$null -ne $A::FromHandle([IntPtr][int64](($h -split "\|")[0])).FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,"WorkholdingTabItem"))) } } until($tabOk -or $sw.Elapsed.TotalSeconds -gt 12); if(-not $tabOk){ "no panel"; Save-Shot "fixture"; exit 0 }
$p=$A::FromHandle([IntPtr][int64](($h -split '\|')[0]))
function Find-Id($i){ $p.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::AutomationIdProperty,$i))) }
(Find-Id 'WorkholdingTabItem').GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 700
$tg=(Find-Id 'AdvancedExpanderCheckBox').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern); if("$($tg.Current.ToggleState)" -eq 'Off'){ $tg.Toggle(); Start-Sleep -Milliseconds 700 }
if(Find-Id 'ActiveFixtureCheckbox'){ 'a fixture is already listed'; Save-Shot 'fixture'; exit 0 }
function Wait-On($what){ $q=[Diagnostics.Stopwatch]::StartNew(); while(-not (& $what) -and $q.Elapsed.TotalSeconds -lt 10){ Start-Sleep -Milliseconds 300 } }
Wait-On { (Find-Id 'AddFromLevelButton').Current.IsEnabled }
(Find-Id 'AddFromLevelButton').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Wait-On { Get-H '^Select Level$' }
$d=Get-H '^Select Level$'; if(-not $d){ 'no level dialog'; Save-Shot 'fixture'; exit 0 }; Start-Sleep -Milliseconds 700
$ed=[Dlg]::Kids($d) | Where-Object { $_ -match '\|Edit\|1359\|' }; $n=''
foreach($y in 357,357,272,289,306,323,340,374,391,408){ if([Win]::PidAt(60,$y) -eq $id){ [Win]::Click(60,$y); Start-Sleep -Milliseconds 500 }; $n=[Dlg]::Text([IntPtr][int64](($ed -split '\|')[0])); if($n -eq $Level){ break } }     # try rows until the right level is picked
if($n -ne $Level){ "wrong level $n"; Save-Shot 'fixture'; exit 0 }
Push-Id $d '\|Button\|1\|'; Start-Sleep -Milliseconds 1200
Wait-On { (Find-Id 'ActiveFixtureCheckbox') }
$t2=(Find-Id 'ActiveFixtureCheckbox').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern); if("$($t2.Current.ToggleState)" -eq 'Off'){ $t2.Toggle(); Start-Sleep -Milliseconds 700 }; "level $n attached, active: $($t2.Current.ToggleState)"
Wait-On { (Find-Id 'OKButton').Current.IsEnabled }
(Find-Id 'OKButton').GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 1000; Save-Shot 'fixture'; exit 0
