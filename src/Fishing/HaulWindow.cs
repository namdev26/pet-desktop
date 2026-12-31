using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

// Everybody on one rope, the giant on the other end. It looks the same on every computer: the order of the cats, what they say and what
// the fish does all come from the round and its clock.
class HaulWindow : Overlay
{
    class Hand { public Rig Rig; public Coat Coat; public string Name; public double X, Step; public Mood Mood; }

    const double Water = 292, First = Water + 60; // the cats stand to the right of it, the host in front
    public static double Zoom { get { return Brain.Size; } } // the cats are as large as they always are
    static double Px { get { return 1 / Zoom; } } // one pixel: writing stays readable however small the cats are
    static double Floor { get { return 72 * Px + 146; } } // room for two lines and what one of them says
    static double High { get { return Floor + 30; } }
    readonly Dictionary<string, Hand> hands = new Dictionary<string, Hand>();
    double t, slip, vigour;
    int count;
    Point corner, at; // at: on the ground, where the host sits
    bool turned = true; // the pond is to the right of the host: all but what is written is drawn the other way round
    Vector away; // from where the host sat to where the whole scene fits on the screen
    double Grown { get { double k = Math.Min(1, t); return k * k * (3 - 2 * k); } } // the pond gets as large as the giant needs it
    double Across(double x) { return turned ? wide - x : x; }
    double Host { get { return Across(aside + First); } }
    bool pressed, carried; Point pressedAt; Vector grip;
    double from, to; // what of it is on the screen
    double wide, aside; // the writing may need more room than small cats do, then they stand in the middle of it

    Point? kept; // where the user has put it

    // The cats of friends are in here for now, so they can be written to in here, and the whole row can be carried away like the pond.
    public HaulWindow() : base(false)
    {
        MouseDown += (s, e) => { if (e.Button != F.MouseButtons.Left) return; pressed = true; carried = false; pressedAt = Program.Mouse; grip = at - pressedAt; };
        MouseCaptureChanged += delegate { LetGo(); };
        MouseUp += (s, e) => { if (e.Button != F.MouseButtons.Left) return; if (pressed && !carried && OnButton) Haul.Join(); LetGo(); };
        Look(); Fit(); Redraw();
    }
    void LetGo()
    {
        if (pressed && carried) { kept = at; if (Haul.Mine(Haul.Host)) Fishing.SitAt(at); } // my own pond comes along
        pressed = carried = false;
    }
    protected override void OnFormClosing(F.FormClosingEventArgs e) { LetGo(); base.OnFormClosing(e); } // it is over while the user still holds it
    protected override void RightClick()
    {
        double x = Across((Program.Mouse.X - corner.X) / Zoom) - aside + slip, y = (Program.Mouse.Y - corner.Y) / Zoom;
        var p = y < Floor - 130 ? null : Haul.All.Where(o => Math.Abs(hands[o.Id].X - x) < Apart / 2).OrderBy(o => Math.Abs(hands[o.Id].X - x)).FirstOrDefault();
        if (p != null && !Haul.Mine(p)) Guests.Menu(p.Id); else if (Fishing.On) Fishing.Menu(); else base.RightClick();
    }

    // for the chase that starts here
    public Point Feet(string id) { return new Point(corner.X + Across(aside + hands[id].X - slip) * Zoom, corner.Y + Floor * Zoom); }
    public Coat CoatOf(string id) { return hands[id].Coat; }
    public string NameOf(string id) { return hands[id].Name; }

    static double Apart { get { int n = Haul.All.Count; return n < 6 ? 92 : n < 9 ? 76 : 64; } }

    // The next place on the rope is free: a paw to press for it.
    double End { get { return First + Apart * Math.Max(0, count - 1) + (count == 0 ? 0 : 66); } }
    Point Button { get { return new Point(End - slip + 17 * Px, Floor - 12 * Px); } }
    bool OnButton { get { return Haul.CanJoin && (new Point(Across((Program.Mouse.X - corner.X) / Zoom) - aside, (Program.Mouse.Y - corner.Y) / Zoom) - Button).Length < 14 * Px; } }

    // It is the pond of the host, so it is where that one sits on this screen.
    void Fit()
    {
        count = Haul.All.Count; double scene = Math.Max(First + Apart * count + 50, End + 14 + 38 * Px); wide = Math.Max(scene, 380 * Px); aside = (wide - scene) / 2;
        SetSize(wide * Zoom, High * Zoom);
        Put(carried ? at : kept ?? Where());
        if (carried || kept != null) away = new Vector();
        Slide();
    }
    void Slide() { MoveTo(corner.X + away.X * (1 - Grown), corner.Y + away.Y * (1 - Grown)); }
    Point Where()
    {
        if (Haul.Mine(Haul.Host)) { turned = !Fishing.Left; return Fishing.Seat; }
        var cat = Guests.Windows.FirstOrDefault(c => c.Friend == Haul.Host.Id && !c.Mind.Out);
        turned = cat == null || !cat.Mind.Left;
        if (cat != null) return cat.Feet;
        var middle = Beside(); return new Point(middle.X + (Host - wide / 2) * Zoom, middle.Y);
    }
    // That one is not on my screen: next to my own pond.
    Point Beside()
    {
        Point pond = Fishing.Middle; if (!Fishing.On) return pond;
        double s = Program.Scale, far = (Pond.W + wide) / 2 * Zoom + 6; var a = F.Screen.FromPoint(new D.Point((int)(pond.X * s), (int)(pond.Y * s))).WorkingArea;
        if (pond.X - far - wide * Zoom / 2 >= a.Left / s) return new Point(pond.X - far, pond.Y);
        if (pond.X + far + wide * Zoom / 2 <= a.Right / s) return new Point(pond.X + far, pond.Y);
        return new Point(pond.X, pond.Y - Pond.H * Zoom);
    }
    // As near to there as it fits on the screen.
    void Put(Point there)
    {
        double z = Zoom, s = Program.Scale;
        var a = F.Screen.FromPoint(new D.Point((int)(there.X * s), (int)(there.Y * s))).WorkingArea;
        // only the empty sides may stick out of it
        corner = new Point(Math.Max(a.Left / s - aside * z, Math.Min(a.Right / s - (wide - aside) * z, there.X - Host * z)), Math.Max(a.Top / s, Math.Min(a.Bottom / s - High * z, there.Y - Floor * z)));
        from = Math.Max(0, (a.Left / s - corner.X) / z); to = Math.Min(wide, (a.Right / s - corner.X) / z);
        at = new Point(corner.X + Host * z, corner.Y + Floor * z); away = there - at;
    }

    void Look()
    {
        for (int i = 0; i < Haul.All.Count; i++)
        {
            var p = Haul.All[i]; Hand h;
            if (!hands.TryGetValue(p.Id, out h))
            {
                bool mine = Haul.Mine(p); var friend = mine ? null : Guests.Cloud.Friends().FirstOrDefault(f => f.Id == p.Id);
                var coat = (mine ? Guests.MyCoat : Guests.CoatOf(p.Id)) ?? Art.Coats[3];
                string name = !mine ? friend == null ? "?" : friend.Name : Guests.MyName == "" ? "Bạn" : Guests.MyName;
                hands[p.Id] = h = new Hand { Rig = new Rig(i * 1.7), Coat = coat, Name = Short(name), X = First + Apart * i + (p.Host ? 0 : 160) }; // the host sits there already
                h.Rig.Update(1, Mood.Sit, 0, 0, 0, true, new Vector(-200, 0)); // and looks at the water
            }
        }
    }
    static string Short(string name) { return name.Length <= 9 ? name : name.Split(' ').Last().Length <= 9 ? name.Split(' ').Last() : name.Substring(0, 8) + "…"; }

    public void Tick(double dt)
    {
        t += dt;
        Look();
        if (count != Haul.All.Count) Fit();
        if (pressed && (Program.Mouse - pressedAt).Length > 4) carried = true;
        if (carried) { Put(Program.Mouse + grip); away = new Vector(); }
        if (carried || t < 1.2) Slide();
        int call = Haul.Calling; bool pull = Haul.Now == Haul.Stage.Pull;
        int heads = Math.Max(1, Haul.All.Count), active = Haul.All.Count(p => p.Active), heaving = call < 0 ? 0 : Haul.All.Count(p => Haul.Heaved(p, call));
        double want = !pull ? 0 : Math.Min(1, active / (double)heads) * .6 + (heaving > 0 ? .25 + .3 * heaving / heads : 0);
        vigour += (want - vigour) * Math.Min(1, dt * 4);
        // the fish pulls the whole row to the water, the row pulls back
        double drag = !pull ? 0 : 26 * (.45 - vigour) + 7 * Math.Sin(Haul.Since * 2.1) + 4 * Math.Sin(Haul.Since * 5.3);
        slip += (drag - slip) * Math.Min(1, dt * 5);
        bool won = Haul.Now == Haul.Stage.Won; var lucky = Haul.Lucky;
        for (int i = 0; i < Haul.All.Count; i++)
        {
            var p = Haul.All[i]; var h = hands[p.Id];
            double place = First + Apart * i, was = h.X;
            h.X += Math.Max(-150 * dt, Math.Min(150 * dt, place - h.X)); // walks to its place
            bool there = Math.Abs(place - h.X) < 2;
            double lost = Haul.After - i * .07; bool envy = won && Haul.After > Giant.Known && p != lucky;
            h.Mood = !there ? Mood.Walk : won ? (envy || Haul.After > 1.2 && Haul.After < Giant.Known ? Mood.Sit : Mood.Happy) : Haul.Now == Haul.Stage.Lost ? (lost < 0 ? Mood.Pull : lost < .55 ? Mood.Tumble : Mood.Dizzy)
                : pull && (p.Active || call >= 0 && Haul.Heaved(p, call)) ? Mood.Pull : Mood.Sit;
            h.Rig.Effort = call >= 0 && Haul.Heaved(p, call) ? 1 : .45;
            h.Rig.Alert = true; h.Rig.Cry = envy && i % 3 == 1;
            h.Step += Math.Abs(h.X - was) * .235;
            h.Rig.Update(dt, h.Mood, h.Step, h.Mood == Mood.Walk ? -78 : 0, 0, true, new Vector(-200, 0));
        }
        if (Program.Due(true, 1)) Redraw();
    }

    // ---- drawing ----

    static readonly Brush Ink = Palette.Brush("#7B4030"), White = Palette.Brush("#FFFFFF");
    static readonly Brush Foam = Palette.Brush("#E3F5FB"), Dark = Palette.Brush("#553B6A86"),
        Bar = Palette.Brush("#FFF3D6"), Good = Palette.Brush("#7DBB62"), Red = Palette.Brush("#E9604F"), Gold = Palette.Brush("#FFD35C");
    static readonly Pen Edge = Palette.Pen(Ink, 2.4), Fine = Palette.Pen(Ink, 1.6);
    static readonly Pen RopeOut = Palette.Pen(Ink, 7.4), RopeIn = Palette.Pen(Palette.Brush("#E8C48A"), 4.2);
    static readonly Geometry Arrow = Palette.Shape("M-7,-22 L7,-22 L7,-6 L16,-6 L0,14 L-16,-6 L-7,-6Z"), Star = Palette.Shape("M0,-9 L2.6,-3 L9,-2.7 L4,1.500 L5.7,7.8 L0,4.2 L-5.7,7.8 L-4,1.500 L-9,-2.7 L-2.6,-3Z"), Drop = Palette.Shape("M0,-5 C3,0 3.500,4 0,4.500 C-3.500,4 -3,0 0,-5Z");

    // A colour that fades. Opacity for a group would do as well, but every one of those is a picture of its own.
    static Brush Faded(uint rgb, double k) { return Palette.Brush("#" + ((int)(Math.Max(0, Math.Min(1, k)) * 15) * 17).ToString("X2") + rgb.ToString("X6")); }

    // Setting text is slow, and most of it stays for a while.
    static readonly Dictionary<string, FormattedText> texts = new Dictionary<string, FormattedText>();
    static FormattedText Set(string s, double size, Brush color)
    {
        string key = size.ToString("0.0") + color + s; FormattedText f;
        if (texts.TryGetValue(key, out f)) return f;
        if (texts.Count > 80) texts.Clear();
        f = Rig.Words(s, size); f.SetForegroundBrush(color);
        return texts[key] = f;
    }

    protected override void Render(DrawingContext dc)
    {
        double z = Zoom, since = Haul.Since;
        dc.PushTransform(new ScaleTransform(z, z));
        var fish = Giant.Fish(Haul.Round); int call = Haul.Calling;
        bool won = Haul.Now == Haul.Stage.Won, lost = Haul.Now == Haul.Stage.Lost, pull = Haul.Now == Haul.Stage.Pull;
        double done = won ? 1 : Haul.Done, after = won || lost ? since - Haul.Ended : 0;
        dc.PushTransform(turned ? new MatrixTransform(-1, 0, 0, 1, wide - aside, 0) : new MatrixTransform(1, 0, 0, 1, aside, 0));

        dc.PushTransform(new MatrixTransform(-1, 0, 0, 1, First, Floor)); Pond.Wide(dc, Grown, Haul.Since); dc.Pop();
        bool given = won && after > Giant.Known + .4; // then it is in front of them
        Point end = given ? new Point(200, Floor - 2) : Fish(dc, fish, done, after, won, lost, pull, call >= 0);
        Rope(dc, end, won || lost);
        for (int i = Haul.All.Count - 1; i >= 0; i--) Cat(dc, i);
        Paws(dc);
        if (Haul.CanJoin) Paw(dc);
        if (won) Lots(dc, after);
        if (given) Fish(dc, fish, done, after, won, lost, pull, false); else if (won) Sparkle(dc, after);
        dc.Pop();
        if (won) Head(dc, fish);
        Talk(dc, z);
        dc.Pop();
    }

    // Rises out of the water as it is pulled. Gives back where the rope is tied.
    Point Fish(DrawingContext dc, Species fish, double done, double after, bool won, bool lost, bool pull, bool call)
    {
        double wild = pull ? .35 + .65 * (call ? 1 : Math.Max(0, Math.Sin(Haul.Since * .9))) : 0;
        double x = 142 - slip * .6 + (pull ? 3 * wild * Math.Sin(t * 19) : 0), y = 62 + 80 * Math.Pow(1 - Math.Max(0, Math.Min(1, Haul.Since / 1.5)), 2) - 74 * done + 4 * Math.Sin(t * 2.3), angle = -6 + 5 * wild * Math.Sin(t * 8);
        if (won) { double k = Math.Min(1, after / .9); y = -12 - 46 * Math.Sin(k * Math.PI) - 26 * k; angle = -14 * Math.Sin(k * Math.PI) + 2.5 * Math.Sin(t * 5) * Math.Exp(-after * .3); x = 142 + 6 * k; }
        if (lost) { double k = Math.Min(1, after / .7); y += 90 * k * k; x -= 26 * k; angle = 14 * k; }
        double line = Floor - 4, size = 1;
        if (won && after > Giant.Known + .4 && Haul.Lucky != null)
        {
            double k = Math.Min(1, (after - Giant.Known - .4) / .8), soft = k * k * (3 - 2 * k); var h = hands[Haul.Lucky.Id];
            x += (h.X - slip + h.Rig.HeadX * .7 - x) * soft; y += (h.Rig.HeadTop + 16 - y) * soft - 90 * Math.Sin(k * Math.PI); size = 1 - .15 * soft; angle += 360 * soft;
        }
        // what is still under water is only a shadow
        dc.DrawEllipse(Dark, null, new Point(x, Floor), 84 * Grown * Math.Min(1, .35 + .65 * Math.Max(0, (Haul.Since + Giant.Gather) / Giant.Gather)), 9);
        dc.PushClip(new RectangleGeometry(new Rect(-20, -40, wide + 40, line + 40)));
        dc.PushTransform(new TranslateTransform(x, line - 34 + y)); dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(size, size)); GiantArt.Draw(dc, fish.Shape, t, won ? 0 : wild); dc.Pop();
        dc.Pop(); dc.Pop(); dc.Pop();
        if (Haul.Now != Haul.Stage.Gather && (!won || after < 1))
        {
            // foam where it breaks the water
            double w = Math.Max(24, 96 * Math.Min(1, done * 1.6 + .15));
            for (int i = 0; i < 9; i++) { double k = i / 8.0 * 2 - 1; dc.DrawEllipse(Foam, null, new Point(x + k * w, line + 2 + 2 * Math.Sin(t * 7 + i * 1.9)), 11, 4.5); }
            if (pull) for (int i = 0; i < 6; i++) { double q = (t * (1 + .5 * wild) + i / 6.0) % 1, a = -2.4 + i * .36; dc.DrawEllipse(Faded(0xC9EAF6, (1 - q) * wild), null, new Point(x + w * .7 * Math.Cos(a) * (1 + q), line - 6 + 52 * Math.Sin(a) * q + 60 * q * q), 3.6, 4.4); }
        }
        if (Haul.Now == Haul.Stage.Gather && t > 1) for (int i = 0; i < 7; i++) { double q = (t * .7 + i * .37) % 1; dc.DrawEllipse(Faded(0xE3F5FB, .6 - .6 * q), Palette.Pen(Faded(0xFFFFFF, 1 - q), 2), new Point(96 + i * 17 + 5 * Math.Sin(i * 4), Floor - 4 - 34 * q), 3 + 6 * q, 3 + 6 * q); } // it bubbles
        if (Haul.Now == Haul.Stage.Gather || lost && after > .5) return new Point(x + 60, line + 4);
        var m = new Matrix(); m.Rotate(angle); m.Translate(x, line - 34 + y); var tie = m.Transform(GiantArt.Mouth);
        return new Point(tie.X, Math.Min(tie.Y, line + 2));
    }

    Point Hold(int i) { var h = hands[Haul.All[i].Id]; var p = h.Rig.Hold; return new Point(h.X - slip + p.X, Floor + p.Y); }

    void Rope(DrawingContext dc, Point from, bool slack)
    {
        var at = new List<Point> { from };
        for (int i = 0; i < Haul.All.Count; i++) if (hands[Haul.All[i].Id].Mood == Mood.Pull) at.Add(Hold(i));
        double last = End - 22 - slip;
        if (at.Count == 1) at.Add(new Point(last - 60, Floor - 3)); // nobody holds it: it lies on the ground
        at.Add(new Point(last, Floor - 3)); at.Add(new Point(last + 22, Floor - 5));
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(at[0], false, false);
            for (int i = 1; i < at.Count; i++)
            {
                bool tight = !slack && i < at.Count - 2 && at.Count > 3; double sag = tight ? 2 : 12;
                x.QuadraticBezierTo(new Point((at[i - 1].X + at[i].X) / 2, Math.Min(Floor - 2, (at[i - 1].Y + at[i].Y) / 2 + sag)), at[i], true, true);
            }
        }
        g.Freeze();
        dc.DrawGeometry(null, RopeOut, g); dc.DrawGeometry(null, RopeIn, g);
    }

    void Cat(DrawingContext dc, int i)
    {
        var h = hands[Haul.All[i].Id];
        dc.PushTransform(new TranslateTransform(h.X - slip - Art.W / 2, Floor - Art.Floor));
        h.Rig.Draw(dc, h.Coat, false);
        dc.Pop();
        if (h.Mood == Mood.Pull) for (int k = 0; k < 2; k++) { double q = (t * 1.3 + k * .5 + i * .3) % 1; dc.PushTransform(new TranslateTransform(h.X - slip + 26 + 20 * q + k * 6, Floor - 112 + 24 * q * q - 10 * q)); dc.DrawGeometry(Faded(0x86C8E8, 1 - q), null, Drop); dc.Pop(); }
    }

    static readonly Brush Pink = Palette.Brush("#EE8296"), Cream = Palette.Brush("#FFF3D6"), Lit = Palette.Brush("#FFD766"), Shade = Palette.Brush("#33553B6A");
    static readonly Pen Rim = Palette.Pen(Ink, 1.4), Halo = Palette.Pen(White, 1.2), Cross = Palette.Pen(White, 1.6);
    static readonly Geometry Pad = Palette.Shape("M0,-.5 C2.6,-.5 4.8,2 4.6,4 C4.4,5.8 2.2,5.4 0,5.4 C-2.2,5.4 -4.4,5.8 -4.6,4 C-4.8,2 -2.6,-.5 0,-.5Z");
    // As large as a head of a small cat, and in pixels, so that it can be hit.
    void Paw(DrawingContext dc)
    {
        bool over = Over && OnButton; double k = Px * (over ? 1.08 : 1 + .05 * Math.Sin(t * 4));
        dc.PushTransform(new MatrixTransform(k, 0, 0, k, Button.X, Button.Y - (over ? 1.5 * Px : 0)));
        dc.DrawEllipse(Shade, null, new Point(0, 2), 11, 11); dc.DrawEllipse(over ? Lit : Cream, Rim, new Point(), 11, 11);
        dc.PushTransform(new ScaleTransform(1.12, 1.12)); dc.DrawGeometry(Pink, null, Pad); foreach (var p in new[] { new Point(-5, -1.6), new Point(-1.8, -4.4), new Point(1.8, -4.4), new Point(5, -1.6) }) dc.DrawEllipse(Pink, null, p, 1.55, 2); dc.Pop();
        dc.DrawEllipse(Good, Halo, new Point(8.5, -8.5), 5, 5); dc.DrawLine(Cross, new Point(6.3, -8.5), new Point(10.7, -8.5)); dc.DrawLine(Cross, new Point(8.5, -10.7), new Point(8.5, -6.3));
        dc.Pop();
    }

    // over the rope
    void Paws(DrawingContext dc)
    {
        for (int i = 0; i < Haul.All.Count; i++)
        {
            var h = hands[Haul.All[i].Id]; if (h.Mood != Mood.Pull) continue;
            var p = Hold(i); var fur = Palette.Solid(h.Coat.Base);
            dc.DrawEllipse(fur, Edge, p + new Vector(5, .5), 6.6, 6.4); dc.DrawEllipse(fur, Edge, p + new Vector(-5, 0), 6.6, 6.4);
        }
    }

    void Sparkle(DrawingContext dc, double after)
    {
        for (int i = 0; i < 14; i++)
        {
            double a = i * 2.4, q = (after * .5 + i * .137) % 1; dc.PushTransform(new MatrixTransform(.7 + .5 * (i % 3) / 2.0, 0, 0, .7 + .5 * (i % 3) / 2.0, 148 + (80 + 50 * q) * Math.Cos(a), Floor - 76 + (50 + 36 * q) * Math.Sin(a)));
            dc.DrawGeometry(Faded(0xFFC93D, 1.6 * Math.Sin(q * Math.PI)), null, Star); dc.Pop();
        }
    }

    // The arrow goes round until it stays with one.
    void Lots(DrawingContext dc, double after)
    {
        var some = Giant.Hopeful(Haul.All); int end = some.IndexOf(Haul.Lucky); if (end < 0 || after < Giant.Lots) return;
        var h = hands[some[Giant.Arrow(end, some.Count, (after - Giant.Lots) / (Giant.Known - Giant.Lots))].Id]; bool sure = after > Giant.Known;
        if (sure && after > Giant.Known + .5) return;
        double x = h.X - slip, y = Floor - 158 + 5 * Math.Sin(t * 12), k = sure ? 1.5 : 1.15;
        dc.PushTransform(new MatrixTransform(k, 0, 0, k, x, y)); dc.DrawGeometry(sure ? Red : Gold, Edge, Arrow); dc.Pop();
        dc.DrawEllipse(null, Palette.Pen(sure ? Red : Gold, 5), new Point(x, Floor - 1), 46, 10);
    }

    // Who has got it. While they pull there is nothing to read, the fish itself shows how far they are.
    void Head(DrawingContext dc, Species fish)
    {
        double size = 13 * Px, middle = Math.Max(from + 190 * Px, Math.Min(to - 190 * Px, wide / 2)), y = 13 * Px, second = 38 * Px;
        string caught = fish.Name + " " + Species.Kilos(Giant.Weight(Haul.Round)); var lucky = Haul.Lucky; bool known = Haul.After > Giant.Known && lucky != null;
        Banner(dc, !known ? "KÉO LÊN RỒI!  " + caught : hands[lucky.Id].Name + " ĐƯỢC CÁ!!!", middle, y, size * 1.05, known ? Red : Good);
        if (known) Banner(dc, caught + (Haul.Mine(lucky) ? string.Concat(Giant.Share(Haul.Round).Select(s => ", " + s.Value + " " + s.Key.Name)) : ""), middle, second, size * .85, null);
        else if (Haul.After > Giant.Lots) Banner(dc, "Con này về tay ai đây???", middle, second, size * .85, null);
    }
    static void Banner(DrawingContext dc, string s, double x, double y, double size, Brush color)
    {
        var f = Set(s, size, color == null ? Ink : White);
        dc.DrawRoundedRectangle(color ?? Bar, Edge, new Rect(x - f.Width / 2 - 13, y - f.Height / 2 - Px, f.Width + 26, f.Height + 2 * Px), 12, 12);
        dc.DrawText(f, new Point(x - f.Width / 2, y - f.Height / 2));
    }

    // One of them says something every few seconds: the same one, and the same words, on every computer.
    void Talk(DrawingContext dc, double z)
    {
        double clock = Haul.Since + Giant.Gather; int turn = (int)(clock / 6);
        if (Haul.All.Count == 0 || Haul.Calling >= 0 || clock % 6 > 4.2 || clock < 0) return;
        var all = Haul.All; int who = Giant.Dice(Haul.Round, 100 + turn, all.Count);
        var asleep = all.Where(p => !p.Active && p != all[who]).ToList(); var best = Giant.Best(all);
        string lazy = asleep.Count == 0 ? null : hands[asleep[Giant.Dice(Haul.Round, 300 + turn, asleep.Count)].Id].Name, strong = best == null || best == all[who] ? null : hands[best.Id].Name;
        var lines = Haul.Now == Haul.Stage.Won ? (Haul.After < Giant.Known ? new[] { "Tui! Tui! Tui!", "Cho tui đi mà~", "Hồi hộp quá trời!", "Lần này phải là tui!" } : new[] { "Ơ... sao hông phải tui?", "Gì kỳ vậy!!!", "Khoan, quay lại đi!" })
            : Haul.Now == Haul.Stage.Lost ? new[] { "Ui da...", "Xíu nữa là được rồi!", "Dây trơn quá!", lazy == null ? "Lần sau nha!" : "Tại " + lazy + " đó!" }
            : Haul.Now == Haul.Stage.Gather ? new[] { "Ê ê, nước sủi bọt kìa!", "Con gì bự dữ vậy trời?", "Xắn tay áo lên!", lazy == null ? "Đủ người rồi, chờ nó thôi!" : lazy + " ơi, vô lẹ!" }
            : Haul.Done > .75 ? new[] { "Ráng lên, sắp được rồi!", "Thấy cái đầu nó rồi!", "Một chút nữa thôi!" }
            : new[] { lazy == null ? "Kéo đều tay nha!" : lazy + " ơi, kéo coi!", lazy == null ? "Hai ba, kéo!" : lazy + " đâu rồi???", strong == null ? "Tui kéo muốn gãy lưng!" : strong + " kéo khoẻ dữ!", "Nó kéo tụi mình xuống nước kìa!", "Đừng ai buông tay!" };
        var hand = hands[all[who].Id];
        var f = Toys.BubbleText(lines[Giant.Dice(Haul.Round, 200 + turn, lines.Length)]);
        double x = Across(aside + hand.X - slip + hand.Rig.HeadX), half = (f.Width + 24) / 2 / z, shift = Math.Max(from + half - x, Math.Min(to - half - x, 0));
        dc.PushTransform(new TranslateTransform(x, Math.Max((f.Height + 18) / z, Floor + hand.Rig.HeadTop + 6)));
        dc.PushTransform(new ScaleTransform(1 / z, 1 / z)); Toys.DrawBubble(dc, f, shift * z); dc.Pop(); dc.Pop();
    }
}
