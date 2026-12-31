using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// How the cat is drawn from where its joints are.
public partial class Rig
{
    const double Edge = 2.3;
    static readonly Color InkC = Art.C("#7B4030");
    static readonly Brush Ink = Palette.Solid(InkC), Pink = Palette.Brush("#F6A6A8"), White = Palette.Solid(Colors.White), EyeB = Palette.Brush("#43201A");
    static readonly Brush Blush = Palette.Solid(Color.FromArgb(170, 255, 150, 150)), Soft = Palette.Solid(Color.FromArgb(26, 140, 80, 70));
    static readonly Brush Shadow = Palette.Round(Color.FromArgb(75, 90, 60, 50));
    static readonly Brush BagRed = Palette.Brush("#F0705F"), BagDark = Palette.Brush("#C94F45"), TieBlue = Palette.Brush("#3F6FB5");
    static readonly Pen Outline = Palette.Pen(Ink, Edge * 2), Line = Palette.Pen(Ink, 2), Fine = Palette.Pen(Ink, 1.7), Lid = Palette.Pen(EyeB, 2.7), BlushLine = Palette.Pen(Palette.Brush("#EF7F85"), 1.4);
    static readonly Geometry
        Head = Palette.Shape("M0,-33 C25,-33 43,-20 47,0 C50,19 30,33 0,33 C-30,33 -50,19 -47,0 C-43,-20 -25,-33 0,-33Z"),
        EarL = Palette.Shape("M-44,-4 C-47,-26 -45,-46 -39,-50 C-32,-54 -19,-43 -9,-30Z"),
        EarR = Palette.Shape("M44,-4 C47,-26 45,-46 39,-50 C32,-54 19,-43 9,-30Z"),
        InL = Palette.Shape("M-38,-25 C-39,-36 -38,-41 -35,-42 C-31,-42 -25,-36 -21,-31 C-28,-30 -34,-28 -38,-25Z"),
        InR = Palette.Shape("M38,-25 C39,-36 38,-41 35,-42 C31,-42 25,-36 21,-31 C28,-30 34,-28 38,-25Z"),
        PatchL = Palette.Shape("M-60,-60 L-3,-60 C-6,-36 -20,-24 -25,-8 C-27,2 -24,12 -29,19 C-34,25 -46,24 -60,20Z"),
        PatchR = Palette.Shape("M60,-50 L22,-50 C22,-30 30,-18 38,-10 C44,-5 50,-6 60,-6Z"),
        Bag = Palette.Shape("M-15,-14 C-15,-24 15,-24 15,-14 L16,14 C16,20 -16,20 -16,14Z M-5,-21 C-5,-28 5,-28 5,-21"),
        Pocket = Palette.Shape("M-11,2 L11,2 L11,11 C11,14 -11,14 -11,11Z"),
        Strap = Palette.Shape("M-.75,-.7 C-.2,-.75 .25,-.35 .2,.35"),
        TieShape = Palette.Shape("M-5,0 L5,0 L3,7 L7,26 L0,33 L-7,26 L-3,7Z M-3,7 L3,7"),
        // outside the head, with a hair of overlap so no seam shows at the ears
        NotHead = Geometry.Combine(new RectangleGeometry(new Rect(-90, -90, 180, 180)), Palette.Shape("M0,-31.5 C24,-31.5 41.5,-19 45.5,0 C48.5,18 29,31.5 0,31.5 C-29,31.5 -48.5,18 -45.5,0 C-41.5,-19 -24,-31.5 0,-31.5Z"), GeometryCombineMode.Exclude, null),
        // colour patch, in units of the body's half width and half height
        Saddle = Palette.Shape("M-.2,-1.2 C-.02,-.75 -.3,-.5 -.2,-.12 C-.12,.2 -.3,.36 -.4,.62 C-.52,.92 -.95,.86 -1.3,.7 L-1.4,-1.2Z"),
        Whiskers = Palette.Shape("M-54,2 L-42,5 M-53,10 L-41,10 M54,2 L42,5 M53,10 L41,10"),
        PawHints = Palette.Shape("M13.5,-13 C12.2,-9 12.4,-5 13.5,-2 M-1,-10 C-2,-7 -1.6,-4 -.4,-1.8"),
        HeadSheen = Palette.Shape("M-34,-14 C-30,-24 -18,-30 -4,-30 C-14,-26 -24,-20 -28,-11 C-30,-7 -36,-9 -34,-14Z"),
        Mouth = Palette.Shape("M-5.5,8.5 C-4.5,11.5 -1,11.5 0,8.8 C1,11.5 4.5,11.5 5.5,8.5"),
        Nose = Palette.Shape("M-2,4.6 C-1,3.8 1,3.8 2,4.6 C1.4,6 -1.4,6 -2,4.6Z"),
        Heart = Palette.Shape("M0,4 C-7,-1 -4,-7 0,-3.4 C4,-7 7,-1 0,4Z");

    // the dog: a mop of soft locks, ears that hang, and a pale muzzle that runs up between the eyes
    static readonly Geometry
        Mop = Palette.Shape("M0,-38 C4,-43 10,-43 13,-40 C26,-41 38,-33 44,-21 C50,-10 52,2 51,11 C54,16 54,23 50,28 C47,27 45,26 43,24 C43,31 39,36 33,39 C31,37 30,35 29,32 C26,39 20,43 13,44 C12,42 12,40 12,38 C9,42 4,45 0,46 C-4,45 -9,42 -12,38 C-12,40 -12,42 -13,44 C-20,43 -26,39 -29,32 C-30,35 -31,37 -33,39 C-39,36 -43,31 -43,24 C-45,26 -47,27 -50,28 C-54,23 -54,16 -51,11 C-52,2 -50,-10 -44,-21 C-38,-33 -26,-41 -13,-40 C-10,-43 -4,-43 0,-38Z"),
        FlopR = Palette.Shape("M20,-35 C35,-43 50,-33 55,-18 C59,-8 64,0 62,12 C61.5,17 59,20 56,21 C56.5,26 52,31 45,32 C44.5,29 44.5,27 45,25 C41,26 37.5,24 36,20 C41,10 41,-10 20,-27Z"), FlopL = Palette.Shape("M-20,-35 C-35,-43 -50,-33 -55,-18 C-59,-8 -64,0 -62,12 C-61.5,17 -59,20 -56,21 C-56.5,26 -52,31 -45,32 C-44.5,29 -44.5,27 -45,25 C-41,26 -37.5,24 -36,20 C-41,10 -41,-10 -20,-27Z"),
        FoldR = Palette.Shape("M34,-14 C40,-4 41,8 36,20 C37.5,24 41,26 45,25 C49,22 51,17 51,11 M45,25 C44.5,27 44.5,29 45,32 M56,21 C57,19 57.5,16 57,13"), FoldL = Palette.Shape("M-34,-14 C-40,-4 -41,8 -36,20 C-37.5,24 -41,26 -45,25 C-49,22 -51,17 -51,11 M-45,25 C-44.5,27 -44.5,29 -45,32 M-56,21 C-57,19 -57.5,16 -57,13"),
        Muzzle = Palette.Shape("M0,-14 C3,-10 5,-7 8,-4 C19,-5 29,3 29,13 C30,18 29,22 26,25 C24,24 22,23 21,21 C20,27 16,31 11,32 C10,30 9.5,29 9,27 C7,31 3,33 0,34 C-3,33 -7,31 -9,27 C-9.5,29 -10,30 -11,32 C-16,31 -20,27 -21,21 C-22,23 -24,24 -26,25 C-29,22 -30,18 -29,13 C-29,3 -19,-5 -8,-4 C-5,-7 -3,-10 0,-14Z"),
        Fringe = Palette.Shape("M2,-38 C13,-37 26,-29 32,-14 C27,-15 23,-17 20.5,-20 C19.5,-17 19.5,-14.5 20,-12 C12,-16 5,-25 2,-38Z M2,-38 C-9,-37 -23,-30 -31,-15 C-26,-16 -22,-18 -19.5,-21 C-18.5,-17 -18.5,-14.5 -19,-12 C-11,-16 -3,-26 2,-38Z"),
        Locks = Palette.Shape("M5,-34 C12,-31 18,-27 22,-22 M-2,-34 C-10,-31 -17,-27 -21,-22 M31,17 C31.5,23 30,28 27,32 M-31,17 C-31.5,23 -30,28 -27,32"),
        Chin = Palette.Shape("M33,39 C31,37 30,35 29,32 C26,39 20,43 13,44 C12,42 12,40 12,38 C9,42 4,45 0,46 C-4,45 -9,42 -12,38 C-12,40 -12,42 -13,44 C-20,43 -26,39 -29,32 C-30,35 -31,37 -33,39"),
        BigNose = Palette.Shape("M-7.5,5.5 C-7.5,1.5 7.5,1.5 7.5,5.5 C7.5,9.5 3,12.6 0,12.6 C-3,12.6 -7.5,9.5 -7.5,5.5Z"),
        Lips = Palette.Shape("M0,12.5 L0,15 M-7,14.5 C-6,18.5 -1.5,18.5 0,15 C1.5,18.5 6,18.5 7,14.5"),
        Grin = Palette.Shape("M-8,15 C-5,17 5,17 8,15 C7,24 3,26 0,26 C-3,26 -7,24 -8,15Z"), Tongue = Palette.Shape("M-4.5,20 C-4,17.5 4,17.5 4.5,20 L4.5,27 C4.5,33 -4.5,33 -4.5,27Z M0,20.5 L0,26");
    static readonly Brush NoseBrown = Palette.Brush("#6E4A43"), NoseShine = Palette.Solid(Color.FromArgb(120, 255, 235, 230)), Toes = Palette.Round(Color.FromArgb(130, 243, 190, 184)), Tan = Palette.Round(Color.FromArgb(125, 226, 172, 122)), MouthRed = Palette.Brush("#B8484F"), TongueC = Palette.Brush("#F58B93");
    bool dog;

    static Color Mix(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }

    Prop wear;
    Outfit Clothes;
    public bool Cutout; // no shadow on the ground
    double flat, spun, roped;
    public void Draw(DrawingContext dc, Coat c, bool showName, Prop prop = Prop.None, bool guest = false)
    {
        wear = prop; Clothes = c.Clothes;
        dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor));
        bool air = mood == Mood.Jump || mood == Mood.Fall || mood == Mood.Held || mood == Mood.Tumble;
        if (mood == Mood.Box) Toys.DrawBoxBack(dc);
        else if (!air && !Cutout) dc.DrawEllipse(Shadow, null, new Point(p[BX] * p[Turn], 0), p[BW] + 20, 8);

        double turn = Math.Abs(p[Turn]) < .12 ? (p[Turn] < 0 ? -.12 : .12) : p[Turn], q = Math.Max(-.35, Math.Min(.3, p[Squash]));
        // rolling needs more room than the window has: a bit smaller and off the edge, eased so that nothing jumps
        double k0 = Clothes >= Outfit.Noodle ? 1.9 : 1; // the big headgear of Jokes needs still more
        // the same for one that leans in a leap: the tail hangs lower and the head sticks out further. Not at the rope, see Hold.
        double lean = (1 - Math.Max(roped, Math.Max(flat, spun))) * Math.Min(1, 3.2 * Math.Abs(Math.Sin(p[Rot] * Math.PI / 360)));
        double fit = 1 - .08 * k0 * Math.Max(flat, spun) - .12 * lean;
        dc.PushTransform(new MatrixTransform(fit, 0, 0, fit, -7 * k0 * flat * turn, -34 * spun - 11 * lean));
        dc.PushTransform(new ScaleTransform(turn * (1 - q * .8), 1 + q));
        dc.PushTransform(new RotateTransform(Shake > 0 ? 5 * Math.Sin(Shake * 58) * Math.Min(1, Shake * 4) : 0)); // from side to side over the paws
        dc.PushTransform(new RotateTransform(p[Rot], 0, p[Pivot]));
        Cat(dc, c);
        dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();

        if (mood == Mood.Box) Toys.DrawBoxFront(dc, Math.Max(0, Math.Min(1, (-60 - p[HY]) / 10)), Palette.Solid(c.Base));

        if (mood == Mood.Sleep)
            for (int i = 0; i < 3; i++)
            {
                double k = (t / 4 + i / 3.0) % 1;
                dc.PushOpacity(Math.Sin(k * Math.PI));
                var z = Words("z", 11 + 9 * k);
                dc.DrawText(z, new Point((p[HX] + 26 + 18 * k + 4 * Math.Sin(k * 7)) * Math.Sign(turn) - z.Width / 2, -92 - 50 * k));
                dc.Pop();
            }
        if (mood == Mood.Happy || mood == Mood.Nuzzle)
            for (int i = 0; i < 3; i++)
            {
                double k = (since / 1.4 + i / 3.0) % 1, s = 1.1 + .8 * k;
                dc.PushOpacity(Math.Sin(k * Math.PI));
                dc.PushTransform(new MatrixTransform(s, 0, 0, s, -50 + 50 * i + 4 * Math.Sin(k * 6 + i), -118 - 36 * k));
                dc.DrawGeometry(Palette.Brush("#FF8E9B"), Palette.Pen(Ink, 1.1), Heart);
                dc.Pop(); dc.Pop();
            }
        if (mood == Mood.Dizzy) Stars(dc);
        if (showName) Tag(dc, c.Name, guest);
        dc.Pop();
    }

    // the name, under the feet at (0, 0); text is slow to set, and it is the same in every picture
    static readonly Dictionary<string, Drawing> tags = new Dictionary<string, Drawing>();
    public static void Tag(DrawingContext dc, string name, bool guest, Flag flag = null)
    {
        string key = Brain.Size + (guest ? "|" : "/") + (flag == null ? "" : flag.Color + "|") + name;
        Drawing tag;
        if (!tags.TryGetValue(key, out tag))
        {
            var made = new DrawingGroup();
            using (var on = made.Open()) DrawTag(on, name, guest, flag);
            made.Freeze();
            if (tags.Count > 60) tags.Clear();
            tags[key] = tag = made;
        }
        dc.DrawDrawing(tag);
    }
    static void DrawTag(DrawingContext dc, string name, bool guest, Flag flag)
    {
        // readable on small cats too, as far as the picture has room
        double size = Math.Max(15, Math.Min(26, 11 / Brain.Size));
        var f = Words(name, size);
        double room = Art.W - (flag == null ? 50 : 72);
        if (f.Width > room) f = Words(name, size * room / f.Width);
        double dot = guest ? size * .75 : 0, pole = flag == null ? 0 : size * .95; // a green light: this one comes from somebody online. A flag: the guild
        double w = f.Width + 22 + dot + pole, high = Math.Max(25, f.Height + 4);
        dc.DrawRoundedRectangle(Palette.Solid(Art.C(flag != null ? flag.Paper : guest ? "#D6ECFF" : "#FFF3D6")), Line, new Rect(-w / 2, 21 - high, w, high), high / 2, high / 2);
        if (guest) dc.DrawEllipse(Online, null, new Point(-w / 2 + 11 + size * .25, 21.5 - high / 2), size * .27, size * .27);
        dc.DrawText(f, new Point(-f.Width / 2 + (dot + pole) / 2, 21 - high / 2 - f.Height / 2));
        if (flag != null) { double k = size / 16; dc.PushTransform(new MatrixTransform(k, 0, 0, k, -w / 2 + 10 + dot, 21 - high / 2 - 7.5 * k)); flag.DrawSmall(dc); dc.Pop(); }
    }

    // where the speech bubble points
    public double HeadX { get { return p[HX] * p[Turn]; } }
    public double HeadTop { get { return p[HY] - 52; } }

    static readonly Brush Online = Palette.Brush("#3FAE5A");
    static readonly Geometry Star = Palette.Shape("M0,-6 L1.7,-2 L6,-1.8 L2.7,1 L3.8,5.2 L0,2.8 L-3.8,5.2 L-2.7,1 L-6,-1.8 L-1.7,-2Z");
    static readonly Brush Gold = Palette.Brush("#FFD766");
    void Stars(DrawingContext dc)
    {
        for (int i = 0; i < 3; i++)
        {
            double a = t * 5 + i * 2.1, near = .85 + .3 * Math.Sin(a);
            dc.PushOpacity(Math.Min(1, since * 4));
            dc.PushTransform(new MatrixTransform(near, 0, 0, near, 44 * Math.Cos(a), -122 + 9 * Math.Sin(a)));
            dc.DrawGeometry(Gold, Fine, Star);
            dc.Pop(); dc.Pop();
        }
    }

    static readonly Pen PaleFine = Palette.Pen(Palette.Brush("#8B7F93"), 1.7), PaleWhisk = Palette.Pen(Palette.Brush("#D9D2DC"), 1.5), DarkEdge = Palette.Pen(Palette.Brush("#15131A"), 1.6);
    static readonly Brush DarkEar = Palette.Brush("#7A5F68"), DarkNose = Palette.Brush("#6E5C66"), Sheen = Palette.Solid(Color.FromArgb(34, 190, 180, 215)), DimBlush = Palette.Solid(Color.FromArgb(75, 240, 120, 130));
    bool dark; Brush iris; Pen lid; Extra extra; Color extraColor;
    static readonly Geometry
        HeadBand = Palette.Shape("M-46,-6 C-48,-50 48,-50 46,-6"), Cups = Palette.Shape("M-54,-10 C-54,-16 -40,-16 -40,-10 L-40,8 C-40,14 -54,14 -54,8Z M54,-10 C54,-16 40,-16 40,-10 L40,8 C40,14 54,14 54,8Z"),
        HeadStripes = Palette.Shape("M-10,-35 L-9,-22 M0,-35 L0,-20 M10,-35 L9,-22 M-52,-7 L-39,-4 M-52,-16 L-41,-12 M52,-7 L39,-4 M52,-16 L41,-12"),
        BodyStripes = Palette.Shape("M-.72,-1 C-.64,-.65 -.7,-.4 -.58,-.12 M-.36,-1.1 C-.27,-.75 -.33,-.5 -.23,-.28 M.02,-1.1 C.1,-.8 .05,-.6 .12,-.42"),
        Band = Palette.Shape("M-27,-6 C-16,7 16,7 27,-6 L25,2 C15,14 -15,14 -25,2Z"),
        BowShape = Palette.Shape("M0,0 C-6,-11 -19,-12 -19,-3 C-20,7 -8,8 0,0Z M0,0 C6,-11 19,-12 19,-3 C20,7 8,8 0,0Z"), BowKnot = Palette.Shape("M-4,-4 C-4,-6 4,-6 4,-4 L4,4 C4,6 -4,6 -4,4Z"),
        CrownShape = Palette.Shape("M-19,0 L-22,-19 L-11,-10 L0,-24 L11,-10 L22,-19 L19,0 C10,4 -10,4 -19,0Z"),
        Frames = Palette.Shape("M-27.5,-1 a11.5,11.5 0 1 1 23,0 a11.5,11.5 0 1 1 -23,0Z M4.5,-1 a11.5,11.5 0 1 1 23,0 a11.5,11.5 0 1 1 -23,0Z M-4.5,-2.5 C-3,-5.5 3,-5.5 4.5,-2.5 M-27.5,-3 L-40,-7 M27.5,-3 L40,-7");
    static readonly Brush Glass = Palette.Solid(Color.FromArgb(38, 160, 210, 240)), BellGold = Palette.Brush("#FFD35C");

    void Cat(DrawingContext dc, Coat c)
    {
        dark = c.Dark; dog = c.IsDog;
        iris = c.Eyes == null ? null : new LinearGradientBrush(Mix(c.Eyes.Value, Art.C("#5A3A10"), .28), c.Eyes.Value, 90);
        lid = dark ? Palette.Pen(iris, 2.7) : Lid;
        extra = c.Extra; Brush extraBrush = Palette.Solid(c.ExtraColor);
        extraColor = c.ExtraColor;
        bool tabby = c.Fur == Fur.Tabby, plain = dog || c.PatchA == c.Base; // skip what cannot be seen anyway
        Brush fur = Palette.Solid(c.Base), shade = Palette.Solid(Mix(c.Base, dark ? Colors.Black : InkC, dark ? .3 : .13)), a = Palette.Solid(c.PatchA);
        double amp = p[Stride], g = p[Gallop];
        double bob = amp * (g * 5 * Math.Sin(step) - (1 - g) * 1.5 * Math.Cos(2 * step));
        double rock = amp * (g * 8 * Math.Cos(step) + (1 - g) * 1.6 * Math.Sin(2 * step + .8));
        double breath = mood == Mood.Walk || mood == Mood.Run ? 0 : mood == Mood.Sleep ? 1.3 * Math.Sin(t * Math.PI / 2) : .7 * Math.Sin(t * 2.3);

        var body = new Matrix();
        body.Rotate(p[BRot] + rock);
        body.Translate(p[BX], p[BY] + bob);
        double flex = 1 + amp * g * .09 * Math.Sin(step + .6); // the spine folds and stretches in a gallop
        double w = p[BW] * flex, h = (p[BH] + breath) / flex;
        Geometry blob = Blob(w, h, p[Pear]);

        Point fh = body.Transform(new Point(w * .52, h * .2)), bh = body.Transform(new Point(-w * .52, h * .22));
        // a cat walks hind, front, other hind, other front; in a gallop the pairs land together
        Geometry fn = MakeLeg(FN, fh, .75, .5, true), ff = MakeLeg(FF, fh + new Vector(7, -1), .25, .58, true);
        Geometry bn = MakeLeg(BN, bh, 0, 0, false), bf = MakeLeg(BF, bh + new Vector(8, -1), .5, .08, false);

        // behind the body
        DrawTail(dc, c, dog ? Palette.Solid(c.A) : a, tabby ? Palette.Solid(c.A) : dog ? Palette.Solid(Mix(c.A, Colors.White, .45)) : fur, body.Transform(new Point(-w * .78, h * .3)));
        if (wear == Prop.Backpack)
        {
            dc.PushTransform(new MatrixTransform(body));
            dc.PushTransform(new MatrixTransform(1, 0, 0, 1, -w * .82, -h * .42));
            dc.DrawGeometry(BagRed, Line, Bag);
            dc.DrawGeometry(BagDark, Fine, Pocket);
            dc.Pop(); dc.Pop();
        }
        double wind = Math.Max(0, Math.Min(1, amp * (.25 + .75 * g) + (mood == Mood.Jump ? .55 : 0)));
        double beat = mood == Mood.Walk || mood == Mood.Run ? step : t * Math.PI / 2;
        double neckY = Math.Min(-20, p[HY] + (dog ? 39 : 30) + bob * .6);
        var back = body; back.Invert(); var neck = back.Transform(new Point(p[HX] * .8 + 2, neckY));
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Back(dc, Clothes, w, h, wind, beat); Wardrobe.Cape(dc, Clothes, neck, w, h, wind, beat, false); dc.Pop();
        foreach (var leg in new[] { ff, bf })
        {
            dc.DrawGeometry(null, Outline, leg);
            dc.DrawGeometry(shade, null, leg);
        }
        Wardrobe.Sleeve(dc, Clothes, ff, MakePaw(FF, .25, .58), shade, true);
        if (dog) { Paw(dc, ff, FF, .25, .58, true); Paw(dc, bf, BF, .5, .08, true); }

        // outline of everything in front first, then the fills: the parts merge into one soft shape
        var head = new Matrix();
        head.Rotate(p[HRot] - rock * .5);
        head.Translate(p[HX], p[HY] + bob * .6 - breath * .8);
        double twitch = t % 6 < .3 ? 9 * Math.Sin(t % 6 / .3 * Math.PI * 2) : 0;
        // hanging ears can only fly outwards
        double flop = 1.7 * Math.Abs(p[Ears]) + Math.Max(0, Math.Min(26, p[Rot] * .5)) + (mood == Mood.Fall ? 22 : 0);
        var earL = new RotateTransform(dog ? flop + Math.Abs(twitch) : p[Ears] + twitch, -28, -24);
        var earR = new RotateTransform(dog ? -flop : -p[Ears], 28, -24);
        Geometry skull = dog ? Mop : Head, left = dog ? FlopL : EarL, right = dog ? FlopR : EarR;
        dc.PushTransform(new MatrixTransform(body)); dc.DrawGeometry(null, Outline, blob); dc.Pop();
        dc.DrawGeometry(null, Outline, fn); dc.DrawGeometry(null, Outline, bn);
        bool hood = Wardrobe.Hooded(Clothes);
        Action headLine = () =>
        {
            dc.DrawGeometry(null, Outline, skull);
            if (hood) return;
            dc.PushTransform(earL); dc.DrawGeometry(null, Outline, left); dc.Pop();
            dc.PushTransform(earR); dc.DrawGeometry(null, Outline, right); dc.Pop();
        };
        dc.PushTransform(new MatrixTransform(head)); headLine(); dc.Pop();

        dc.PushTransform(new MatrixTransform(body)); dc.DrawGeometry(fur, null, blob); dc.Pop();
        dc.DrawGeometry(fur, null, bn);
        foreach (var part in plain ? new Geometry[] { null } : new[] { bn, null }) // the patch runs from the back down the thigh
        {
            if (part != null) dc.PushClip(part);
            dc.PushTransform(new MatrixTransform(body));
            if (part == null) dc.PushClip(blob);
            dc.PushTransform(new ScaleTransform(w, h));
            if (!plain) dc.DrawGeometry(a, null, Saddle);
            if (tabby) dc.DrawGeometry(null, Palette.Pen(Palette.Solid(c.A), .15), BodyStripes);
            dc.Pop();
            if (part == null) { if (dark) dc.DrawEllipse(Sheen, null, new Point(-w * .1, -h * .75), w * .7, h * .5);
            else dc.DrawEllipse(Soft, null, new Point(0, h * 1.05), w * 1.1, h * .42); dc.Pop(); }
            dc.Pop();
            if (part != null) dc.Pop();
        }
        bool pawUp = p[FN + 1] < -48 && p[HRot] < 30; // a paw at the face is drawn over the face
        if (dog) Paw(dc, bn, BN, 0, 0, false);
        // the sleeve goes under the shirt, the paw comes out on top
        if (!pawUp) { dc.DrawGeometry(fur, null, fn); Wardrobe.Sleeve(dc, Clothes, fn, MakePaw(FN, .75, .5), fur, false); }
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Body(dc, Clothes, w, h, blob); dc.Pop();
        if (!pawUp) { Wardrobe.Paw(dc, Clothes, fn, MakePaw(FN, .75, .5), fur); if (dog) Paw(dc, fn, FN, .75, .5, false); }
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Cape(dc, Clothes, neck, w, h, wind, beat, true); dc.Pop();
        if (wear == Prop.Backpack)
        {
            dc.PushTransform(new MatrixTransform(body));
            dc.PushClip(blob);
            dc.PushTransform(new ScaleTransform(w, h));
            dc.DrawGeometry(null, new Pen(BagDark, .17), Strap);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
        if (Clothes != Outfit.None) { dc.PushTransform(new TranslateTransform(p[HX] * .8 + 2, neckY)); Wardrobe.Neck(dc, Clothes, 3 * Math.Sin(beat) + 24 * wind, -neckY); dc.Pop(); }
        if (extra == Extra.Collar && Clothes == Outfit.None)
        {
            dc.PushTransform(new TranslateTransform(p[HX] * .8 + 2, p[HY] + (dog ? 41 : 29) + bob * .6)); // below the beard
            dc.DrawGeometry(extraBrush, Fine, Band);
            dc.DrawEllipse(BellGold, Fine, new Point(0, 10), 5.4, 5.4);
            dc.DrawLine(Fine, new Point(0, 11), new Point(0, 14));
            dc.Pop();
        }
        if (wear == Prop.Tie)
        {
            dc.PushTransform(new TranslateTransform(p[HX] * .75 + 4, p[HY] + 30 + bob * .6));
            dc.PushTransform(new RotateTransform(3 * Math.Sin(t * 3)));
            dc.DrawGeometry(TieBlue, Fine, TieShape);
            dc.Pop(); dc.Pop();
        }
        // sitting: two short strokes hint at the paws
        if (p[Tuck] > .6)
        {
            dc.PushOpacity(Math.Min(1, p[Tuck] * 2.5 - 1.5));
            dc.PushTransform(new TranslateTransform(p[BX], 0));
            dc.DrawGeometry(null, dark ? PaleFine : Fine, PawHints);
            dc.Pop(); dc.Pop();
        }

        dc.PushTransform(new MatrixTransform(head));
        if (Jokes.Behind(dc, Clothes, dog, -head.OffsetY)) headLine();
        if (dog) DogHead(dc, c, earL, earR);
        else CatHead(dc, c, earL, earR);
        Face(dc);
        Wardrobe.Head(dc, Clothes, beat, new Vector(p[LookX], p[LookY]), dog);
        Hat(dc, extraBrush);
        dc.Pop();
        if (wear == Prop.Rod) Fish(dc, fur);
        if (pawUp)
        {
            // the line fades towards the shoulder, so the raised leg grows out of the chest
            var fade = new LinearGradientBrush(Color.FromArgb(0, InkC.R, InkC.G, InkC.B), InkC, fh, new Point(p[FN], p[FN + 1])) { MappingMode = BrushMappingMode.Absolute };
            dc.DrawGeometry(null, Palette.Pen(fade, 3.6), fn);
            dc.DrawGeometry(fur, null, fn);
            Wardrobe.Sleeve(dc, Clothes, fn, MakePaw(FN, .75, .5), fur, false);
            if (dog) Paw(dc, fn, FN, .75, .5, false);
        }
    }

    void CatHead(DrawingContext dc, Coat c, Transform earL, Transform earR)
    {
        Brush fur = Palette.Solid(c.Base), a = Palette.Solid(c.PatchA);
        bool tabby = c.Fur == Fur.Tabby, plain = c.PatchA == c.Base;
        dc.DrawGeometry(fur, null, Head);
        if (!plain)
        {
            dc.PushClip(Head);
            dc.DrawGeometry(a, null, PatchL);
            dc.DrawGeometry(Palette.Solid(c.PatchB), null, PatchR);
            dc.Pop();
        }
        if (tabby) { dc.PushClip(Head); dc.DrawGeometry(null, Palette.Pen(Palette.Solid(c.A), 4.4), HeadStripes); dc.Pop(); }
        if (!Wardrobe.Hooded(Clothes))
        {
            dc.PushClip(NotHead);
            dc.PushTransform(earL); dc.DrawGeometry(a, null, EarL); dc.Pop();
            dc.PushTransform(earR); dc.DrawGeometry(Palette.Solid(c.EarB), null, EarR); dc.Pop();
            dc.Pop();
            dc.PushTransform(earL); dc.DrawGeometry(dark ? DarkEar : Pink, null, InL); dc.Pop();
            dc.PushTransform(earR); dc.DrawGeometry(dark ? DarkEar : Pink, null, InR); dc.Pop();
        }
        if (dark) dc.DrawGeometry(Sheen, null, HeadSheen);
        dc.DrawGeometry(null, dark ? PaleWhisk : Line, Whiskers);
    }

    void Hat(DrawingContext dc, Brush extraBrush)
    {
        if (wear == Prop.Headset)
        {
            dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#4A4F6B"), 5), HeadBand);
            dc.DrawGeometry(Palette.Brush("#6C8FE0"), Line, Cups);
        }
        if (extra == Extra.Bow && Clothes == Outfit.None) // one thing on the head is enough
        {
            dc.PushTransform(new MatrixTransform(.94, -.34, .34, .94, -27, -33));
            dc.DrawGeometry(extraBrush, Fine, BowShape); dc.DrawGeometry(extraBrush, Fine, BowKnot);
            dc.Pop();
        }
        if (extra == Extra.Crown && Clothes == Outfit.None)
        {
            dc.PushTransform(new TranslateTransform(0, -29));
            dc.DrawGeometry(extraBrush, Line, CrownShape);
            foreach (double x in new[] { -10.0, 0, 10 }) dc.DrawEllipse(White, null, new Point(x, -3.5), 2, 2);
            dc.Pop();
        }
    }

    // pink toes
    void Paw(DrawingContext dc, Geometry leg, int at, double walk, double gallop, bool far)
    {
        Point foot = MakePaw(at, walk, gallop);
        dc.PushClip(leg);
        dc.DrawEllipse(Toes, null, foot + new Vector(1, 6), 13, 10);
        if (far) dc.DrawEllipse(Soft, null, foot + new Vector(1, 6), 13, 10);
        dc.Pop();
    }

    void DogHead(DrawingContext dc, Coat c, Transform earL, Transform earR)
    {
        Brush hair = Palette.Solid(c.A);
        // the ears grow out of the hair without a seam
        Color far = Mix(c.A, Art.C("#C98F4A"), .08);
        var hairL = new LinearGradientBrush(new GradientStopCollection { new GradientStop(far, .45), new GradientStop(c.A, .97) }, 0); var hairR = new LinearGradientBrush(new GradientStopCollection { new GradientStop(c.A, .03), new GradientStop(far, .55) }, 0);
        Color white = Mix(c.A, Colors.White, .9);
        var pale = new LinearGradientBrush(Color.FromArgb(0, white.R, white.G, white.B), white, 90); pale.GradientStops[0].Offset = .02; pale.GradientStops[1].Offset = .4;
        Pen strand = Palette.Pen(Palette.Solid(Mix(c.A, Art.C("#B98A5A"), .36)), 1.6), fold = Palette.Pen(Palette.Solid(Mix(c.A, InkC, .5)), 1.7);
        dc.DrawGeometry(hair, null, Mop);
        dc.PushClip(Mop);
        dc.PushTransform(new TranslateTransform(p[LookX] * .8, p[LookY] * .8)); foreach (double x in new[] { -13.0, 13 }) dc.DrawEllipse(Tan, null, new Point(x * 1.25, -3), 16, 14);
        dc.DrawGeometry(pale, null, Muzzle); dc.Pop();
        dc.Pop();
        dc.DrawGeometry(Palette.Solid(Mix(c.A, Colors.White, .5)), null, Fringe); dc.DrawGeometry(null, strand, Locks); dc.DrawGeometry(null, strand, Chin);
        if (Wardrobe.Hooded(Clothes)) return;
        dc.PushTransform(earL); dc.DrawGeometry(hairL, null, FlopL); dc.DrawGeometry(null, fold, FoldL); dc.Pop();
        dc.PushTransform(earR); dc.DrawGeometry(hairR, null, FlopR); dc.DrawGeometry(null, fold, FoldR); dc.Pop();
    }

    static readonly Pen RodOut = Palette.Pen(Ink, 5), RodIn = Palette.Pen(Palette.Brush("#D9A05B"), 2.4);
    // the rod of a friend's cat while it is carried about; at the pond the picture is that of Pond
    void Fish(DrawingContext dc, Brush paw)
    {
        double sway = 1.8 * Math.Sin(t * 1.1) + .7 * Math.Sin(t * 2.7);
        var rod = new PathGeometry(new[] { new PathFigure(new Point(24, -30), new[] { new QuadraticBezierSegment(new Point(52, -84 + sway * .3), new Point(92 + sway * .5, -98 + sway), true) }, false) });
        dc.DrawGeometry(null, RodOut, rod); dc.DrawGeometry(null, RodIn, rod);
        dc.DrawEllipse(paw, Line, new Point(24, -30), 6.2, 5.8);
    }

    // where the front paws hold the rope, in units from the middle of the cat
    public Point Hold
    {
        get
        {
            var m = new Matrix(); m.RotateAt(p[Rot], 0, p[Pivot]); m.Scale(p[Turn], 1);
            return m.Transform(new Point((p[FN] + p[FF]) / 2, (p[FN + 1] + p[FF + 1]) / 2));
        }
    }

    // for the test: where the four paws are, in units from the middle of the cat
    public Point[] PawsOnGround()
    {
        return new[] { MakePaw(FN, .75, .5), MakePaw(FF, .25, .58), MakePaw(BN, 0, 0), MakePaw(BF, .5, .08) }.Select(f => new Point(f.X * p[Turn], f.Y)).ToArray();
    }

    // One leg: a short soft stub that widens into the belly. No joints or toes, at this size they only look messy.
    Point MakePaw(int at, double walk, double gallop) { double pitch; return MakePaw(at, walk, gallop, out pitch); }

    Point MakePaw(int at, double walk, double gallop, out double pitch)
    {
        double g = Math.Max(0, Math.Min(1, p[Gallop])), amp = p[Stride];
        double phase = step / (2 * Math.PI) + walk + (gallop - walk) * g;
        phase -= Math.Floor(phase);
        // on the ground the paw goes back evenly, in the air it swings forward in an arc
        double ground = .6 - .2 * g, reach = 8 + 7 * g, x, up = 0;
        pitch = 0;
        if (phase < ground) x = 1 - 2 * phase / ground;
        else
        {
            double u = (phase - ground) / (1 - ground);
            x = -1 + 2 * u * u * (3 - 2 * u);
            up = Math.Sin(u * Math.PI);
            pitch = 16 * Math.Cos(u * Math.PI); // trails, then reaches
        }
        return new Point(p[at] + amp * reach * x, p[at + 1] - amp * (6 + 4 * g) * up);
    }

    // The front paws of a cat behind something, over its edge: (0, 0) is the middle of the edge.
    public const double Peek = 61, Grip = 15; // the edge is this high above the ground the cat sits on; the paws hang down this far
    static readonly Geometry Mitten = Palette.Shape("M-9.5,-3 C-9.5,-11 9.5,-11 9.5,-3 C10.5,4 10,13.5 0,13.5 C-10,13.5 -10.5,4 -9.5,-3Z"), Toe = Palette.Shape("M-3.2,7.5 C-3.4,9.5 -3.2,11 -2.8,12.4 M3.2,7.5 C3.4,9.5 3.2,11 2.8,12.4");
    public static void Paws(DrawingContext dc, Coat c)
    {
        foreach (int side in new[] { -1, 1 })
        {
            dc.PushTransform(new TranslateTransform(side * 33, 0)); dc.PushTransform(new RotateTransform(side * -7));
            dc.DrawGeometry(null, Outline, Mitten); dc.DrawGeometry(Palette.Solid(c.Base), null, Mitten); dc.DrawGeometry(null, c.Dark ? PaleFine : Fine, Toe);
            dc.Pop(); dc.Pop();
        }
    }

    Geometry MakeLeg(int at, Point hip, double walk, double gallop, bool front)
    {
        double pitch, amp = p[Stride];
        Point foot = MakePaw(at, walk, gallop, out pitch);
        Vector d = foot - hip;
        double air = Math.Max(0, Math.Min(1, (-10 - p[at + 1]) / 18));
        pitch = pitch * amp + air * (Math.Atan2(d.Y, d.X) * 180 / Math.PI - 90 + (d.X < 0 && d.Y < 0 ? 360 : 0));
        d.Normalize();
        var side = new Vector(-d.Y, d.X); // towards the tail on a straight leg
        Point half = hip + (foot - hip) * .5;
        double top = front ? 11 : 13;

        var paw = new Matrix(); paw.Rotate(pitch); paw.Translate(foot.X, foot.Y);
        var q = new[]
        {
            hip + side * top, half + side * (top * .5 + 4),
            paw.Transform(new Point(-7.4, -1)), paw.Transform(new Point(-6.2, 5.2)), paw.Transform(new Point(0, 7.4)),
            paw.Transform(new Point(7, 5.4)), paw.Transform(new Point(8.4, -.6)),
            half - side * (top * .5 + 3.6), hip - side * top
        };
        return Smooth(q, 0, q.Length - 1, true);
    }

    void DrawTail(DrawingContext dc, Coat c, Brush patch, Brush tip, Point from)
    {
        var at = new Point[Links + 1];
        at[0] = from;
        for (int i = 0; i < Links; i++)
            at[i + 1] = at[i] + new Vector(Math.Cos(tail[i] * Math.PI / 180), Math.Sin(tail[i] * Math.PI / 180)) * (dog ? 6.6 : 10.5);
        for (int i = 1; i <= Links; i++) at[i].Y = Math.Min(at[i].Y, Math.Abs(p[Rot]) > 60 || mood == Mood.Held || mood == Mood.Jump ? 99 : -7); // lies on the ground, not in it
        // thick at the root, full in the middle, soft point at the end
        var width = dog ? new[] { 6.5, 8, 9.4, 10.4, 10.2, 8.4, 5 } : new[] { 8.5, 7.4, 7, 7.2, 7.4, 6.6, 4.4 }; // a dog has a plume
        var q = new Point[2 * Links + 3];
        for (int i = 0; i <= Links; i++)
        {
            Vector d = at[Math.Min(Links, i + 1)] - at[Math.Max(0, i - 1)];
            d.Normalize();
            var n = new Vector(-d.Y, d.X) * width[i];
            q[i] = at[i] + n; q[2 * Links + 2 - i] = at[i] - n;
            if (i == Links) q[Links + 1] = at[i] + d * 4.5;
        }
        var shape = Smooth(q, 0, q.Length - 1, true);
        dc.DrawGeometry(null, Outline, shape);
        dc.DrawGeometry(patch, null, shape);
        dc.PushClip(shape);
        dc.DrawGeometry(null, Palette.Pen(tip, 22), Smooth(at, Links - 1, Links, false));
        dc.Pop();
    }

    // a curve through the points first..last; its ends follow the points beyond them
    static Geometry Smooth(Point[] at, int first, int last, bool closed)
    {
        int n = at.Length;
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var x = g.Open())
        {
            x.BeginFigure(at[first], closed, closed);
            for (int i = first; i < last + (closed ? 1 : 0); i++)
            {
                Point a = at[i % n], b = at[(i + 1) % n];
                Point before = closed ? at[(i + n - 1) % n] : at[Math.Max(0, i - 1)], after = closed ? at[(i + 2) % n] : at[Math.Min(n - 1, i + 2)];
                x.BezierTo(a + (b - before) / 6, b - (after - a) / 6, b, true, true);
            }
        }
        g.Freeze();
        return g;
    }

    // an egg: pear > 0 is narrower at the top
    static Geometry Blob(double w, double h, double pear)
    {
        const double k = .58;
        double top = w * (1 - pear);
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new Point(0, -h), true, true);
            x.BezierTo(new Point(top * k, -h), new Point(w, -h * k), new Point(w, h * .1), true, true);
            x.BezierTo(new Point(w, h * .75), new Point(w * .68, h), new Point(0, h), true, true);
            x.BezierTo(new Point(-w * .68, h), new Point(-w, h * .75), new Point(-w, h * .1), true, true);
            x.BezierTo(new Point(-w, -h * k), new Point(-top * k, -h), new Point(0, -h), true, true);
        }
        g.Freeze();
        return g;
    }

    static readonly Brush Tear = Palette.Brush("#CC8CCBF0");
    void Face(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(p[LookX], p[LookY]));
        double blink = t % 4.1 < .22 ? Math.Abs(Math.Cos(t % 4.1 / .22 * Math.PI)) : 1, open = Math.Max(0, p[Eye]) * blink * (1 - Math.Min(1, Math.Max(0, p[Smile])));
        double big = (dog ? .9 : 1) * (1 + .22 * p[Wide]), apart = dog ? 18 : 16;
        foreach (double x in new[] { -apart, apart })
        {
            dc.DrawEllipse(dark || dog ? DimBlush : Blush, null, new Point(x * (dog ? 1.27 : 1.62), dog ? 9.5 : 8.5), dog ? 6 : 7.5, dog ? 4.2 : 5);
            if (Brain.Size >= .5 && !dark && !dog) foreach (double d in new[] { -2.5, 1.5 }) dc.DrawLine(BlushLine, new Point(x * 1.62 + d + 1, 6.8), new Point(x * 1.62 + d - .6, 10));
            if (mood == Mood.Dizzy || mood == Mood.Pull && Effort > .75) // > <
            {
                double s = x < 0 ? 1 : -1;
                dc.DrawLine(lid, new Point(x - 4.5 * s, -5.5), new Point(x + 4 * s, -1));
                dc.DrawLine(lid, new Point(x + 4 * s, -1), new Point(x - 4.5 * s, 3.5));
            }
            else if (Cry)
            {
                // squeezed shut, and it runs down
                double down = .5 + .5 * Math.Sin(step * .5 + t * 6 * (mood == Mood.Run ? 0 : 1) + x);
                dc.DrawGeometry(null, lid, Palette.Shape(x < 0 ? "M-23,-3 C-19,3 -13,3 -9.5,-1" : "M23,-3 C19,3 13,3 9.5,-1"));
                dc.DrawGeometry(Tear, null, Palette.Shape(x < 0 ? "M-20,1.5 C-22,9 -23,16 -21,23 C-19,26 -14,26 -13,22 C-13,15 -13,8 -13.5,1.5Z" : "M20,1.5 C22,9 23,16 21,23 C19,26 14,26 13,22 C13,15 13,8 13.500,1.5Z"));
                dc.DrawEllipse(Tear, null, new Point(x * (1.2 + .5 * down), 22 + 9 * down), 2.4, 3);
            }
            else if (open > .25)
            {
                double ry = 6.8 * big * open;
                if (iris != null)
                {
                    // round coloured eyes with a big soft pupil, like the cat on the photo
                    dc.DrawEllipse(iris, DarkEdge, new Point(x, -1), 8.6 * big, 8.8 * big * open);
                    dc.DrawEllipse(EyeB, null, new Point(x + p[LookX] * .14, -1), 5.6 * big, Math.Min(ry, 6.4 * big * open));
                }
                else dc.DrawEllipse(EyeB, null, new Point(x, -1), 6 * big, ry);
                dc.DrawEllipse(White, null, new Point(x - 1.6 * big, -1 - ry * .42), 2.2 * big, 2.2 * big * open);
                dc.DrawEllipse(White, null, new Point(x + 2.2 * big, -1 + ry * .4), 1.1, 1.1 * open);
            }
            else
            {
                double up = p[Smile] > .5 ? -6 : 5;
                var arc = new PathFigure(new Point(x - 6.5, -1 - up * .3), new[] { new BezierSegment(new Point(x - 4, -1 + up), new Point(x + 4, -1 + up), new Point(x + 6.5, -1 - up * .3), true) }, false);
                dc.DrawGeometry(null, lid, new PathGeometry(new[] { arc }));
            }
        }
        double yawn = Math.Min(1.1, p[Yawn]);
        if (dog)
        {
            if (yawn > .15) dc.DrawEllipse(MouthRed, Fine, new Point(0, 14 + 7 * yawn), 8 * yawn, 8.5 * yawn);
            else if (mood == Mood.Happy || mood == Mood.Nuzzle || mood == Mood.Run || mood == Mood.Roll) { dc.DrawGeometry(MouthRed, Fine, Grin); dc.DrawGeometry(TongueC, Fine, Tongue); }
            else if (p[Wide] > .75) dc.DrawEllipse(MouthRed, Fine, new Point(0, 17), 3.4, 4);
            else dc.DrawGeometry(null, Fine, Lips);
            dc.DrawGeometry(NoseBrown, null, BigNose);
            dc.DrawEllipse(NoseShine, null, new Point(-2.4, 5), 2.2, 1.1);
            if (extra == Extra.Glasses) dc.DrawGeometry(Glass, Palette.Pen(Palette.Solid(extraColor), 2.6), Frames);
            dc.Pop(); return;
        }
        dc.DrawGeometry(dark ? DarkNose : Ink, null, Nose);
        if (Cry) dc.DrawEllipse(Palette.Brush("#C8505A"), Fine, new Point(0, 14), 6, 4.5);
        else if (yawn > .15) dc.DrawEllipse(Palette.Brush("#C8505A"), Fine, new Point(0, 9 + 8 * yawn), 8 * yawn, 9 * yawn);
        else if (p[Wide] > .75) dc.DrawEllipse(Palette.Brush("#E9777F"), Fine, new Point(0, 12), 3.2, 4);
        else dc.DrawGeometry(null, dark ? PaleFine : Fine, Mouth);
        if (extra == Extra.Glasses) { dc.DrawGeometry(Glass, Palette.Pen(Palette.Solid(extraColor), 2.6), Frames); }
        dc.Pop();
    }

    public static FormattedText Words(string s, double size)
    {
        return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, Ink); // the newer form that also takes the pixel density is missing before .NET 4.6.2
    }
}
