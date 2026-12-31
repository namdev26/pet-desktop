using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// The friends, each on a card, and next to them how to get more of them.
class FriendsPage
{
    public readonly View View;
    readonly GuildCard guild = new GuildCard(); readonly Cast cast = new Cast();
    readonly StackPanel left = new StackPanel(), right = new StackPanel();
    readonly TextBlock code = Manager.Text("", 23, true), note = Manager.Hint("");
    readonly Button all;
    string drawn, stuck; // stuck: what the note says as long as there is no line

    public FriendsPage()
    {
        all = Manager.Big("Nhắn tất cả", "Nhắn tất cả bạn bè", () => new Write(null, "tất cả bạn bè").Show()); all.Margin = new Thickness(0, 0, 0, 11); right.Children.Add(all);

        var link = new StackPanel(); link.Children.Add(Manager.Heading("Mã của bạn"));
        var codes = new DockPanel { LastChildFill = false }; codes.Children.Add(code);
        var copy = Button("Chép", Brushes.White, () => { if (Guests.Cloud.Code != null) try { Clipboard.SetText(Guests.Cloud.Code); note.Text = "Đã chép, gửi cho bạn bè nhập là thành bạn"; } catch (System.Runtime.InteropServices.COMException) { } }, "Chép mã của bạn");
        DockPanel.SetDock(copy, Dock.Right); codes.Children.Add(copy); link.Children.Add(codes);
        var more = Manager.Heading("Thêm bạn"); more.Margin = new Thickness(0, 12, 0, 7); link.Children.Add(more);
        var ask = new DockPanel(); var box = new TextBox { MaxLength = 6, CharacterCasing = CharacterCasing.Upper, FontSize = 15 }; box.ToolTip = "Mã 6 ký tự của bạn bè"; AutomationProperties.SetName(box, "Mã của bạn bè"); Manager.Ghost(box, "Mã bạn bè");
        Action go = () => Guests.Cloud.Ask(box.Text, wrong => box.Dispatcher.BeginInvoke(new Action(() => { note.Text = wrong ?? "Đã gửi, chờ đồng ý"; if (wrong == null) box.Text = ""; })));
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) go(); };
        var add = Button("Kết bạn", Manager.Yellow, go); DockPanel.SetDock(add, Dock.Right); ask.Children.Add(add); ask.Children.Add(box); link.Children.Add(ask);
        note.Margin = new Thickness(2, 7, 0, 0); link.Children.Add(note);
        right.Children.Add(Manager.Group(link, 11)); right.Children.Add(guild.Panel);

        View = new View { Title = "Bạn bè", Body = Manager.Columns(left, right, 268), Sync = Draw, Tick = cast.Tick };
        Guests.Changed += Draw; Account.Changed += Draw;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; // friends also go silent without a word
        t.Tick += delegate { Draw(); }; t.Start();
    }

    public static Button Button(string label, Brush back, Action act, string name = null)
    {
        var b = Manager.Press(Manager.Text(label, 13.5, true), back, name ?? label, act);
        b.Padding = new Thickness(13, 5, 13, 7); b.Margin = new Thickness(6, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    // ---- how a friend is ----

    static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]> { { "on", new[] { "online", "#6BBF7B" } }, { "away", new[] { "đi vắng", "#E8B84A" } }, { "meet", new[] { "đang họp", "#D9665E" } }, { "lunch", new[] { "đi ăn", "#E8963C" } }, { "home", new[] { "đã về", "#8E93A8" } }, { "off", new[] { "offline", "#C9BBA8" } } };
    static string[] Word(Friend f) { return Words[Guests.Alive(f) && Words.ContainsKey(f.Status) ? f.Status : "off"]; }
    public static string State(Friend f) { return Guests.Doing(f, Throne.Is(f.Id) && f.Status == "on" && Guests.Alive(f) ? "trùm hồ" : Word(f)[0]); }
    public static string Light(Friend f) { return Word(f)[1]; }
    public static Coat CoatOf(Friend f) { int n; return Coat.Load(f.Cat, out n) ?? new Coat(f.Name, Fur.Plain, "#FFFFFF"); }
    // its cat, in the posture of what the friend is doing
    public static Portrait Stand(Cast cast, Friend f, double zoom, FrameworkElement under = null)
    {
        bool here = Guests.Alive(f); string s = here ? f.Status : "off"; bool fishes = Guests.Doing(f, "") != "", king = here && Throne.Is(f.Id);
        var p = cast.Add(CoatOf(f), zoom, fishes ? Mood.Sit : s == "away" ? Mood.Sleep : s == "home" || s == "lunch" ? Mood.Walk : king ? Mood.Happy : Mood.Sit,
            fishes ? Prop.Rod : s == "meet" ? Prop.Headset : s == "home" || s == "lunch" ? Prop.Backpack : Prop.None, king, under);
        p.On = here; p.HorizontalAlignment = HorizontalAlignment.Center;
        return p;
    }

    // ---- the page ----

    void Draw()
    {
        if (!View.Body.IsVisible) return;
        var c = Guests.Cloud; code.Text = c.Code ?? "······";
        string why = Guests.Online && !c.Connected ? c.Problem ?? Account.Problem ?? "Đang kết nối..." : null;
        if (why != null) note.Text = why; else if (note.Text == stuck) note.Text = "";
        stuck = why;
        if (c.Waiting == 0 && note.Text.StartsWith("Đã gửi")) note.Text = "";
        note.Visibility = Manager.See(note.Text != "");
        var friends = c.Friends(); var ask = c.Asking(); all.Visibility = Manager.See(friends.Count > 0);
        // only draw anew what looks different, or a button would vanish under the mouse
        string look = guild.Look + "|" + Guests.MyCoat.Look + "|" + string.Join("|", ask.Select(f => f.Id + f.Name + f.Cat)) + "|" + c.Waiting + "|" + string.Join("|", friends.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + State(f) + Light(f) + Guests.Unpinned.Contains(f.Id)));
        if (look == drawn) return;
        drawn = look; guild.Draw(); left.Children.Clear(); cast.Clear();

        foreach (var f in ask)
        {
            string id = f.Id; var row = new DockPanel(); row.Children.Add(new Head(CoatOf(f), 38) { Margin = new Thickness(0, 0, 10, 0) });
            var no = Button("Bỏ", Brushes.White, () => c.Decline(id), "Bỏ " + f.Name); var yes = Button("Đồng ý", Manager.Yellow, () => c.Accept(id), "Đồng ý " + f.Name);
            foreach (var b in new[] { no, yes }) { DockPanel.SetDock(b, Dock.Right); row.Children.Add(b); }
            var words = new TextBlock { FontSize = 14, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; words.Inlines.Add(new System.Windows.Documents.Run(f.Name) { FontWeight = FontWeights.SemiBold }); words.Inlines.Add(" muốn kết bạn"); row.Children.Add(words);
            var box = Manager.Group(row, 10); box.Padding = new Thickness(12, 8, 12, 8); box.Background = Palette.Brush("#FFF1F4"); box.BorderBrush = Palette.Brush("#F6C3CF"); left.Children.Add(box);
        }
        if (c.Waiting > 0) left.Children.Add(Manager.Label("Đang chờ " + c.Waiting + " người đồng ý"));
        if (friends.Count == 0) { Nobody(); return; }

        var ids = friends.Select(f => f.Id).ToArray(); bool any = ids.Any(i => !Guests.Unpinned.Contains(i)), first = true;
        foreach (bool here in new[] { true, false })
        {
            var some = friends.Where(f => Guests.Alive(f) == here).ToList(); if (some.Count == 0) continue;
            var top = new DockPanel { LastChildFill = false }; top.Children.Add(Manager.Label((here ? "Đang online" : "Offline") + " (" + some.Count + ")"));
            if (first && ids.Length > 1) { var both = Manager.Bare(any ? "hidden" : "eye", any ? "Ẩn hết" : "Hiện hết", (any ? "Ẩn hết" : "Hiện hết") + " mèo bạn bè", () => Guests.Pin(ids, !any)); both.ToolTip = any ? "Cất hết mèo bạn bè khỏi màn hình" : "Cho hết mèo bạn bè ra màn hình"; both.Padding = new Thickness(8, 1, 8, 2); both.Margin = new Thickness(0, -4, 0, 4); DockPanel.SetDock(both, Dock.Right); top.Children.Add(both); }
            first = false; left.Children.Add(top);
            var grid = Manager.Tiles(190, 2); grid.Margin = new Thickness(-5, 0, -5, 4);
            foreach (var f in some) grid.Children.Add(Card(f));
            left.Children.Add(grid);
        }
    }

    void Nobody()
    {
        var inside = new StackPanel { Margin = new Thickness(0, 16, 0, 16) }; inside.Children.Add(cast.Add(Guests.MyCoat, .7)); ((FrameworkElement)inside.Children[0]).HorizontalAlignment = HorizontalAlignment.Center;
        inside.Children.Add(Manager.Text("Chưa có bạn nào", 16, true)); var how = Manager.Hint("Chép mã của bạn gửi cho đồng nghiệp, hoặc nhập mã của họ"); how.HorizontalAlignment = HorizontalAlignment.Center; how.TextAlignment = TextAlignment.Center; inside.Children.Add(how);
        left.Children.Add(Manager.Group(inside));
    }

    UIElement Card(Friend f)
    {
        string id = f.Id, who = f.Name; bool here = !Guests.Unpinned.Contains(id);
        var inside = new StackPanel(); var cat = new StackPanel();
        var visit = new Button { Style = (Style)Manager.Look["Bare"], Content = cat, Padding = new Thickness(0, 4, 0, 2), HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = "Sang nhà " + who };
        cat.Children.Add(Stand(cast, f, .54, visit)); var name = Manager.Text(who, 14.5, true); name.TextTrimming = TextTrimming.CharacterEllipsis; cat.Children.Add(name);
        AutomationProperties.SetName(visit, "Sang nhà " + who); visit.Click += delegate { Program.Visit(id); }; inside.Children.Add(visit);
        var line = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
        line.Children.Add(new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, Fill = Palette.Brush(Light(f)), Margin = new Thickness(0, 2, 5, 0) }); line.Children.Add(Manager.Hint(State(f))); inside.Children.Add(line);
        var acts = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        var talk = Button("Nhắn", Manager.Yellow, () => new Write(id, who).Show(), "Nhắn " + who); talk.Margin = new Thickness(0); acts.Children.Add(talk);
        acts.Children.Add(Manager.Small("gift", "Tặng cá hoặc đồ cho " + who, () => Give.Open(id, who))); acts.Children.Add(Manager.Small("poke", "Chọc " + who, () => Guests.Send(id, "poke"))); inside.Children.Add(acts);
        var eye = Manager.Bare(here ? "eye" : "hidden", "", (here ? "Cất mèo của " : "Cho mèo của ") + who + (here ? " khỏi màn hình" : " ra màn hình"), () => Guests.Pin(new[] { id }, !here));
        eye.Padding = new Thickness(5); eye.HorizontalAlignment = HorizontalAlignment.Right; eye.VerticalAlignment = VerticalAlignment.Top; eye.Margin = new Thickness(0, 5, 5, 0);
        var both = new Grid(); both.Children.Add(inside); both.Children.Add(eye);
        var card = Manager.Group(both, 10); card.Padding = new Thickness(6, 4, 6, 11); card.Margin = new Thickness(5, 0, 5, 10);
        return card;
    }
}
