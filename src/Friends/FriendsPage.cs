using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

// The page: who I am, my code, and the friends.
class FriendsPage
{
    public static UIElement Make() { return new FriendsPage().page; }

    readonly StackPanel page = Manager.Page("Bạn bè");
    readonly GuildCard guild = new GuildCard();
    readonly StackPanel online = new StackPanel(), asking = new StackPanel(), friends = new StackPanel();
    readonly WrapPanel picks = new WrapPanel { Margin = new Thickness(-3, 4, -3, 0) };
    readonly StackPanel myself = new StackPanel { Width = 170, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock code = Manager.Text("", 24, true), note = Manager.Hint("");
    string drawn, stuck; // stuck: what the note says as long as there is no line
    TextBox name;

    FriendsPage()
    {
        // which cat is whose, in the colours they have on the screen
        var key = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -6, 0, 14) };
        key.Children.Add(Tag("Tên bạn bè", "#D6ECFF", true)); key.Children.Add(Meaning("mèo bạn bè"));
        key.Children.Add(Tag("Tên mèo", "#FFF3D6", false)); key.Children.Add(Meaning("mèo của bạn"));
        page.Children.Add(key);

        // me: my cat, big, and everything to change about it
        var me = new DockPanel();
        DockPanel.SetDock(myself, Dock.Left); me.Children.Add(myself);
        var about = new StackPanel { Margin = new Thickness(18, 0, 0, 0) };
        var row = new DockPanel();
        var label = Manager.Text("Tên bạn", 15, true); label.Margin = new Thickness(0, 0, 14, 0);
        name = new TextBox { Text = Guests.MyName, MaxLength = 12 };
        System.Windows.Automation.AutomationProperties.SetName(name, "Tên bạn");
        name.TextChanged += delegate { if (name.Text.Trim() == Guests.MyName) return; Guests.MyName = name.Text.Trim(); Guests.Save(); };
        row.Children.Add(label); row.Children.Add(name);
        about.Children.Add(row);
        var change = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 12, 0, 0) };
        change.Children.Add(Button("Sửa mèo", Manager.Yellow, () => Program.Edit(Guests.MyCoat), "Sửa mèo của bạn"));
        change.Children.Add(Button("Mèo mới", Brushes_White, () => { Guests.MyCat = Program.EditNew().Name; Guests.Save(); }, "Tạo mèo mới cho bạn"));
        about.Children.Add(change);
        var pick = Manager.Hint("Hoặc chọn con khác"); pick.Margin = new Thickness(0, 14, 0, 0);
        about.Children.Add(pick); about.Children.Add(picks);
        me.Children.Add(about);
        page.Children.Add(Manager.Group(me));
        page.Children.Add(asking);
        page.Children.Add(guild.Panel);
        page.Children.Add(friends);

        var codes = new DockPanel { LastChildFill = false };
        var ml = Manager.Text("Mã của bạn", 15, true); ml.Margin = new Thickness(0, 0, 16, 0);
        codes.Children.Add(ml); codes.Children.Add(code);
        var copy = Button("Chép", Brushes_White, () => { if (Guests.Cloud.Code != null) try { Clipboard.SetText(Guests.Cloud.Code); note.Text = "Đã chép"; } catch (System.Runtime.InteropServices.COMException) { } });
        DockPanel.SetDock(copy, Dock.Right); codes.Children.Add(copy);
        var ask = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var box = new TextBox { MaxLength = 6, CharacterCasing = CharacterCasing.Upper, FontSize = 16 };
        System.Windows.Automation.AutomationProperties.SetName(box, "Mã của bạn bè");
        Action go = () => Guests.Cloud.Ask(box.Text, wrong => page.Dispatcher.BeginInvoke(new Action(() => { note.Text = wrong ?? "Đã gửi, chờ đồng ý"; if (wrong == null) box.Text = ""; })));
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) go(); };
        var add = Button("Kết bạn", Manager.Yellow, go);
        DockPanel.SetDock(add, Dock.Right); ask.Children.Add(add); ask.Children.Add(box);
        note.Margin = new Thickness(2, 6, 0, 0);
        var link = new StackPanel(); link.Children.Add(codes); link.Children.Add(ask); link.Children.Add(note);
        online.Children.Add(Manager.Group(link));

        online.Children.Add(Manager.Group(Manager.Switch("Ẩn trạng thái", "", "Bạn bè chỉ thấy online hoặc offline.", Guests.Quiet, q => { Guests.Quiet = q; Guests.Save(); })));
        page.Children.Add(online);
        if (Account.Ready) page.Children.Add(AccountCard.State());
        AccountCard.Guard(page);
        page.IsVisibleChanged += delegate { drawn = null; Draw(); };
        Guests.Changed += Draw; Account.Changed += Draw;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; // friends also go silent without a word
        t.Tick += delegate { Draw(); };
        t.Start();
        Draw();
    }

    static System.Windows.Media.Brush Brushes_White { get { return System.Windows.Media.Brushes.White; } }
    public static Button Button(string label, System.Windows.Media.Brush back, Action act, string name = null)
    {
        var b = Manager.Press(Manager.Text(label, 13.5, true), back, name ?? label, act);
        b.Padding = new Thickness(13, 6, 13, 6); b.Margin = new Thickness(8, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]> { { "on", new[] { "online", "#6BBF7B" } }, { "away", new[] { "đi vắng", "#E8B84A" } }, { "meet", new[] { "đang họp", "#D9665E" } }, { "lunch", new[] { "đi ăn", "#E8963C" } }, { "home", new[] { "đã về", "#8E93A8" } }, { "off", new[] { "offline", "#C9BBA8" } } };

    void Draw()
    {
        if (!page.IsVisible) return;
        var c = Guests.Cloud;
        code.Text = c.Code ?? "······";
        if (!name.IsKeyboardFocused && name.Text != Guests.MyName) name.Text = Guests.MyName; // changed on another computer
        string why = Guests.Online && !c.Connected ? c.Problem ?? Account.Problem ?? "Đang kết nối..." : null;
        if (why != null) note.Text = why; else if (note.Text == stuck) note.Text = "";
        stuck = why;
        if (c.Waiting == 0 && note.Text.StartsWith("Đã gửi")) note.Text = "";
        var all = c.Friends(); var ask = c.Asking();
        // only draw anew what looks different, or a button would vanish under the mouse
        string look = guild.Look + "|" + Guests.MyCat + "|" + string.Join("|", Program.Coats.Select(x => x.Name + x.Look)) + "|" + string.Join("|", ask.Select(f => f.Id + f.Name + f.Cat)) + "|" + c.Waiting + "|" + string.Join("|", all.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + Guests.Doing(f, "") + (Guests.Alive(f) ? f.Status : "off") + Guests.Unpinned.Contains(f.Id)));
        if (look == drawn) return;
        drawn = look;
        guild.Draw();

        myself.Children.Clear();
        var big = Manager.Press(new Portrait(.62) { Coat = Guests.MyCoat, On = true, Rig = new Rig(2) }, Manager.Lit, "Mèo của bạn: " + Guests.MyCoat.Name, () => Program.Edit(Guests.MyCoat));
        big.ToolTip = "Bấm để sửa"; big.Padding = new Thickness(4);
        myself.Children.Add(big);
        var seen = Manager.Text("Bạn bè thấy bạn là con này", 12, false); seen.Foreground = Manager.Quiet; seen.Margin = new Thickness(0, 6, 0, 0);
        myself.Children.Add(seen);

        picks.Children.Clear();
        foreach (var coat in Program.Coats)
        {
            var mine = coat; bool chosen = coat == Guests.MyCoat;
            var b = Manager.Press(new Portrait(.29) { Coat = coat, On = true, Rig = new Rig(2) }, chosen ? Manager.Lit : System.Windows.Media.Brushes.White, "Đại diện: " + coat.Name, () => { Guests.MyCat = mine.Name; Guests.WakeMine(); Guests.Save(); Draw(); });
            b.Margin = new Thickness(3); b.ToolTip = coat.Name;
            if (chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            picks.Children.Add(b);
        }

        asking.Children.Clear();
        foreach (var f in ask)
        {
            string id = f.Id;
            asking.Children.Add(Manager.Group(Row(f, "muốn kết bạn", "#F0709A", true, Button("Đồng ý", Manager.Yellow, () => c.Accept(id), "Đồng ý " + f.Name), Button("Bỏ", System.Windows.Media.Brushes.White, () => c.Decline(id), "Bỏ " + f.Name)), 10));
        }

        friends.Children.Clear();
        if (c.Waiting > 0) { var w = Manager.Hint("Đang chờ " + c.Waiting + " người đồng ý"); w.Margin = new Thickness(4, 0, 0, 10); friends.Children.Add(w); }
        if (all.Count > 0)
        {
            var ids = all.Select(f => f.Id).ToArray();
            var top = new DockPanel { LastChildFill = false, Margin = new Thickness(4, 0, 0, 10) };
            top.Children.Add(Manager.Text("Hiện " + ids.Count(i => !Guests.Unpinned.Contains(i)) + "/" + ids.Length + " bạn", 15, true));
            foreach (var b in new[] { Button("Ẩn hết", System.Windows.Media.Brushes.White, () => Guests.Pin(ids, false), "Ẩn hết mèo bạn bè"), Button("Hiện hết", System.Windows.Media.Brushes.White, () => Guests.Pin(ids, true), "Hiện hết mèo bạn bè"), Button("Nhắn tất cả", Manager.Yellow, () => new Write(null, "tất cả " + ids.Length + " bạn").Show(), "Nhắn tất cả bạn bè") }) { DockPanel.SetDock(b, Dock.Right); top.Children.Add(b); }
            friends.Children.Add(top);
        }
        bool? alive = null;
        foreach (var f in all.OrderBy(f => Guests.Alive(f) ? 0 : 1))
        {
            if (alive != Guests.Alive(f))
            {
                alive = Guests.Alive(f);
                var title = Manager.Text((alive.Value ? "Đang online" : "Offline") + " (" + all.Count(x => Guests.Alive(x) == alive) + ")", 13.5, true);
                title.Foreground = Manager.Quiet; title.HorizontalAlignment = HorizontalAlignment.Left; title.Margin = new Thickness(4, 4, 0, 6);
                friends.Children.Add(title);
            }
            string id = f.Id, who = f.Name;
            var state = Words[Guests.Alive(f) && Words.ContainsKey(f.Status) ? f.Status : "off"];
            bool here = !Guests.Unpinned.Contains(id);
            Button drop = null; bool sure = false;
            drop = Button("Xoá", System.Windows.Media.Brushes.White, () => { if (!sure) { sure = true; ((TextBlock)drop.Content).Text = "Xoá thật?"; return; } c.Unfriend(id); }, "Xoá bạn " + who);
            var tick = new CheckBox { Style = (Style)Manager.Look["Tick"], IsChecked = here, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-6, 0, 8, 0), ToolTip = "Hiện mèo của " + who };
            System.Windows.Automation.AutomationProperties.SetName(tick, "Hiện mèo của " + who);
            tick.Checked += delegate { Guests.Pin(new[] { id }, true); };
            tick.Unchecked += delegate { Guests.Pin(new[] { id }, false); };
            var row = Row(f, Guests.Doing(f, state[0]), state[1], here,
                Button("Nhắn", Manager.Yellow, () => new Write(id, who).Show(), "Nhắn " + who),
                Button("Tặng", System.Windows.Media.Brushes.White, () => Give.Open(id, who), "Tặng cá hoặc đồ cho " + who),
                Button("Chọc", System.Windows.Media.Brushes.White, () => Guests.Send(id, "poke"), "Chọc " + who),
                drop);
            row.Children.Insert(0, tick);
            var frame = Manager.Group(row, 10);
            if (here) { frame.Background = Manager.Lit; frame.BorderBrush = Manager.Yellow; }
            friends.Children.Add(frame);
        }
    }

    static UIElement Tag(string text, string color, bool dot)
    {
        var inside = new StackPanel { Orientation = Orientation.Horizontal };
        if (dot) inside.Children.Add(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Palette.Brush("#3FAE5A"), Margin = new Thickness(0, 1, 5, 0) });
        inside.Children.Add(Manager.Text(text, 12, true));
        return new Border { Child = inside, Background = Palette.Brush(color), BorderBrush = Manager.Ink, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(11), Padding = new Thickness(9, 1, 9, 3) };
    }
    static UIElement Meaning(string text) { var t = Manager.Hint(text); t.Margin = new Thickness(7, 2, 20, 0); return t; }

    static DockPanel Row(Friend f, string state, string color, bool here, params Button[] buttons)
    {
        int n;
        var row = new DockPanel();
        var coat = Coat.Load(f.Cat, out n) ?? new Coat(f.Name, Fur.Plain, "#FFFFFF");
        row.Children.Add(new Portrait(.27) { Coat = coat, On = here, Rig = new Rig(2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-6, -4, 6, -4) });
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var b in buttons) { b.Margin = new Thickness(6, 0, 0, 0); b.Padding = new Thickness(11, 5, 11, 5); right.Children.Add(b); }
        DockPanel.SetDock(right, Dock.Right); row.Children.Add(right);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var name = Manager.Text(f.Name, 15, true); name.HorizontalAlignment = HorizontalAlignment.Left; name.TextTrimming = TextTrimming.CharacterEllipsis;
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, Fill = Palette.Brush(color), Margin = new Thickness(0, 2, 5, 0) }); line.Children.Add(Manager.Hint(state));
        words.Children.Add(name); words.Children.Add(line);
        row.Children.Add(words);
        return row;
    }
}
