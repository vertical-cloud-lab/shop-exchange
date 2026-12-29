// MK-22b collimator adapter, setup A (plate side up), Haas DM-1, Mastercam 2026.
// Builds the job in MK-22b-setup-A.md from the STEP file, then checks it and writes a report.
// Tools and holders come from the shop's DM-1 library. The vise is built on level 120 from ASSUMED sizes; attach it by hand
// (Machine Group Setup, Workholding, add from level 120, tick it). In Verify, turn on Collision Checking and, in its options,
// "Tool vs. Fixture", shank and shoulder: they are off by default, and Verify then misses vise crashes.
// It never posts G-code. A person must review the job. DO NOT CUT.
// Results: a new folder under runs\ next to this script, for every run.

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
using Mastercam.Support;
using Mastercam.Solids;
using Mastercam.Tools;
using Tl = Cnc.Tool.Interop;

new SetupA().Run();

public class SetupA
{
    // ---- inputs
    static readonly string Root = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "shop-exchange-setup");
    static readonly string Step = System.IO.Path.Combine(Root, "MK-22b-pr364.step");
    const string ToolLib = @"N:\Shared Mastercam 2026\mill\Tools\_HAAS DM-1 TOOLING.tooldb";
    const string Machine = @"N:\Shared Mastercam 2026\CNC_MACHINES\GENERIC HAAS 3X MILL.mcam-mmd";

    // ---- the plan, in mm (feeds in in/min, tools in inches as in the library)
    const double Flange = 84.0, CornerR = 4.0, HoleD = 18.0, Bar = 88.9, BarLength = 40.0, FaceStock = 2.0;
    const double FaceMillBody = 2.3642; // in, T15 over its 45 degree inserts; it cuts 2 in at the bottom
    const int FlangeLevel = 101, BarLevel = 102, HoleLevel = 103, ViseLevel = 120;

    // ---- the vise. ASSUMED sizes, a common 6 in machine vise (Kurt DX6 class). The shop must measure the real one.
    const double JawTop = -16.0;                        // from the plan: 22 mm of the bar is gripped
    const double JawWidth = 152.4;                 // 6 in; the bed is where the parallels end, 44.2 mm (1.74 in) below the jaw tops
    const double FixedJaw = 50.0, MovingJaw = 75.0;     // thickness along the clamping direction
    const double SecondViseGap = 60.0;                  // to the second Kurt on the table (photo Dec 29), a guess from the photo
    const double BedLength = 400.0, BedHeight = 45.0;
    const double ParallelHeight = 22.225, ParallelThick = 3.175;   // 7/8 x 1/8 in

    string outDir;
    readonly StringBuilder log = new StringBuilder();
    int failed;
    double k = 1.0;                 // mm to the file's units: 1 in a metric file, 1/25.4 in an inch file
    MCView plane;

    double Mm(double v) { return v * k; }
    double Ipm(double v) { return v * 25.4 * k; }
    static string F(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }

    void Log(string s) { log.AppendLine(s); System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "log.txt"), log.ToString()); }
    void Check(string what, bool ok, string detail)
    {
        if (!ok) failed++;
        Log((ok ? "PASS  " : "FAIL  ") + what + ": " + detail);
    }
    void Near(string what, double got, double want, double tol)
    {
        Check(what, System.Math.Abs(got - want) <= tol, F(got / k) + " mm, expected " + F(want / k));
    }
    void Try(string what, Action a)
    {
        try { a(); }
        catch (Exception e) { failed++; Log("ERROR " + what + ": " + e.GetType().Name + ": " + e.Message); }
    }

    public void Run()
    {
        if (!System.IO.File.Exists(Step)) { DialogManager.Error("File not found: " + Step, "MK-22b setup A"); return; }
        if (!FileManager.New(true)) return;          // asks to save whatever was open; Cancel stops here

        outDir = System.IO.Path.Combine(Root, "mastercam", "runs", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        System.IO.Directory.CreateDirectory(outDir);
        Log("MK-22b setup A, " + DateTime.Now.ToString("s") + ", " + FileManager.MastercamExeProductVersionName());

        try { Build(); }
        catch (Exception e) { failed++; Log("STOPPED: " + e); }

        Try("save", () =>
        {
            var part = System.IO.Path.Combine(outDir, "MK-22b-setup-A.mcam");
            Check("save job", FileManager.SaveAs(part, false), part);
        });
        Log(failed == 0 ? "RESULT: all checks passed" : "RESULT: " + failed + " problem(s)");
        DialogManager.OK((failed == 0 ? "All checks passed." : failed + " problem(s), see log.txt.")
            + "\n\nNot posted. Do not cut.\n\n" + outDir, "MK-22b setup A");
    }

    void Build()
    {
        if (!FileManager.Open(Step)) throw new Exception("could not open " + Step);
        k = SettingsManager.Metric ? 1.0 : 1.0 / 25.4;
        Log("units: " + (SettingsManager.Metric ? "mm" : "inch"));

        CheckSolid();
        MakePlane();

        Try("machine", () => Check("machine group", MachineDefManager.CreateMachineGroup(ProductType.Mill, Machine),
            MachineDefManager.GetCurrentMachineName()));
        Try("stock", MakeStock);

        // geometry on the plate face, world z = 0
        double h = Mm(Flange / 2), b = Mm(Bar / 2);
        OnLevel(FlangeLevel, "flange outline", () =>
            RoundedSquare(h, Mm(CornerR)));
        OnLevel(BarLevel, "bar outline", () =>
            GeometryCreationManager.CreateRectangle(new Point3D(-b, -b, 0), new Point3D(b, b, 0)).Cast<Geometry>().ToArray());
        OnLevel(HoleLevel, "beam hole", () =>
        {
            var c = new ArcGeometry(plane, new Point3D(0, 0, 0), Mm(HoleD / 2), 0, 360);
            if (!c.Commit()) throw new Exception("circle not created");
            return new Geometry[] { c };
        });

        Try("vise", MakeVise);

        // The shop's own tools, with their holders and stick-outs (in).
        LoadTools();
        Tool t15 = ShopTool(15, 2.0, 1.574594, "BSMC075138");
        Tool t6 = ShopTool(6, 0.5, 1.5, "Hydraulic Chuck");
        Tool t7 = ShopTool(7, 0.375, 1.3, "Hydraulic Chuck_Small");
        Tool t13 = ShopTool(13, 0.25, 1.2, "BTG050300");

        Try("op 1", () => Face("1 Face, rough", BarLevel, t15, FaceStock, 0, 0.2, 0.9, FacingCutStyle.ZigZag, 2000, 30));
        Try("op 2", () => Face("2 Face, finish", BarLevel, t15, 0.2, 0, 0, 0, FacingCutStyle.OneWay, 2000, 20));
        Try("op 3", () => Outline("3 Outline, rough", FlangeLevel, t6, -10.5, 0.25, 5.25, 6100, 55, 0.5 * 25.4));
        Try("op 4", () => Bore("4 and 5 Beam hole, rough and finish", t7));
        Try("op 6", () => Outline("6 Outline, finish", FlangeLevel, t7, -10.0, 0, 0, 8000, 45, 0.375 * 25.4));
        Try("op 7a", () => Chamfer("7a Break edge, outline", FlangeLevel, t13, false));
        Try("op 7b", () => Chamfer("7b Break edge, hole", HoleLevel, t13, true));

        OperationsManager.RefreshOperationsManager(true);
        Try("report", Report);
    }

    // The STEP file must be the part the plan was written for.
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
        Near("part width X", pts.Max(p => p.x) - pts.Min(p => p.x), Mm(Flange), tol);
        Near("part width Y", pts.Max(p => p.y) - pts.Min(p => p.y), Mm(Flange), tol);
        Near("plate face at Z", pts.Min(p => p.z), 0, tol);
        Near("part top at Z", pts.Max(p => p.z), Mm(36), tol);
        var holes = edges.OfType<ArcGeometry>().Where(a => System.Math.Abs(a.Data.Radius - Mm(HoleD / 2)) < tol
            && System.Math.Abs(a.Data.CenterPoint.x) < tol && System.Math.Abs(a.Data.CenterPoint.y) < tol).ToArray();
        Check("beam hole on center", holes.Length > 0, holes.Length + " edge(s) of radius 9 mm at X0 Y0");
        LevelsManager.SetLevelVisible(110, false);
    }

    // Plate face up: turn the part's axes 180 degrees about X, origin unchanged.
    void MakePlane()
    {
        plane = new MCView
        {
            ViewName = "SETUP A PLATE UP",
            ViewOrigin = new Point3D(0, 0, 0),
            ViewMatrix = new Matrix3D(new Point3D(1, 0, 0), new Point3D(0, -1, 0), new Point3D(0, 0, -1)),
            WorkOffsetNumber = 0                     // 0 is G54
        };
        Check("plane", plane.Commit(), plane.ViewName);
        var saved = SearchManager.GetViews().FirstOrDefault(v => v.ViewName == "SETUP A PLATE UP");
        if (saved == null) throw new Exception("plane not found after it was created");
        plane = saved;
        Check("plane Z points out of the plate face", plane.ViewMatrix.Row3.z < -0.999, F(plane.ViewMatrix.Row3.z));
        ViewManager.WorkCoordinateSystem = plane;
        ViewManager.CPlane = plane;
        ViewManager.TPlane = plane;
    }

    void MakeStock()
    {
        double b = Mm(Bar / 2);
        // World axes: 2 mm outside the plate face (z -2) to 38 mm the other way.
        Check("stock", MillStock.SetToTwoPoints(new Point3D(-b, -b, Mm(-FaceStock)), new Point3D(b, b, Mm(BarLength - FaceStock))), "set");
        var d = MillStock.GetStockData();
        LogStock("two points", d);
        // Tie the stock to the setup plane: its top center is 2 mm above the finished plate face.
        d.StockPlaneID = plane.ViewID;
        d.StockPlaneName = plane.ViewName;
        d.StockOriginLocation = StockOriginPosition.Top_Center;
        d.StockOrigin = new Point3D(0, 0, Mm(FaceStock));
        d.StockSize = new Point3D(Mm(Bar), Mm(Bar), Mm(BarLength));
        d.DisplayStock = true;
        Check("stock on the setup plane", MillStock.SetStockData(d), "set");
        d = MillStock.GetStockData();
        LogStock("read back", d);
        Check("stock plane", d.StockPlaneName == plane.ViewName, d.StockPlaneName);
    }

    void LogStock(string what, MillStockData d)
    {
        Log("      stock, " + what + ": size " + P(d.StockSize) + ", origin " + P(d.StockOrigin) + ", at " + d.StockOriginLocation
            + ", plane " + d.StockPlaneName + " (" + d.StockPlaneID + "), shape " + d.StockShape + ", shown " + d.DisplayStock);
    }

    // Tools come from a copy of the shop's library, so the shared file is never opened by this script.
    List<Tl.TlAssembly> library;
    readonly Dictionary<int, double> stickout = new Dictionary<int, double>();   // mm, by tool number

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

    Tool ShopTool(int number, double dia, double wantStickout, string wantHolder)
    {
        var found = library.Where(x => x.ToolNumber == number).ToList();
        Check("T" + number + " in the library", found.Count == 1, found.Count + " found");
        if (found.Count == 0) throw new Exception("no T" + number + " in the library");
        bool canceled = false;
        int group = GroupManager.GetActiveMachineGroup().ID;
        if (!Tl.TlServices.GetIToolSystem().AddToMachineGroup(found[0], group, ref canceled, false, true, false, true, false))
            throw new Exception("T" + number + " was not added to the job");
        var inJob = Tl.TlServices.GetIToolSystem().GetAssemblies().Where(x => x.ToolNumber == number).ToList();
        Check("T" + number + " in the job", inJob.Count == 1, inJob.Count + " found");
        var a = inJob[0];
        stickout[number] = a.GetToolProjection(true);
        Check("T" + number + " stick-out", System.Math.Abs(stickout[number] - wantStickout * 25.4) < 0.01, F(stickout[number]) + " mm, library " + F(wantStickout) + " in");
        Check("T" + number + " holder", a.HasMainHolder() && a.MainHolder.Name == wantHolder, a.HasMainHolder() ? a.MainHolder.Name : "none");
        var tool = SearchManager.GetTools().FirstOrDefault(x => x.Slot == a.Slot);
        if (tool == null) throw new Exception("T" + number + " slot " + a.Slot + " not found");
        double got = tool.IsMetric ? tool.Diameter / 25.4 : tool.Diameter;
        Check("T" + number + " diameter", System.Math.Abs(got - dia) < 0.0005, tool.Name + ", " + F(got) + " in");
        return tool;
    }

    // Vise blocks, in the setup's own axes (mm): X along the jaws, Y across them, Z0 at the finished plate face.
    void MakeVise()
    {
        LevelsManager.SetLevelName(ViseLevel, "VISES, ASSUMED SIZES (6 in, Kurt DX6 class)");
        double b = Bar / 2, w = JawWidth / 2, under = FaceStock - BarLength, bed = under - ParallelHeight;
        Block("fixed jaw", -w, w, b, b + FixedJaw, bed, JawTop);
        Block("moving jaw", -w, w, -b - MovingJaw, -b, bed, JawTop);
        Block("bed", -w, w, -BedLength / 2, BedLength / 2, bed - BedHeight, bed);
        Block("parallel, fixed side", -w, w, b - ParallelThick, b, bed, under);
        Block("parallel, moving side", -w, w, -b, -b + ParallelThick, bed, under);
        // The second vise, to the right, same height, jaws open around nothing.
        double x0 = w + SecondViseGap, x1 = x0 + JawWidth;
        Block("second, fixed jaw", x0, x1, b, b + FixedJaw, bed, JawTop);
        Block("second, moving jaw", x0, x1, -b - MovingJaw, -b, bed, JawTop);
        Block("second, bed", x0, x1, -BedLength / 2, BedLength / 2, bed - BedHeight, bed);
        LevelsManager.SetLevelVisible(ViseLevel, true);
        LevelsManager.SetMainLevel(BarLevel);
        ViewManager.CPlane = plane;
    }

    int measureLevel = 130;

    void Block(string name, double x0, double x1, double y0, double y1, double z0, double z1)
    {
        // Setup axes to world: Y and Z change sign.
        var lo = new Point3D(Mm(x0), Mm(-y1), Mm(-z1));
        var hi = new Point3D(Mm(x1), Mm(-y0), Mm(-z0));
        int alone = ++measureLevel;             // the box call measures the whole level, so each block starts on its own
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

        // Measure the block that was really made, in world axes.
        ViewManager.CPlane = SearchManager.GetSystemView(SystemPlaneType.Top);
        Point3D gl, gh;
        var extra = GeometryCreationManager.RectangularBoundingBox(new BoundingBoxCommonParams { CreateCenterPoint = true },
            new BoundingBoxRectangularParams(), new Geometry[] { made[0] }, out gl, out gh);
        if (extra != null) foreach (var x in extra) x.Delete();
        made[0].Retrieve(); made[0].Selected = false; made[0].Level = ViseLevel; made[0].Commit(); made[0].Retrieve();
        var still = SearchManager.GetSolidGeometry().Where(s => s.Selected).ToArray();
        foreach (var s in still) { s.Selected = false; s.Commit(); }
        if (still.Length > 0) Log("      cleared " + still.Length + " selected solid(s)");
        LevelsManager.SetLevelVisible(ViseLevel, false);   // hidden while the next block is measured
        double off = new[] { gl.x - lo.x, gl.y - lo.y, gl.z - lo.z, gh.x - hi.x, gh.y - hi.y, gh.z - hi.z }.Max(v => System.Math.Abs(v));
        Check("vise " + name, off < Mm(0.01) && made[0].Level == ViseLevel, "world " + P(gl) + " to " + P(gh) + ", off by " + F(off / k) + " mm, level " + made[0].Level);
    }

    Geometry[] OnLevel(int level, string name, Func<Geometry[]> make)
    {
        LevelsManager.SetMainLevel(level);
        LevelsManager.SetLevelName(level, name);
        ViewManager.CPlane = plane;
        ViewManager.ConstructionDepth = 0;
        Geometry[] g = make();
        if (g == null || g.Length == 0) throw new Exception("no geometry for " + name);
        return g;
    }

    // CreateRectangleWithFillets leaves the sharp corners in (5 chains), so draw the 4 lines and 4 arcs.
    Geometry[] RoundedSquare(double h, double r)
    {
        double i = h - r, m = i + r * System.Math.Sqrt(0.5);
        var g = new List<Geometry>
        {
            new LineGeometry(new Point3D(-i, h, 0), new Point3D(i, h, 0)),
            new ArcGeometry(new Point3D(i, h, 0), new Point3D(m, m, 0), new Point3D(h, i, 0)),
            new LineGeometry(new Point3D(h, i, 0), new Point3D(h, -i, 0)),
            new ArcGeometry(new Point3D(h, -i, 0), new Point3D(m, -m, 0), new Point3D(i, -h, 0)),
            new LineGeometry(new Point3D(i, -h, 0), new Point3D(-i, -h, 0)),
            new ArcGeometry(new Point3D(-i, -h, 0), new Point3D(-m, -m, 0), new Point3D(-h, -i, 0)),
            new LineGeometry(new Point3D(-h, -i, 0), new Point3D(-h, i, 0)),
            new ArcGeometry(new Point3D(-h, i, 0), new Point3D(-m, m, 0), new Point3D(-i, h, 0))
        };
        foreach (var e in g) if (!e.Commit()) throw new Exception("outline not created");
        return g.ToArray();
    }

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
        l.ClearanceOn = true; l.ClearanceIncremental = false; l.Clearance = Mm(25);
        l.RetractOn = true; l.RetractIncremental = false; l.Retract = Mm(12);
        l.FeedPlaneIncremental = false; l.FeedPlane = Mm(4);
        l.TopStockIncremental = false; l.TopStock = Mm(top);
        l.DepthIncremental = false; l.Depth = Mm(depth);
    }

    OperationExtentsData Finish(Operation op)
    {
        if (!op.Commit()) throw new Exception("operation was not created");
        if (!op.Regenerate()) throw new Exception("toolpath did not calculate");
        var e = OperationsManager.GetOperationExtents(op.GetOperationID());
        if (e == null || !e.IsDataValid) throw new Exception("no toolpath extents");
        return e;
    }

    void Extents(string name, OperationExtentsData e, double wantLowestZ)
    {
        Log("      " + name + " tool center, plane axes, mm: " + P(e.TPlaneMin) + " to " + P(e.TPlaneMax));
        Near(name + " lowest Z", e.TPlaneMin.z, Mm(wantLowestZ), Mm(0.02));
    }

    void Face(string name, int level, Tool tool, double top, double depth, double leave, double maxStep, FacingCutStyle style, int rpm, double ipm)
    {
        var op = new FacingOperation();
        Common(op, name, tool, top, depth, rpm, ipm);
        op.CutParams.CutStyle = style;
        op.CutParams.MaxStepover = Mm(30);
        op.CutParams.ClimbCut = true;
        // Finishing passes all run the same way, so the face stays flat. Mastercam's default turns the last one around.
        if (style == FacingCutStyle.OneWay) op.CutParams.ReverseDirectionOnLastPass = false;
        op.CutParams.AutoAngle = false;
        op.CutParams.RoughingAngle = 0;
        // Mastercam measures this to the cutter's far edge. The whole body must clear the bar by 2 mm.
        double body = Mm(FaceMillBody * 25.4 / 2), reach = Mm(tool.Diameter * 25.4 / 2);
        op.CutParams.AlongOverlap = body + reach + Mm(2);
        op.CutParams.ApproachDistance = Mm(5);
        op.CutParams.ExitDistance = Mm(5);
        op.CutParams.LeaveStock.OnFloors = Mm(leave);
        op.CutParams.LeaveStock.OnWalls = 0;
        op.DepthCuts.Enabled = maxStep > 0;
        if (maxStep > 0) op.DepthCuts.MaxRoughStep = Mm(maxStep);
        op.SetChainArray(Chains(level, ChainDirectionType.Clockwise));
        var e = Finish(op);
        Extents(name, e, depth + leave);
        Check(name + " covers the bar in Y", e.TPlaneMax.y + reach >= Mm(Bar / 2) && e.TPlaneMin.y - reach <= -Mm(Bar / 2), "cutter edge to edge");
        Check(name + " starts and ends off the bar", e.TPlaneMax.x - body >= Mm(Bar / 2) && e.TPlaneMin.x + body <= -Mm(Bar / 2), "whole cutter body, in X");
    }

    void Outline(string name, int level, Tool tool, double depth, double leave, double step, int rpm, double ipm, double toolDiaMm)
    {
        ContourOperation op = null;
        OperationExtentsData e = null;
        // Climb outside a boss is clockwise with the tool on the left. If the chain comes out the
        // other way the tool lands inside the part: delete that try and turn the chain around.
        foreach (var dir in new[] { ChainDirectionType.Clockwise, ChainDirectionType.CounterClockwise })
        {
            op = new ContourOperation();
            Common(op, name, tool, 0, depth, rpm, ipm);
            op.CutParams.ContourSubtype = ContourSubtypeType.Basic;
            op.CutParams.LeaveStock.OnWalls = Mm(leave);
            op.CutParams.LeaveStock.OnFloors = 0;
            op.CutterComp.Type = CutterCompType.CutterCompComputer;
            op.CutterComp.Direction = CutterCompDir.CutterCompLeft;
            op.CutterComp.RollCorners = CutterCompRoll.CutterCompRollSharp;
            op.DepthCuts.Enabled = step > 0;
            if (step > 0) op.DepthCuts.MaxRoughStep = Mm(step);
            op.MultiPass.Enabled = false;
            Leads(op, 6, 4);
            op.SetChainArray(Chains(level, dir));
            e = Finish(op);
            if (e.TPlaneMax.x > Mm(Flange / 2)) { Log("      " + name + " chain direction " + dir); break; }
            op.Delete(); op = null;
        }
        if (op == null) throw new Exception("the tool stays inside the part in both chain directions");
        Extents(name, e, depth);
        // Without the lead in and out, the tool's center runs this far from the middle.
        double run = Flange / 2 + leave + toolDiaMm / 2;
        Near(name + " tool path on the side without the lead", System.Math.Min(e.TPlaneMax.y, System.Math.Min(-e.TPlaneMin.y,
            System.Math.Min(e.TPlaneMax.x, -e.TPlaneMin.x))), Mm(run), Mm(0.05));
        double far = System.Math.Max(System.Math.Max(e.TPlaneMax.y, -e.TPlaneMin.y), System.Math.Max(e.TPlaneMax.x, -e.TPlaneMin.x));
        Check(name + " plunges off the bar", far - Mm(toolDiaMm / 2) > Mm(Bar / 2), "cutter edge " + F(far / k - toolDiaMm / 2) + " mm out, bar at " + F(Bar / 2));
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

    void Bore(string name, Tool tool)
    {
        var op = new HelixBoreOperation();
        Common(op, name, tool, 0, -5.0, 8000, 25);
        op.CutParams.CircleDiameter = Mm(HoleD);
        op.CutParams.StartAtCenter = true;
        op.CutParams.PerpendicularEntry = false;
        op.CutParams.EntryExitArcSweepAngle = 90;
        op.CutParams.LeaveStock.OnWalls = 0;
        op.CutParams.LeaveStock.OnFloors = 0;
        op.CutterComp.Type = CutterCompType.CutterCompComputer;
        op.RoughFinish.OutputArcMoves = true;
        op.RoughFinish.RoughPitch = Mm(1.0);
        op.RoughFinish.RoughNumberPasses = 1;
        op.RoughFinish.RoughFeedrateFinalDepth = Ipm(25);
        op.RoughFinish.Finish.Enabled = true;
        op.RoughFinish.Finish.FinishMethod = HelixBoreFinishMethod.Circle;
        op.RoughFinish.Finish.FinishStepover = Mm(0.25);
        op.RoughFinish.Finish.SpindleSpeed = 8000;
        op.RoughFinish.Finish.Feedrate = Ipm(20);
        op.DrillPoints = new ArrayList { new DrillPoint(new Point3D(0, 0, 0)) };
        var e = Finish(op);
        Extents(name, e, -5.0);
        double r = (HoleD - 0.375 * 25.4) / 2;
        Near(name + " tool path radius", e.TPlaneMax.x, Mm(r), Mm(0.05));
        Near(name + " centered in Y", e.TPlaneMax.y + e.TPlaneMin.y, 0, Mm(0.05));
    }

    void Chamfer(string name, int level, Tool tool, bool inside)
    {
        ContourOperation op = null;
        OperationExtentsData e = null;
        double edge = inside ? HoleD / 2 : Flange / 2;
        foreach (var dir in new[] { ChainDirectionType.Clockwise, ChainDirectionType.CounterClockwise })
        {
            op = new ContourOperation();
            Common(op, name, tool, 0, 0, 10000, 20);
            op.CutParams.ContourSubtype = ContourSubtypeType.Chamfer2D;
            op.CutParams.LeaveStock.OnWalls = 0;
            op.CutParams.LeaveStock.OnFloors = 0;
            op.Chamfer.Width = Mm(0.3);
            op.Chamfer.ToolTipOffset = Mm(1.0);
            op.CutterComp.Type = CutterCompType.CutterCompComputer;
            op.CutterComp.Direction = CutterCompDir.CutterCompLeft;
            op.DepthCuts.Enabled = false;
            op.MultiPass.Enabled = false;
            if (inside) Leads(op, 1, 1); else Leads(op, 4, 3);
            op.SetChainArray(Chains(level, dir));
            e = Finish(op);
            bool isInside = e.TPlaneMax.x < Mm(edge);
            if (isInside == inside) { Log("      " + name + " chain direction " + dir); break; }
            op.Delete(); op = null;
        }
        if (op == null) throw new Exception("the tool is on the wrong side in both chain directions");
        Log("      " + name + " tool center, plane axes, mm: " + P(e.TPlaneMin) + " to " + P(e.TPlaneMax));
        Check(name + " stays shallow", e.TPlaneMin.z > Mm(-2.5) && e.TPlaneMin.z < 0, "lowest Z " + F(e.TPlaneMin.z / k) + " mm. The real tool's tip must be checked");
    }

    Chain[] Chains(int level, ChainDirectionType dir)
    {
        SelectionManager.UnselectAllGeometry();
        var chains = ChainManager.ChainAll(true, false, null, dir, level);
        if (chains == null || chains.Length != 1) throw new Exception("expected 1 chain, got " + (chains == null ? 0 : chains.Length));
        if (!chains[0].IsClosed) throw new Exception("chain is open");
        return chains;
    }

    string P(Point3D p) { return "(" + F(p.x / k) + ", " + F(p.y / k) + ", " + F(p.z / k) + ")"; }

    void Report()
    {
        Operation[] ops = SearchManager.GetOperations();
        Check("operations", ops != null && ops.Length == 7, (ops == null ? 0 : ops.Length) + " of 7 (hole rough and finish are one)");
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
        Check("tools in the job", Tl.TlServices.GetIToolSystem().GetAssemblies().Count == 4, Tl.TlServices.GetIToolSystem().GetAssemblies().Count + " of 4");
        foreach (var op in ops) Try("clearance, " + op.Name, () => Clearance(op));

        GraphicsManager.ToolpathDisplayOn = true;
        foreach (var view in new[] { "plan", "iso" })
        {
            Try("view " + view, () => { ViewManager.GraphicsView = view == "plan" ? plane : SearchManager.GetSystemView(SystemPlaneType.IsoReverse); });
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
        foreach (var side in new[] { SystemPlaneType.Front, SystemPlaneType.IsoReverse })
            Try("picture of stock " + side, () =>
            {
                ViewManager.GraphicsView = SearchManager.GetSystemView(side);
                GraphicsManager.FitScreen();
                GraphicsManager.Repaint(true);
                FileManager.SaveGraphicScreenToBitmap(System.IO.Path.Combine(outDir, "stock-" + side + ".bmp"), true, true, true);
            });
        // Leave the screen looking down on the plate face, so Verify opens on the side being cut.
        Try("final view", () =>
        {
            double a = System.Math.Sqrt(0.5), b = System.Math.Sqrt(1 / 6.0), c = System.Math.Sqrt(1 / 3.0);
            var v = new MCView { ViewName = "SETUP A 3D VIEW", ViewOrigin = new Point3D(0, 0, 0),
                ViewMatrix = new Matrix3D(new Point3D(a, -a, 0), new Point3D(-b, -b, -2 * b), new Point3D(c, c, -c)) };
            if (!v.Commit()) throw new Exception("view not created");
            ViewManager.GraphicsView = SearchManager.GetViews().First(x => x.ViewName == "SETUP A 3D VIEW");
            GraphicsManager.FitScreen();
            GraphicsManager.Repaint(true);
            FileManager.SaveGraphicScreenToBitmap(System.IO.Path.Combine(outDir, "final.bmp"), true, true, true);
        });
        SelectionManager.UnselectAllGeometry();
        foreach (var o in ops) Check("toolpath up to date, " + o.Name, !o.Dirty, o.Dirty ? "needs regenerating" : "yes");
    }

    // The holder's nose is one stick-out above the tool tip. If it never comes down to the raw bar's top,
    // it cannot touch the bar, the part or the vise, which are all below that.
    void Clearance(Operation op)
    {
        double low = OperationsManager.GetOperationExtents(op.GetOperationID()).TPlaneMin.z / k;
        double nose = low + stickout[op.OperationTool.Number];
        Check("holder above the raw bar, " + op.Name, nose - FaceStock > 5, "nose no lower than Z" + F(nose) + ", bar top Z" + F(FaceStock));
        Check("cutter above the jaws, " + op.Name, low - JawTop > 5, "lowest Z" + F(low) + ", jaw tops Z" + F(JawTop) + " (assumed vise)");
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
            s.AppendLine(name + " = " + Convert.ToString(v, CultureInfo.InvariantCulture));
        else if (!(v is IEnumerable) && t.Namespace != null && t.Namespace.StartsWith("Mastercam"))
            Dump(s, v, name + ".", depth + 1);
    }
}
