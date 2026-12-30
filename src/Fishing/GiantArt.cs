using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// The giants: about 230 wide, (0, 0) in the middle, looking to the right, the rope is at Mouth.
public static class GiantArt
{
    public static readonly Point Mouth = new Point(92, 8);
    static readonly Brush Ink = Palette.Brush("#7B4030"), Eye = Palette.Brush("#43201A"), White = Palette.Brush("#FFFFFF"), Pink = Palette.Brush("#99FF9696"), Red = Palette.Brush("#D8616A");
    static readonly Pen Edge = Palette.Pen(Ink, 3.4), Fine = Palette.Pen(Ink, 2.4), Lid = Palette.Pen(Eye, 3.6);

    static readonly Geometry
        Whale = Palette.Shape("M-96,-4 C-74,-20 -48,-60 10,-62 C64,-63 100,-38 101,2 C102,32 78,52 28,54 C-24,55 -64,30 -96,-4Z"),
        WhaleBelly = Palette.Shape("M104,4 C84,22 40,26 4,24 C-26,22 -50,24 -70,22 L-40,70 L110,70Z"),
        Grooves = Palette.Shape("M86,22 C82,34 72,42 62,46 M66,27 C62,38 54,46 44,50 M46,29 C42,40 34,48 24,51 M26,29 C22,40 16,47 6,51"),
        Fluke = Palette.Shape("M-84,-4 C-100,-10 -108,-34 -130,-42 C-137,-30 -132,-18 -122,-9 C-134,-6 -142,6 -139,20 C-120,20 -102,14 -84,8Z"),
        WhaleFin = Palette.Shape("M22,26 C18,48 2,68 -20,70 C-26,54 -16,36 0,26Z"),
        Chart = Palette.Shape("M-42,-14 L-26,-28 L-14,-20 L8,-42 M-4,-43 L9,-43 L9,-30"),
        Shark = Palette.Shape("M-94,0 C-62,-24 -22,-46 26,-46 C68,-46 98,-28 107,-8 C102,4 94,9 88,14 C62,38 10,40 -30,28 C-60,20 -80,8 -94,0Z"),
        SharkBelly = Palette.Shape("M110,-4 C80,6 40,12 0,12 C-34,12 -62,8 -94,2 L-40,60 L100,60Z"),
        Dorsal = Palette.Shape("M-12,-40 C-6,-66 12,-82 32,-86 C28,-66 34,-52 44,-42Z"),
        SharkTail = Palette.Shape("M-82,-4 C-98,-18 -110,-46 -132,-54 C-134,-32 -122,-14 -112,-1 C-122,10 -128,24 -124,38 C-106,30 -92,16 -82,5Z"),
        SharkFin = Palette.Shape("M20,20 C16,42 0,60 -24,64 C-24,46 -14,30 0,20Z"),
        Jaw = Palette.Shape("M99,5 C86,15 66,17 48,11 C54,27 74,31 88,20Z"), Teeth = Palette.Shape("M50,11 L56,19 L62,13 L68,21 L74,14 L80,21 L86,11 L92,14 L98,5 C86,15 66,17 50,11Z"),
        Gills = Palette.Shape("M24,-18 C19,-8 19,2 23,10 M12,-17 C7,-7 7,2 11,10 M0,-15 C-5,-6 -5,2 -1,9"),
        Octopus = Palette.Shape("M-40,26 C-34,8 -58,-6 -56,-34 C-54,-64 -26,-80 6,-80 C40,-80 66,-62 66,-32 C66,-6 46,8 52,26 C30,38 -20,38 -40,26Z"),
        Phone = Palette.Shape("M-90,-50 L-70,-55 C-68,-55.500 -67,-55 -66.500,-53 L-59,-22 C-58.500,-20 -59,-19 -61,-18.500 L-81,-13.500 C-83,-13 -84,-13.500 -84.500,-15.500 L-92,-46.500 C-92.500,-48.500 -92,-49.500 -90,-50Z"), Screen = Palette.Shape("M-87,-46 L-70,-50 L-63.500,-24 L-80.500,-20Z"),
        Mug = Palette.Shape("M66,44 L90,44 L88,66 C88,70 68,70 68,66Z M90,49 C100,48 100,60 89,60");
    // back ones first; the last one holds the rope
    static readonly Geometry[] Arms = new[] { "M-34,18 C-62,34 -86,14 -76,-16", "M36,22 C44,46 66,60 78,54", "M-22,28 C-26,56 -58,58 -66,40", "M6,30 C8,60 -20,66 -30,54", "M44,18 C62,34 84,26 92,6" }.Select(a => Palette.Shape(a)).ToArray();

    // strain: 0 calm to 1 fighting; t moves the fins
    public static void Draw(DrawingContext dc, string shape, double t = 0, double strain = 0)
    {
        double wag = 7 * Math.Sin(t * (3 + 9 * strain));
        if (shape == "whale")
        {
            Turned(dc, wag, -88, 0, () => dc.DrawGeometry(Palette.Brush("#5F93BF"), Edge, Fluke));
            Body(dc, Whale, "#6FA6D2", () => { dc.DrawGeometry(Palette.Brush("#EAF4FA"), null, WhaleBelly); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#B9D2E2"), 2.4), Grooves); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#CFE6F5"), 4), Chart); });
            Turned(dc, wag * .8, 12, 30, () => dc.DrawGeometry(Palette.Brush("#5F93BF"), Edge, WhaleFin));
            Look(dc, new Point(62, -8), strain, false); dc.DrawEllipse(Pink, null, new Point(50, 7), 8, 5);
            dc.DrawGeometry(null, Fine, Palette.Shape("M100,4 C92,11 82,12 74,8"));
        }
        else if (shape == "shark")
        {
            Turned(dc, wag, -86, 0, () => dc.DrawGeometry(Palette.Brush("#73879E"), Edge, SharkTail));
            dc.DrawGeometry(Palette.Brush("#73879E"), Edge, Dorsal);
            Body(dc, Shark, "#869CB4", () => { dc.DrawGeometry(Palette.Brush("#F2F5F8"), null, SharkBelly); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#64788F"), 2.6), Gills); });
            Turned(dc, wag * .8, 10, 24, () => dc.DrawGeometry(Palette.Brush("#73879E"), Edge, SharkFin));
            dc.DrawGeometry(Red, Fine, Jaw); dc.DrawGeometry(White, Palette.Pen(Ink, 1.4), Teeth);
            Look(dc, new Point(66, -14), strain, true); dc.DrawEllipse(Pink, null, new Point(46, 1), 8, 5);
        }
        else
        {
            Brush skin = Palette.Brush("#EE8E9E"), dark = Palette.Brush("#DD7488");
            for (int i = 0; i < Arms.Length; i++)
            {
                int k = i; Turned(dc, i == Arms.Length - 1 ? 0 : wag * (i % 2 == 0 ? .5 : -.6), 0, 20, () =>
                {
                    dc.DrawGeometry(null, Palette.Pen(Ink, 21), Arms[k]); dc.DrawGeometry(null, Palette.Pen(k < 2 ? dark : skin, 14.5), Arms[k]);
                    if (k == 0) { dc.DrawGeometry(Palette.Brush("#4A4F6B"), Fine, Phone); dc.DrawGeometry(Palette.Brush("#BFE3FF"), null, Screen); }
                    if (k == 1) { dc.DrawGeometry(Palette.Brush("#FFF3D6"), Fine, Mug); }
                });
            }
            Body(dc, Octopus, "#EE8E9E", () => { dc.DrawEllipse(Palette.Brush("#F7B4BF"), null, new Point(-22, -58), 15, 8); foreach (var p in new[] { new Point(40, -58), new Point(50, -46), new Point(30, -66) }) dc.DrawEllipse(dark, null, p, 4, 3); });
            Look(dc, new Point(-6, -20), strain, false); Look(dc, new Point(32, -20), strain, false);
            dc.DrawEllipse(Pink, null, new Point(-22, -4), 8, 5); dc.DrawEllipse(Pink, null, new Point(48, -4), 8, 5);
            dc.DrawEllipse(Red, Fine, new Point(13, -2), 5, 4 + 3 * strain);
        }
    }

    static void Turned(DrawingContext dc, double angle, double x, double y, Action draw) { dc.PushTransform(new RotateTransform(angle, x, y)); draw(); dc.Pop(); }
    static void Body(DrawingContext dc, Geometry shape, string color, Action marks)
    {
        dc.DrawGeometry(null, Palette.Pen(Ink, 6.8), shape); dc.DrawGeometry(Palette.Brush(color), null, shape);
        dc.PushClip(shape); marks(); dc.Pop();
    }
    static void Look(DrawingContext dc, Point p, double strain, bool angry)
    {
        if (strain > .7) { dc.DrawLine(Lid, p + new Vector(-7, -6), p + new Vector(5, 0)); dc.DrawLine(Lid, p + new Vector(5, 0), p + new Vector(-7, 6)); }
        else { dc.DrawEllipse(Eye, null, p, 7.5, 8.5); dc.DrawEllipse(White, null, p + new Vector(-2.4, -3.2), 2.8, 2.8); dc.DrawEllipse(White, null, p + new Vector(2.8, 3), 1.4, 1.4); }
        if (angry) dc.DrawLine(Lid, p + new Vector(-12, -17), p + new Vector(8, -9));
    }
}
