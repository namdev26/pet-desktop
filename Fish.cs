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
    public void Draw(DrawingContext dc)
    {
        if (Shape != null)
        {
            foreach (var part in Things[Shape]) dc.DrawGeometry(B1(part.Item1), Edge, G(part.Item2));
            if (Shape == "key") { var t = Rig.Words("Esc", 11); dc.DrawText(t, new Point(-t.Width / 2, -11)); }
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
    public Action Bites = delegate { }, Lands = delegate { };
    public double Since; // in this state

    readonly Random rnd;
    double line, need; // how long the line has been in, and how long this fish takes
    double pull, heavy;
    double idle, shift; // nobody there for so long; at work without a break for so long

    public Angler(Random rnd) { this.rnd = rnd; Cast(); }

    public bool Tired { get { return shift > 3600; } } // an hour without a break
    public double Calm { get { return Math.Max(0, Math.Min(1, (idle - 90) / 300)); } } // the water, while nobody works
    public double Pulled { get { return Math.Min(1, pull / heavy); } }
    double calmest; // the best moment of this cast

    void Cast() { Now = Doing.Waiting; Since = 0; line = 0; need = 110 + 150 * rnd.NextDouble(); calmest = 0; Catch = null; }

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
            if (touched) pull += 1;
            if (working) pull += dt * .25;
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

    void Pick()
    {
        // a quiet pond brings the rare ones closer
        double r = rnd.NextDouble(), luck = 1 + 3 * calmest;
        var rank = r < .0012 * luck ? Rank.Legend : r < .022 * luck ? Rank.Rare : r < .022 * luck + .2 ? Rank.Good : r > .87 ? Rank.Junk : Rank.Common;
        var some = Species.All.Where(s => s.Rank == rank).ToArray();
        Catch = some[rnd.Next(some.Length)];
        Weight = Catch.Least + (Catch.Most - Catch.Least) * Math.Pow(rnd.NextDouble(), 2.2); // big ones are seldom
        heavy = 6 + 5 * (int)Catch.Rank + 6 * rnd.NextDouble();
    }

    // "dried 12", then one line per kind: count, best, name
    public string Save() { return "dried " + Dried + string.Concat(Book.Select(b => "\n" + b.Value.Count + " " + b.Value.Best.ToString("0.###", CultureInfo.InvariantCulture) + " " + b.Key)); }
    public void Load(string text)
    {
        foreach (var l in text.Split('\n'))
        {
            var p = l.Trim().Split(new[] { ' ' }, 3); int n; double best;
            if (p.Length == 2 && p[0] == "dried" && int.TryParse(p[1], out n)) Dried = Math.Max(0, n);
            else if (p.Length == 3 && int.TryParse(p[0], out n) && n > 0 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out best) && Species.Find(p[2]) != null) Book[p[2]] = new Entry { Count = n, Best = best };
        }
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
    static readonly Pen Edge = P(Ink, 2.2), Fine = P(Ink, 1.5), Rod = P(Ink, 5), RodIn = P(B("#D9A05B"), 2.4), Thread = P(B("#A08C80"), 1.1), Ring = P(White, 1.6);
    static readonly Geometry
        Shore = G("M178,206 C166,196 186,184 214,183 C246,179 292,180 314,189 C328,196 322,210 300,214 C262,220 196,219 178,206Z"), Pool = G("M190,203 C184,195 200,189 222,188 C250,185 286,186 304,193 C314,199 306,207 288,209 C256,213 204,213 190,203Z"),
        Pad = G("M282,197 C287,193 298,193 301,197 L292,198 L300,201 C294,204 284,203 282,197Z"), Stem = G("M309,190 C308,176 311,164 309,152 M316,193 C317,182 315,174 318,166"), Cattail = G("M306.5,158 C306.5,146 311.5,146 311.5,158 C311.5,161 306.5,161 306.5,158Z M315.6,171 C315.6,162 320,162 320,171 C320,174 315.6,174 315.6,171Z"),
        Pail = G("M20,176 L54,176 L50,205 C50,208 24,208 24,205Z"), Rim = G("M18,176 C18,170 56,170 56,176 C56,182 18,182 18,176Z"), Handle = G("M19,176 C20,154 54,154 55,176"), Tail = G("M0,0 C-2,-8 -9,-13 -8,-18 C-3,-17 -1,-14 0,-11 C1,-14 4,-17 9,-18 C9,-12 3,-8 2,0Z");
    static readonly string[] Tails = { "#8FA86B", "#EE8296", "#4E7FB0", "#E39A4E", "#A694D6" };

    public static void Draw(DrawingContext dc, Rig rig, Coat coat, Angler a, double t)
    {
        bool bite = a.Now == Angler.Doing.Bite, landed = a.Now == Angler.Doing.Landed;
        double tug = bite ? a.Pulled : 0, shake = bite ? Math.Sin(t * 23) : 0;
        // water
        dc.DrawGeometry(Bank, Edge, Shore);
        dc.DrawGeometry(null, P(Reed, 2.2), Stem); dc.DrawGeometry(Reed, Fine, Cattail);
        dc.DrawGeometry(Water, Fine, Pool);
        dc.PushClip(Pool);
        dc.DrawEllipse(Deep, null, new Point(252, 211), 46, 8);
        for (int i = 0; i < 3; i++) { double k = (t * .16 + i / 3.0) % 1; dc.PushOpacity(Math.Sin(k * Math.PI) * .8); dc.DrawLine(P(Light, 2.2), new Point(200 + i * 34 + 9 * k, 194 + i * 4), new Point(216 + i * 34 + 9 * k, 194 + i * 4)); dc.Pop(); }
        dc.Pop();
        dc.DrawGeometry(Leaf, Fine, Pad);

        // bucket, fuller with every fish of today
        dc.DrawGeometry(null, Fine, Handle);
        dc.DrawGeometry(TinDark, Edge, Rim);
        for (int i = 0; i < Math.Min(5, (a.Today + 1) / 2); i++) { dc.PushTransform(new MatrixTransform(.9, 0, 0, .9, 26 + i * 5.5, 179 - i % 2 * 2)); dc.PushTransform(new RotateTransform(-22 + i * 11)); dc.DrawGeometry(B(Tails[i]), Fine, Tail); dc.Pop(); dc.Pop(); }
        dc.DrawGeometry(Tin, Edge, Pail);

        dc.PushTransform(new TranslateTransform(CatX - Art.W / 2, Floor - Art.Floor));
        rig.Draw(dc, coat, false);
        dc.Pop();

        // rod, thread and float
        var hand = new Point(CatX + 24, Floor - 30);
        double up = landed ? 1 : 0;
        var tip = new Point(214 - 14 * tug - 12 * up, 116 + 20 * tug + 2.5 * shake * tug - 8 * up);
        var bend = new Point(CatX + 62, Floor - 88 - 14 * tug);
        var rod = new PathGeometry(new[] { new PathFigure(hand, new[] { new QuadraticBezierSegment(bend, tip, true) }, false) });
        dc.DrawGeometry(null, Rod, rod); dc.DrawGeometry(null, RodIn, rod);
        dc.DrawEllipse(B("#C9CED6"), Fine, new Point(hand.X + 11, hand.Y - 10), 4.6, 4.6);
        dc.DrawEllipse(coat.IsDog ? B("#FFFCF6") : B(string.Format("#{0:X2}{1:X2}{2:X2}", coat.Base.R, coat.Base.G, coat.Base.B)), Edge, hand, 6.5, 6);
        if (landed)
        {
            // swings out of the water and hangs there to be admired
            double k = Math.Min(1, a.Since / .55), ease = 1 - Math.Pow(1 - k, 3);
            var at = new Point(244 - 34 * ease, 196 - 48 * ease - 26 * Math.Sin(k * Math.PI));
            dc.DrawLine(Thread, tip, at);
            dc.PushTransform(new TranslateTransform(at.X, at.Y + 16)); dc.PushTransform(new RotateTransform(9 * Math.Sin(t * 5) * Math.Exp(-a.Since * .6)));
            if (a.Catch.Rank >= Rank.Rare) for (int i = 0; i < 8; i++) { double w = i * Math.PI / 4 + t * .7; dc.DrawLine(P(B("#FFD35C"), 2.4), new Point(41 * Math.Cos(w), 34 * Math.Sin(w)), new Point(50 * Math.Cos(w), 42 * Math.Sin(w))); }
            a.Catch.Draw(dc);
            dc.Pop(); dc.Pop();
            if (k < 1) Drops(dc, k);
            return;
        }
        double bob = bite ? 5 + 2.5 * shake : 1.3 * Math.Sin(t * 1.7);
        var f = new Point(246 + (bite ? 5 * Math.Sin(t * 3.1) : 0), 195 + bob);
        var sag = new Point((tip.X + f.X) / 2 - (bite ? 0 : 7), (tip.Y + f.Y) / 2 + (bite ? 0 : 14));
        dc.DrawGeometry(null, Thread, new PathGeometry(new[] { new PathFigure(tip, new[] { new QuadraticBezierSegment(sag, new Point(f.X, f.Y - 8), true) }, false) }));
        for (int i = 0; i < 2; i++) { double k = (t * (bite ? 1.3 : .45) + i * .5) % 1; dc.PushOpacity((1 - k) * .85); dc.DrawEllipse(null, Ring, new Point(f.X, 197), 6 + 15 * k, 2 + 4 * k); dc.Pop(); }
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, 199)));
        dc.DrawEllipse(White, Fine, f, 5, 6);
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, f.Y))); dc.DrawEllipse(Red, Fine, f, 5, 6); dc.Pop();
        dc.DrawLine(Fine, new Point(f.X, f.Y - 6), new Point(f.X, f.Y - 10));
        dc.Pop();
        if (bite) Drops(dc, (t * 1.6) % 1);
    }

    static void Drops(DrawingContext dc, double k)
    {
        dc.PushOpacity(1 - k);
        foreach (double x in new[] { -16.0, -7, 6, 15 }) dc.DrawEllipse(Light, Fine, new Point(247 + x * (.6 + k), 192 - 26 * Math.Sin(k * Math.PI) * (1 - Math.Abs(x) / 40)), 2.4, 3);
        dc.Pop();
    }
}
