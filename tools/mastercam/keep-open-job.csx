// Saves a copy of whatever job is open, and reads its parameters back, so a person's changes are never lost or missed.
// Copy it to Documents\shop-exchange-setup\mastercam and run it with run.ps1 before a rebuild if the title has a *.
#r "C:\Program Files\Mastercam 2026\ToolNetApi.dll"
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Mastercam.BasicGeometry;
using Mastercam.Curves;
using Mastercam.Database;
using Mastercam.Database.Types;
using Mastercam.GeometryUtility;
using Mastercam.GeometryUtility.Types;
using Mastercam.IO;
using Mastercam.IO.Types;
using Mastercam.Math;
using Mastercam.Operations;
using Mastercam.Operations.Types;
using Mastercam.Solids;
using Mastercam.Support;
using Mastercam.Tools;
using Tl = Cnc.Tool.Interop;
var dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "shop-exchange-setup", "mastercam", "runs", DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-open-job-before-rebuild");
System.IO.Directory.CreateDirectory(dir);
var all = new StringBuilder();
var ops = SearchManager.GetOperations();
foreach (var op in ops) { all.AppendLine().AppendLine("==== " + op.Name); ReadBack.Dump(all, op, "", 0); }
System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "parameters.txt"), all.ToString());
bool ok = FileManager.SaveAs(System.IO.Path.Combine(dir, "open-job-before-rebuild.mcam"), false);
System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "log.txt"), ops.Length + " operations\r\nRESULT: " + (ok ? "saved" : "NOT saved"));
public static class ReadBack
{
    public static void Dump(StringBuilder s, object o, string path, int depth)
    {
        if (o == null || depth > 4) return;
        const BindingFlags pub = BindingFlags.Public | BindingFlags.Instance;
        foreach (var p in o.GetType().GetProperties(pub).Where(p => p.CanRead && p.GetIndexParameters().Length == 0).OrderBy(p => p.Name))
        {
            object v;
            try { v = p.GetValue(o, null); } catch { continue; }
            One(s, path + p.Name, v, depth);
        }
        foreach (var f in o.GetType().GetFields(pub).OrderBy(f => f.Name))
        {
            object v;
            try { v = f.GetValue(o); } catch { continue; }
            One(s, path + f.Name, v, depth);
        }
    }

    static void One(StringBuilder s, string name, object v, int depth)
    {
        if (v == null) return;
        var t = v.GetType();
        if (t.IsPrimitive || t.IsEnum || v is string || v is DateTime)
            s.AppendLine(name + " = " + Convert.ToString(v, CultureInfo.InvariantCulture)
                .Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "~"));      // no login name in published files
        else if (!(v is IEnumerable) && t.Namespace != null && t.Namespace.StartsWith("Mastercam"))
            Dump(s, v, name + ".", depth + 1);
    }
}
