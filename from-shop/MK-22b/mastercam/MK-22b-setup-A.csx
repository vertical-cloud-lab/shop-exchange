// MK-22b collimator adapter, setup A (plate side up), Haas DM-1. The plan is in MK-22b-setup-A.md.
// Build and run it with tools/mastercam (see the mastercam skill). DO NOT CUT.
// Spots on the finished part (x,y=heights, mm): plate face, beam hole floor, and the step left outside the outline.
// Heights are in the part's own axes, as the STL is saved: 0 is the finished plate face, 38.47 the sawn bottom.
// PART-CHECK: 30,30=0/38.47 -41,0=0/38.47 0,0=5/38.47 8.5,0=5/38.47 9.6,0=0/38.47 43.5,0=10.59/38.47
public class Part : MillSetup
{
    const double Flange = 84, CornerR = 4, Hole = 18;
    const int FlangeLevel = 101, HoleLevel = 103;

    public Part()
    {
        Part = "MK-22b"; Setup = "A plate up"; WantOperations = 6;
        Flip = true; ZeroX = 0; ZeroY = 0; FaceZ = 0;                       // the plate face is at the part's Z0, facing -Z
        PartX = Flange; PartY = Flange; PartHeight = 36;
        BarX = 3.5 * In; BarY = 3.5 * In; BarZ = 1.5625 * In; BarMin = 38.5;
        FaceStock = 0.048 * In;                                             // one pass (Michael: no thin finishing pass)
        ParallelHeight = 0.875 * In;                                        // grips 0.86 in
    }

    protected override void Cut()
    {
        OutlineEdges(FlangeLevel, "flange outline", Flange / 2, Flange / 2, CornerR);
        var hole = HoleEdge(HoleLevel, "beam hole", 0, 0, Hole);

        // number, diameter, stick-out (in) and holder, as in the shop's DM-1 library
        var t15 = ShopTool(15, 2.0, 1.574594, "BSMC075138");
        var t6 = ShopTool(6, 0.5, 1.5, "Hydraulic Chuck");
        var t7 = ShopTool(7, 0.375, 1.3, "Hydraulic Chuck_Small");
        var t13 = ShopTool(13, 0.25, 1.2, "BTG050300");

        // top, depth, left for later, depth per pass (0: all in one)
        Face("1 Face", t15, 0, Top, 0, 0, FacingCutStyle.OneWay, 2000, 30);
        // depth, left on the wall, depth per pass
        Outline("2 Outline, rough", FlangeLevel, Flange / 2, Flange / 2, t6, -0.465 * In, 0.010 * In, 0.210 * In, 6100, 55);
        // depth, drop per turn, left for the finish pass
        Bore("3 and 4 Beam hole, rough and finish", hole, 0, 0, Hole, t7, -0.245 * In, 0.040 * In, 0.010 * In, 8000, 25, 8000, 20);
        Outline("5 Outline, finish", FlangeLevel, Flange / 2, Flange / 2, t7, -0.445 * In, 0, 0, 8000, 45);
        Chamfer("6a Break edge, outline", FlangeLevel, Flange / 2, t13, false, 0.3, 1.0, 10000, 20);
        Chamfer("6b Break edge, hole", HoleLevel, Hole / 2, t13, true, 0.3, 1.0, 10000, 20);
    }
}
