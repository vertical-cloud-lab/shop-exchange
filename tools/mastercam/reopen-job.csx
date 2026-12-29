// Opens the newest saved job with its vises attached. Copy it to Documents\shop-exchange-setup\mastercam and run it with run.ps1 -Max 6.
using System;
using System.Linq;
using Mastercam.IO;
var runs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "shop-exchange-setup", "mastercam", "runs");
var last = new System.IO.DirectoryInfo(runs).GetDirectories("*-with-vises").OrderBy(d => d.Name).Last();
if (FileManager.New(true)) FileManager.Open(last.GetFiles("*.mcam")[0].FullName);
