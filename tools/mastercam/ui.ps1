# Shared by the other scripts here. Clicks land on the main monitor at 1920x1200, with Mastercam 2026 maximized.
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,System.Drawing,System.Windows.Forms
Add-Type -TypeDefinition 'using System.Runtime.InteropServices; public static class Dpi3 { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); }'
[void][Dpi3]::SetProcessDPIAware()
$A=[Windows.Automation.AutomationElement]; $T=[Windows.Automation.TreeScope]
$Shots=Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'shop-recordings\shots'; [void](New-Item -ItemType Directory -Force $Shots)
function Get-McWindows { $id=(Get-Process Mastercam -ErrorAction Stop | Select-Object -First 1).Id; $A::RootElement.FindAll($T::Children,(New-Object Windows.Automation.PropertyCondition($A::ProcessIdProperty,$id))) }
function Save-Shot($name){ $b=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $bmp=New-Object Drawing.Bitmap $b.Width,$b.Height; $g=[Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($b.Location,[Drawing.Point]::Empty,$b.Size); $bmp.Save("$Shots\$name.png"); $g.Dispose(); $bmp.Dispose() }
function Find-Named($root,$name){ $root.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition($A::NameProperty,$name))) }
function Show-Tree($root){ $root.FindAll($T::Descendants,[Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $c=$_.Current; if($c.Name -or $c.AutomationId){ "$($c.ControlType.ProgrammaticName -replace 'ControlType.','') | $($c.Name) | id=$($c.AutomationId) | enabled=$($c.IsEnabled) | $($c.BoundingRectangle) | $(($_.GetSupportedPatterns() | ForEach-Object { $_.ProgrammaticName -replace 'PatternIdentifiers.Pattern','' }) -join ',')" } } }

Add-Type -TypeDefinition @"
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class Win {
 [StructLayout(LayoutKind.Sequential)] public struct PT { public int X; public int Y; }
 public delegate bool EnumProc(IntPtr h, IntPtr l);
 [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(PT p);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
 [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint x,uint y,uint d,UIntPtr e);
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 public static uint PidAt(int x,int y){ PT p; p.X=x; p.Y=y; uint id; GetWindowThreadProcessId(WindowFromPoint(p), out id); return id; }
 public static void Click(int x,int y){ PT o; GetCursorPos(out o); SetCursorPos(x,y); System.Threading.Thread.Sleep(150); mouse_event(2,0,0,0,UIntPtr.Zero); System.Threading.Thread.Sleep(60); mouse_event(4,0,0,0,UIntPtr.Zero); System.Threading.Thread.Sleep(150); SetCursorPos(o.X,o.Y); }
 public static string[] Titles(uint pid){ var r=new List<string>(); EnumWindows((h,l)=>{ uint id; GetWindowThreadProcessId(h,out id); if(id==pid && IsWindowVisible(h)){ var s=new StringBuilder(300); GetWindowText(h,s,300); r.Add(h.ToInt64()+" | "+s); } return true; },IntPtr.Zero); return r.ToArray(); }
}
"@

Add-Type -TypeDefinition @"
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class Dlg {
 public delegate bool EnumProc(IntPtr h, IntPtr l);
 [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr p, EnumProc f, IntPtr l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] public static extern int GetDlgCtrlID(IntPtr h);
 [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h,uint m,IntPtr w,string l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h,uint m,IntPtr w,StringBuilder l);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 public static string Text(IntPtr h){ var s=new StringBuilder(1000); SendMessage(h,0x000D,(IntPtr)1000,s); return s.ToString(); }
 public static List<string> Kids(IntPtr p){ var r=new List<string>(); EnumChildWindows(p,(h,l)=>{ var c=new StringBuilder(200); GetClassName(h,c,200); if(IsWindowVisible(h)) r.Add(h.ToInt64()+"|"+c+"|"+GetDlgCtrlID(h)+"|"+Text(h)); return true; },IntPtr.Zero); return r; }
}
"@

$id=[uint32](Get-Process Mastercam -ErrorAction Stop | Select-Object -First 1).Id
function Get-Wins { [Win]::Titles($id) | Where-Object { $_ -notmatch '\| $' } }
function Get-H($pat){ $l=Get-Wins | Where-Object { ($_ -split ' \| ',2)[1] -match $pat } | Select-Object -First 1; if($l){ [IntPtr][int64](($l -split ' \| ',2)[0]) } }
function Push-Button($h,$pat){ $b=[Dlg]::Kids($h) | Where-Object { $_ -match "^\d+\|Button\|$pat" } | Select-Object -First 1; if($b){ [void][Dlg]::PostMessage([IntPtr][int64](($b -split '\|')[0]),0x00F5,[IntPtr]::Zero,[IntPtr]::Zero); $true } }
function Close-Done { $m=Get-H '^Setup script$'; if($m){ [void](Push-Button $m '.*OK'); Start-Sleep -Milliseconds 700 } }   # the build's own "finished" box
