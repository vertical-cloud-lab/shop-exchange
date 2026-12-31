#r "C:\Program Files\Mastercam 2026\ToolNetApi.dll"
// Shared code for scripted mill setups in Mastercam 2026. build.sh joins this file and a part's script into one,
// because the NET-Script Editor doesn't accept #load. Sizes are in mm (write 0.05 * In for inches),
// feeds in in/min, tool sizes in inches. X0 Y0 is the bar's center. Z0 is a surface that can be probed
// before the first cut: the TOP OF THE RAW BAR (RawTop = 0), or the PARALLELS under the part (RawTop = BarZ).
// It never posts G-code. A person must review the job. DO NOT CUT.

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

//@@PART@@

public abstract class MillSetup
{
    // ---- inputs, set in the part's constructor
    protected string Part, Setup;                       // "MK-22b", "A plate up"
    protected bool Flip;                                // true: the part's -Z side is up (turned 180 degrees about X)
    protected const double In = 25.4;
    protected double ZeroX, ZeroY, FaceZ;               // the bar's center, and the finished upper face, in the part's own axes
    protected double PartX, PartY, PartHeight;          // the solid's size, checked against the STEP file
    double gripY;
    protected double GripY { get { return gripY > 0 ? gripY : BarY; } set { gripY = value; } }     // width between the jaws, if not the bar's
    protected double BarX, BarY, BarZ, BarMin;          // raw bar as sawn, and the shortest one that may be used
    protected double FaceStock;                         // faced off the raw top
    protected double RawTop = 0;                        // the raw top, in setup Z: 0, or BarZ if Z0 is on the parallels
    protected double Top { get { return RawTop - FaceStock; } } // the finished upper face, in setup Z
    protected double ParallelHeight = 0.875 * In;       // parallels stand on the vise bed
    protected double JawClearance = 3;                  // least height of any cutter above the jaws
    protected double Grip { get { return JawHeight - ParallelHeight; } }                   // how much of the bar is between the jaws
    double JawTop { get { return RawTop - BarZ + Grip + (Crash == "jaws" ? 11 : 0); } }
    protected Action<string> StockStl = null;                // writes the stock as an STL, if it isn't a plain bar
    protected int WantOperations;                          // how many operations the setup should end up with
    string Crash = "";                                  // "jaws" or "holder": a deliberate crash, to prove Verify reports it

    // ---- the vises: two Kurt 3610V (6 in. reverse), identified from photos and the shop's 6 x 15 in. Sizes from Kurt's drawing.
    // The FIXED jaw is at the front, by the screw. The gap was measured in the shop. The jaws' old cuts aren't modeled.
    protected double JawWidth = 6.0 * In, JawHeight = 1.735 * In, JawPlate = 0.725 * In, BlockHeight = 1.485 * In, FixedBlock = 2.75 * In, MovingBlock = 4.5 * In,
        BedLength = 15.073 * In, BedHeight = 3.187 * In, BedFront = 0.12 * In, ParallelThick = 3.175, SecondViseGap = 2.75 * In;

    protected string ToolLib = @"N:\Shared Mastercam 2026\mill\Tools\_HAAS DM-1 TOOLING.tooldb";
    protected string Machine = @"N:\Shared Mastercam 2026\CNC_MACHINES\GENERIC HAAS 3X MILL.mcam-mmd";
    const double FaceMillBody = 2.3642;                 // in, T15 over its 45 degree inserts; it cuts 2 in at the bottom
    protected const int BarLevel = 102, ViseLevel = 120;

    protected abstract void Cut();                      // the operations

    string outDir, step;
    readonly StringBuilder log = new StringBuilder();
    int failed, measureLevel = 130;
    double k = 1.0;                                     // mm to the file's units
    protected MCView plane;
    List<Tl.TlAssembly> library;
    readonly Dictionary<int, double> stickout = new Dictionary<int, double>();   // mm, by tool number

    protected double Mm(double v) { return v * k; }
    double Ipm(double v) { return v * 25.4 * k; }
    protected static string F(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
    string P(Point3D p) { return "(" + F(p.x / k) + ", " + F(p.y / k) + ", " + F(p.z / k) + ")"; }
    // Setup axes (mm) to the part's own axes (file units). Points handed to Mastercam are in the part's axes.
    protected Point3D W(double x, double y, double z)
    {
        double s = Flip ? -1 : 1;
        return new Point3D(Mm(ZeroX + x), Mm(ZeroY + s * y), Mm(FaceZ + s * (z - Top)));
    }

    protected void Log(string s) { log.AppendLine(s); System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "log.txt"), log.ToString()); }
    protected void Check(string what, bool ok, string detail) { if (!ok) failed++; Log((ok ? "PASS  " : "FAIL  ") + what + ": " + detail); }
    protected void Near(string what, double got, double want, double tol) { Check(what, System.Math.Abs(got - want) <= tol, F(got / k) + " mm, expected " + F(want / k)); }
    protected void Try(string what, Action a)
    {
        try { a(); }
        catch (Exception e) { failed++; Log("ERROR " + what + ": " + e.GetType().Name + ": " + e.Message); }
    }

    public void Run(string crash)
    {
        Crash = crash;
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        // The part's own folder has the newest drawing; to-shop/parts is the general set.
        var source = System.IO.Path.Combine(docs, "shop-exchange", "to-shop", Part, Part + ".step");
        if (!System.IO.File.Exists(source)) source = System.IO.Path.Combine(docs, "shop-exchange", "to-shop", "parts", Part + ".step");
        if (!System.IO.File.Exists(source)) { DialogManager.Error("File not found: " + source, "Setup script"); return; }
        if (!FileManager.New(true)) return;             // asks to save whatever was open; Cancel stops here
        outDir = System.IO.Path.Combine(docs, "shop-exchange-setup", "mastercam", "runs",
            DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Part + "-" + Setup.Substring(0, 1) + (Crash == "" ? "" : "-CRASH-TEST"));
        System.IO.Directory.CreateDirectory(outDir);
        step = System.IO.Path.Combine(outDir, Part + ".step");
        System.IO.File.Copy(source, step);
        Log(Part + " setup " + Setup + ", " + DateTime.Now.ToString("s") + ", " + FileManager.MastercamExeProductVersionName() + (Crash == "" ? "" : ", CRASH TEST: " + Crash));

        bool built = false;
        try { Build(); built = true; }
        catch (Exception e) { failed++; Log("STOPPED: " + e); }
        if (waitFor == null) { End(built); return; }
        // Dynamic Mill calculates in the background, and Mastercam only hands the result over once this script has returned.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (s, a) =>
        {
            bool ready = false;
            try { ready = System.Math.Abs(Extents(waitFor).TPlaneMin.z) < 1e6 && !SearchManager.GetOperation(waitFor.GetOperationID()).Dirty; } catch { }
            if (!ready && clock.Elapsed.TotalSeconds < 40) return;
            timer.Stop();
            Try("background toolpath", () => whenReady(clock.Elapsed.TotalSeconds));
            End(built);
        };
        timer.Start();
    }

    static System.Windows.Forms.Timer timer;
    Operation waitFor;
    Action<double> whenReady;

    void End(bool built)
    {
        if (built) { OperationsManager.RefreshOperationsManager(true); Try("report", Report); }
        if (Crash == "") Try("save", () =>
        {
            var file = System.IO.Path.Combine(outDir, Part + "-setup.mcam");
            Check("save job", FileManager.SaveAs(file, false), System.IO.Path.GetFileName(file));
        });
        Log(failed == 0 ? "RESULT: all checks passed" : "RESULT: " + failed + " problem(s)");
        DialogManager.OK((failed == 0 ? "All checks passed." : failed + " problem(s), see log.txt.") + "\n\nNot posted. Do not cut.", "Setup script");
    }

    void Build()
    {
        if (!FileManager.Open(step)) throw new Exception("could not open the STEP file");
        k = SettingsManager.Metric ? 1.0 : 1.0 / 25.4;
        Log("units: " + (SettingsManager.Metric ? "mm" : "inch"));
        CheckSolid();
        MakePlane();
        Try("machine", () => Check("machine group", MachineDefManager.CreateMachineGroup(ProductType.Mill, Machine), MachineDefManager.GetCurrentMachineName()));
        Try("stock", MakeStock);
        OnLevel(BarLevel, "bar outline", () => Rectangle(BarX / 2, BarY / 2, 0, RawTop));
        Try("vise", MakeVise);
        LoadTools();
        Cut();
    }

    // The STEP file must be the part the setup was written for.
    void CheckSolid()
    {
        SolidGeometry[] solids = SearchManager.GetSolidGeometry();
        Check("one solid", solids != null && solids.Length == 1, (solids == null ? 0 : solids.Length) + " found");
        if (solids == null || solids.Length == 0) return;
        LevelsManager.SetMainLevel(110);
        LevelsManager.SetLevelName(110, "solid edges (check only)");
        foreach (var s in solids) { s.Selected = true; s.Commit(); }
        Geometry[] edges = GeometryCreationManager.CreateEdgeCurves(0, 0, true, false);
        foreach (var s in solids) { s.Retrieve(); s.Selected = false; s.Commit(); }
        if (edges == null) { Check("solid edges", false, "none created"); return; }
        var pts = new List<Point3D>();
        foreach (var l in edges.OfType<LineGeometry>()) { pts.Add(l.Data.Point1); pts.Add(l.Data.Point2); }
        double tol = Mm(0.02);
        Near("part width X", pts.Max(p => p.x) - pts.Min(p => p.x), Mm(PartX), tol);
        Near("part width Y", pts.Max(p => p.y) - pts.Min(p => p.y), Mm(PartY), tol);
        Near("part height", pts.Max(p => p.z) - pts.Min(p => p.z), Mm(PartHeight), tol);
        Near("zero is the part's center in X", (pts.Max(p => p.x) + pts.Min(p => p.x)) / 2, Mm(ZeroX), tol);
        Near("zero is the part's center in Y", (pts.Max(p => p.y) + pts.Min(p => p.y)) / 2, Mm(ZeroY), tol);
        Near("the part's upper face", Flip ? pts.Min(p => p.z) : pts.Max(p => p.z), Mm(FaceZ), tol);
        partEdges = edges;
        LevelsManager.SetLevelVisible(110, false);
    }
    Geometry[] partEdges;

    // Toolpaths select curves made from the part's own edges on the finished face, not redrawn ones.
    bool At(double got, double want) { return System.Math.Abs(got / k - want) < 0.02; }

    protected void OutlineEdges(int level, string name, double hx, double hy, double r, double z = double.NaN)
    {
        if (double.IsNaN(z)) z = FaceZ;                     // z is in the part's own axes
        Func<Point3D, bool> rim = p => At(p.z, z) && (At(System.Math.Abs(p.x / k - ZeroX) * k, hx) || At(System.Math.Abs(p.y / k - ZeroY) * k, hy));
        var found = partEdges.OfType<LineGeometry>().Where(l => rim(l.Data.Point1) && rim(l.Data.Point2)).Cast<Geometry>()
            .Concat(partEdges.OfType<ArcGeometry>().Where(a => At(a.Data.Radius, r) && At(a.Data.CenterPoint.z, z)
                && At(System.Math.Abs(a.Data.CenterPoint.x / k - ZeroX) * k, hx - r) && At(System.Math.Abs(a.Data.CenterPoint.y / k - ZeroY) * k, hy - r))).ToArray();
        Check(name + " from the part's edges", found.Length == 8, found.Length + " edges, 4 sides and 4 corners");
        ToLevel(level, name, found);
    }

    protected ArcGeometry HoleEdge(int level, string name, double x, double y, double dia, double z = double.NaN)
    {
        if (double.IsNaN(z)) z = FaceZ;
        var w = W(x, y, Top);
        var found = partEdges.OfType<ArcGeometry>().Where(a => At(a.Data.Radius, dia / 2) && At(a.Data.CenterPoint.x, w.x / k)
            && At(a.Data.CenterPoint.y, w.y / k) && At(a.Data.CenterPoint.z, z)).ToArray();
        Check(name + " from the part's edge", found.Length == 1, found.Length + " edge(s) of dia " + F(dia) + " at the part's Z" + F(z) + ", X" + F(x) + " Y" + F(y));
        if (found.Length == 0) throw new Exception("no such hole: " + name);
        ToLevel(level, name, found);
        return found[0];
    }

    void ToLevel(int level, string name, Geometry[] gs)
    {
        foreach (var g in gs) { g.Retrieve(); g.Selected = false; g.Level = level; if (!g.Commit()) throw new Exception("not moved: " + name); }
        LevelsManager.SetLevelName(level, name);
        LevelsManager.SetLevelVisible(level, true);
    }

    // Mastercam turns points into the plane's directions but leaves out its origin, both here and in toolpath extents.
    Point3D offset;
    Point3D Shift(Point3D p) { return new Point3D(p.x - offset.x, p.y - offset.y, p.z - offset.z); }
    struct Box { public Point3D TPlaneMin, TPlaneMax; }
    Box Extents(Operation op)
    {
        var e = OperationsManager.GetOperationExtents(op.GetOperationID());
        if (e == null || !e.IsDataValid) throw new Exception("no toolpath extents");
        return new Box { TPlaneMin = Shift(e.TPlaneMin), TPlaneMax = Shift(e.TPlaneMax) };
    }

    void MakePlane()
    {
        var name = "SETUP " + Setup.ToUpperInvariant();
        double s = Flip ? -1 : 1;
        plane = new MCView { ViewName = name, ViewOrigin = W(0, 0, 0), WorkOffsetNumber = 0,      // 0 is G54
            ViewMatrix = new Matrix3D(new Point3D(1, 0, 0), new Point3D(0, s, 0), new Point3D(0, 0, s)) };
        Check("plane", plane.Commit(), plane.ViewName);
        var saved = SearchManager.GetViews().FirstOrDefault(v => v.ViewName == name);
        if (saved == null) throw new Exception("plane not found after it was created");
        plane = saved;
        Check("plane Z points out of the upper face", plane.ViewMatrix.Row3.z * s > 0.999, F(plane.ViewMatrix.Row3.z));
        // Z0 must be a surface that exists before the first cut: the raw top, or the parallels.
        offset = ViewManager.ConvertToViewCoordinates(plane.ViewOrigin, plane);
        var face = Shift(ViewManager.ConvertToViewCoordinates(new Point3D(Mm(ZeroX), Mm(ZeroY), Mm(FaceZ)), plane));
        Near("finished face, from the probed Z0", face.z, Mm(Top), Mm(0.001));
        Check("X0 Y0 is the bar's center", System.Math.Abs(face.x) < Mm(0.001) && System.Math.Abs(face.y) < Mm(0.001), P(face));
        ViewManager.WorkCoordinateSystem = plane; ViewManager.CPlane = plane; ViewManager.TPlane = plane;
    }

    void MakeStock()
    {
        var a = W(-BarX / 2, -BarY / 2, RawTop - BarZ); var b = W(BarX / 2, BarY / 2, RawTop);
        Check("stock", MillStock.SetToTwoPoints(new Point3D(a.x, System.Math.Min(a.y, b.y), System.Math.Min(a.z, b.z)),
            new Point3D(b.x, System.Math.Max(a.y, b.y), System.Math.Max(a.z, b.z))), "set");
        // Tie the stock to the setup plane, or Verify puts it on the wrong side of a flipped part.
        var d = MillStock.GetStockData();
        d.StockPlaneID = plane.ViewID; d.StockPlaneName = plane.ViewName;
        d.StockOriginLocation = StockOriginPosition.Top_Center;
        // The stock origin leaves out the plane's own origin too. Without it the bar sat FaceStock too low and facing cut air.
        // (An STL stock is already in the part's axes.)
        d.StockOrigin = StockStl != null ? new Point3D(0, 0, Mm(RawTop)) : new Point3D(offset.x, offset.y, offset.z + Mm(RawTop));
        d.StockSize = new Point3D(Mm(BarX), Mm(BarY), Mm(BarZ));
        d.DisplayStock = true;
        if (StockStl != null)
        {
            d.StlFilename = System.IO.Path.Combine(outDir, "stock.stl");
            StockStl(d.StlFilename);
            d.StockShape = StockShapes.StlFile;
        }
        Check("stock on the setup plane", MillStock.SetStockData(d), "set");
        d = MillStock.GetStockData();
        Check("stock plane", d.StockPlaneName == plane.ViewName, d.StockPlaneName + ", " + d.StockShape + ", size " + P(d.StockSize) + ", origin " + P(d.StockOrigin));
    }

    // Tools come from a copy of the shop's library, so the shared file is never opened by this script.
    void LoadTools()
    {
        var copy = System.IO.Path.Combine(outDir, "dm1-tools.tooldb");
        System.IO.File.Copy(ToolLib, copy);
        System.IO.File.SetAttributes(copy, System.IO.FileAttributes.Normal);
        var lib = Tl.FactoryMethods.CreateIToolLibraryLoader().LoadMillAssemblies(copy);
        if (lib == null) throw new Exception("tool library did not load");
        library = lib.Repository.GetAll();
        Log("      library: " + library.Count + " tools with holders");
    }

    // Diameter and stick-out (in) are what the plan was written for. If the library changes, the check fails.
    protected Tool ShopTool(int number, double dia, double wantStickout, string wantHolder)
    {
        var sys = Tl.TlServices.GetIToolSystem();
        var found = library.Where(x => x.ToolNumber == number).ToList();
        Check("T" + number + " in the library", found.Count == 1, found.Count + " found");
        if (found.Count == 0) throw new Exception("no T" + number + " in the library");
        bool canceled = false;
        if (!sys.AddToMachineGroup(found[0], GroupManager.GetActiveMachineGroup().ID, ref canceled, false, true, false, true, false))
            throw new Exception("T" + number + " was not added to the job");
        var a = sys.GetAssemblies().Single(x => x.ToolNumber == number);
        stickout[number] = a.GetToolProjection(true);
        Check("T" + number + " stick-out", System.Math.Abs(stickout[number] - wantStickout * 25.4) < 0.01, F(stickout[number]) + " mm, plan " + F(wantStickout) + " in");
        Check("T" + number + " holder", a.HasMainHolder() && a.MainHolder.Name == wantHolder, a.HasMainHolder() ? a.MainHolder.Name : "none");
        var tool = SearchManager.GetTools().First(x => x.Slot == a.Slot);
        double got = tool.IsMetric ? tool.Diameter / 25.4 : tool.Diameter;
        Check("T" + number + " diameter", System.Math.Abs(got - dia) < 0.0005, tool.Name + ", " + F(got) + " in");
        return tool;
    }

    // Blocks in the setup's own axes: X along the jaws, Y across them.
    void MakeVise()
    {
        LevelsManager.SetLevelName(ViseLevel, "VISES, Kurt 3610V, two");
        double b = GripY / 2, w = JawWidth / 2, under = RawTop - BarZ, bed = under - ParallelHeight;
        Check("bar is gripped", JawTop - under > 3, F(JawTop - under) + " mm of the bar is between the jaws");
        double x1 = w + SecondViseGap, x2 = x1 + JawWidth;
        foreach (var v in new[] { new { n = "", l = -w, r = w }, new { n = "second, ", l = x1, r = x2 } })
        {
            double front = -b - JawPlate - FixedBlock, blocks = JawTop - (JawHeight - BlockHeight);
            Block(v.n + "fixed jaw", v.l, v.r, -b - JawPlate, -b, bed, JawTop);
            Block(v.n + "fixed block", v.l, v.r, front, -b - JawPlate, bed, blocks);
            Block(v.n + "moving jaw", v.l, v.r, b, b + JawPlate, bed, JawTop);
            Block(v.n + "moving block", v.l, v.r, b + JawPlate, b + JawPlate + MovingBlock, bed, blocks);
            Block(v.n + "bed", v.l, v.r, front - BedFront, front - BedFront + BedLength, bed - BedHeight, bed);
        }
        Block("parallel, fixed side", -w, w, -b, -b + ParallelThick, bed, under);
        Block("parallel, moving side", -w, w, b - ParallelThick, b, bed, under);
        LevelsManager.SetLevelVisible(ViseLevel, true);
        LevelsManager.SetMainLevel(BarLevel);
        ViewManager.CPlane = plane;
    }

    void Block(string name, double x0, double x1, double y0, double y1, double z0, double z1)
    {
        Point3D a = W(x0, y0, z0), b = W(x1, y1, z1);
        var lo = new Point3D(a.x, System.Math.Min(a.y, b.y), System.Math.Min(a.z, b.z));
        var hi = new Point3D(b.x, System.Math.Max(a.y, b.y), System.Math.Max(a.z, b.z));
        int alone = ++measureLevel;
        LevelsManager.SetMainLevel(alone);
        var before = new HashSet<int>(SearchManager.GetSolidGeometry().Select(s => s.GetEntityID()));
        var g = new BlockSolid
        {
            Name = "VISE " + name,
            XWidth = hi.x - lo.x, YWidth = hi.y - lo.y, ZWidth = hi.z - lo.z,
            BasePoint = new Point3D((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z),
            XAxisVector = new Point3D(1, 0, 0), YAxisVector = new Point3D(0, 1, 0), ZAxisVector = new Point3D(0, 0, 1)
        };
        g.Level = alone;
        if (!g.Commit()) throw new Exception(name + " not created");
        var made = SearchManager.GetSolidGeometry().Where(s => !before.Contains(s.GetEntityID())).ToArray();
        if (made.Length != 1) throw new Exception(name + ": " + made.Length + " new solids");

        // Measure the block that was really made. The box call also counts other visible selected blocks, so hide those.
        ViewManager.CPlane = SearchManager.GetSystemView(SystemPlaneType.Top);
        Point3D gl, gh;
        var extra = GeometryCreationManager.RectangularBoundingBox(new BoundingBoxCommonParams { CreateCenterPoint = true },
            new BoundingBoxRectangularParams(), new Geometry[] { made[0] }, out gl, out gh);
        if (extra != null) foreach (var x in extra) x.Delete();
        made[0].Retrieve(); made[0].Selected = false; made[0].Level = ViseLevel; made[0].Commit(); made[0].Retrieve();
        LevelsManager.SetLevelVisible(ViseLevel, false);
        double off = new[] { gl.x - lo.x, gl.y - lo.y, gl.z - lo.z, gh.x - hi.x, gh.y - hi.y, gh.z - hi.z }.Max(v => System.Math.Abs(v));
        Check("vise " + name, off < Mm(0.01) && made[0].Level == ViseLevel, "part axes " + P(gl) + " to " + P(gh) + ", off by " + F(off / k) + " mm, level " + made[0].Level);
    }

    // ---- geometry, in setup axes at Z0
    protected void OnLevel(int level, string name, Func<IEnumerable<Geometry>> make)
    {
        LevelsManager.SetMainLevel(level);
        LevelsManager.SetLevelName(level, name);
        ViewManager.CPlane = plane;
        ViewManager.ConstructionDepth = 0;
        foreach (var g in make()) if (!g.Commit()) throw new Exception("not created: " + name);
    }

    protected Geometry Circle(double x, double y, double dia)
    {
        // The arc's center is given in the plane's own axes.
        return new ArcGeometry(plane, new Point3D(Mm(x), Mm(y), 0), Mm(dia / 2), 0, 360);
    }

    // Lines and three-point arcs. CreateRectangleWithFillets leaves the sharp corners in, which breaks the chain.
    protected IEnumerable<Geometry> Rectangle(double hx, double hy, double r, double z = 0)
    {
        double ix = hx - r, iy = hy - r, m = r * System.Math.Sqrt(0.5);
        yield return new LineGeometry(W(-ix, -hy, z), W(ix, -hy, z));
        yield return new LineGeometry(W(hx, -iy, z), W(hx, iy, z));
        yield return new LineGeometry(W(ix, hy, z), W(-ix, hy, z));
        yield return new LineGeometry(W(-hx, iy, z), W(-hx, -iy, z));
        if (r > 0) foreach (var q in new[] { new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, 1 }, new[] { -1, -1 } })
            yield return new ArcGeometry(W(q[0] * ix, q[1] * hy, z), W(q[0] * (ix + m), q[1] * (iy + m), z), W(q[0] * hx, q[1] * iy, z));
    }

    Chain[] Chains(int level, ChainDirectionType dir)
    {
        SelectionManager.UnselectAllGeometry();
        var chains = ChainManager.ChainAll(true, false, null, dir, level);
        if (chains == null || chains.Length != 1) throw new Exception("expected 1 chain, got " + (chains == null ? 0 : chains.Length));
        if (!chains[0].IsClosed) throw new Exception("chain is open");
        return chains;
    }

    // ---- operations
    void Common(Operation op, string name, Tool tool, double top, double depth, int rpm, double ipm)
    {
        op.Name = name;
        op.OperationTool = tool;
        op.WCS = plane; op.ToolPlane = plane; op.ConstructionPlane = plane;
        op.SpindleSpeed = rpm;
        op.FeedRate = Ipm(ipm);
        op.PlungeRate = Ipm(System.Math.Min(ipm, 15));
        op.LengthOffset = tool.Number; op.DiameterOffset = tool.Number;
        op.Coolant.OperationCoolant = CoolantMode.COOL_FLOOD;   // the tool's own setting is not passed on
        var l = op.Linking;
        l.ClearanceOn = true; l.ClearanceIncremental = false; l.Clearance = Mm(RawTop + 1.0 * In);
        l.RetractOn = true; l.RetractIncremental = false; l.Retract = Mm(RawTop + 0.5 * In);
        l.FeedPlaneIncremental = false; l.FeedPlane = Mm(RawTop + 0.2 * In);
        l.TopStockIncremental = false; l.TopStock = Mm(top);
        l.DepthIncremental = false; l.Depth = Mm(depth);
    }

    Box Finish(Operation op, string name)
    {
        if (!op.Commit()) throw new Exception("operation was not created");
        if (!op.Regenerate()) throw new Exception("toolpath did not calculate");
        var e = Extents(op);
        Log("      " + name + " tool center, setup axes, mm: " + P(e.TPlaneMin) + " to " + P(e.TPlaneMax));
        return e;
    }

    protected void Face(string name, Tool tool, double top, double depth, double leave, double maxStep, FacingCutStyle style, int rpm, double ipm)
    {
        Try(name, () =>
        {
            var op = new FacingOperation();
            Common(op, name, tool, top, depth, rpm, ipm);
            op.CutParams.CutStyle = style;
            op.CutParams.MaxStepover = Mm(1.3 * In);               // three lines across a 3.5 in bar with a 2 in cutter, if one-way: zig-zag makes four
            op.CutParams.ClimbCut = true;
            // Finishing passes all run the same way, so the face stays flat. Mastercam's default turns the last one around.
            if (style == FacingCutStyle.OneWay) op.CutParams.ReverseDirectionOnLastPass = false;
            op.CutParams.AutoAngle = false;
            op.CutParams.RoughingAngle = 0;
            // Mastercam measures this to the cutter's far edge. The whole body must clear the bar by 2 mm.
            double body = Mm(FaceMillBody * 25.4 / 2), reach = Mm(tool.Diameter * 25.4 / 2);
            op.CutParams.AlongOverlap = Mm(System.Math.Ceiling((body + reach + Mm(2)) / Mm(0.1 * In)) * 0.1 * In);   // round numbers are easier to check
            op.CutParams.ApproachDistance = Mm(0.2 * In);
            op.CutParams.ExitDistance = Mm(0.2 * In);
            op.CutParams.LeaveStock.OnFloors = Mm(leave);
            op.CutParams.LeaveStock.OnWalls = 0;
            op.DepthCuts.Enabled = maxStep > 0;
            if (maxStep > 0) op.DepthCuts.MaxRoughStep = Mm(maxStep);
            op.SetChainArray(Chains(BarLevel, ChainDirectionType.Clockwise));
            var e = Finish(op, name);
            Near(name + " lowest Z", e.TPlaneMin.z, Mm(depth + leave), Mm(0.02));
            Check(name + " covers the bar in Y", e.TPlaneMax.y + reach >= Mm(BarY / 2) && e.TPlaneMin.y - reach <= -Mm(BarY / 2), "cutter edge to edge");
            Check(name + " starts and ends off the bar", e.TPlaneMax.x - body >= Mm(BarX / 2) && e.TPlaneMin.x + body <= -Mm(BarX / 2), "whole cutter body, in X");
        });
    }

    // Outside a rectangle on its own level. Climb cut: clockwise with the tool on the left.
    protected void Outline(string name, int level, double hx, double hy, Tool tool, double depth, double leave, double step, int rpm, double ipm)
    {
        Try(name, () =>
        {
            double r = tool.Diameter * 25.4 / 2, z = depth;
            if (Crash == "holder" && step > 0) z = Top - stickout[tool.Number] - 10;     // drives the holder into the bar
            var e = Side(name, level, hx, false, () =>
            {
                var op = new ContourOperation();
                Common(op, name, tool, Top, z, rpm, ipm);
                op.CutParams.ContourSubtype = ContourSubtypeType.Basic;
                op.CutParams.LeaveStock.OnWalls = Mm(leave);
                op.CutParams.LeaveStock.OnFloors = 0;
                op.CutterComp.RollCorners = CutterCompRoll.CutterCompRollSharp;
                op.DepthCuts.Enabled = step > 0;
                if (step > 0) op.DepthCuts.MaxRoughStep = Mm(step);
                Leads(op, 0.25 * In, 0.125 * In);
                return op;
            });
            Near(name + " lowest Z", e.TPlaneMin.z, Mm(depth), Mm(0.02));
            // One side has the lead in and out, so measure how far the tool's center runs on the nearer side.
            Near(name + " tool path in X", System.Math.Min(e.TPlaneMax.x, -e.TPlaneMin.x), Mm(hx + leave + r), Mm(0.05));
            Near(name + " tool path in Y", System.Math.Min(e.TPlaneMax.y, -e.TPlaneMin.y), Mm(hy + leave + r), Mm(0.05));
            double farX = System.Math.Max(e.TPlaneMax.x, -e.TPlaneMin.x) / k - r, farY = System.Math.Max(e.TPlaneMax.y, -e.TPlaneMin.y) / k - r;
            Check(name + " plunges off the bar", farX > BarX / 2 || farY > BarY / 2, "cutter edge " + F(farX) + " mm out in X and " + F(farY) + " in Y, bar at " + F(BarX / 2) + " and " + F(BarY / 2));
        });
    }

    // Rings around a round boss, from the outside in: first a corner's reach out, last on the boss itself.
    protected void Rings(string name, int level, double radius, double outer, Tool tool, double depth, double leaveWall, double leaveFloor, double stepZ, double stepXY, int rpm, double ipm)
    {
        Try(name, () =>
        {
            double r = tool.Diameter * 25.4 / 2, z = depth;
            if (Crash == "holder" && stepZ > 0) z = Top - stickout[tool.Number] - 10;    // drives the holder into the part
            int rings = stepXY > 0 ? (int)System.Math.Ceiling((outer - radius - leaveWall) / stepXY) : 1;
            var e = Side(name, level, radius, false, () =>
            {
                var op = new ContourOperation();
                Common(op, name, tool, Top, z, rpm, ipm);
                op.CutParams.ContourSubtype = ContourSubtypeType.Basic;
                op.CutParams.LeaveStock.OnWalls = Mm(leaveWall);
                op.CutParams.LeaveStock.OnFloors = Mm(leaveFloor);
                op.DepthCuts.Enabled = stepZ > 0;
                if (stepZ > 0) op.DepthCuts.MaxRoughStep = Mm(stepZ);
                Leads(op, 0.25 * In, 0.125 * In);
                return op;
            }, rings, stepXY);
            Near(name + " lowest Z", e.TPlaneMin.z, Mm(depth + leaveFloor), Mm(0.02));
            Near(name + " first ring", System.Math.Min(System.Math.Min(e.TPlaneMax.x, -e.TPlaneMin.x), System.Math.Min(e.TPlaneMax.y, -e.TPlaneMin.y)), Mm(radius + leaveWall + (rings - 1) * stepXY + r), Mm(0.05));
            Log("      " + name + ": " + rings + " ring(s)");
        });
    }

    protected void Chamfer(string name, int level, double edge, Tool tool, bool inside, double width, double tipOffset, int rpm, double ipm)
    {
        Try(name, () =>
        {
            var e = Side(name, level, edge, inside, () =>
            {
                var op = new ContourOperation();
                Common(op, name, tool, Top, Top, rpm, ipm);
                op.CutParams.ContourSubtype = ContourSubtypeType.Chamfer2D;
                op.CutParams.LeaveStock.OnWalls = 0;
                op.CutParams.LeaveStock.OnFloors = 0;
                op.Chamfer.Width = Mm(width);
                op.Chamfer.ToolTipOffset = Mm(tipOffset);
                op.DepthCuts.Enabled = false;
                if (inside) Leads(op, 0.05 * In, 0.05 * In); else Leads(op, 0.125 * In, 0.125 * In);
                return op;
            });
            Check(name + " stays shallow", e.TPlaneMin.z > Mm(Top - 2.5) && e.TPlaneMin.z < Mm(Top), F(Top - e.TPlaneMin.z / k) + " mm below the finished face. The real tool's tip must be checked");
        });
    }

    // If the chain comes out the wrong way around, the tool lands on the wrong side: delete that try and turn it.
    Box Side(string name, int level, double edge, bool inside, Func<ContourOperation> make, int rings = 1, double ringStep = 0)
    {
        foreach (var dir in new[] { ChainDirectionType.Clockwise, ChainDirectionType.CounterClockwise })
        {
            var op = make();
            op.CutterComp.Type = CutterCompType.CutterCompComputer;
            op.CutterComp.Direction = CutterCompDir.CutterCompLeft;
            op.MultiPass.Enabled = rings > 1;
            if (rings > 1)
            {
                op.MultiPass.RoughNumberCuts = (short)rings; op.MultiPass.RoughCutSpacing = Mm(ringStep);
                op.MultiPass.FinishNumberCuts = 0; op.MultiPass.KeepToolDown = true;
            }
            op.SetChainArray(Chains(level, dir));
            var e = Finish(op, name);
            if ((e.TPlaneMax.x < Mm(edge)) == inside) { Log("      " + name + " chain direction " + dir); return e; }
            op.Delete();
        }
        throw new Exception("the tool is on the wrong side in both chain directions");
    }

    void Leads(ContourOperation op, double line, double arc)
    {
        op.LeadInOut.Enabled = true;
        op.LeadInOut.EnterAtMidPt = true;
        op.LeadInOut.GougeCheck = true;
        op.LeadInOut.OverLap = Mm(1);
        op.LeadInOut.Entry.Enabled = true; op.LeadInOut.Exit.Enabled = true;
        op.LeadInOut.Entry.LineLength = Mm(line); op.LeadInOut.Exit.LineLength = Mm(line);
        op.LeadInOut.Entry.ArcRadius = Mm(arc); op.LeadInOut.Exit.ArcRadius = Mm(arc);
        op.LeadInOut.Entry.ArcSweep = 90; op.LeadInOut.Exit.ArcSweep = 90;
    }

    // Mastercam's 2D Dynamic Mill from outside the bar, around a round boss. The script API can't make one or mark a chain as
    // avoidance, so it imports <setup script>-dynamic.mcam-operations: one operation, set up in Mastercam's own pages with its two chains
    // (bar: machining region, from outside; boss: AVOIDANCE region). It has folder paths in it, so it stays off GitHub.
    protected void Dynamic(string name, double radius, Tool tool, double depth, double leaveFloor, int rpm, double ipm)
    {
        Try(name, () =>
        {
            double z = Crash == "holder" ? Top - stickout[tool.Number] - 10 : depth;      // drives the holder into the part
            var opt = new OperationsManager.ImportOptions();
            opt.FilePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "shop-exchange-setup", "mastercam", Part + "-setup-" + Setup.Substring(0, 1) + "-dynamic.mcam-operations");
            opt.ImportOperationGeometry = true; opt.ImportOperationGroups = false; opt.SetOpViewsToCurrentSystemViews = true;
            var had = new HashSet<int>(SearchManager.GetGeometry().Select(g => g.GetEntityID()));
            ViewManager.WorkCoordinateSystem = plane; ViewManager.TPlane = plane; ViewManager.CPlane = plane;
            var ids = OperationsManager.ImportAllOperations(opt);
            if (ids.Length != 1) throw new Exception(ids.Length + " operations in the template, expected 1");
            // Its chains come along as new geometry. Put them on their own level, and check that they fit this part.
            LevelsManager.SetLevelName(125, "Dynamic Mill chains");
            double far = 0, boss = 0;
            foreach (var g in SearchManager.GetGeometry().Where(g => !had.Contains(g.GetEntityID())))
            {
                var line = g as LineGeometry; var arc = g as ArcGeometry;
                if (line != null) far = System.Math.Max(far, System.Math.Max(System.Math.Abs(line.EndPoint1.x), System.Math.Abs(line.EndPoint1.y)));
                if (arc != null) boss = arc.Data.Radius;
                g.Level = 125; g.Commit();
            }
            Near(name + " chain, bar", far, Mm(BarX / 2), Mm(0.01));
            Near(name + " chain, boss to go around", boss, Mm(radius), Mm(0.01));
            var op = (ChainBasedOperation)SearchManager.GetOperation(ids[0]);
            // Commit() would turn the avoidance region into nothing, and the boss would be milled away. So a good build changes nothing
            // here: it checks the template's values. (The holder crash copy is committed, since it only has to crash.)
            if (Crash == "holder") { Common(op, name, tool, Top, z, rpm, ipm); op.Commit(); }
            var l = op.Linking;
            Check(name + " tool, speed, feed", op.OperationTool.Number == tool.Number && op.LengthOffset == tool.Number && op.SpindleSpeed == rpm && System.Math.Abs(op.FeedRate - Ipm(ipm)) < Ipm(0.1),
                "T" + op.OperationTool.Number + " H" + op.LengthOffset + " S" + op.SpindleSpeed + " feed " + F(op.FeedRate / 25.4 / k) + " in/min");
            Check(name + " planes", op.WCS.ViewName == plane.ViewName && op.ToolPlane.ViewName == plane.ViewName, op.WCS.ViewName + ", " + op.ToolPlane.ViewName);
            Near(name + " top of stock", l.TopStock, Mm(Top), Mm(0.01));
            Near(name + " depth", l.Depth, Mm(z), Mm(0.01));
            Near(name + " retract", l.Retract, Mm(RawTop + 0.5 * In), Mm(0.01));
            Near(name + " clearance", l.Clearance, Mm(RawTop + 1.0 * In), Mm(0.01));
            op.Regenerate();
            waitFor = op;
            whenReady = seconds =>
            {
            var e = Extents(op);
            Near(name + " lowest Z", e.TPlaneMin.z, Mm(z + leaveFloor), Mm(0.02));
            Check(name + " starts off the bar", System.Math.Max(e.TPlaneMax.x, -e.TPlaneMin.x) > Mm(BarX / 2 + tool.Diameter * 25.4 / 2), "tool path X" + F(e.TPlaneMin.x / k) + " to " + F(e.TPlaneMax.x / k) + ", " + F(seconds) + " s to calculate");
            };
        });
    }

    // Helical bore, rough and finish in one operation.
    protected void Bore(string name, ArcGeometry edge, double x, double y, double dia, Tool tool, double depth, double pitch, double finish, int rpm, double ipm, int finishRpm, double finishIpm)
    {
        Try(name, () =>
        {
            var op = new HelixBoreOperation();
            Common(op, name, tool, Top, depth, rpm, ipm);
            op.CutParams.CircleDiameter = Mm(dia);
            op.CutParams.StartAtCenter = true;
            op.CutParams.PerpendicularEntry = false;
            op.CutParams.EntryExitArcSweepAngle = 90;
            op.CutParams.LeaveStock.OnWalls = 0;
            op.CutParams.LeaveStock.OnFloors = 0;
            op.CutterComp.Type = CutterCompType.CutterCompComputer;
            op.RoughFinish.OutputArcMoves = true;
            op.RoughFinish.RoughPitch = Mm(pitch);
            op.RoughFinish.RoughNumberPasses = 1;
            op.RoughFinish.RoughFeedrateFinalDepth = Ipm(ipm);
            op.RoughFinish.Finish.Enabled = finish > 0;
            op.RoughFinish.Finish.FinishMethod = HelixBoreFinishMethod.Circle;
            op.RoughFinish.Finish.FinishStepover = Mm(finish);
            op.RoughFinish.Finish.SpindleSpeed = finishRpm;
            op.RoughFinish.Finish.Feedrate = Ipm(finishIpm);
            op.DrillPoints = new ArrayList { new DrillPoint(edge) };
            var e = Finish(op, name);
            Near(name + " lowest Z", e.TPlaneMin.z, Mm(depth), Mm(0.02));
            Near(name + " tool path radius", (e.TPlaneMax.x - e.TPlaneMin.x) / 2, Mm((dia - tool.Diameter * 25.4) / 2), Mm(0.05));
            Near(name + " center X", (e.TPlaneMax.x + e.TPlaneMin.x) / 2, Mm(x), Mm(0.05));
            Near(name + " center Y", (e.TPlaneMax.y + e.TPlaneMin.y) / 2, Mm(y), Mm(0.05));
        });
    }

    // ---- read everything back
    void Report()
    {
        Operation[] ops = SearchManager.GetOperations();
        Check("operations", ops != null && ops.Length == WantOperations, (ops == null ? 0 : ops.Length) + " of " + WantOperations);
        if (ops == null) return;

        var all = new StringBuilder("Read back from Mastercam after the build. Lengths and feeds are in the file's units ("
            + (SettingsManager.Metric ? "mm, mm/min" : "in, in/min") + ").\r\n");
        foreach (var op in ops)
        {
            all.AppendLine().AppendLine("==== " + op.Name);
            Dump(all, op, "", 0);
        }
        System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "parameters.txt"), all.ToString());

        Log("");
        foreach (var op in ops)
            Log("op " + op.GetOperationID() + " | " + op.Name + " | T" + op.OperationTool.Number + " dia " + F(op.OperationTool.Diameter)
                + " | S" + op.SpindleSpeed + " | feed " + F(op.FeedRate / 25.4 / k) + " in/min | depth " + F(op.Linking.Depth / k) + " mm | "
                + F(op.CalcCycleTime()) + " cycle");

        foreach (var f in ops.OfType<FacingOperation>().Where(o => o.CutParams.CutStyle == FacingCutStyle.OneWay))
            Check("every pass runs the same way, " + f.Name, !f.CutParams.ReverseDirectionOnLastPass, "reverse on last pass " + f.CutParams.ReverseDirectionOnLastPass);
        foreach (var op in ops) Check("flood coolant, " + op.Name, op.Coolant.OperationCoolant == CoolantMode.COOL_FLOOD, "setting " + op.Coolant.OperationCoolant);

        Log("");
        Check("tools in the job", Tl.TlServices.GetIToolSystem().GetAssemblies().Count == stickout.Count, Tl.TlServices.GetIToolSystem().GetAssemblies().Count + " of " + stickout.Count);
        foreach (var op in ops) Try("clearance, " + op.Name, () => Clearance(op));

        GraphicsManager.ToolpathDisplayOn = true;
        foreach (var view in new[] { "plan", "iso" })
        {
            Try("view " + view, () => { ViewManager.GraphicsView = view == "plan" ? plane : SearchManager.GetSystemView(Flip ? SystemPlaneType.IsoReverse : SystemPlaneType.Iso); });
            foreach (var show in ops)
                Try("picture " + show.Name, () =>
                {
                    foreach (var o in ops) o.DisplayToolpath = o.GetOperationID() == show.GetOperationID();
                    GraphicsManager.FitScreen();
                    GraphicsManager.Repaint(true);
                    var file = System.IO.Path.Combine(outDir, view + "-op" + show.GetOperationID() + ".bmp");
                    if (!FileManager.SaveGraphicScreenToBitmap(file, true, true, true)) Log("INFO  no picture " + file);
                });
        }
        Try("show all toolpaths", () => { foreach (var o in ops) o.DisplayToolpath = true; });
        foreach (var side in new[] { SystemPlaneType.Front, Flip ? SystemPlaneType.IsoReverse : SystemPlaneType.Iso })
            Try("picture of stock " + side, () =>
            {
                ViewManager.GraphicsView = SearchManager.GetSystemView(side);
                GraphicsManager.FitScreen();
                GraphicsManager.Repaint(true);
                FileManager.SaveGraphicScreenToBitmap(System.IO.Path.Combine(outDir, "stock-" + side + ".bmp"), true, true, true);
            });
        // Leave the screen looking down on the upper face, so Verify opens on the side being cut.
        Try("final view", () =>
        {
            double a = System.Math.Sqrt(0.5), b = System.Math.Sqrt(1 / 6.0), c = System.Math.Sqrt(1 / 3.0);
            if (!Flip) ViewManager.GraphicsView = SearchManager.GetSystemView(SystemPlaneType.Iso);
            else
            {
            var v = new MCView { ViewName = "SETUP 3D VIEW", ViewOrigin = new Point3D(0, 0, 0),
                ViewMatrix = new Matrix3D(new Point3D(a, -a, 0), new Point3D(-b, -b, -2 * b), new Point3D(c, c, -c)) };
            if (!v.Commit()) throw new Exception("view not created");
            ViewManager.GraphicsView = SearchManager.GetViews().First(x => x.ViewName == "SETUP 3D VIEW");
            }
            GraphicsManager.FitScreen();
            GraphicsManager.Repaint(true);
            FileManager.SaveGraphicScreenToBitmap(System.IO.Path.Combine(outDir, "final.bmp"), true, true, true);
        });
        SelectionManager.UnselectAllGeometry();
        foreach (var o in ops) Check("toolpath up to date, " + o.Name, !o.Dirty, o.Dirty ? "needs regenerating" : "yes");
    }

    // The holder's nose is one stick-out above the tool tip. If it never comes down to the bar's top,
    // it cannot touch the bar, the part or the vise, which are all below that.
    void Clearance(Operation op)
    {
        double low = Extents(op).TPlaneMin.z / k;
        double nose = low + stickout[op.OperationTool.Number];
        double over = op is FacingOperation ? RawTop : Top;      // facing comes first, so later tools only have the finished face under them
        Check("holder above the bar, " + op.Name, nose - over > 5, "nose no lower than Z" + F(nose) + ", bar top then Z" + F(over));
        // If Z0 is the bar's real top, a shorter bar brings every cut closer to the jaws.
        double worst = RawTop == 0 ? JawTop + BarZ - BarMin : JawTop;      // with Z0 on the parallels it doesn't matter
        var reach = Extents(op); double r = op.OperationTool.Diameter * 25.4 / 2;
        double side = System.Math.Max(reach.TPlaneMax.y, -reach.TPlaneMin.y) / k + r;
        if (side < GripY / 2 - 3) Check("cutter stays between the jaws, " + op.Name, true, "reaches Y" + F(side) + ", jaws at Y" + F(GripY / 2));
        else Check("cutter above the jaws, " + op.Name, low - worst > JawClearance, "lowest Z" + F(low) + ", jaw tops Z" + F(JawTop) + ", or Z" + F(worst) + " with the shortest bar");
        // ToolHolder.GetMillHolderFromOperation returns the last tool's holder for every operation, so ask the job's tool list.
        var a = Tl.TlServices.GetIToolSystem().GetAssemblies().Single(x => x.Slot == op.OperationTool.Slot);
        Check("holder on the operation, " + op.Name, a.ToolNumber == op.OperationTool.Number && a.HasMainHolder() && a.GetTotalHolderLength() > 0,
            "T" + a.ToolNumber + " in " + (a.HasMainHolder() ? a.MainHolder.Name : "no holder") + ", holder length " + F(a.GetTotalHolderLength()));
    }

    static void Dump(StringBuilder s, object o, string path, int depth)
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
