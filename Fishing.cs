using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

// Fishing in the app: who fishes, where the pond is, and when.
static class Fishing
{
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i); // when something was touched last. Not what: there is no keyboard hook in this app.

    public static readonly Angler Game = new Angler(new Random());
    public static bool On;
    public static Action Changed = delegate { }; // for the page
    static FishWindow window;
    static double x = double.NaN, y;
    static int touched;
    static double until, proudUntil; // takes a break until then; has just caught something rare

    public static void Load(string text)
    {
        foreach (var l in text.Split('\n'))
        {
            var p = l.Trim().Split(' '); double a, b;
            if (p[0] == "on") On = p.Length > 1 && p[1] == "1";
            if (p[0] == "at" && p.Length == 3 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { x = a; y = b; }
        }
        Game.Load(text);
        Game.Bites = () => { if (window != null) window.Say(Game.Catch.Rank >= Rank.Rare ? "Ê ê, con này nặng lắm!!!" : "Ê ê có cá!"); };
        Game.Lands = () =>
        {
            var c = Game.Catch;
            if (window != null) window.Say(c.Name + (c.Rank == Rank.Junk ? "" : " " + Species.Kilos(Game.Weight)) + (Game.Record && c.Rank != Rank.Junk && Game.Book[c.Name].Count > 1 ? " (kỷ lục!)" : "") + "! " + c.Say);
            if (c.Rank >= Rank.Rare) { proudUntil = Program.Now + 45; foreach (var cat in Brain.Cats) cat.Notice("Cá hiếm kìa!!!"); }
            Save();
            Changed();
        };
    }
    static void Save() { Program.SaveFish(string.Format(CultureInfo.InvariantCulture, "on {0}\nat {1:0} {2:0}\n", On ? 1 : 0, double.IsNaN(x) ? 0 : x, y) + Game.Save()); }

    public static void Switch(bool on) { On = on; until = 0; Save(); Changed(); }
    public static void MoveTo(double left, double top) { x = left; y = top; Save(); }

    // It is at the pond right now.
    public static bool Busy { get { return On && !Scenes.GoingHome && Program.Now > until; } }
    // The cat is needed elsewhere. True when it was fishing.
    public static bool GetUp(double seconds)
    {
        if (!Busy) return false;
        until = Program.Now + seconds;
        Assign();
        return true;
    }
    // In the line about my cat that friends get, in place of the number of cats: 1 as usual, 2 fishing, 3 has just caught something rare.
    // Versions from before there was fishing take it for a number and do not mind.
    public static int Sign { get { return !Busy ? 1 : Program.Now < proudUntil ? 3 : 2; } }

    // The cat friends see goes fishing, so it does not run about at the same time.
    static void Assign()
    {
        var fisher = Busy ? Program.cats.FirstOrDefault(c => c.Coat == Guests.MyCoat && (c.Mind.Fishing || !c.Mind.Out && c.Mind.Note == null && c.Mind.Mood != Mood.Held)) : null;
        foreach (var c in Program.cats)
        {
            if (c == fisher) { c.Mind.Fishing = c.Mind.Out = true; continue; }
            if (!c.Mind.Fishing) continue;
            c.Mind.Fishing = false;
            var at = window != null ? window.CatAt : new Point(200, 0);
            c.Mind.Return(at.X, at.Y - 30);
        }
    }

    public static void Tick(double dt)
    {
        var i = new LastInput { Size = 8 };
        GetLastInputInfo(ref i);
        bool now = i.Time != touched; touched = i.Time;
        if (On && Busy) Game.Step(dt, now);
        Assign();
        bool show = Busy && !Program.Away;
        if (show && window == null)
        {
            Place();
            window = new FishWindow(x, y);
        }
        if (window == null) return;
        if (!On) { window.Quiet(); window.Close(); window = null; return; }
        if (window.Visible != show) { window.Quiet(); window.Visible = show; if (show) window.Raise(); }
        if (show) window.Tick(dt);
    }

    // The lower right corner to begin with, and never off the screens.
    static void Place()
    {
        double w = Pond.W * Brain.Size, h = Pond.H * Brain.Size, s = Program.Scale;
        bool seen = !double.IsNaN(x) && F.Screen.AllScreens.Any(z => z.WorkingArea.Contains((int)((x + w / 2) * s), (int)((y + h / 2) * s)));
        if (seen && !(x == 0 && y == 0)) return;
        var a = F.Screen.PrimaryScreen.WorkingArea;
        x = a.Right / s - w - 12; y = a.Bottom / s - h * Pond.Floor / Pond.H - 14 * Brain.Size;
    }
    public static void Resize() { if (window != null) window.Fit(); }
    public static IEnumerable<Overlay> Windows { get { return window != null && window.Visible ? new Overlay[] { window } : new Overlay[0]; } }

    public static void Menu()
    {
        var m = new F.ContextMenuStrip();
        m.Items.Add("Sổ cá").Click += delegate { Program.OpenPage(5); };
        m.Items.Add("Thôi câu").Click += delegate { Switch(false); };
        Program.Popup(m);
    }
}

class FishWindow : Overlay
{
    readonly Rig rig = new Rig(3);
    readonly Tackle tackle = new Tackle();
    BubbleWindow bubble;
    double x, y, t, drawn, quietAt;
    bool pressed, carried;
    Vector grip; Point pressedAt;

    public FishWindow(double x, double y) : base(false)
    {
        this.x = x; this.y = y;
        MouseDown += (s, e) => { if (e.Button != F.MouseButtons.Left) return; pressed = true; carried = false; pressedAt = Program.Mouse; grip = new Point(this.x, this.y) - pressedAt; };
        MouseUp += (s, e) =>
        {
            if (e.Button != F.MouseButtons.Left || !pressed) return;
            pressed = false;
            if (carried) Fishing.MoveTo(this.x, this.y); else Program.OpenPage(5);
        };
        Fit();
    }
    protected override void RightClick() { Fishing.Menu(); }
    public void Fit() { SetSize(Pond.W * Brain.Size, Pond.H * Brain.Size); MoveTo(x, y); Redraw(); }
    public Point CatAt { get { return new Point(x + Pond.CatX * Brain.Size, y + Pond.Floor * Brain.Size); } }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Brain.Size, Brain.Size));
        Pond.Draw(dc, rig, Guests.MyCoat, Fishing.Game, tackle, t);
        dc.Pop();
    }

    public void Say(string words)
    {
        if (!Visible) return;
        if (bubble == null) bubble = new BubbleWindow(words); else bubble.Change(words);
        quietAt = t + 3.5 + words.Length * .07;
    }
    public void Quiet() { if (bubble != null) { bubble.Close(); bubble = null; } }

    public void Tick(double dt)
    {
        t += dt;
        if (pressed)
        {
            var to = Program.Mouse + grip;
            if ((Program.Mouse - pressedAt).Length > 4) carried = true;
            if (carried) { x = to.X; y = to.Y; MoveTo(x, y); }
        }
        var g = Fishing.Game;
        bool lively = g.Now != Angler.Doing.Waiting || g.Since < 3 || g.Nibble > 0;
        var mood = g.Now == Angler.Doing.Landed && g.Since > .5 && g.Since < 3.4 ? Mood.Happy : g.Now == Angler.Doing.Waiting && g.Tired ? Mood.Sleep : Mood.Sit;
        tackle.Step(dt, g);
        rig.Alert = lively && g.Now != Angler.Doing.Landed;
        rig.Update(dt, mood, 0, 0, 0, false, tackle.Look);
        drawn += dt;
        if (drawn >= (lively ? .032 : .055) * Program.Strain) { drawn = 0; Redraw(); }
        if (bubble == null) return;
        if (t > quietAt) { Quiet(); return; }
        var at = CatAt;
        bubble.Follow(at.X + rig.HeadX * Brain.Size, at.Y + rig.HeadTop * Brain.Size);
    }
}

// The book: what has been caught so far, and shadows of the rest.
class FishPage
{
    class Picture : FrameworkElement
    {
        public Species Kind; public bool Known;
        public Picture() { Width = 104; Height = 64; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushOpacity(Known ? 1 : .13);
            dc.PushTransform(new TranslateTransform(50, 34));
            if (Known) Kind.Draw(dc);
            else dc.DrawText(Rig.Words("?", 34), new Point(-9, -26));
            dc.Pop(); dc.Pop();
        }
    }

    public static UIElement Make() { return new FishPage().page; }

    readonly StackPanel page = Manager.Page("Câu cá");
    readonly WrapPanel book = new WrapPanel { Margin = new Thickness(-5, 0, -5, 0) };
    readonly TextBlock money = Manager.Text("", 17, true), known = Manager.Hint(""), state = Manager.Hint("");
    CheckBox on;

    FishPage()
    {
        var turn = (DockPanel)Manager.Switch("Đi câu", "Làm việc bình thường là mèo câu cá", "Mèo đại diện của bạn ra một góc ngồi câu. App chỉ biết có người vừa đụng phím hay chuột, không biết phím nào. Nghỉ tay một lúc thì dễ gặp cá hiếm. Kéo hồ câu đi chỗ khác được.", Fishing.On, Fishing.Switch);
        on = turn.Children.OfType<CheckBox>().First();
        page.Children.Add(Manager.Group(turn));
        var row = new DockPanel { LastChildFill = false, Margin = new Thickness(4, 0, 4, 12) };
        var left = new StackPanel(); money.HorizontalAlignment = HorizontalAlignment.Left; left.Children.Add(money); left.Children.Add(state);
        row.Children.Add(left);
        DockPanel.SetDock(known, Dock.Right); known.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(known);
        page.Children.Add(row);
        page.Children.Add(book);
        page.IsVisibleChanged += delegate { Draw(); };
        Fishing.Changed += Draw;
    }

    static readonly string[] Frames = { "#D9CDBD", "#CFE3B4", "#A9D3EE", "#C9A7F0", "#FFC94D" }, Ranks = { "đồ linh tinh", "thường", "ngon", "hiếm", "huyền thoại" };

    void Draw()
    {
        if (!page.IsVisible) return;
        var g = Fishing.Game;
        if (on.IsChecked != Fishing.On) on.IsChecked = Fishing.On; // stopped at the pond
        money.Text = g.Dried + " cá khô";
        state.Text = "Hôm nay câu được " + g.Today;
        known.Text = "Đã gặp " + g.Book.Count + "/" + Species.All.Length;
        book.Children.Clear();
        foreach (var s in Species.All)
        {
            Angler.Entry e; bool met = g.Book.TryGetValue(s.Name, out e);
            var inside = new StackPanel();
            inside.Children.Add(new Picture { Kind = s, Known = met });
            var name = Manager.Text(met ? s.Name : "???", 12.5, true); name.TextWrapping = TextWrapping.Wrap; name.TextAlignment = TextAlignment.Center; name.Height = 34;
            inside.Children.Add(name);
            var line = Manager.Hint(met ? "×" + e.Count + (s.Rank == Rank.Junk ? "" : "  " + Species.Kilos(e.Best)) : Ranks[(int)s.Rank]); line.FontSize = 12; line.HorizontalAlignment = HorizontalAlignment.Center;
            inside.Children.Add(line);
            book.Children.Add(new Border { Child = inside, Width = 118, Background = met ? Brushes.White : Manager.Cream, BorderBrush = Manager.Paint(Frames[(int)s.Rank]), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(4, 2, 4, 8), Margin = new Thickness(5, 0, 5, 10), ToolTip = met ? s.Say + "  (" + Ranks[(int)s.Rank] + ", " + s.Worth + " cá khô)" : null });
        }
    }
}
