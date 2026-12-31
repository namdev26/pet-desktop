using System;
using System.Windows;
using System.Windows.Media;
using F = System.Windows.Forms;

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
    double x, y, t, quietAt, talkAt = 12; // when it says something next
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
            if (carried) Fishing.MoveTo(this.x, this.y); else Program.OpenPage(Tab.Fish);
        };
        Fit();
    }
    protected override void RightClick() { Fishing.Menu(); }
    public void Put(double left, double top) { x = left; y = top; MoveTo(x, y); }
    public void Fit() { SetSize(Pond.W * Brain.Size, Pond.H * Brain.Size); MoveTo(x, y); Redraw(); }
    public Point CatAt { get { return new Point(x + (Fishing.Left ? Pond.W - Pond.CatX : Pond.CatX) * Brain.Size, y + Pond.Floor * Brain.Size); } }

    public Point Head { get { return new Point((Fishing.Left ? -1 : 1) * rig.HeadX, rig.HeadTop); } } // seen from there

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Brain.Size, Brain.Size));
        Pond.Draw(dc, rig, Guests.MyCoat, Fishing.Game, tackle, t, Fishing.Left);
        if (Guests.Online) { dc.PushTransform(new TranslateTransform(Fishing.Left ? Pond.W - Pond.CatX : Pond.CatX, Pond.Floor)); Rig.Tag(dc, Guests.Label(Guests.MyCoat), false, Guests.Cloud.Guild); dc.Pop(); } // whose it is, like the others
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
        if (Program.Due(!lively, 1)) Redraw();
        if (bubble == null) return;
        if (t > quietAt) { Quiet(); return; }
        var at = CatAt;
        bubble.Follow(at.X + (Fishing.Left ? -1 : 1) * rig.HeadX * Brain.Size, at.Y + rig.HeadTop * Brain.Size);
    }
}
