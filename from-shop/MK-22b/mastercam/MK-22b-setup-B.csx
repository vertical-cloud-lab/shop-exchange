// MK-22b collimator adapter, setup B (sleeve up), Haas DM-1. The plan is in MK-22b-setup-B.md.
// Build and run it with tools/mastercam (see the mastercam skill). DO NOT CUT.
// Only 6 mm of flange is in the jaws, so the roughing is narrow (0.050 in). The bore stops at 25.0 until the collimator is measured.
// Spots on the finished part (x,y=heights, mm): sleeve wall, bore floor, beam hole, flange, and outside it.
// PART-CHECK: 15,0=0/36 0,15=0/36 -15,0=0/36 12,12=0/36 16.8,0=0/36 10,0=0/3.2 0,0=none 25,25=0/8 -38,38=0/8 38,-20=0/8 18.8,0=0/8 43,0=none
public class Part : MillSetup
{
    const double Flange = 84, CornerR = 4, Hole = 18, HoleDeep = 5, Shoulder = 0.417 * In;     // as setup A leaves them; Shoulder is its deepest outline cut
    const double Bar = 3.5 * In, Sleeve = 34.96, FlangeTop = 8, RoughBore = 25.0, Lip = 3;
    const int SleeveLevel = 101, BoreLevel = 103, SleeveTopLevel = 121;      // fixture.ps1 picks level 120 by its row, so extra levels go after it

    public Part()
    {
        Part = "MK-22b"; Setup = "B sleeve up"; WantOperations = 6;
        Flip = false; ZeroX = 0; ZeroY = 0; FaceZ = 36;
        PartX = Flange; PartY = Flange; PartHeight = 36;
        BarX = Bar; BarY = Bar; GripY = Flange;
        BarZ = (1.5625 - 0.048) * In; BarMin = 38.5 - 0.048 * In;           // what setup A leaves of the bar
        RawTop = BarZ;                                                      // Z0 is the parallels, under the plate face
        FaceStock = BarZ - 36;
        ParallelHeight = 1.5 * In;                                          // grips 0.235 in; the jaw tops are 2 mm under the flange's top
        JawClearance = 1.9;
        StockStl = WriteStock;
    }

    protected override void Cut()
    {
        var sleeve = HoleEdge(SleeveLevel, "sleeve", 0, 0, Sleeve, FlangeTop);
        HoleEdge(122, "bore, in the model", 0, 0, 27.04, Lip);                // only checks where it is; its size is a placeholder
        ArcGeometry bore = null;                                            // Mastercam takes the diameter from the circle picked, so draw the 25.0 one
        OnLevel(BoreLevel, "bore, rough size", () => new Geometry[] { bore = (ArcGeometry)Circle(0, 0, RoughBore) });
        OnLevel(SleeveTopLevel, "sleeve top edge", () => new Geometry[] { Circle(0, 0, Sleeve) });      // the saw cut splits the model's own edge

        var t15 = ShopTool(15, 2.0, 1.574594, "BSMC075138");
        var t6 = ShopTool(6, 0.5, 1.5, "Hydraulic Chuck");
        var t13 = ShopTool(13, 0.25, 1.2, "BTG050300");
        double corner = Bar / 2 * System.Math.Sqrt(2);

        // top, depth, left for later, depth per pass
        Face("1 Face", t15, RawTop, Top, 0, 0.050 * In, FacingCutStyle.OneWay, 2000, 30);      // two equal passes, no thin finishing pass (Michael)
        // boss radius, tool, depth, left on the floor. One full-depth pass, 0.050 in wide
        Dynamic("2 Around the sleeve, Dynamic Mill", Sleeve / 2, t6, FlangeTop, 0.010 * In, 12200, 110);
        // depth, drop per turn, left for a finish pass (none: it waits for the collimator)
        Bore("3 Bore, rough to 25.0", bore, 0, 0, RoughBore, t6, Lip + 0.2, 0.040 * In, 0, 6100, 25, 6100, 25);
        Rings("4 Flange top, finish", SleeveLevel, Sleeve / 2, corner, t6, FlangeTop, 0.010 * In, 0, 0, 0.300 * In, 6100, 40);
        Rings("5 Sleeve, finish", SleeveLevel, Sleeve / 2, corner, t6, FlangeTop, 0, 0, 0, 0, 6100, 30);
        Chamfer("6 Break edge, sleeve top", SleeveTopLevel, Sleeve / 2, t13, false, 0.3, 1.0, 10000, 20);
    }

    // The bar as setup A leaves it, sleeve end up: an 84 mm square with the beam hole below, the raw bar above.
    void WriteStock(string file)
    {
        var angles = new List<double>();
        for (int i = 0; i < 360; i += 3) angles.Add(i * System.Math.PI / 180);
        double h = Flange / 2, c = h - CornerR;
        foreach (var q in new[] { System.Math.Atan2(c, h), System.Math.Atan2(h, c) }) for (int i = 0; i < 4; i++) angles.Add(q + i * System.Math.PI / 2);
        angles.Sort();
        Func<double, double> square = a => 1 / System.Math.Max(System.Math.Abs(System.Math.Cos(a)), System.Math.Abs(System.Math.Sin(a)));
        Func<double, double> flange = a =>
        {
            double u = System.Math.Abs(System.Math.Cos(a)), v = System.Math.Abs(System.Math.Sin(a)), s = h * square(a);
            if (s * System.Math.Min(u, v) <= c + 1e-9) return s;
            double m = c * (u + v);                                         // where the ray meets the corner's arc
            return m + System.Math.Sqrt(m * m - 2 * c * c + CornerR * CornerR);
        };
        Func<double, double> bar = a => Bar / 2 * square(a), hole = a => Hole / 2, zero = a => 0;
        var s2 = new StringBuilder("solid stock\n");
        // each band joins two loops; walking up the outside, over the top and down the hole keeps the faces pointing out
        var bands = new[] { Tuple.Create(hole, 0.0, flange, 0.0), Tuple.Create(flange, 0.0, flange, Shoulder), Tuple.Create(flange, Shoulder, bar, Shoulder),
            Tuple.Create(bar, Shoulder, bar, RawTop), Tuple.Create(bar, RawTop, zero, RawTop), Tuple.Create(zero, HoleDeep, hole, HoleDeep), Tuple.Create(hole, HoleDeep, hole, 0.0) };
        foreach (var b in bands) for (int i = 0; i < angles.Count; i++)
        {
            double a0 = angles[i], a1 = angles[(i + 1) % angles.Count];
            Func<Func<double, double>, double, double, Point3D> at = (f, a, z) => new Point3D(Mm(f(a) * System.Math.Cos(a)), Mm(f(a) * System.Math.Sin(a)), Mm(z));
            Point3D p = at(b.Item1, a0, b.Item2), q = at(b.Item1, a1, b.Item2), r = at(b.Item3, a1, b.Item4), t = at(b.Item3, a0, b.Item4);
            if (b.Item1 != zero) Facet(s2, p, q, r);
            if (b.Item3 != zero) Facet(s2, p, r, t);
        }
        System.IO.File.WriteAllText(file, s2.Append("endsolid stock\n").ToString());
    }

    static void Facet(StringBuilder s, params Point3D[] v)
    {
        double ax = v[1].x - v[0].x, ay = v[1].y - v[0].y, az = v[1].z - v[0].z, bx = v[2].x - v[0].x, by = v[2].y - v[0].y, bz = v[2].z - v[0].z;
        double nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, n = System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
        Func<double, string> g = d => d.ToString("0.########", CultureInfo.InvariantCulture);
        s.Append("facet normal " + g(nx / n) + " " + g(ny / n) + " " + g(nz / n) + "\nouter loop\n");
        foreach (var p in v) s.Append("vertex " + g(p.x) + " " + g(p.y) + " " + g(p.z) + "\n");
        s.Append("endloop\nendfacet\n");
    }
}
