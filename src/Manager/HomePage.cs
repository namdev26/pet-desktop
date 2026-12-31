using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

// The house of one of us: the cats at the shore, whose they are, and what was posted. Mine has the whole herd in it as well.
class HomePage
{
    class Card { public Button Cat, Less, More; public Border Frame; public Portrait Portrait; public TextBlock Count; }

    public readonly View View;
    readonly bool mine; string friend; // friend: whose house, not mine
    readonly Cast cover = new Cast(), herd = new Cast(); readonly List<Card> cards = new List<Card>(); readonly Tools tools = new Tools();
    readonly Shore shore = new Shore(210, 1100, 0); readonly StackPanel page = new StackPanel(), who = new StackPanel(), yard = new StackPanel(); readonly DockPanel line = new DockPanel { Margin = new Thickness(4, 12, 0, 12) };
    readonly Posts posts; readonly WrapPanel tabs;
    string covered, titled, made; bool naming; int tab;

    public HomePage(string friend)
    {
        this.friend = friend; mine = friend == null;
        posts = new Posts(p => p.Kind != "cry" && p.From == (mine ? Feed.Me : this.friend), mine ? "Chưa đăng gì. Bấm Đăng ảnh để khoe mèo" : "Chưa thấy bài nào");
        page.Children.Add(shore); page.Children.Add(line);
        if (mine) { tabs = Manager.Tabs("home", new[] { "Bầy mèo", "Đã đăng" }, 0, i => { tab = i; Lay(); }); page.Children.Add(tabs); page.Children.Add(yard); } else page.Children.Add(Manager.Label("Đã đăng"));
        page.Children.Add(posts.Panel);
        View = new View { Title = mine ? "Nhà mình" : "", Body = mine ? Manager.Columns(page, tools.Panel, 236) : Manager.Scroll(page), Back = Tab.Friends, Sync = Sync, Tick = dt => { cover.Tick(dt); herd.Tick(dt); tools.Tick(dt); } };
        if (!mine) page.Margin = new Thickness(0, 0, 6, 14);
        Manager.Fitted += delegate { titled = null; Sync(); };
        Lay();
    }

    public void Visit(string id) { friend = id; covered = titled = null; }
    void Lay()
    {
        if (!mine) return;
        yard.Visibility = Manager.See(tab == 0); posts.Panel.Visibility = Manager.See(tab == 1); Sync();
    }

    public void Sync()
    {
        if (!View.Body.IsVisible) return;
        if (mine) Mine(); else Theirs();
        posts.Sync();
    }

    // ---- mine ----

    // the one that stands for me in the middle of the left half, the others around it
    static readonly double[] Seats = { .3, .13, .45, .59, .73 }, Near = { .5, .17, .83, -1, -1 };

    void Mine()
    {
        tools.Panel.Visibility = Manager.See(!Guests.Online); // online it is on the first page
        tools.Sync();
        tabs.Visibility = Manager.See(Guests.Online || Feed.All.Any(p => p.From == Feed.Me)); if (tabs.Visibility != Visibility.Visible && tab != 0) { ((RadioButton)tabs.Children[0]).IsChecked = true; return; }

        var here = Program.Coats.OrderBy(c => c == Guests.MyCoat ? 0 : 1).ToList(); Func<Coat, bool> awake = c => Program.Counts[Program.Coats.IndexOf(c)] > 0;
        here = here.OrderBy(c => c == Guests.MyCoat ? 0 : awake(c) ? 1 : 2).Take(Guests.Online ? Seats.Length : 4).ToList();
        string look = Guests.Online + string.Join("|", here.Select(c => c.Name + c.Look + awake(c)));
        if (look != covered)
        {
            covered = look; shore.Clear(); cover.Clear();
            for (int i = 0; i < here.Count; i++)
            {
                var c = here[i]; var inside = new StackPanel(); var cat = cover.Add(c, i == 0 ? .8 : .6, awake(c) ? Mood.Sit : Mood.Sleep); inside.Children.Add(cat); inside.Children.Add(Shore.Plate(c.Name, true));
                var b = new Button { Style = (Style)Manager.Look["Bare"], Content = inside, Padding = new Thickness(0), ToolTip = "Thay đồ" }; AutomationProperties.SetName(b, "Thay đồ cho " + c.Name); b.Click += delegate { Program.Dress(c); };
                shore.Add(b, Seats[i] * (Guests.Online ? 1 : 1.15), Near[i], i == 0 ? 12 : 8);
            }
        }

        look = Guests.MyName + (Guests.Cloud.Guild == null || !Guests.Online ? "" : Guests.Cloud.Guild.Look) + naming + Guests.Online + Account.Open;
        if (look != titled && !(naming && titled != null && titled.Contains("True" + Guests.Online))) { titled = look; Title(); }

        look = string.Join("|", Program.Coats.Select(c => c.Name + c.Look)) + Guests.MyCat;
        if (look != made) { made = look; Herd(); }
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i]; int n = Program.Counts[i]; bool on = n > 0;
            herd.Set(c.Portrait, on ? Mood.Sit : Mood.Sleep);
            c.Frame.Background = on ? Manager.Lit : Brushes.White; c.Frame.BorderBrush = on ? Manager.Yellow : Manager.Edge;
            AutomationProperties.SetItemStatus(c.Cat, on ? n + " con đang chơi" : "đang ngủ"); c.Cat.ToolTip = on ? "Bấm để cho đi ngủ" : "Bấm để gọi ra chơi";
            c.Count.Text = n.ToString(); c.Less.IsEnabled = on; c.More.IsEnabled = n < Program.Coats[i].Most;
        }
    }

    void Title()
    {
        line.Children.Clear();
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(FriendsPage.Button("Chụp ảnh", Brushes.White, () => new Studio(Guests.MyCoat).Show(), "Chụp ảnh mèo của bạn"));
        if (Guests.Online) { right.Children.Clear(); var post = Manager.Big("Đăng ảnh", "Đăng ảnh mèo", () => new Studio(Guests.MyCoat).Show()); right.Children.Add(post); }
        DockPanel.SetDock(right, Dock.Right); line.Children.Add(right);

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var row = new DockPanel { LastChildFill = false };
        if (naming)
        {
            var box = new TextBox { Text = Guests.MyName, MaxLength = 12, FontSize = 16, Width = 170 }; AutomationProperties.SetName(box, "Tên bạn"); bool done = false;
            Action<bool> end = keep => { if (done) return; done = true; naming = false; if (keep && box.Text.Trim() != Guests.MyName) { Guests.MyName = box.Text.Trim(); Guests.Save(); } titled = null; Sync(); };
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) end(true); if (e.Key == Key.Escape) end(false); }; box.LostKeyboardFocus += delegate { end(true); };
            row.Children.Add(box); box.Loaded += delegate { box.Focus(); box.SelectAll(); };
        }
        else
        {
            row.Children.Add(Big(Guests.MyName == "" ? "Nhà của bạn" : "Nhà của " + Guests.MyName));
            var pen = Manager.Bare("pencil", "", "Đổi tên bạn", () => { naming = true; titled = null; Sync(); }); pen.Padding = new Thickness(5); pen.ToolTip = "Đổi tên, bạn bè thấy tên này"; pen.Margin = new Thickness(4, 0, 0, 0); row.Children.Add(pen);
        }
        left.Children.Add(row); var g = Guests.Online ? Guests.Cloud.Guild : null; if (g != null) left.Children.Add(Under(g));
        line.Children.Add(left);
    }
    static TextBlock Big(string s) { var t = Manager.Text(s, 20, true); t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
    static UIElement Under(Flag g)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(new GuildCard.Banner(g, .3)); var t = Manager.Hint("Hội " + g.Name); t.Margin = new Thickness(5, 0, 0, 0); row.Children.Add(t); return row;
    }

    void Herd()
    {
        cards.Clear(); herd.Clear(); yard.Children.Clear();
        var top = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 9) };
        var sleep = FriendsPage.Button("Cho ngủ hết", Brushes.White, () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] > 0) Program.SetCount(i, 0); }, "Cho cả bầy đi ngủ"); var wake = FriendsPage.Button("Gọi cả bầy", Brushes.White, () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] == 0) Program.SetCount(i, 1); }, "Gọi cả bầy ra chơi");
        wake.Margin = new Thickness(0); top.Children.Add(wake); top.Children.Add(sleep); yard.Children.Add(top);
        var grid = Manager.Tiles(190, 2); grid.Margin = new Thickness(-5, 0, -5, 0);
        for (int i = 0; i < Program.Coats.Count; i++) grid.Children.Add(Make(i));
        if (Program.Coats.Count < 30)
        {
            var inside = new StackPanel(); inside.Children.Add(Manager.Text("+", 38, false)); inside.Children.Add(Manager.Text("Mèo mới", 14, true));
            var add = Manager.Press(inside, Brushes.Transparent, "Thêm mèo mới", () => Program.EditNew()); add.MinHeight = 172; add.Margin = new Thickness(5, 0, 5, 10); grid.Children.Add(add);
        }
        yard.Children.Add(grid);
    }

    UIElement Make(int i)
    {
        var coat = Program.Coats[i]; string name = coat.Name; bool me = coat == Guests.MyCoat; var c = new Card();
        c.Cat = new Button { Style = (Style)Manager.Look["Bare"], Padding = new Thickness(0) }; AutomationProperties.SetName(c.Cat, name); c.Cat.Click += delegate { Program.SetCount(i, Program.Counts[i] > 0 ? 0 : 1); };
        c.Cat.Content = c.Portrait = herd.Add(coat, .54, Program.Counts[i] > 0 ? Mood.Sit : Mood.Sleep, Prop.None, false, c.Cat);
        c.Less = Manager.Press(Manager.Text("−", 16, true), Brushes.White, "Bớt " + name, () => Program.SetCount(i, Program.Counts[i] - 1)); c.More = Manager.Press(Manager.Text("+", 16, true), Brushes.White, "Thêm " + name, () => Program.SetCount(i, Program.Counts[i] + 1));
        c.Less.Width = c.More.Width = 36; c.Less.Height = c.More.Height = 30; c.Count = Manager.Text("", 15, true); c.Count.Width = 32; c.Count.TextAlignment = TextAlignment.Center;
        var many = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) }; many.Children.Add(c.Less); many.Children.Add(c.Count); many.Children.Add(c.More);
        var inside = new StackPanel(); inside.Children.Add(c.Cat);
        var called = Manager.Text(name, 14.5, true); called.TextTrimming = TextTrimming.CharacterEllipsis;
        if (coat.IsDog) { called.Inlines.Add(new System.Windows.Documents.Run("  Limited") { FontSize = 11.5, Foreground = Palette.Brush("#B07A1E") }); called.ToolTip = "Chỉ có một con duy nhất"; }
        inside.Children.Add(called); inside.Children.Add(many);
        var both = new Grid(); both.Children.Add(inside);
        var pencil = Manager.Bare("pencil", "", "Sửa " + name, () => Program.Edit(coat)); pencil.Padding = new Thickness(5); pencil.ToolTip = "Sửa"; pencil.HorizontalAlignment = HorizontalAlignment.Right; pencil.VerticalAlignment = VerticalAlignment.Top; both.Children.Add(pencil);
        var star = Manager.Bare(me ? "star" : "star off", "", me ? name + " đang đại diện cho bạn" : "Cho " + name + " đại diện cho bạn", () => { Guests.MyCat = coat.Name; Guests.WakeMine(); Guests.Save(); Guests.Changed(); }); star.Padding = new Thickness(5); star.HorizontalAlignment = HorizontalAlignment.Left; star.VerticalAlignment = VerticalAlignment.Top;
        star.ToolTip = me ? "Con này đại diện cho bạn: bạn bè thấy nó, và nó đi câu" : "Cho con này đại diện cho bạn"; both.Children.Add(star);
        c.Frame = Manager.Group(both, 10); c.Frame.Padding = new Thickness(5, 5, 5, 11); c.Frame.Margin = new Thickness(5, 0, 5, 10); cards.Add(c);
        return c.Frame;
    }

    // ---- of a friend ----

    void Theirs()
    {
        var f = Guests.Cloud.Friends().FirstOrDefault(x => x.Id == friend); if (f == null) { if (covered != "") { covered = titled = ""; shore.Clear(); cover.Clear(); line.Children.Clear(); line.Children.Add(Manager.Hint("Không thấy nhà này nữa")); } return; }
        string id = f.Id, name = f.Name, look = id + name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + FriendsPage.State(f) + FriendsPage.Light(f);
        if (look != covered)
        {
            covered = look; shore.Clear(); cover.Clear(); var inside = new StackPanel(); inside.Children.Add(FriendsPage.Stand(cover, f, .9)); inside.Children.Add(Shore.Plate(name, false, FriendsPage.Light(f))); shore.Add(inside, .3, .5, 12);
        }
        var g = Guests.Cloud.FlagOf(id); look += g == null ? "" : g.Look; if (look == titled) return;
        titled = look; line.Children.Clear();
        var acts = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        acts.Children.Add(Manager.Small("paw", "Vuốt mèo của " + name, () => Guests.Send(id, "pet"))); acts.Children.Add(Manager.Small("poke", "Chọc " + name, () => Guests.Send(id, "poke"))); acts.Children.Add(Manager.Small("gift", "Tặng cá hoặc đồ cho " + name, () => Give.Open(id, name)));
        Button drop = null; bool sure = false;
        drop = FriendsPage.Button("Xoá bạn", Brushes.White, () => { if (!sure) { sure = true; ((TextBlock)drop.Content).Text = "Xoá thật?"; return; } Guests.Cloud.Unfriend(id); Program.OpenPage(Tab.Friends); }, "Xoá bạn " + name); acts.Children.Add(drop);
        var talk = Manager.Big("Nhắn", "Nhắn " + name, () => new Write(id, name).Show()); talk.Margin = new Thickness(8, 0, 0, 0); acts.Children.Add(talk);
        foreach (FrameworkElement b in acts.Children) b.VerticalAlignment = VerticalAlignment.Center;
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var head = Big("Nhà của " + name); head.HorizontalAlignment = HorizontalAlignment.Left; words.Children.Add(head);
        if (g != null) words.Children.Add(Under(g)); else words.Children.Add(Manager.Hint(FriendsPage.State(f)));
        DockPanel.SetDock(acts, Manager.Slim ? Dock.Bottom : Dock.Right); if (Manager.Slim) acts.Margin = new Thickness(-5, 8, 0, 0);
        line.Children.Add(acts); line.Children.Add(words);
    }
}
