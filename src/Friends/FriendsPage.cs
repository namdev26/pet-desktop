using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The friends on a meadow, each in the posture of what they do. My flag stands on the left, and on the right a sign with how to get more of them.
class FriendsPage
{
    public readonly View View;
    readonly Manager window; readonly Canvas body = new Canvas(), flag = new Canvas(), meadow = new Canvas(), tools = new Canvas(); readonly Cast cast = new Cast(); readonly Pager pager;
    readonly StackPanel code = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; readonly TextBlock note = Ui.Wrapped("", 16); readonly Border board;
    string drawn, flown, lettered, said = ""; // said: the answer to the last thing I did at the sign

    // between the feet, and how large. The last one is for who wants to be a friend, if there is somebody
    static readonly double[][] Seats = { new[] { 369, 557, .95 }, new[] { 261, 350, .85 }, new[] { 415, 356, .85 }, new[] { 563, 358, .85 }, new[] { 113, 552, .88 }, new[] { 662, 562, .86 } };

    public FriendsPage(Manager window)
    {
        this.window = window; body.Background = Brushes.Transparent; foreach (var c in new[] { flag, meadow, tools }) body.Children.Add(c);
        Ui.Put(body, code, 777, 228, 0, .5); Ui.Put(body, Ui.Pic("copy", 40, "Chép mã của bạn", () => { if (Guests.Cloud.Code == null) return; try { Clipboard.SetText(Guests.Cloud.Code); Say("Đã chép, gửi cho bạn bè nhập là thành bạn"); } catch (System.Runtime.InteropServices.COMException) { Say("Clipboard đang bận, thử lại nha"); } }), 950, 206);
        var box = Ui.Field("Mã bạn bè", 6, "Mã của bạn bè"); box.CharacterCasing = CharacterCasing.Upper; box.ToolTip = "Mã 6 ký tự của bạn bè"; box.Width = 140; box.Height = 42; box.HorizontalContentAlignment = HorizontalAlignment.Center;
        Action go = () => Guests.Cloud.Ask(box.Text, wrong => box.Dispatcher.BeginInvoke(new Action(() => { Say(wrong ?? "Đã gửi, chờ đồng ý"); if (wrong == null) box.Text = ""; })));
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) go(); }; Ui.Put(body, box, 776, 309); Ui.Put(body, Ui.Pic("plus", 42, "Kết bạn", go), 928, 309);
        note.TextAlignment = TextAlignment.Center; note.HorizontalAlignment = HorizontalAlignment.Center; note.MaxHeight = 84; board = Ui.Panel(note); board.Width = 248; board.Padding = new Thickness(10, 6, 10, 8); Ui.Put(body, board, 760, 396);
        pager = new Pager(body, 6, 6, 708, 428, 38, "bạn bè", Sync); pager.Wheel(body);
        View = new View { Body = body, Scene = "meadow", Paint = Paint, Sync = Sync, Tick = cast.Tick, Shown = () => { pager.At = 0; said = ""; } };
    }
    void Say(string what) { said = what; Sync(); }

    static void Paint(DrawingContext dc, Rect all)
    {
        Backdrop.Shore(dc, all, 3230, -1180, -84); var edge = Palette.Pen(Ui.Line, Ui.Thick);
        dc.DrawRectangle(Palette.Brush("#B5653A"), edge, new Rect(872, 180, 22, 424)); foreach (double y in new[] { 192.0, 294 }) dc.DrawRoundedRectangle(Brushes.White, edge, new Rect(760, y, 248, 72), 10, 10); dc.PushTransform(new TranslateTransform(837, 572)); Tuft(dc); dc.Pop();
    }
    static readonly Geometry Blades = Palette.Shape("M14,40 Q10,22 2,14 Q20,18 24,34 Q26,16 20,4 Q36,16 36,38Z M56,40 Q56,20 70,8 Q66,22 68,32 Q76,20 90,18 Q80,28 78,40Z");
    static void Tuft(DrawingContext dc) { dc.DrawEllipse(Palette.Brush("#B98A62"), Palette.Pen(Ui.Line, Ui.Thick), new Point(46, 34), 36, 10); dc.DrawGeometry(Palette.Brush("#8FBF6E"), Palette.Pen(Palette.Brush("#5F8F4B"), 2.6), Blades); }

    public static Button Button(string label, Brush back, Action act, string name = null) // old
    {
        var b = Manager.Press(Manager.Text(label, 13.5, true), back, name ?? label, act);
        b.Padding = new Thickness(13, 5, 13, 7); b.Margin = new Thickness(6, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    // ---- how a friend is ----

    static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]> { { "on", new[] { "online", "#3FAE5A" } }, { "away", new[] { "đi vắng", "#E8B84A" } }, { "meet", new[] { "đang họp", "#D9665E" } }, { "lunch", new[] { "đi ăn", "#E8963C" } }, { "home", new[] { "đã về", "#8E93A8" } }, { "off", new[] { "offline", "#B9AFA4" } } };
    static string[] Word(Friend f) { return Words[Guests.Alive(f) && Words.ContainsKey(f.Status) ? f.Status : "off"]; }
    public static string State(Friend f) { return Guests.Doing(f, Throne.Is(f.Id) && f.Status == "on" && Guests.Alive(f) ? "trùm hồ" : Word(f)[0]); }
    public static string Light(Friend f) { return Word(f)[1]; }
    public static Coat CoatOf(Friend f) { int n; return Coat.Load(f.Cat, out n) ?? new Coat(f.Name, Fur.Plain, "#FFFFFF"); }
    // its cat, in the posture of what the friend is doing
    public static Portrait Stand(Cast cast, Friend f, double zoom, FrameworkElement under = null)
    {
        bool here = Guests.Alive(f); string s = here ? f.Status : "off"; bool fishes = Guests.Doing(f, "") != "", king = here && Throne.Is(f.Id);
        var p = cast.Add(CoatOf(f), zoom, fishes ? Mood.Sit : s == "away" || s == "off" ? Mood.Sleep : s == "home" || s == "lunch" ? Mood.Walk : king ? Mood.Happy : Mood.Sit,
            fishes ? Prop.Rod : s == "meet" ? Prop.Headset : s == "home" || s == "lunch" ? Prop.Backpack : Prop.None, king, under);
        p.On = here; p.HorizontalAlignment = HorizontalAlignment.Center;
        return p;
    }
    // what of a friend can be seen, without what comes with every sign of life
    public static string LookOf(Friend f) { return f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + State(f) + Light(f); }

    // ---- the page ----

    void Sync()
    {
        if (!body.IsVisible) return;
        var c = Guests.Cloud; string mine = c.Code ?? "······"; if (mine != lettered) { lettered = mine; code.Children.Clear(); foreach (char l in mine) { var t = Ui.Text(l.ToString(), 31); t.FontWeight = FontWeights.Bold; t.Margin = new Thickness(0, 0, 4, 0); code.Children.Add(t); } AutomationProperties.SetName(code, "Mã của bạn " + mine); }
        string tell = Guests.Online && !c.Connected ? c.Problem ?? Account.Problem ?? "Đang kết nối..." : said != "" && !(c.Waiting == 0 && said.StartsWith("Đã gửi")) ? said : c.Waiting > 0 ? "Đang chờ " + c.Waiting + " người đồng ý" : ""; note.Text = tell; board.Visibility = Ui.See(tell != "");

        var g = c.Guild; int called = c.Invitations().Count; string look = c.HasGuilds + (g == null ? "" : g.Look) + called; if (look != flown) { flown = look; Ui.Anew(flag, () => { if (c.HasGuilds) Fly(g, called); }); }

        var ask = c.Asking().FirstOrDefault(); pager.Per = ask == null ? 6 : 5; var friends = c.Friends().OrderBy(f => Guests.Alive(f) ? 0 : 1).ThenBy(f => f.Name, StringComparer.CurrentCulture).ToList(); var some = pager.Cut(friends); bool any = friends.Any(f => !Guests.Unpinned.Contains(f.Id));
        look = string.Join("|", some.Select(LookOf)) + "|" + (ask == null ? "" : ask.Id + ask.Name + ask.Cat) + "|" + friends.Count + any + (friends.Count == 0 ? Guests.MyCoat.Look : ""); if (look == drawn) return;
        drawn = look; cast.Clear(); Ui.Anew(meadow, () => Meadow(some, ask, friends.Count == 0)); Ui.Anew(tools, () => Tools(friends.Select(f => f.Id).ToArray(), any));
    }

    void Fly(Guild g, int called)
    {
        var inside = new Grid(); inside.Children.Add(g != null ? (FrameworkElement)new GuildCard.Banner(g, 3.3) : new Drawn(dc => { dc.DrawLine(Palette.Pen(Ui.Line, 4), new Point(0, 0), new Point(0, -52)); var p = new Pen(Ui.Line, 1.5) { DashStyle = new DashStyle(new[] { 2.6, 1.8 }, 0) }; dc.DrawGeometry(Palette.Brush("#B8FFFFFF"), p, Palette.Shape("M0,-52 C12,-60 24,-44 40,-52 L40,-24 C24,-16 12,-32 0,-24Z")); }, 146, 190));
        if (g == null) inside.Children.Add(new Icon("plus", 50) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 34, 0, 0) }); var red = Ui.Badge(); Ui.Count(red, g == null ? called : 0); red.Margin = new Thickness(0, 4, -4, 0); inside.Children.Add(red);
        string name = g != null ? "Hội " + g.Name : called > 0 ? "Có hội mời bạn" : "Lập hội"; Ui.Put(flag, Ui.Thing(inside, name, GuildCard.Open), 46, 318, 0, 1);
        flag.Children.Add(new Drawn(Tuft, 94, 50) { IsHitTestVisible = false }); Canvas.SetLeft(flag.Children[1], 8); Canvas.SetTop(flag.Children[1], 284); Ui.Put(flag, Ui.Tag(g != null ? g.Name : "Hội"), 56, 334, .5);
    }

    void Meadow(List<Friend> some, Friend ask, bool nobody)
    {
        for (int i = 0; i < some.Count; i++)
        {
            var f = some[i]; double x = Seats[i][0], y = Seats[i][1], z = Seats[i][2]; var b = Ui.Thing(null, f.Name + ", " + State(f), () => window.Ring(f, z, x, y)); b.Content = Ui.Snug(Stand(cast, f, z, b), z);
            Canvas.SetLeft(b, x - (Art.W / 2 - 44) * z); Canvas.SetTop(b, y - (Art.Floor - 26) * z); meadow.Children.Add(b); Ui.Put(meadow, Ui.Tag(f.Name, Light(f)), x, y + 7, .5);
        }
        if (ask != null)
        {
            string id = ask.Id; var s = Seats[5]; Ui.Stand(meadow, cast.Add(CoatOf(ask), s[2], Mood.Sit), s[2], s[0], s[1]).IsHitTestVisible = false; Ui.Put(meadow, Ui.Tag(ask.Name), s[0], s[1] + 7, .5);
            var two = Ui.Row(12, Ui.Pic("check", 42, "Đồng ý " + ask.Name, () => Guests.Cloud.Accept(id)), Ui.Pic("no", 42, "Bỏ " + ask.Name, () => Guests.Cloud.Decline(id))); var bubble = Ui.Bubble(two); bubble.ToolTip = ask.Name + " muốn kết bạn"; Ui.Put(meadow, bubble, s[0], s[1] - 118, .5, 1);
        }
        if (!nobody) return;
        Ui.Stand(meadow, cast.Add(Guests.MyCoat, 1.1, Mood.Sit), 1.1, 400, 557).IsHitTestVisible = false; var how = Ui.Wrapped("Gửi mã của bạn cho đồng nghiệp, hoặc nhập mã của họ", 19); how.MaxWidth = 250; how.TextAlignment = TextAlignment.Center; Ui.Put(meadow, Ui.Bubble(how), 400, 392, .5, 1);
    }

    void Tools(string[] ids, bool any)
    {
        if (ids.Length == 0) return;
        Ui.Put(tools, Ui.Pic("horn", 66, "Nhắn tất cả bạn bè", () => new Write(null, "tất cả bạn bè").Show(), true), 926, 506); if (ids.Length < 2) return;
        var two = new Grid { Width = 78, Height = 64 }; two.Children.Add(new Icon("cat0", 48, true) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }); two.Children.Add(new Icon(any ? "hidecat" : "cat0", 52, true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom });
        Ui.Put(tools, Ui.Thing(two, (any ? "Ẩn hết" : "Hiện hết") + " mèo bạn bè", () => Guests.Pin(ids, !any), any ? "Cất hết mèo bạn bè khỏi màn hình" : "Cho hết mèo bạn bè ra màn hình"), 800, 498, .5); Ui.Put(tools, Ui.Tag(any ? "Ẩn hết" : "Hiện hết"), 800, 566, .5);
    }
}
