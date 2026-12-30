using System;
using System.Windows;
using System.Windows.Media;

// The costumes that are there to be laughed at. Wardrobe calls these where it draws its own, in the same units.
static class Jokes
{
    static readonly Brush Ink = Palette.Brush("#7B4030"), White = Palette.Brush("#FFFFFF"), Gold = Palette.Brush("#FFD35C"), Cream = Palette.Brush("#FFF3D6"), Black = Palette.Brush("#3A3440"), Red = Palette.Brush("#D8413C"), Shine = Palette.Brush("#C8FFFFFF");
    static readonly Pen Edge = Palette.Pen(Ink, 2.2), Fine = Palette.Pen(Ink, 1.6);

    // on the way to work by scooter, not one ray of sun gets through
    static readonly Brush Rose = Palette.Brush("#F29BB4"), RoseDeep = Palette.Brush("#D96C8D"), Mint = Palette.Brush("#6CC3B5"), Cloth1 = Palette.Brush("#CFE8F2"), Check = Palette.Brush("#8FBFD6");
    static readonly Geometry
        SunHood = Palette.Shape("F0 M0,-46 C24,-47 45,-36 50,-14 C57,10 43,42 0,42 C-43,42 -57,10 -50,-14 C-45,-36 -24,-47 0,-46Z M1,-21 C24,-21 38,-10 38,7 C38,23 22,31 1,31 C-20,31 -36,23 -36,7 C-36,-10 -22,-21 1,-21Z"),
        FaceHole = Palette.Shape("M1,-24 C26,-24 41,-11 41,7 C41,25 24,34 1,34 C-22,34 -39,25 -39,7 C-39,-11 -24,-24 1,-24Z"), FaceMask = Palette.Shape("M-40,7 C-22,1 -9,5 0,3 C9,5 22,1 42,7 L42,34 L-40,34Z"), MaskLines = Palette.Shape("M-40,14 C-20,9 20,9 42,14 M-40,21 C-20,17 20,17 42,21 M-40,28 C-20,25 20,25 42,28 M-24,4 L-22,34 M-12,4 L-11,34 M0,3 L0,34 M12,4 L11,34 M24,4 L22,34"),
        Helmet = Palette.Shape("M-48,-19 C-52,-50 -27,-64 0,-64 C27,-64 52,-50 48,-19 C24,-31 -24,-31 -48,-19Z"), HelmetBand = Palette.Shape("M-9,-70 L9,-70 L11,-24 L-11,-24Z"), Visor = Palette.Shape("M-52,-17 C-32,-34 32,-34 52,-17 C48,-10 39,-12 34,-15 C16,-22 -16,-22 -34,-15 C-39,-12 -48,-10 -52,-17Z"),
        Shades = Palette.Shape("M-33,-12 C-26,-14 -9,-13 -4,-9 C-2,3 -8,11 -17,11 C-27,11 -32,1 -33,-12Z M33,-12 C26,-14 9,-13 4,-9 C2,3 8,11 17,11 C27,11 32,1 33,-12Z M-5,-7 C-2,-10 2,-10 5,-7");

    // the aunt from next door
    static readonly Brush Lilac = Palette.Brush("#B98AD0"), Hair = Palette.Brush("#5E4650"), Curler = Palette.Brush("#FF9EB8"), CurlerDark = Palette.Brush("#E0708F");
    static readonly Geometry Perm = Palette.Shape("M-43,-12 C-52,-26 -44,-42 -34,-44 C-32,-56 -14,-60 0,-57 C14,-60 32,-56 34,-44 C44,-42 52,-26 43,-12 C36,-24 22,-28 0,-28 C-22,-28 -36,-24 -43,-12Z");

    // the boss of the alley
    static readonly Brush Tattoo = Palette.Brush("#4E74B8"), Rib = Palette.Brush("#D9DEE8"), Bleach = Palette.Brush("#FFDE6B"), Root = Palette.Brush("#E8963C");
    static readonly Geometry
        Tank = Palette.Shape("M-34,-40 L-22,-40 C-18,-18 -6,-8 7,-8 C19,-8 27,-18 30,-40 L40,-40 L40,-16 C44,-8 50,-4 60,-4 L60,30 L-60,30 L-60,-4 C-46,-6 -36,-14 -34,-40Z"),
        Quiff = Palette.Shape("M-25,-23 C-37,-36 -36,-56 -20,-62 C-2,-72 30,-72 39,-57 C44,-47 35,-39 25,-43 C27,-36 26,-29 24,-23 C10,-31 -10,-31 -25,-23Z"), QuiffLines = Palette.Shape("M-20,-33 C-23,-48 -8,-58 12,-58 M-8,-35 C-8,-46 4,-52 22,-51 M5,-36 C7,-42 14,-45 25,-43"), Roots = Palette.Shape("M-40,-20 L-32,-38 L-22,-32 L-13,-41 L-4,-34 L6,-42 L14,-35 L27,-41 L30,-20Z"),
        Pixels = Palette.Shape("M-44,-12 L44,-12 L44,-6 L31,-6 L31,3 L27,3 L27,9 L8,9 L8,3 L4,3 L4,-6 L-4,-6 L-4,3 L-8,3 L-8,9 L-27,9 L-27,3 L-31,3 L-31,-6 L-44,-6Z"), PixelShine = Palette.Shape("M-25,-7 h4.5 v4.5 h-4.5Z M-20.5,-2.5 h4.5 v4.5 h-4.5Z M-16,-7 h4.5 v4.5 h-4.5Z M10,-7 h4.5 v4.5 h-4.5Z M14.5,-2.5 h4.5 v4.5 h-4.5Z M19,-7 h4.5 v4.5 h-4.5Z"),
        Chain = Palette.Shape("M-28,-6 C-16,15 18,15 30,-6"), Bone = Palette.Shape("M-9,0 L8,0 M-4,-4 L-4,4 M0,-4.5 L0,4.5 M4,-3.5 L4,3.5 M8,0 L12,-4 M8,0 L12,4");
    static readonly Pen Links = Dashed(Palette.Brush("#D99A2B"), 1.8, 1.2, 2.6), Holes = Dashed(Palette.Brush("#C9CFDA"), 1.5, 1.4, 2);

    // the end of the month
    static readonly Brush Pack = Palette.Brush("#EE5F43"), PackBand = Palette.Brush("#FFD35C"), Noodles = Palette.Brush("#FFD873"), China = Palette.Brush("#FFFDF6"), Jade = Palette.Brush("#4FA08C"), Yolk = Palette.Brush("#FFB52E"), Wood = Palette.Brush("#C98747");
    static readonly Geometry
        Bowl = Palette.Shape("M-47,-22 C-46,-46 -30,-62 -15,-63 L-14,-69 L14,-69 L15,-63 C30,-62 46,-46 47,-22 C24,-32 -24,-32 -47,-22Z"), BowlRim = Palette.Shape("M-45,-27 C-24,-37 24,-37 45,-27"), BowlFoot = Palette.Shape("M-15,-63 C-6,-61 6,-61 15,-63"),
        Strands = Palette.Shape("M-43,-22 c-6,6 3,9 -2,16 c-4,6 4,9 0,16 M-36,-24 c-5,6 3,9 -2,16 c-3,5 3,7 0,12 M-28,-25 c-4,4 3,6 0,11 M43,-22 c6,6 -3,9 2,16 c4,6 -4,9 0,16 c2,4 -2,6 -1,9 M36,-24 c5,6 -3,9 2,16 M-17,-27 c-4,4 3,5 0,9 M-6,-28 c-3,3 3,5 0,9 M6,-28 c3,3 -3,5 0,8 M17,-27 c4,4 -3,6 1,11 M27,-25 c4,4 -3,5 0,9"),
        EggWhite = Palette.Shape("M-14,-2 C-17,-10 -7,-14 0,-11 C8,-15 17,-9 14,-1 C18,6 11,12 4,9 C0,14 -7,12 -8,8 C-15,9 -18,3 -14,-2Z"), Rooster = Palette.Shape("M-9,1 C-13,-3 -13,-9 -9,-11 C-7,-7 -4,-4 0,-4 C2,-9 5,-11 8,-9 L12,-7 L8,-5 C9,2 5,7 -1,7 C-5,7 -8,5 -9,1Z");

    // bread
    static readonly Brush Crust = Palette.Brush("#CF8B48"), Crumb = Palette.Brush("#FFE7BA"), Pores = Palette.Brush("#F2CF95"), Butter = Palette.Brush("#FFE066"), Jam = Palette.Brush("#D8405A");
    static readonly Geometry
        Slice = Palette.Shape("M-60,-40 C-68,-64 -36,-73 0,-73 C36,-73 68,-64 60,-40 C58,-32 56,-28 56,-22 L57,36 C57,46 52,49 44,49 L-44,49 C-52,49 -57,46 -57,36 L-56,-22 C-56,-28 -58,-32 -60,-40Z"), Inside = Palette.Shape("M-53,-42 C-58,-59 -32,-66 0,-66 C32,-66 58,-59 53,-42 C51,-34 49,-29 49,-22 L50,34 C50,40 47,42 42,42 L-42,42 C-47,42 -50,40 -50,34 L-49,-22 C-49,-29 -51,-34 -53,-42Z"),
        JamDrip = Palette.Shape("M4,-66 C24,-67 52,-62 54,-48 C54,-40 47,-40 46,-46 C45,-51 38,-51 37,-45 L36,-34 C35,-28 27,-28 27,-34 L26,-46 C25,-52 17,-52 16,-47 C14,-41 5,-43 5,-50 C5,-56 -1,-64 4,-66Z");

    // the banana
    static readonly Brush Peel = Palette.Brush("#FFDB4D"), PeelIn = Palette.Brush("#FFF6CF"), PeelLine = Palette.Brush("#E3B02C"), Stem = Palette.Brush("#8A6238"), Tear = Palette.Brush("#8FD0F5");
    static readonly Geometry
        BananaHood = Palette.Shape("F0 M3,-68 L17,-69 C17,-61 24,-55 33,-46 C53,-28 58,8 43,28 C32,43 -32,43 -43,28 C-58,8 -52,-28 -30,-46 C-14,-56 3,-59 3,-68Z M1,-21 C24,-21 38,-10 38,7 C38,23 22,30 1,30 C-20,30 -36,23 -36,7 C-36,-10 -22,-21 1,-21Z"), BananaTip = Palette.Shape("M2.5,-65 L2,-74 C6,-77 14,-77 18,-75 L17.5,-65 C13,-63 7,-63 2.5,-65Z"), Ridges = Palette.Shape("M8,-62 C2,-50 -28,-46 -42,-14 M13,-62 C18,-50 36,-40 46,-12 M10,-60 C9,-48 5,-40 4,-29"),
        PeelL = Palette.Shape("M-31,-10 C-41,2 -46,14 -43,27 C-30,24 -18,15 -8,2Z"), PeelR = Palette.Shape("M33,-10 C43,2 48,14 45,27 C32,24 20,15 10,2Z"), PeelM = Palette.Shape("M-15,-4 C-13,12 -6,24 3,31 C11,24 18,12 19,-4Z"), Drop = Palette.Shape("M0,-6 C3,-1 4.5,1 4.5,3.5 C4.5,8 -4.5,8 -4.5,3.5 C-4.5,1 -3,-1 0,-6Z");

    // the curse of the third floor toilet
    static readonly Brush Paper = Palette.Brush("#FBFBF7"), Tube = Palette.Brush("#CBA27A");
    static readonly Pen Wrap = Palette.Pen(Palette.Brush("#B4ACA6"), 1.5);
    static readonly Geometry
        WrapTop = Palette.Shape("M-47,-5 C-50,-24 -40,-35 -20,-37 L20,-37 C40,-35 50,-24 47,-5 C40,-14 26,-19 12,-19 C-10,-20 -32,-17 -47,-5Z"), WrapTopLines = Palette.Shape("M-46,-15 C-28,-29 14,-32 40,-26 M-38,-29 C-14,-36 22,-28 47,-12"), WrapChin = Palette.Shape("M-47,10 C-34,22 -16,24 0,23.5 C18,24 36,22 47,10 C47,24 30,34 0,34 C-30,34 -47,24 -47,10Z"), WrapChinLines = Palette.Shape("M-42,21 C-20,30 18,30 43,19"),
        Streamer = Palette.Shape("M6,-65 C28,-68 44,-58 47,-41 C49,-29 44,-20 49,-7 L62,-11 C57,-23 61,-31 60,-43 C56,-66 32,-76 6,-65Z"), Tears = Palette.Shape("M46.5,-45 L60,-49 M46.5,-24 L59.5,-27"), Turns = Palette.Shape("M-50,-20 C-18,-10 20,-16 50,-26 M-50,-10 C-20,2 22,-2 50,-13 M-50,3 C-20,10 18,9 50,-2 M-50,11 C-14,20 24,18 50,8 M-50,-2 C-30,8 10,20 50,19");

    // mother's lump of gold
    static readonly Brush Lump = Palette.Brush("#FFC73A"), LumpDark = Palette.Brush("#DE9A1E"), Eye = Palette.Brush("#43201A");
    static readonly Geometry
        Swirl = Palette.Shape("M-32,-24 C-44,-27 -43,-42 -30,-43 C-36,-54 -24,-60 -16,-58 C-19,-69 -5,-71 1,-80 C6,-72 19,-69 15,-58 C25,-60 36,-53 30,-43 C43,-42 44,-27 32,-24 C12,-32 -12,-32 -32,-24Z"), SwirlLines = Palette.Shape("M-30,-43 C-14,-37 8,-37 25,-44 M-16,-58 C-7,-53 5,-53 12,-58"), SwirlShine = Palette.Shape("M-33,-35 C-33,-38 -30,-39 -27,-39 M-24,-51 C-23,-53 -21,-54 -18,-53"),
        Rolls = Palette.Shape("M-50,-13 C-20,-3 22,-3 50,-15 M-50,4 C-20,13 22,13 50,2"), RollShine = Palette.Shape("M-24,-2 C-20,.5 -15,2 -10,2.5 M-24,14 C-19,16.5 -14,17.5 -8,18"), Spark = Palette.Shape("M0,-8 C1,-2 2,-1 8,0 C2,1 1,2 0,8 C-1,2 -2,1 -8,0 C-2,-1 -1,-2 0,-8Z");

    static Pen Dashed(Brush b, double width, double on, double off) { var p = new Pen(b, width) { DashStyle = new DashStyle(new[] { on, off }, 0), StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, DashCap = PenLineCap.Round }; p.Freeze(); return p; }
    static void Flower(DrawingContext dc, Point at, double r, Brush petals, Brush middle)
    {
        for (int i = 0; i < 5; i++) dc.DrawEllipse(petals, null, at + new Vector(r * Math.Cos(i * 1.257 - .3), r * Math.Sin(i * 1.257 - .3)), r * .72, r * .72);
        dc.DrawEllipse(middle, null, at, r * .5, r * .5);
    }

    public static Brush Cloth(Outfit o)
    {
        switch (o)
        {
            case Outfit.Sunproof: return Rose; case Outfit.Auntie: return Lilac; case Outfit.Noodle: return Pack; case Outfit.Banana: return Peel; case Outfit.Mummy: return Paper; case Outfit.Nugget: return Lump; default: return null;
        }
    }

    public static void Body(DrawingContext dc, Outfit o)
    {
        if (o == Outfit.Sunproof)
        {
            foreach (var q in new[] { new Point(-24, -12), new Point(-11, 2), new Point(-25, 13), new Point(-5, -17), new Point(24, -8), new Point(28, 11), new Point(-6, 18) }) Flower(dc, q, 3.2, White, Gold);
            dc.DrawLine(Palette.Pen(RoseDeep, 4), new Point(10, -40), new Point(10, 23)); dc.DrawLine(Palette.Pen(White, 1.4), new Point(10, -40), new Point(10, 23)); dc.DrawRoundedRectangle(Gold, Fine, new Rect(7.5, -7, 5, 8), 2, 2);
        }
        if (o == Outfit.Auntie)
        {
            foreach (var q in new[] { new Point(-22, -9), new Point(1, 5), new Point(-22, 15), new Point(25, -5), new Point(23, 15) }) Flower(dc, q, 4.6, Cream, Red);
            foreach (var q in new[] { new Point(-8, -10), new Point(12, -11), new Point(-10, 11), new Point(13, 14), new Point(-34, 4), new Point(35, 6) }) dc.DrawEllipse(Gold, null, q, 2, 2);
        }
        if (o == Outfit.Boss)
        {
            dc.DrawGeometry(White, Fine, Tank);
            dc.PushClip(Tank); for (double x = -45; x < 50; x += 7.5) dc.DrawLine(Palette.Pen(Rib, 1.3), new Point(x, -40), new Point(x, 23)); dc.Pop();
            dc.DrawGeometry(null, Fine, Tank);
        }
        if (o == Outfit.Noodle)
        {
            dc.DrawGeometry(null, Palette.Pen(PackBand, 6), Palette.Shape("M-50,-17 C-28,-24 -14,-8 7,-14 C24,-19 34,-10 50,-17"));
            dc.DrawEllipse(Cream, Fine, new Point(7, 5), 12.5, 11); dc.DrawGeometry(null, Palette.Pen(Yolk, 2), Palette.Shape("M0,2 q2.5,-4 5,0 t5,0 t4,0")); dc.DrawGeometry(Red, Fine, Palette.Shape("M-2,4 L16,4 C15,11 11,13 7,13 C3,13 -1,11 -2,4Z"));
            dc.DrawGeometry(PackBand, Fine, Palette.Shape("M-50,24 L-50,18 L-45,21 L-40,18 L-35,21 L-30,18 L-25,21 L-20,18 L-15,21 L-10,18 L-5,21 L0,18 L5,21 L10,18 L15,21 L20,18 L25,21 L30,18 L35,21 L40,18 L45,21 L50,18 L50,24Z"));
        }
        if (o == Outfit.Banana) { dc.DrawGeometry(null, Palette.Pen(PeelLine, 1.8), Palette.Shape("M-20,-40 C-26,-14 -24,8 -20,24 M7,-40 C9,-14 9,8 7,24 M26,-40 C32,-14 31,8 27,24")); foreach (var q in new[] { new Point(-10, 12), new Point(-6, 16), new Point(20, 8), new Point(-31, 5) }) dc.DrawEllipse(Stem, null, q, 1.7, 1.3); }
        if (o == Outfit.Mummy) dc.DrawGeometry(null, Wrap, Turns);
        if (o == Outfit.Nugget) { dc.DrawGeometry(null, Palette.Pen(LumpDark, 5), Rolls); dc.DrawGeometry(null, Fine, Rolls); dc.DrawGeometry(null, Palette.Pen(Shine, 2.6), RollShine); }
    }

    // Rings around the paw: whichever way the leg points, they lie across it.
    public static void Sleeve(DrawingContext dc, Outfit o, Geometry leg, Point paw)
    {
        if (o != Outfit.Boss && o != Outfit.Mummy) return;
        dc.PushClip(leg);
        if (o == Outfit.Boss) { dc.DrawEllipse(null, Palette.Pen(Tattoo, 2.6), paw, 13, 13); dc.DrawEllipse(null, Dashed(Tattoo, 3, .4, 1.5), paw, 18, 18); dc.DrawEllipse(null, Palette.Pen(Tattoo, 1.8), paw, 23, 23); }
        else foreach (double r in new[] { 14.0, 20, 26, 32 }) dc.DrawEllipse(null, Wrap, paw + new Vector(3, 0), r, r);
        dc.Pop();
    }

    public static void Neck(DrawingContext dc, Outfit o, double sway, double room)
    {
        if (o == Outfit.Auntie) for (int i = 0; i < 9; i++) { double a = Math.PI * (.08 + .105 * i); dc.DrawEllipse(White, Fine, new Point(1 - 29 * Math.Cos(a), -6 + 15 * Math.Sin(a)), 3.7, 3.7); }
        if (o == Outfit.Boss)
        {
            dc.DrawGeometry(null, Palette.Pen(Ink, 8.6), Chain); dc.DrawGeometry(null, Palette.Pen(Gold, 5.4), Chain); dc.DrawGeometry(null, Links, Chain);
            dc.PushTransform(new RotateTransform(sway * .5, 1, 9)); dc.DrawEllipse(Gold, Edge, new Point(1, 18), 9.5, 9); dc.PushTransform(new MatrixTransform(.62, 0, 0, .62, .4, 18)); dc.DrawGeometry(null, Palette.Pen(Ink, 2.6), Bone); dc.DrawEllipse(Ink, null, new Point(-9, 0), 3.6, 3.4); dc.Pop(); dc.Pop();
        }
        if (o == Outfit.Banana)
        {
            // close to the floor the peel has no room to hang
            dc.PushTransform(new ScaleTransform(1, Math.Max(.35, Math.Min(1, (room - 4) / 34))));
            dc.DrawGeometry(PeelIn, Edge, PeelM); dc.DrawGeometry(PeelIn, Edge, PeelL); dc.DrawGeometry(PeelIn, Edge, PeelR);
            dc.DrawGeometry(null, Palette.Pen(PeelLine, 1.4), Palette.Shape("M2,8 L3,22 M-24,3 L-36,19 M26,3 L38,19"));
            dc.Pop();
        }
    }

    // Between the body and the head; room: from its middle to the floor, the slice moves up before it sinks in. True when something was drawn, then the head needs its outline again.
    public static bool Behind(DrawingContext dc, Outfit o, bool dog, double room)
    {
        if (o != Outfit.Toast) return false;
        dc.PushTransform(new MatrixTransform(dog ? 1.08 : 1, 0, 0, 1, 0, -Math.Max(0, Math.Min(15, 56 - room))));
        dc.DrawGeometry(Crust, Edge, Slice); dc.DrawGeometry(Crumb, null, Inside);
        foreach (var q in new[] { new Point(-44, -52), new Point(-24, -60), new Point(-51, 36), new Point(-30, 38), new Point(44, 37), new Point(20, 39), new Point(-8, -57), new Point(-50, 20), new Point(51, 14) }) dc.DrawEllipse(Pores, null, q, 2.4, 1.7);
        dc.DrawGeometry(Jam, Fine, JamDrip); dc.DrawGeometry(null, Palette.Pen(Shine, 2.4), Palette.Shape("M17,-60 C26,-61 36,-59 42,-56"));
        dc.Pop();
        return true;
    }

    public static void Head(DrawingContext dc, Outfit o, double sway, Vector look)
    {
        if (o == Outfit.Sunproof)
        {
            dc.PushClip(FaceHole); dc.DrawGeometry(Cloth1, null, FaceMask); dc.DrawGeometry(null, Palette.Pen(Check, 1.5), MaskLines); dc.DrawGeometry(null, Fine, Palette.Shape("M-40,7 C-22,1 -9,5 0,3 C9,5 22,1 42,7")); dc.Pop();
            dc.DrawGeometry(Rose, Edge, SunHood);
            foreach (var q in new[] { new Point(-43, 4), new Point(-33, 27), new Point(-8, 36), new Point(20, 34), new Point(41, 22), new Point(44.5, -1) }) Flower(dc, q, 2.4, White, Gold);
            dc.PushTransform(new TranslateTransform(look.X * .6, look.Y * .6)); dc.DrawGeometry(Black, Fine, Shades); dc.DrawGeometry(null, Palette.Pen(Shine, 2.6), Palette.Shape("M-27,-7 L-21,-8 M-26,-1 L-24.5,-1.5 M10,-6 L16,-8 M10.5,0 L12,-.8")); dc.Pop();
            dc.DrawGeometry(Mint, Edge, Helmet); dc.PushClip(Helmet); dc.DrawGeometry(Cream, Fine, HelmetBand); dc.Pop(); dc.DrawGeometry(null, Edge, Helmet);
            dc.DrawGeometry(null, Palette.Pen(Shine, 4), Palette.Shape("M-37,-39 C-34,-46 -29,-51 -22,-54")); dc.DrawGeometry(Mint, Edge, Visor);
        }
        if (o == Outfit.Auntie)
        {
            dc.DrawGeometry(Hair, Edge, Perm);
            foreach (var r in new[] { new Vector3(-25, -35, -32), new Vector3(25, -35, 32), new Vector3(0, -37, 0), new Vector3(-16, -54, -14), new Vector3(16, -54, 14) })
            {
                dc.PushTransform(new MatrixTransform(Math.Cos(r.A), Math.Sin(r.A), -Math.Sin(r.A), Math.Cos(r.A), r.X, r.Y));
                dc.DrawRoundedRectangle(Curler, Fine, new Rect(-11.5, -7, 23, 14), 5, 5); dc.DrawGeometry(null, Palette.Pen(CurlerDark, 1.5), Palette.Shape("M-5.5,-6 L-5.5,6 M0,-6 L0,6 M5.5,-6 L5.5,6")); dc.DrawLine(Palette.Pen(Shine, 1.8), new Point(-7.5, -4), new Point(7, -4));
                dc.Pop();
            }
            dc.DrawEllipse(Eye, null, new Point(11 + look.X, 19 + look.Y), 1.9, 1.9); // the beauty spot
        }
        if (o == Outfit.Boss)
        {
            dc.DrawGeometry(Bleach, Edge, Quiff); dc.PushClip(Quiff); dc.DrawGeometry(Root, null, Roots); dc.Pop(); dc.DrawGeometry(null, Fine, QuiffLines); dc.DrawGeometry(null, Edge, Quiff); dc.DrawGeometry(null, Palette.Pen(Shine, 2.8), Palette.Shape("M4,-64 C14,-66 26,-64 32,-58"));
            dc.PushTransform(new TranslateTransform(look.X, look.Y));
            dc.DrawLine(Palette.Pen(Ink, 4), new Point(6, 17), new Point(25, 23)); dc.DrawLine(Palette.Pen(Cream, 1.7), new Point(6, 17), new Point(25, 23));
            dc.DrawGeometry(Black, null, Pixels); dc.DrawGeometry(White, null, PixelShine);
            dc.Pop();
        }
        if (o == Outfit.Noodle)
        {
            foreach (var s in new[] { Palette.Shape("M10,-56 L35,-81"), Palette.Shape("M18,-54 L45,-75") }) { dc.DrawGeometry(null, Palette.Pen(Ink, 6.4), s); dc.DrawGeometry(null, Palette.Pen(Wood, 3), s); }
            dc.PushTransform(new SkewTransform(sway * 1.6, 0, 0, -24)); dc.DrawGeometry(null, Palette.Pen(Ink, 7.2), Strands); dc.DrawGeometry(null, Palette.Pen(Noodles, 4), Strands); dc.Pop();
            dc.DrawGeometry(China, Edge, Bowl); dc.DrawGeometry(null, Palette.Pen(Jade, 2.6), BowlRim); dc.DrawGeometry(null, Fine, BowlFoot);
            dc.DrawGeometry(Red, null, Rooster.CloneAt(new Point(-11, -46))); dc.DrawGeometry(null, Palette.Pen(Jade, 2.4), Palette.Shape("M-16,-39 L-17,-36 M-10,-38.5 L-10,-36 M-32,-39 C-29,-43 -28,-47 -29,-50 M-33,-44 L-29,-44"));
            dc.PushTransform(new MatrixTransform(.95, .3, -.3, .95, 26, -36)); dc.DrawGeometry(White, Edge, EggWhite); dc.DrawEllipse(Yolk, Fine, new Point(-1, -1), 5.8, 5.4); dc.DrawEllipse(Shine, null, new Point(-3, -3), 1.7, 1.4); dc.Pop();
        }
        if (o == Outfit.Toast) { dc.PushTransform(new MatrixTransform(.97, -.22, .22, .97, -4, -36)); dc.DrawRoundedRectangle(Butter, Edge, new Rect(-13, -9, 26, 15), 3, 3); dc.DrawLine(Palette.Pen(Shine, 2.6), new Point(-8, -4.5), new Point(2, -4.5)); dc.Pop(); }
        if (o == Outfit.Banana)
        {
            dc.DrawGeometry(Peel, Edge, BananaHood); dc.PushClip(BananaHood); dc.DrawGeometry(null, Palette.Pen(PeelLine, 1.9), Ridges); dc.Pop(); dc.DrawGeometry(Stem, Edge, BananaTip);
            foreach (var q in new[] { new Point(-43, 6), new Point(-40, 11), new Point(43, 17), new Point(24, -39), new Point(28, -35), new Point(-22, -34) }) dc.DrawEllipse(Stem, null, q, 1.9, 1.5);
            dc.PushTransform(new TranslateTransform(look.X, look.Y)); foreach (double x in new[] { -25.0, 25 }) dc.DrawGeometry(Tear, Fine, Drop.CloneAt(new Point(x, 14 + sway))); dc.Pop();
        }
        if (o == Outfit.Mummy)
        {
            dc.PushTransform(new RotateTransform(sway * 2, 6, -62)); dc.DrawGeometry(Paper, Edge, Streamer); dc.DrawGeometry(null, Holes, Tears); dc.Pop();
            dc.DrawGeometry(Paper, Edge, WrapTop); dc.PushClip(WrapTop); dc.DrawGeometry(null, Wrap, WrapTopLines); dc.Pop();
            dc.DrawGeometry(Paper, Edge, WrapChin); dc.PushClip(WrapChin); dc.DrawGeometry(null, Wrap, WrapChinLines); dc.Pop();
            dc.DrawGeometry(Paper, Edge, Palette.Shape("M-20,-66 L18,-66 C24,-66 26,-59 26,-52 C26,-45 24,-38 18,-38 L-20,-38 C-26,-38 -28,-45 -28,-52 C-28,-59 -26,-66 -20,-66Z"));
            dc.DrawEllipse(Paper, Fine, new Point(-20, -52), 7.6, 13.6); dc.DrawEllipse(Tube, Fine, new Point(-20, -52), 3.4, 6); dc.DrawGeometry(null, Holes, Palette.Shape("M4,-64 C8,-56 8,-48 4,-40"));
        }
        if (o == Outfit.Nugget)
        {
            dc.DrawGeometry(Lump, Edge, Swirl); dc.PushClip(Swirl); dc.DrawGeometry(null, Palette.Pen(LumpDark, 4.6), SwirlLines); dc.Pop(); dc.DrawGeometry(null, Fine, SwirlLines); dc.DrawGeometry(null, Edge, Swirl); dc.DrawGeometry(null, Palette.Pen(Shine, 3), SwirlShine);
            foreach (double x in new[] { -8.0, 8 }) dc.DrawEllipse(Eye, null, new Point(x, -35), 1.9, 2.3); dc.DrawGeometry(null, Palette.Pen(Eye, 1.5), Palette.Shape("M-3,-33 q3,3 6,0"));
            foreach (var s in new[] { new Point(-40, -58), new Point(38, -66), new Point(48, -44) }) { double k = .85 + .25 * sway * (s.X > 40 || s.X < 0 ? 1 : -1); dc.PushTransform(new MatrixTransform(k, 0, 0, k, s.X, s.Y)); dc.DrawGeometry(Cream, Fine, Spark); dc.Pop(); }
        }
    }

    struct Vector3 { public readonly double X, Y, A; public Vector3(double x, double y, double degrees) { X = x; Y = y; A = degrees * Math.PI / 180; } }
}
