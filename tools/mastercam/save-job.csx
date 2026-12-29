// Saves the open job, with its vises attached, into a new folder under runs\. Copy it to
// Documents\shop-exchange-setup\mastercam first: run.ps1 looks for runs\ next to the script.
using System;
using System.Linq;
using Mastercam.IO;
using Mastercam.Support;
var runs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "shop-exchange-setup", "mastercam", "runs");
var last = new System.IO.DirectoryInfo(runs).GetDirectories().Where(d => d.GetFiles("*-setup.mcam").Length == 1 && !d.Name.EndsWith("-with-vises")).OrderBy(d => d.Name).Last();
var dir = System.IO.Path.Combine(runs, DateTime.Now.ToString("yyyyMMdd-HHmmss") + last.Name.Substring(15) + "-with-vises");
System.IO.Directory.CreateDirectory(dir);
int ops = SearchManager.GetOperations().Length, solids = SearchManager.GetSolidGeometry().Length;
bool ours = ops > 0 && solids == 9;                 // the part and eight vise blocks
bool ok = ours && FileManager.SaveAs(System.IO.Path.Combine(dir, last.GetFiles("*-setup.mcam")[0].Name), false);
System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "log.txt"), ops + " operations, " + solids + " solids\r\nRESULT: " + (ok ? "saved" : "NOT saved"));
