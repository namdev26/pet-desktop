using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

public enum Rank { Junk, Common, Good, Rare, Legend }

// Something that can hang on the hook, and how it is drawn.
public class Species
{
    public string Name, Say; public Rank Rank; public double Least, Most; // kg
    public string A, B; public double Long = 1, High = 1; public string Mark = "", Extra = "", Shape; // Shape: a drawing of its own, for things that are no fish
    public int Worth { get { return Rank == Rank.Junk ? 1 : Rank == Rank.Common ? 3 : Rank == Rank.Good ? 8 : Rank == Rank.Rare ? 30 : 120; } }

    static Species F(string name, Rank r, double least, double most, string a, string b, double l, double h, string mark, string extra, string say) { return new Species { Name = name, Rank = r, Least = least, Most = most, A = a, B = b, Long = l, High = h, Mark = mark, Extra = extra, Say = say }; }
    static Species T(string name, string shape, string say) { return new Species { Name = name, Rank = Rank.Junk, Least = .05, Most = .6, Shape = shape, Say = say }; }

    // The order is the order in the book. Saved by name.
    public static readonly Species[] All =
    {
        F("Cá lòng tong", Rank.Common, .02, .1, "#A9D3E8", "#E9F6FB", .8, .62, "line", "", "Nhỏ mà có võ"),
        F("Cá rô", Rank.Common, .1, .6, "#8FA86B", "#DDE5B8", .9, 1.05, "bars", "spiky", "Rô chiên giòn~"),
        F("Cá diếc", Rank.Common, .1, .8, "#C9B27A", "#F3E9C6", .95, 1, "scales", "", "Nấu canh là hết bài"),
        F("Cá bống", Rank.Common, .05, .3, "#B98A62", "#EBD3B4", .9, .7, "spots", "", "Kho tiêu đi!"),
        F("Cá trê", Rank.Common, .3, 2.5, "#6E6A74", "#CFC8C6", 1.1, .72, "", "whiskers", "Râu dài hơn tui luôn"),
        F("Cá chép", Rank.Common, .5, 4, "#E39A4E", "#FBE3B8", 1.05, 1, "scales", "whiskers", "Chưa kịp hoá rồng"),
        F("Cá lóc", Rank.Good, .5, 5, "#5F7358", "#DCE3C8", 1.2, .72, "bars", "", "Nướng trui thôi!"),
        F("Cá hồng", Rank.Good, .5, 6, "#EE8296", "#FFE0E2", 1, 1.05, "", "spiky", "Hồng cả buổi chiều"),
        F("Cá thu lương", Rank.Good, 1, 9, "#4E7FB0", "#E4F0F8", 1.25, .7, "waves", "", "Thu thì có, lương thì chưa"),
        F("Cá ngủ nướng", Rank.Good, .8, 5, "#A694D6", "#EDE6FB", 1, .95, "", "sleepy", "Đừng gọi, 5 phút nữa thôi"),
        F("Cá nóc cục súc", Rank.Good, .2, 2, "#F2C94F", "#FFF6D8", .82, 1.45, "spots", "spikes", "Đụng vô là phồng"),
        F("Cá deadline", Rank.Rare, 2, 15, "#D9534A", "#FFD9CF", 1.15, .9, "bars", "angry", "Nó dí mình thì có!"),
        F("Cá trăng rằm", Rank.Rare, 1, 12, "#F6E3A0", "#FFFBEA", 1, 1.2, "", "glow", "Sáng cả góc bàn"),
        F("Cá cà phê sữa", Rank.Rare, 1, 8, "#8A5B3F", "#F3DFC3", 1, 1, "swirl", "", "Tỉnh ngủ liền"),
        F("Cá wifi", Rank.Rare, .5, 6, "#58B7B0", "#E0F7F4", 1, .95, "wifi", "", "Full vạch luôn!"),
        F("Cá thứ Sáu", Rank.Legend, 10, 60, "#FF9A62", "#FFE9B8", 1.2, 1.05, "waves", "crown", "CUỐI TUẦN RỒI!!!"),
        F("Cá thưởng Tết", Rank.Legend, 8, 88, "#D8322F", "#FFE07A", 1.15, 1.1, "coins", "crown", "Tháng 13 là có thật!"),
        T("Chiếc dép", "slipper", "Còn một chiếc nữa đâu?"),
        T("USB cũ", "usb", "Có 3 file tên final"),
        T("Deadline tuần trước", "paper", "Thả lại xuống nước đi..."),
        T("Đơn xin nghỉ phép", "letter", "Ký chưa sếp ơi?"),
        T("Ly trà sữa rỗng", "cup", "Còn 2 cục trân châu"),
        T("Phím Esc", "key", "Hèn gì thoát hông được"),
    };
    public static Species Find(string name) { return All.FirstOrDefault(s => s.Name == name); }

    static Brush B1(string c) { var b = new SolidColorBrush(Art.C(c)); b.Freeze(); return b; }
    static readonly Brush Ink = B1("#7B4030"), Eye = B1("#43201A"), White = B1("#FFFFFF"), Gold = B1("#FFD35C"), Glow = B1("#55FFF3B0"), Pink = B1("#88FF9696");
    static Pen P(Brush b, double w) { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    static readonly Pen Edge = P(Ink, 2.2), Fine = P(Ink, 1.5);
    static Geometry G(string s) { var g = Geometry.Parse(s); g.Freeze(); return g; }
    static readonly Geometry Body = G("M-27,0 C-23,-12 -8,-15 5,-12 C14,-10 20,-5 24,-2 C20,6 12,11 3,12 C-9,14 -23,11 -27,0Z"), Belly = G("M-27,1 C-15,5 10,6 24,-1 C20,7 12,11 3,12 C-9,14 -23,11 -27,1Z"),
        TailFin = G("M20,-2 C26,-5 31,-13 38,-13 C35,-6 35,3 38,10 C31,9 26,3 20,0Z"), TopFin = G("M-8,-12 C-4,-21 8,-22 13,-14 L8,-10 L-8,-11Z"), Spiky = G("M-12,-12 L-9,-20 L-5,-14 L-1,-22 L3,-14 L8,-20 L12,-9Z"), SideFin = G("M-6,3 C-2,1 5,3 6,8 C1,10 -5,8 -6,3Z"),
        Bars = G("M-12,-15 L-10,13 M-1,-15 L0,13 M10,-13 L10,11"), Scales = G("M-8,-7 q4,4 0,8 M0,-8 q4,4 0,8 M8,-7 q4,4 0,8 M-4,0 q4,4 0,8 M4,0 q4,4 0,8 M12,-1 q3,3 0,6"), Waves = G("M-12,-7 q4,-4 8,0 t8,0 t8,0 M-10,0 q4,-4 8,0 t8,0 t8,0"),
        Swirl = G("M8,0 C8,-7 -5,-8 -6,0 C-7,7 4,7 4,1 C4,-3 -2,-3 -2,1"), Wifi = G("M-8,-3 C-4,-9 8,-9 12,-3 M-4,1 C-1,-3 5,-3 8,1"), Whisk = G("M-26,3 C-32,4 -34,8 -35,12 M-24,5 C-28,8 -29,12 -28,15"), Crown = G("M-7,0 L-9,-10 L-4,-5 L0,-12 L4,-5 L9,-10 L7,0Z"),
        Spikes = G("M-18,-9 L-22,-15 M-8,-14 L-9,-21 M4,-13 L6,-20 M13,-8 L18,-14 M-18,9 L-22,14 M-7,13 L-8,20 M5,12 L7,18"), Angry = G("M-22,-9 L-13,-6");
    static readonly Dictionary<string, Tuple<string, string>[]> Things = new Dictionary<string, Tuple<string, string>[]>
    {
        { "slipper", new[] { Tuple.Create("#6FA8DC", "M-26,8 C-29,1 -24,-5 -14,-6 L12,-8 C22,-9 28,-3 26,4 C25,9 18,11 8,11 L-18,12 C-23,12 -25,11 -26,8Z"), Tuple.Create("#F2E2B8", "M-6,-7 C-4,-17 10,-18 14,-8 L9,-6 C7,-11 1,-11 -1,-6Z") } },
        { "usb", new[] { Tuple.Create("#C9CED6", "M12,-6 L25,-6 L25,6 L12,6Z"), Tuple.Create("#5B6C8F", "M-24,-9 C-26,-9 -27,-8 -27,-6 L-27,6 C-27,8 -26,9 -24,9 L12,9 L12,-9Z"), Tuple.Create("#F2D16B", "M-20,-4 L-4,-4 L-4,4 L-20,4Z") } },
        { "paper", new[] { Tuple.Create("#FFFDF5", "M-17,-17 L10,-19 L18,-10 L16,16 L-15,18Z"), Tuple.Create("#E46A5E", "M-10,-9 L6,-10 L6,-6 L-10,-5Z M-10,-1 L11,-2 L11,1 L-10,2Z M-10,6 L8,5 L8,8 L-10,9Z") } },
        { "letter", new[] { Tuple.Create("#FFF3D6", "M-24,-14 L24,-14 L24,14 L-24,14Z"), Tuple.Create("#FFE3A3", "M-24,-14 L24,-14 L0,5Z"), Tuple.Create("#E9707A", "M-4,1 C-4,-4 4,-4 4,1 C4,6 -4,6 -4,1Z") } },
        { "cup", new[] { Tuple.Create("#FBEBD6", "M-13,-10 L13,-10 L9,18 L-9,18Z"), Tuple.Create("#C98F5A", "M-10.5,8 L10.5,8 L9,18 L-9,18Z"), Tuple.Create("#8CC7B5", "M-16,-15 L16,-15 L15,-9 L-15,-9Z"), Tuple.Create("#F28A9A", "M3,-15 L8,-29 L12,-28 L7,-15Z"), Tuple.Create("#5A3426", "M-6,14 a2.4,2.4 0 1 0 .1,0Z M4,13 a2.4,2.4 0 1 0 .1,0Z") } },
        { "key", new[] { Tuple.Create("#8C93A3", "M-18,-12 L18,-12 L21,15 L-21,15Z"), Tuple.Create("#E9EDF3", "M-14,-15 L14,-15 L16,8 L-16,8Z") } },
    };

    // About 60 wide, (0, 0) in the middle.
    // mirrored: the picture around it is, writing has to be turned back
    public void Draw(DrawingContext dc, bool mirrored = false)
    {
        if (Shape != null)
        {
            foreach (var part in Things[Shape]) dc.DrawGeometry(B1(part.Item1), Edge, G(part.Item2));
            if (Shape == "key") { var t = Rig.Words("Esc", 11); dc.PushTransform(new ScaleTransform(mirrored ? -1 : 1, 1)); dc.DrawText(t, new Point(-t.Width / 2, -11)); dc.Pop(); }
            return;
        }
        if (Extra == "glow") dc.DrawEllipse(Glow, null, new Point(2, 0), 36, 27);
        if (Extra == "crown") dc.DrawEllipse(Glow, null, new Point(2, 0), 40, 28);
        Brush a = B1(A), b = B1(B);
        Pen mark = P(B1(Mark == "coins" ? "#FFE07A" : Mix(A)), 2.4);
        dc.PushTransform(new ScaleTransform(Long * .92, High * .92));
        dc.DrawGeometry(a, Edge, TailFin);
        dc.DrawGeometry(a, Edge, Extra == "spiky" ? Spiky : TopFin);
        if (Extra == "spikes") dc.DrawGeometry(null, Edge, Spikes);
        dc.DrawGeometry(a, Edge, Body);
        dc.PushClip(Body);
        dc.DrawGeometry(b, null, Belly);
        if (Mark == "bars") dc.DrawGeometry(null, P(B1(Mix(A)), 4), Bars);
        if (Mark == "scales") dc.DrawGeometry(null, mark, Scales);
        if (Mark == "waves") dc.DrawGeometry(null, mark, Waves);
        if (Mark == "swirl") dc.DrawGeometry(null, P(B1("#F3DFC3"), 3), Swirl);
        if (Mark == "wifi") { dc.DrawGeometry(null, P(White, 2.6), Wifi); dc.DrawEllipse(White, null, new Point(2, 5), 2, 2); }
        if (Mark == "line") dc.DrawLine(P(B1("#6FA9C9"), 2.4), new Point(-14, -1), new Point(22, -2));
        if (Mark == "spots") foreach (var p in new[] { new Point(-4, -7), new Point(5, -4), new Point(13, -5), new Point(0, 1), new Point(9, 3) }) dc.DrawEllipse(B1(Mix(A)), null, p, 2.2, 2.2);
        if (Mark == "coins") foreach (var p in new[] { new Point(-3, -5), new Point(7, -2), new Point(0, 5) }) dc.DrawEllipse(Gold, Fine, p, 3.4, 3.4);
        dc.Pop();
        dc.DrawGeometry(null, Edge, Body);
        dc.DrawGeometry(a, Fine, SideFin);
        dc.Pop();
        double ex = -17 * Long * .92, ey = -3 * High * .92;
        if (Extra == "sleepy") dc.DrawGeometry(null, P(Eye, 2), G("M-20,-3 q3,3 6,0"));
        else { dc.DrawEllipse(Eye, null, new Point(ex, ey), 3.1, 3.5); dc.DrawEllipse(White, null, new Point(ex - 1, ey - 1.3), 1.2, 1.2); }
        dc.DrawEllipse(Pink, null, new Point(ex + 4, ey + 6), 3.2, 2);
        if (Extra == "whiskers") dc.DrawGeometry(null, Fine, Whisk);
        if (Extra == "angry") dc.DrawGeometry(null, P(Eye, 2.2), Angry);
        if (Extra == "crown") { dc.PushTransform(new MatrixTransform(.95, -.2, .2, .95, -11, -13 * High)); dc.DrawGeometry(Gold, Fine, Crown); dc.Pop(); }
    }
    static string Mix(string c) { var x = Art.C(c); return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", (int)(x.R * .74), (int)(x.G * .7), (int)(x.B * .7)); }

    public static string Kilos(double kg) { return kg < 1 ? Math.Round(kg * 1000) + " g" : kg.ToString(kg < 10 ? "0.0" : "0", CultureInfo.InvariantCulture).Replace('.', ',') + " kg"; }
}

// The rules of fishing. All it knows of the user is whether the keyboard or the mouse was touched just now, never which key.
// It counts the time somebody works, not the strokes: hammering the keys catches nothing more.
public class Angler
{
    public enum Doing { Waiting, Bite, Landed }
    public class Entry { public int Count; public double Best; }

    public Doing Now { get; private set; }
    public Species Catch { get; private set; } // on the hook, or just landed
    public double Weight { get; private set; }
    public bool Record { get; private set; }
    public int Dried; // dried fish, the money
    public int Today; // caught since the app was started
    public readonly Dictionary<string, Entry> Book = new Dictionary<string, Entry>();
    public readonly HashSet<Outfit> Owned = new HashSet<Outfit>();
    readonly Dictionary<string, int> moved = new Dictionary<string, int>(); // given to me, less what I gave away or paid with. The book only counts what was caught.
    public Action Bites = delegate { }, Lands = delegate { };
    public double Since; // in this state

    readonly Random rnd;
    double line, need; // how long the line has been in, and how long this fish takes
    double pull, heavy;
    double idle, shift; // nobody there for so long; at work without a break for so long

    public int Stock(string fish) { Entry e; int m; return Math.Max(0, (Book.TryGetValue(fish, out e) ? e.Count : 0) + (moved.TryGetValue(fish, out m) ? m : 0)); }
    public void Move(string fish, int by) { int m; moved.TryGetValue(fish, out m); moved[fish] = m + by; }
    public bool Enough(Wardrobe w) { return w.Price.All(p => Stock(p.Key) >= p.Value); }
    public bool Buy(Wardrobe w)
    {
        if (Owned.Contains(w.Kind) || !Pay(w)) return false;
        Owned.Add(w.Kind);
        return true;
    }
    public bool Pay(Wardrobe w)
    {
        if (!Enough(w)) return false;
        foreach (var p in w.Price) Move(p.Key, -p.Value);
        return true;
    }
    // Clothes on their way to a friend: "skin|Pirate". had: they were there already, then it is the fish they cost.
    public static string PackClothes(Wardrobe w) { return "skin|" + w.Kind; }
    public bool UnpackClothes(string text, out Wardrobe w, out bool had)
    {
        var p = (text ?? "").Split('|'); Outfit o; w = null; had = false;
        if (p.Length != 2 || p[0] != "skin" || !Enum.TryParse(p[1], out o) || (w = Wardrobe.Of(o)) == null) return false;
        had = !Owned.Add(o);
        if (had) foreach (var f in w.Price) Move(f.Key, f.Value);
        return true;
    }
    // A present on its way: "Cá rô|5".
    public static string Pack(string fish, int n) { return fish + "|" + n; }
    public bool Unpack(string text, out string fish, out int n)
    {
        var p = (text ?? "").Split('|'); fish = p[0]; n = 0;
        if (p.Length != 2 || Species.Find(fish) == null || !int.TryParse(p[1], out n) || n < 1 || n > Largest) return false;
        Move(fish, n);
        return true;
    }
    public const int Largest = 99; // present

    public Angler(Random rnd) { this.rnd = rnd; Cast(); }

    public bool Tired { get { return shift > 3600; } } // an hour without a break
    public double Calm { get { return Math.Max(0, Math.Min(1, (idle - 20) / 60)); } } // the water, while nobody works
    public double Pulled { get { return Math.Min(1, pull / heavy); } }
    double calmest; // the best moment of this cast
    public double Nibble { get { return Now == Doing.Waiting ? Math.Max(0, (line / need - .9) / .1) : 0; } } // something is sniffing at the bait

    // about a minute from fish to fish
    void Cast() { Now = Doing.Waiting; Since = 0; line = 0; need = 32 + 40 * rnd.NextDouble(); calmest = 0; Catch = null; }

    public void Step(double dt, bool touched)
    {
        Since += dt;
        idle = touched ? 0 : idle + dt;
        bool working = idle < 4;
        if (idle > 180) shift = 0; else if (working) shift += dt;
        calmest = Math.Max(calmest, Calm);
        if (Now == Doing.Waiting)
        {
            line += dt * (working ? 1 : .45) * (Tired ? .3 : 1);
            if (line < need) return;
            Pick();
            Now = Doing.Bite; Since = 0; pull = 0;
            Bites();
        }
        else if (Now == Doing.Bite)
        {
            // Whatever is done at the desk reels it in. It stays on the hook until somebody is back.
            if (working) pull += dt * 1.7;
            if (pull < heavy || Since < 2.5) return;
            Entry e;
            if (!Book.TryGetValue(Catch.Name, out e)) Book[Catch.Name] = e = new Entry();
            Record = Weight > e.Best;
            e.Count++; e.Best = Math.Max(e.Best, Weight);
            Dried += Catch.Worth; Today++;
            Now = Doing.Landed; Since = 0;
            Lands();
        }
        else if (Since > (Catch.Rank >= Rank.Rare ? 9 : 5.5)) Cast();
    }

    // The angler of a friend, seen from here: nothing is decided, only what they caught is shown.
    public void Follow(Species caught, int today)
    {
        Today = today;
        if (caught == null) return;
        Catch = caught; Now = Doing.Bite; Since = 0; pull = 0; heavy = 1;
    }
    public void StepAlong(double dt)
    {
        Since += dt;
        if (Now == Doing.Bite) { pull = Since / 4; if (Since > 4) { Now = Doing.Landed; Since = 0; } }
        else if (Now == Doing.Landed && Since > (Catch.Rank >= Rank.Rare ? 9 : 5.5)) Cast();
    }

    void Pick()
    {
        // a quiet pond brings the rare ones closer
        double r = rnd.NextDouble(), luck = 1 + 3 * calmest;
        var rank = r < .0004 * luck ? Rank.Legend : r < .0075 * luck ? Rank.Rare : r < .0075 * luck + .2 ? Rank.Good : r > .87 ? Rank.Junk : Rank.Common;
        var some = Species.All.Where(s => s.Rank == rank).ToArray();
        Catch = some[rnd.Next(some.Length)];
        Weight = Catch.Least + (Catch.Most - Catch.Least) * Math.Pow(rnd.NextDouble(), 2.2); // big ones are seldom
        heavy = 6 + 5 * (int)Catch.Rank + 6 * rnd.NextDouble();
    }

    // "dried 12", then one line per kind: count, best, name
    public string Save() { return "dried " + Dried + string.Concat(Book.Select(b => "\n" + b.Value.Count + " " + b.Value.Best.ToString("0.###", CultureInfo.InvariantCulture) + " " + b.Key)) + string.Concat(moved.Where(m => m.Value != 0).Select(m => "\nmoved " + m.Value + " " + m.Key)) + string.Concat(Owned.Select(o => "\nown " + o)); }
    public void Load(string text)
    {
        foreach (var l in text.Split('\n'))
        {
            var p = l.Trim().Split(new[] { ' ' }, 3); int n; double best;
            if (p.Length == 2 && p[0] == "dried" && int.TryParse(p[1], out n)) Dried = Math.Max(0, n);
            else if (p.Length == 3 && p[0] == "moved" && int.TryParse(p[1], out n) && Species.Find(p[2]) != null) moved[p[2]] = n;
            else if (p.Length == 2 && p[0] == "own") { Outfit o; if (Enum.TryParse(p[1], out o) && Wardrobe.Of(o) != null) Owned.Add(o); }
            else if (p.Length == 3 && int.TryParse(p[0], out n) && n > 0 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out best) && Species.Find(p[2]) != null) Book[p[2]] = new Entry { Count = n, Best = best };
        }
    }
}

// Rod, line and float, moved by forces: the rod bends under what pulls at it and springs back, the line has weight
// and swings, the float rides on the water. Units and places like in Pond.
public class Tackle
{
    const int N = 15; // points of the line
    const double Length = 112, G = 900, Surface = 197, Home = 250;
    readonly Point[] at = new Point[N], was = new Point[N];
    double angle = -50, turning; // of the grip, in degrees, and its speed
    double bend = 8, bendV, whip, whipV; // the rod sways as a whole, and trembles near the tip
    double line = 100; // how much is out
    public Point Float; Vector floatV;
    public bool Wet { get; private set; }
    double dip, dipV, t, crank, noise, noiseTo, pump, fishTurn;
    Angler.Doing last; bool begun, thrown;
    public class Drop { public Point At; public Vector V; public double Age; }
    public class Ripple { public double X, Age, Size; }
    public readonly List<Drop> Drops = new List<Drop>();
    public readonly List<Ripple> Ripples = new List<Ripple>();
    readonly Random rnd = new Random(7);

    public double Lean { get; private set; } // of the cat, in degrees, backwards is negative
    public Point Hand { get { return new Point(140 + Lean * .9 + 2.2 * Math.Cos(angle * Math.PI / 180), 171 + (angle + 50) * .09); } }
    public double Crank { get { return crank; } }
    public Point[] Line { get { return at; } }
    public double FishTurn { get { return fishTurn; } }
    // what the cat keeps its eyes on, seen from its face
    public Vector Look { get { return (last == Angler.Doing.Landed || !Wet ? at[N - 1] : Float) - new Point(120, 122); } }

    static double Cos(double a) { return Math.Cos(a * Math.PI / 180); }
    static double Sin(double a) { return Math.Sin(a * Math.PI / 180); }

    // A point on the rod, 0 the grip, 1 the tip.
    public Point Rod(double s)
    {
        var along = new Vector(Cos(angle), Sin(angle)); var across = new Vector(-along.Y, along.X);
        double off = bend * s * s * (1.35 - .35 * s) + whip * s * s * (1 - 1.3 * s) * 2;
        return Hand + along * (Length * s - bend * bend / Length * .55 * s * s * s) + across * off;
    }

    public void Step(double dt, Angler a)
    {
        for (double left = Math.Min(dt, .1); left > 1e-6; left -= .004) Move(Math.Min(.004, left), a);
    }

    void Move(double h, Angler a)
    {
        t += h;
        if (!begun)
        {
            begun = true; last = a.Now; thrown = true; Wet = true; Float = new Point(Home, Surface);
            var tip0 = Rod(1);
            for (int i = 0; i < N; i++) at[i] = was[i] = tip0 + (Float - tip0) * (i / (N - 1.0));
        }
        if (a.Now != last)
        {
            if (a.Now == Angler.Doing.Bite) { Splash(Float.X, 5); dipV += 260; bendV += 260; }
            if (a.Now == Angler.Doing.Landed) { Splash(Float.X, 12); Wet = false; for (int i = 0; i < N; i++) was[i] = at[i] + new Vector(-.1, 1.1) * (i / (N - 1.0)); }
            if (a.Now == Angler.Doing.Waiting) { thrown = false; Wet = false; }
            last = a.Now;
        }
        if (rnd.NextDouble() < h * 3.2) noiseTo = rnd.NextDouble();
        noise += (noiseTo - noise) * (1 - Math.Exp(-h * 5));

        bool casting = a.Now == Angler.Doing.Waiting && !Wet;
        double want = -50 + 1.3 * Math.Sin(t * .8), lean = 0, pull = .05, stiff = 9, damp = .75; // breathing
        if (casting)
        {
            // back, a breath, and a flick from the wrist
            double c = a.Since;
            if (c < .62) { want = -104; lean = -7; stiff = 8; } else if (c < .98) { want = -33; lean = 4; stiff = 19; damp = .95; } else { want = -45; stiff = 7; damp = 1; }
            if (!thrown && c >= .76)
            {
                thrown = true;
                Float = at[N - 1];
                const double fly = .92;
                floatV = new Vector((Home - Float.X) / fly, (Surface - Float.Y - .5 * G * fly * fly) / fly);
            }
        }
        else if (a.Now == Angler.Doing.Bite)
        {
            // Pulls up slowly, gives in quickly while it reels. The fish has a say in it.
            double cycle = t * .85 % 1, up = cycle < .68 ? Smooth(cycle / .68) : 1 - Smooth((cycle - .68) / .32);
            pump += (up - pump) * (1 - Math.Exp(-h * 14));
            want = -58 - 15 * pump + 7 * noise; lean = -3 - 6 * pump + 3 * noise; stiff = 11;
            pull = Math.Min(1, a.Since * 2.4) * (.62 + .5 * noise + .22 * pump);
            crank += h * (cycle > .68 ? 900 : 220);
        }
        else if (a.Now == Angler.Doing.Landed) { want = a.Since < .45 ? -66 : -56 + 1.5 * Math.Sin(t * 1.3); lean = a.Since < .5 ? -6 : 0; pull = .3; stiff = 7; damp = 1; if (a.Since < .7) crank += h * 1300; }
        Lean += (lean - Lean) * (1 - Math.Exp(-h * 7));

        double torque = stiff * stiff * (want - angle) - 2 * damp * stiff * turning;
        turning += torque * h; angle += turning * h;

        // the rod: loaded by the line at its tip, left behind when the hand moves
        var tip = Rod(1);
        var across = new Vector(-Sin(angle), Cos(angle));
        Vector d = at[1] - tip; if (d.Length > .01) d.Normalize();
        double load = pull * Math.Max(-.2, d * across), rest = 12 + 60 * load, jerk = torque * Math.PI / 180 * Length;
        bendV += (14.5 * 14.5 * (rest - bend) - 2 * .13 * 14.5 * bendV - jerk * .3) * h; bend += bendV * h;
        whipV += (41 * 41 * (-whip) - 2 * .09 * 41 * whipV - jerk * .22 + (a.Now == Angler.Doing.Bite ? 5200 * (rnd.NextDouble() - .5) : 0)) * h; whip += whipV * h;
        bend = Math.Max(-46, Math.Min(64, bend)); whip = Math.Max(-16, Math.Min(16, whip));
        tip = Rod(1);

        // the far end of the line
        if (Wet)
        {
            double wave = 1.5 * Math.Sin(t * 1.7) + .8 * Math.Sin(t * 2.9 + 1);
            if (a.Now == Angler.Doing.Bite)
            {
                double to = Home - 26 * a.Pulled + 30 * (noise - .5) + 9 * Math.Sin(t * 2.3);
                Float.X += (to - Float.X) * (1 - Math.Exp(-h * 4.5));
                dip += (15 - dip) * (1 - Math.Exp(-h * 9));
                if (rnd.NextDouble() < h * 5) Splash(Float.X, 1);
                line = (Float - tip).Length * 1.002;
            }
            else
            {
                if (a.Nibble > 0 && rnd.NextDouble() < h * (.8 + 1.8 * a.Nibble)) { dipV += 45 + 75 * rnd.NextDouble(); Ripples.Add(new Ripple { X = Float.X, Size = .7 }); }
                Float.X += (Home + 5 * Math.Sin(t * .37) + 2 * Math.Sin(t * .91) - Float.X) * (1 - Math.Exp(-h * 1.5));
                dipV += (12.0 * 12 * (0 - dip) - 2 * .2 * 12 * dipV) * h; dip += dipV * h;
                line += ((Float - tip).Length * 1.07 - line) * (1 - Math.Exp(-h * 1.6)); // some slack
                if (rnd.NextDouble() < h * .5) Ripples.Add(new Ripple { X = Float.X, Size = .55 });
            }
            Float.Y = Surface + wave * .8 + dip;
        }
        else if (casting && thrown)
        {
            floatV.Y += G * h; Float += floatV * h;
            line = Math.Max(60, (Float - tip).Length * 1.04);
            if (Float.Y >= Surface && floatV.Y > 0) { Float.Y = Surface; Wet = true; dipV = 210; dip = 0; Splash(Float.X, 8); }
        }
        else if (casting) line += (34 - line) * (1 - Math.Exp(-h * 9));
        else line += (30 - line) * (1 - Math.Exp(-h * 3.2)); // up with it

        // the line: every point falls and is held by its neighbours
        bool free = !Wet && !(casting && thrown);
        double part = line / (N - 1);
        for (int i = 1; i < N; i++)
        {
            Vector v = (at[i] - was[i]) * (free && i == N - 1 ? (a.Now == Angler.Doing.Landed && a.Since < .8 ? .995 : .9988) : .994);
            was[i] = at[i];
            double wind = 14 * Math.Sin(t * .9 + i * .35) + 9 * Math.Sin(t * 2.1 - i * .2);
            at[i] += v + new Vector(wind, G * (free ? .8 : .3)) * (h * h);
        }
        for (int pass = 0; pass < 14; pass++)
        {
            at[0] = tip; if (!free) at[N - 1] = Float - new Vector(0, a.Now == Angler.Doing.Bite ? 0 : 8);
            for (int i = 1; i < N; i++)
            {
                Vector x = at[i] - at[i - 1]; double len = Math.Max(.01, x.Length), off = (len - part) / len;
                double first = i == 1 ? 0 : free && i == N - 1 ? .93 : .5, second = i == N - 1 ? (free ? .07 : 0) : i == 1 ? 1 : .5; // the catch is heavy
                at[i - 1] += x * off * first; at[i] -= x * off * second;
            }
        }
        at[0] = tip; if (!free) at[N - 1] = Float - new Vector(0, a.Now == Angler.Doing.Bite ? 0 : 8);
        if (a.Now == Angler.Doing.Landed)
        {
            // hangs from its mouth and does not like it
            Vector x = at[N - 1] - at[N - 4];
            double strength = Math.Exp(-a.Since * .32), fits = Math.Max(0, Math.Sin(t * 1.9)) * strength;
            fishTurn = Math.Atan2(-x.X, x.Y) * 57.3 * .8 + 17 * fits * Math.Sin(t * 26) + 4 * Math.Sin(t * 2.2);
            if (a.Since < 3 && rnd.NextDouble() < h * 9 * Math.Exp(-a.Since)) Drops.Add(new Drop { At = at[N - 1] + new Vector(rnd.Next(-8, 9), 52), V = new Vector(rnd.Next(-15, 16), 10) });
        }

        for (int i = Drops.Count - 1; i >= 0; i--) { var o = Drops[i]; o.Age += h; o.V.Y += G * h; o.At += o.V * h; if (o.At.Y > Surface + 3 && o.V.Y > 0) { if (o.At.X > 195 && o.At.X < 302) Ripples.Add(new Ripple { X = o.At.X, Size = .35 }); Drops.RemoveAt(i); } }
        for (int i = Ripples.Count - 1; i >= 0; i--) { Ripples[i].Age += h; if (Ripples[i].Age > 1.5) Ripples.RemoveAt(i); }
        if (Ripples.Count > 14) Ripples.RemoveRange(0, Ripples.Count - 14);
    }
    static double Smooth(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }

    void Splash(double x, int drops)
    {
        Ripples.Add(new Ripple { X = x, Size = drops > 3 ? 1.35 : .8 });
        for (int i = 0; i < drops; i++) Drops.Add(new Drop { At = new Point(x + rnd.Next(-5, 6), Surface - 2), V = new Vector(rnd.Next(-70, 71), -rnd.Next(90, 90 + 14 * Math.Min(12, drops + 2))) });
    }
}

// The corner with the pond: the cat with its rod, the bucket, the float.
public static class Pond
{
    public const double W = 330, H = 236, Floor = 206, CatX = 112; // the canvas, and where the cat sits on it
    static Brush B(string c) { var b = new SolidColorBrush(Art.C(c)); b.Freeze(); return b; }
    static Pen P(Brush b, double w) { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    static Geometry G(string s) { var g = Geometry.Parse(s); g.Freeze(); return g; }
    static readonly Brush Ink = B("#7B4030"), Bank = B("#BFD58F"), BankDark = B("#A3BF74"), Water = B("#8FD0E8"), Light = B("#C3E9F5"), Deep = B("#6DB6D6"), Leaf = B("#7DBB62"), Red = B("#E9604F"), White = B("#FFFFFF"), Tin = B("#9FB4C7"), TinDark = B("#7F97AD"), Reed = B("#8A5B3F");
    static readonly Pen Edge = P(Ink, 2.2), Fine = P(Ink, 1.5), Thread = P(B("#A08C80"), 1.1), Ring = P(White, 1.6);
    static readonly Geometry
        Shore = G("M178,206 C166,196 186,184 214,183 C246,179 292,180 314,189 C328,196 322,210 300,214 C262,220 196,219 178,206Z"), Pool = G("M190,203 C184,195 200,189 222,188 C250,185 286,186 304,193 C314,199 306,207 288,209 C256,213 204,213 190,203Z"),
        Pad = G("M282,197 C287,193 298,193 301,197 L292,198 L300,201 C294,204 284,203 282,197Z"), Stem = G("M309,190 C308,176 311,164 309,152 M316,193 C317,182 315,174 318,166"), Cattail = G("M306.5,158 C306.5,146 311.5,146 311.5,158 C311.5,161 306.5,161 306.5,158Z M315.6,171 C315.6,162 320,162 320,171 C320,174 315.6,174 315.6,171Z"),
        Pail = G("M20,176 L54,176 L50,205 C50,208 24,208 24,205Z"), Rim = G("M18,176 C18,170 56,170 56,176 C56,182 18,182 18,176Z"), Handle = G("M19,176 C20,154 54,154 55,176"), Tail = G("M0,0 C-2,-8 -9,-13 -8,-18 C-3,-17 -1,-14 0,-11 C1,-14 4,-17 9,-18 C9,-12 3,-8 2,0Z");
    static readonly string[] Tails = { "#8FA86B", "#EE8296", "#4E7FB0", "#E39A4E", "#A694D6" };

    public static void Draw(DrawingContext dc, Rig rig, Coat coat, Angler a, Tackle k, double t, bool left = false)
    {
        if (left) dc.PushTransform(new ScaleTransform(-1, 1, W / 2, 0)); // the pond on the other side
        bool bite = a.Now == Angler.Doing.Bite, landed = a.Now == Angler.Doing.Landed;
        // water
        dc.DrawGeometry(Bank, Edge, Shore);
        dc.PushTransform(new RotateTransform(1.6 * Math.Sin(t * 1.1), 311, 192));
        dc.DrawGeometry(null, P(Reed, 2.2), Stem); dc.DrawGeometry(Reed, Fine, Cattail);
        dc.Pop();
        dc.DrawGeometry(Water, Fine, Pool);
        dc.PushClip(Pool);
        dc.DrawEllipse(Deep, null, new Point(252, 211), 46, 8);
        for (int i = 0; i < 3; i++) { double q = (t * .16 + i / 3.0) % 1; dc.PushOpacity(Math.Sin(q * Math.PI) * .8); dc.DrawLine(P(Light, 2.2), new Point(200 + i * 34 + 9 * q, 194 + i * 4), new Point(216 + i * 34 + 9 * q, 194 + i * 4)); dc.Pop(); }
        if (bite) { dc.PushOpacity(.3); dc.DrawEllipse(Ink, null, new Point(k.Float.X + 7, 204), 15, 4); dc.Pop(); } // a shadow down there
        foreach (var o in k.Ripples) { double q = o.Age / 1.5, e = 1 - (1 - q) * (1 - q); dc.PushOpacity((1 - q) * .9); dc.DrawEllipse(null, Ring, new Point(o.X, 198), 4 + 25 * o.Size * e, 1.4 + 6.5 * o.Size * e); dc.Pop(); }
        dc.Pop();
        dc.PushTransform(new TranslateTransform(1.6 * Math.Sin(t * .6), .6 * Math.Sin(t * 1.3))); dc.DrawGeometry(Leaf, Fine, Pad); dc.Pop();

        // bucket, fuller with every fish of today
        dc.DrawGeometry(null, Fine, Handle);
        dc.DrawGeometry(TinDark, Edge, Rim);
        for (int i = 0; i < Math.Min(5, (a.Today + 1) / 2); i++) { dc.PushTransform(new MatrixTransform(.9, 0, 0, .9, 26 + i * 5.5, 179 - i % 2 * 2)); dc.PushTransform(new RotateTransform(-22 + i * 11 + 7 * Math.Sin(t * 9 + i * 2) * Math.Max(0, Math.Sin(t * .7 + i * 1.9) - .8) * 5)); dc.DrawGeometry(B(Tails[i]), Fine, Tail); dc.Pop(); dc.Pop(); }
        dc.DrawGeometry(Tin, Edge, Pail);

        // the cat puts its weight into it
        dc.PushTransform(new RotateTransform(k.Lean, CatX - 8, Floor));
        dc.PushTransform(new TranslateTransform(CatX - Art.W / 2, Floor - Art.Floor));
        rig.Draw(dc, coat, false);
        dc.Pop(); dc.Pop();

        // rod: thick at the grip, thin at the tip
        const int M = 14;
        var spine = Enumerable.Range(0, M + 1).Select(i => k.Rod(i / (double)M)).ToArray();
        dc.DrawGeometry(Ink, null, Ribbon(spine, 3.5, 1.5)); dc.DrawGeometry(Wood, null, Ribbon(spine, 2, .5));
        foreach (int i in new[] { 5, 9, 12 }) dc.DrawEllipse(null, Fine, spine[i], 1.7, 1.7); // rings for the line
        var hand = k.Hand;
        Vector up = spine[1] - spine[0]; up.Normalize(); var side = new Vector(-up.Y, up.X);
        dc.DrawLine(P(Ink, 8.6), hand - up * 11, hand + up * 7); dc.DrawLine(P(Cork, 5.4), hand - up * 11, hand + up * 7);
        var reel = hand + up * 15 + side * 6.5;
        dc.DrawLine(Fine, hand + up * 15, reel); dc.DrawEllipse(B("#C9CED6"), Fine, reel, 5.2, 5.2);
        var knob = reel + new Vector(6.5 * Math.Cos(k.Crank / 57.3), 6.5 * Math.Sin(k.Crank / 57.3));
        dc.DrawLine(P(Ink, 2.2), reel, knob); dc.DrawEllipse(Red, Fine, knob, 2.1, 2.1);

        // arm and paw around the grip
        Brush fur = B(string.Format("#{0:X2}{1:X2}{2:X2}", coat.Base.R, coat.Base.G, coat.Base.B));
        var shoulder = new Point(CatX + 9 + k.Lean * .75, Floor - 45);
        var elbow = new Point((shoulder.X + hand.X) / 2 - 1, Math.Max(shoulder.Y, hand.Y) + 5);
        var arm = new PathGeometry(new[] { new PathFigure(shoulder, new[] { new QuadraticBezierSegment(elbow, hand, true) }, false) });
        dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, W, H)), new EllipseGeometry(shoulder, 10, 10)));
        dc.DrawGeometry(null, P(Ink, 15), arm);
        dc.Pop();
        dc.DrawGeometry(null, P(Wardrobe.Cloth(coat.Clothes) ?? fur, 11), arm);
        dc.DrawEllipse(fur, Edge, hand, 6.6, 6);

        // line, and what hangs on it
        var line = k.Line; int last = line.Length - 1;
        dc.DrawGeometry(null, bite ? Taut : Thread, Curve(line));
        if (landed)
        {
            var c = a.Catch; var end = line[last];
            if (c.Rank >= Rank.Rare) for (int i = 0; i < 9; i++) { double w = i * Math.PI * 2 / 9 + t * .6, grow = Math.Min(1, a.Since * 2) * (1 + .1 * Math.Sin(t * 5 + i)); var m = end + new Vector(0, 26); dc.DrawLine(P(Shine, 2.4), m + new Vector(36 * Math.Cos(w), 40 * Math.Sin(w)) * grow, m + new Vector(45 * Math.Cos(w), 50 * Math.Sin(w)) * grow); }
            dc.PushTransform(new TranslateTransform(end.X, end.Y));
            dc.PushTransform(new RotateTransform(k.FishTurn + (c.Shape == null ? 74 : 0)));
            dc.PushTransform(c.Shape == null ? new TranslateTransform(25 * c.Long, 0) : new TranslateTransform(0, 19));
            c.Draw(dc, left);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
        else if (!bite)
        {
            var f = k.Wet ? k.Float : line[last] + new Vector(0, 8);
            Vector hang = line[last] - line[last - 2];
            double tilt = k.Wet ? 7 * Math.Sin(t * 1.3) + (k.Float.X - 250) * .8 : Math.Atan2(-hang.X, hang.Y) * 57.3;
            if (k.Wet) dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, 199.5)));
            dc.PushTransform(new RotateTransform(tilt, f.X, f.Y));
            dc.DrawEllipse(White, Fine, f, 5, 6);
            dc.PushClip(new RectangleGeometry(new Rect(f.X - 9, f.Y - 12, 18, 12))); dc.DrawEllipse(Red, Fine, f, 5, 6); dc.Pop();
            dc.DrawLine(Fine, new Point(f.X, f.Y - 6), new Point(f.X, f.Y - 10));
            dc.Pop();
            if (k.Wet) dc.Pop();
        }
        foreach (var o in k.Drops) dc.DrawEllipse(Light, Fine, o.At, 2, 2.6);
        if (left) dc.Pop();
    }

    static readonly Brush Wood = B("#D9A05B"), Cork = B("#F0C894"), Shine = B("#FFD35C");
    static readonly Pen Taut = P(B("#8C776B"), 1.3);

    // a smooth line through the points
    static Geometry Curve(Point[] q)
    {
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(q[0], false, false);
            for (int i = 1; i < q.Length - 1; i++) x.QuadraticBezierTo(q[i], q[i] + (q[i + 1] - q[i]) * .5, true, true);
            x.LineTo(q[q.Length - 1], true, true);
        }
        g.Freeze();
        return g;
    }
    static Geometry Ribbon(Point[] q, double thick, double thin)
    {
        var left = new List<Point>(); var right = new List<Point>();
        for (int i = 0; i < q.Length; i++)
        {
            Vector d = q[Math.Min(q.Length - 1, i + 1)] - q[Math.Max(0, i - 1)]; d.Normalize();
            var n = new Vector(-d.Y, d.X) * (thick + (thin - thick) * i / (q.Length - 1.0));
            left.Add(q[i] + n); right.Insert(0, q[i] - n);
        }
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var x = g.Open()) { x.BeginFigure(left[0], true, true); x.PolyLineTo(left.Skip(1).Concat(right).ToArray(), true, true); }
        g.Freeze();
        return g;
    }
}
