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
    public static bool On, Left; // Left: the pond is to the left of the cat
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
            if (p[0] == "left") Left = p.Length > 1 && p[1] == "1";
            if (p[0] == "at" && p.Length == 3 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { x = a; y = b; }
        }
        Game.Load(text);
        Game.Bites = () => { if (window != null) window.Bite(Game.Catch.Rank >= Rank.Rare); };
        Game.Lands = () =>
        {
            var c = Game.Catch;
            latest = Array.IndexOf(Species.All, c);
            if (window != null) window.Say(c.Name + (c.Rank == Rank.Junk ? "" : " " + Species.Kilos(Game.Weight)) + (Game.Record && c.Rank != Rank.Junk && Game.Book[c.Name].Count > 1 ? " (kỷ lục!)" : "") + "! " + c.Say);
            if (c.Rank >= Rank.Rare) { proudUntil = Program.Now + 45; }
            Crowd.See(null, Guests.Label(Guests.MyCoat), c);
            Save();
            Changed();
        };
    }
    public static void Keep() { Save(); Changed(); }
    static void Save() { Program.SaveFish(string.Format(CultureInfo.InvariantCulture, "on {0}\nat {1:0} {2:0}\nleft {3}\n", On ? 1 : 0, double.IsNaN(x) ? 0 : x, y, Left ? 1 : 0) + Game.Save()); }

    public static void Switch(bool on) { On = on; until = 0; Save(); Changed(); }
    public static void TurnAround() { Left = !Left; Save(); Changed(); if (window != null) window.Fit(); }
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
    // In front of that the last catch, two digits, and how many today. Versions from before there was fishing take it for a number and do not mind.
    public static int Sign { get { return !Busy ? 1 : (Program.Now < proudUntil ? 3 : 2) + 10 * latest + 1000 * Math.Min(9999, Game.Today); } }
    static int latest = 99; // place in Species.All, 99 for nothing yet
    public static void Read(string cat, out int sign, out Species caught, out int today)
    {
        int n; if (!int.TryParse(cat.Split('\t')[0], out n)) n = 1;
        sign = n % 10; if (sign < 1 || sign > 3) sign = 1;
        int which = n / 10 % 100; caught = which < Species.All.Length && n >= 1000 ? Species.All[which] : null;
        today = n / 1000;
    }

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
    // The cat at my pond laughs about somebody else, or answers those who laugh about it.
    public static void Laugh(string words) { if (window != null) window.Laugh(words); }
    public static void Answer(string words) { if (window != null) window.Say(words); }
    public static void Resize() { if (window != null) window.Fit(); }
    public static IEnumerable<Overlay> Windows { get { return window != null && window.Visible ? new Overlay[] { window } : new Overlay[0]; } }

    public static void Menu()
    {
        var m = new F.ContextMenuStrip();
        m.Items.Add("Sổ cá").Click += delegate { Program.OpenPage(5); };
        m.Items.Add(Left ? "Quay sang phải" : "Quay sang trái").Click += delegate { TurnAround(); };
        m.Items.Add("Thôi câu").Click += delegate { Switch(false); };
        Program.Popup(m);
    }
}

// What it says at the pond. Not often, and an old joke only after all the others.
static class Talk
{
    static readonly Random rnd = new Random();
    public static string Bite(bool big)
    {
        return big ? Mimic.Pick(rnd, "Ê ê, con này nặng lắm!!!", "Cần sắp gãy rồi!!!", "Trời ơi con gì bự dữ!!!", "Gọi thêm người lẹ!!!")
            : Mimic.Pick(rnd, "Ê ê có cá!", "Dính rồi! Gõ tiếp đi!", "Kéo phụ coi!", "Có con cắn câu nè!", "Nó chịu rep rồi!", "Lên lẹ còn họp!", "Nặng dữ, chắc cá có thâm niên");
    }
    public static string Cast() { return Mimic.Pick(rnd, "Quăng nè!", "Bay đi cưng!", "Ván mới!", "Lần này con bự!", "Né ra né ra!", "Đi làm đi, phao ơi"); }
    public static string Nibble() { return Mimic.Pick(rnd, "Suỵt...", "Có gì rỉa rỉa...", "Khoan khoan...", "Nó tới kìa...", "Đừng thở mạnh..."); }
    public static string Gone() { return Mimic.Pick(rnd, "M đâu rồi? Cá chờ nè!", "Về kéo phụ coi, tay tui mỏi rồi", "Con cá hỏi chừng nào m về"); }
    public static string Tired() { return Mimic.Pick(rnd, "M đứng dậy đi vòng vòng đi, tui cũng mỏi", "Hơn tiếng rồi đó, cá nó còn nghỉ", "Zzz... cá tự nhảy vô xô đi"); }
    public static string Quiet() { return Mimic.Pick(rnd, "Nước yên ghê, hình như có con xịn", "Nghỉ tay cái là cá lại gần liền", "Yên quá... nghe được tiếng lương về"); }
    public static string Wait(int today)
    {
        if (today >= 10 && rnd.Next(5) == 0) return Mimic.Pick(rnd, "Nay được " + today + " con, vượt KPI rồi", today + " con rồi, xin tăng lương được chưa?");
        return Mimic.Pick(rnd, "Tui câu cá, m câu giờ", "Cá nó seen mà hông rep", "Suỵt, cá đang họp", "Mồi hôm nay: deadline của m", "Ngồi đây tính lương theo giờ hay theo con?", "Cá ơi, KPI hôm nay là m đó", "Con hôm qua bự lắm, tại m hông thấy",
            "Nước yên như nhóm chat lúc sếp hỏi ai rảnh", "Gõ tiếp đi, tui lo phần cá", "Cá cũng né thứ Hai m ơi", "Nghề tay trái của tui đó", "Kiên nhẫn là một kỹ năng mềm", "Tui hông ngủ, tui đang tập trung", "Cá hỏi có trà chiều hông", "Hồ này thuê hay mua vậy?",
            "Câu hoài hông dính, chắc cá xin nghỉ phép", "M làm việc của m, cá làm việc của cá", "Bún mà nhảy xuống là tui nghỉ luôn", "Ai đi ngang nhớ khen tui nha", "Báo cáo: phao vẫn nổi", "Để tui ước tính: 2 con cá = 1 deadline", "Cá này kho hay chiên?");
    }
}

class FishWindow : Overlay
{
    readonly Rig rig = new Rig(3);
    readonly Tackle tackle = new Tackle();
    BubbleWindow bubble;
    double x, y, t, drawn, quietAt, talkAt = 12; // when it says something next
    Angler.Doing was; bool nibbled, called;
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
    public Point CatAt { get { return new Point(x + (Fishing.Left ? Pond.W - Pond.CatX : Pond.CatX) * Brain.Size, y + Pond.Floor * Brain.Size); } }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Brain.Size, Brain.Size));
        Pond.Draw(dc, rig, Guests.MyCoat, Fishing.Game, tackle, t, Fishing.Left);
        if (Guests.Online) { dc.PushTransform(new TranslateTransform(Fishing.Left ? Pond.W - Pond.CatX : Pond.CatX, Pond.Floor)); Rig.Tag(dc, Guests.Label(Guests.MyCoat), false); dc.Pop(); } // whose it is, like the others
        dc.Pop();
    }

    public void Say(string words)
    {
        if (!Visible) return;
        if (bubble == null) bubble = new BubbleWindow(words); else bubble.Change(words);
        quietAt = t + 3.5 + words.Length * .07;
    }
    double laughUntil;
    public void Laugh(string words) { laughUntil = t + 3.5; if (words != null) Say(words); }
    // Bites and catches speak up at once, the rest only into the silence.
    void Chatter(Angler g)
    {
        if (g.Now != was)
        {
            if (g.Now == Angler.Doing.Waiting && Dice(.15)) Say(Talk.Cast());
            was = g.Now; nibbled = called = false;
            talkAt = Dice(.4) ? t + 12 + 22 * Next() : double.MaxValue; // a fish a minute: it need not talk every time
        }
        if (g.Now == Angler.Doing.Bite && !called && g.Since > 60) { called = true; Say(Talk.Gone()); }
        if (g.Now != Angler.Doing.Waiting || bubble != null) return;
        if (g.Nibble > 0 && !nibbled) { nibbled = true; if (Dice(.25)) Say(Talk.Nibble()); return; }
        if (t < talkAt) return;
        talkAt = t + 60 + 90 * Next();
        var role = Voices.Of(Guests.MyCoat.Clothes, When.Pond);
        Say(g.Tired ? Talk.Tired() : role.Length > 0 && Dice(.6) ? Mimic.Pick(rnd, role) : g.Calm > .5 ? Talk.Quiet() : Talk.Wait(g.Today));
    }
    public void Bite(bool big) { if (big || Dice(.5)) Say(Talk.Bite(big)); }
    static readonly Random rnd = new Random();
    static double Next() { return rnd.NextDouble(); }
    static bool Dice(double chance) { return Next() < chance; }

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
        var mood = t < laughUntil || g.Now == Angler.Doing.Landed && g.Since > .5 && g.Since < 3.4 ? Mood.Happy : g.Now == Angler.Doing.Waiting && g.Tired ? Mood.Sleep : Mood.Sit;
        tackle.Step(dt, g);
        rig.Alert = lively && g.Now != Angler.Doing.Landed;
        rig.Update(dt, mood, 0, 0, 0, false, tackle.Look);
        Chatter(g);
        drawn += dt;
        if (drawn >= (lively ? .032 : .055) * Program.Strain) { drawn = 0; Redraw(); }
        if (bubble == null) return;
        if (t > quietAt) { Quiet(); return; }
        var at = CatAt;
        bubble.Follow(at.X + (Fishing.Left ? -1 : 1) * rig.HeadX * Brain.Size, at.Y + rig.HeadTop * Brain.Size);
    }
}

// The book: what has been caught so far, and shadows of the rest.
class FishPage
{
    public class Picture : FrameworkElement
    {
        public Species Kind; public bool Known;
        static readonly Brush Shadow = Manager.Paint("#C4B9AC");
        readonly double zoom;
        public Picture(double zoom = 1) { this.zoom = zoom; Width = 104 * zoom; Height = 64 * zoom; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 50 * zoom, 34 * zoom));
            if (Known) Kind.Draw(dc);
            else
            {
                // only its shadow
                var shape = new DrawingGroup();
                using (var inside = shape.Open()) Kind.Draw(inside);
                var all = shape.Bounds;
                dc.PushOpacityMask(new DrawingBrush(shape) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = all, ViewportUnits = BrushMappingMode.Absolute, Viewport = all });
                dc.DrawRectangle(Shadow, null, all);
                dc.Pop();
            }
            dc.Pop();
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
        var turnRound = Manager.Press(Manager.Text("Đổi hướng", 13.5, true), Brushes.White, "Đổi hướng câu", Fishing.TurnAround);
        turnRound.Padding = new Thickness(13, 6, 13, 6); turnRound.Margin = new Thickness(14, 0, 0, 0); turnRound.VerticalAlignment = VerticalAlignment.Center; turnRound.ToolTip = "Hồ ở bên trái hay bên phải mèo";
        DockPanel.SetDock(turnRound, Dock.Right); row.Children.Add(turnRound);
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
            Angler.Entry e; bool met = g.Book.TryGetValue(s.Name, out e); int have = g.Stock(s.Name);
            bool seen = met || have > 0; // a present shows as well, but only what was caught counts as met
            var inside = new StackPanel();
            inside.Children.Add(new Picture { Kind = s, Known = seen });
            var name = Manager.Text(seen ? s.Name : "Chưa gặp", 12.5, true); if (!seen) name.Foreground = Manager.Quiet; name.TextWrapping = TextWrapping.Wrap; name.TextAlignment = TextAlignment.Center; name.Height = 34;
            inside.Children.Add(name);
            var line = Manager.Hint(met ? "×" + have + (s.Rank == Rank.Junk ? "" : "  " + Species.Kilos(e.Best)) : seen ? "×" + have + "  được cho" : Ranks[(int)s.Rank]); line.FontSize = 12; line.HorizontalAlignment = HorizontalAlignment.Center;
            inside.Children.Add(line);
            book.Children.Add(new Border { Child = inside, Width = 118, Background = seen ? Brushes.White : Manager.Cream, BorderBrush = Manager.Paint(Frames[(int)s.Rank]), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(4, 2, 4, 8), Margin = new Thickness(5, 0, 5, 10), ToolTip = seen ? s.Say + "  (" + Ranks[(int)s.Rank] + ", " + s.Worth + " cá khô). " + (met ? "Đã câu " + e.Count + " con." : "Được cho, chưa tự câu.") : null });
        }
    }
}
