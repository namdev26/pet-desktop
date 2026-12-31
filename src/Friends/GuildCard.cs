using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The guild on the page of the friends: found one, get in, see who is in it, and what its leader can do.
class GuildCard
{
    public class Banner : FrameworkElement
    {
        readonly Flag flag; readonly double zoom;
        public Banner(Flag flag, double zoom) { this.flag = flag; this.zoom = zoom; Width = 48 * zoom; Height = 62 * zoom; VerticalAlignment = VerticalAlignment.Center; }
        protected override void OnRender(DrawingContext dc) { dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 3 * zoom, 59 * zoom)); flag.Draw(dc); dc.Pop(); }
    }

    public readonly StackPanel Panel = new StackPanel();
    readonly TextBlock note = Manager.Hint("");
    readonly HashSet<string> busy = new HashSet<string>(); // a request is on its way, the button waits for the answer

    // what is on it, to draw it anew only when that changes
    public string Look
    {
        get
        {
            var c = Guests.Cloud; var g = c.Guild;
            return c.HasGuilds + "|" + c.NoGuilds + (g == null ? "" : g.Look + g.Leader + g.Leaderless(c.Now) + g.CriesLeft(Guild.Day(DateTime.Now)) + string.Join(",", g.Mates.Select(m => m.Id + m.Name)))
                + "|" + string.Join(",", c.Invitations().Select(i => i.Look + i.From)) + "|" + string.Join(",", c.Friends().Select(f => c.FlagOf(f.Id) == null)) + string.Join(",", Guests.Invited) + "|" + string.Join(",", busy) + note.Text;
        }
    }

    // After an answer of the server.
    void Say(string wrong) { note.Text = wrong ?? ""; Guests.Changed(); }
    Action<string> Answer(string what, Action worked = null)
    {
        busy.Add(what); note.Text = "";
        return wrong => Panel.Dispatcher.BeginInvoke(new Action(() => { busy.Remove(what); if (wrong == null && worked != null) worked(); Say(wrong); }));
    }

    static Button Small(string label, Brush back, string name, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 13.5, true), back, name, act);
        b.Padding = new Thickness(12, 5, 12, 7); b.Margin = new Thickness(6, 6, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }
    // the column is narrow: what can be done stands below
    static WrapPanel Below() { return new WrapPanel { Margin = new Thickness(-6, 4, 0, 0) }; }
    // asks once more in its own words
    static Button Twice(string label, string sure, string name, Action act)
    {
        Button b = null; bool asked = false;
        b = Small(label, Brushes.White, name, () => { if (!asked) { asked = true; ((TextBlock)b.Content).Text = sure; return; } act(); });
        return b;
    }

    public void Draw()
    {
        Panel.Children.Clear();
        var c = Guests.Cloud; var g = c.Guild;
        if (!c.HasGuilds) return; // not known yet, or the server knows nothing of guilds
        var all = new StackPanel();
        if (g == null) Without(all); else Within(all, g);
        if (note.Parent != null) ((Panel)note.Parent).Children.Remove(note);
        if (note.Text != "") { note.Margin = new Thickness(2, 8, 0, 0); all.Children.Add(note); }
        Panel.Children.Add(Manager.Group(all));
    }

    void Without(StackPanel all)
    {
        var c = Guests.Cloud;
        foreach (var i in c.Invitations())
        {
            var one = i; var from = c.Friends().FirstOrDefault(f => f.Id == i.From);
            var row = new DockPanel();
            row.Children.Add(new Banner(i, .8));
            var right = Below(); right.Margin = new Thickness(-6, 4, 0, 14);
            var join = Small("Vào hội", Manager.Yellow, "Vào hội " + i.Name, () => { c.Join(one.Id, Answer("join")); Guests.Changed(); }); join.IsEnabled = !busy.Contains("join");
            right.Children.Add(join); right.Children.Add(Small("Bỏ", Brushes.White, "Bỏ lời mời của hội " + i.Name, () => c.Refuse(one.Id)));
            DockPanel.SetDock(right, Dock.Bottom); row.Children.Insert(0, right);
            row.Children.Add(Words(i.Name, (from == null ? "" : from.Name + " ") + "mời bạn vào hội"));
            all.Children.Add(row);
        }
        var top = new DockPanel();
        var start = Small("Lập hội", all.Children.Count > 0 ? Brushes.White : Manager.Yellow, "Lập hội", () => new GuildWindow(null).Show());
        start.Margin = new Thickness(0, 10, 0, 0); start.HorizontalAlignment = HorizontalAlignment.Left; DockPanel.SetDock(start, Dock.Bottom); top.Children.Add(start);
        top.Children.Add(Words("Hội", "Rủ bạn bè về chung một màu cờ"));
        all.Children.Add(top);
    }

    static StackPanel Words(string title, string hint)
    {
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        var head = Manager.Text(title, 17, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.TextTrimming = TextTrimming.CharacterEllipsis;
        words.Children.Add(head); words.Children.Add(Manager.Hint(hint));
        return words;
    }

    void Within(StackPanel all, Guild g)
    {
        var c = Guests.Cloud; bool lead = g.Leader == c.Id;
        var friends = c.Friends();
        Func<Mate, string> called = m => { var f = friends.FirstOrDefault(x => x.Id == m.Id); return m.Id == c.Id ? "Bạn" : f != null ? f.Name : m.Name; };
        var leader = g.Mates.FirstOrDefault(m => m.Id == g.Leader);

        var top = new DockPanel();
        top.Children.Add(new Banner(g, 1.15));
        var right = Below();
        if (lead)
        {
            int left = g.CriesLeft(Guild.Day(DateTime.Now));
            var cry = Small("Hô khẩu hiệu", Manager.Yellow, "Hô khẩu hiệu", () => new CryWindow(g).Show());
            cry.IsEnabled = left > 0; cry.ToolTip = left > 0 ? "Mèo cả hội cùng hét. Hôm nay còn " + left + " lần" : "Hôm nay hô đủ rồi, mai nha"; ToolTipService.SetShowOnDisabled(cry, true);
            right.Children.Add(cry); right.Children.Add(Small("Sửa", Brushes.White, "Sửa tên và cờ hội", () => new GuildWindow(g).Show()));
        }
        else if (g.Leaderless(c.Now))
        {
            var take = Small("Nhận làm chủ hội", Manager.Yellow, "Nhận làm chủ hội", () => { c.TakeOver(Answer("take")); Guests.Changed(); }); take.IsEnabled = !busy.Contains("take");
            take.ToolTip = "Chủ hội vắng hơn 2 tuần rồi"; right.Children.Add(take);
        }
        var go = Twice("Rời hội", g.Mates.Count == 1 ? "Giải tán?" : "Rời thật?", "Rời hội", () => c.Leave(Answer("leave"))); go.IsEnabled = !busy.Contains("leave");
        if (g.Mates.Count == 1) go.ToolTip = "Còn mình bạn, rời là hội tan, cá không trả lại";
        right.Children.Add(go);
        DockPanel.SetDock(right, Dock.Bottom); top.Children.Insert(0, right);
        top.Children.Add(Words(g.Name, g.Mates.Count + "/" + Guild.Most + " người" + (lead ? ", bạn là chủ hội" : leader == null ? "" : ", chủ hội " + called(leader))));
        all.Children.Add(top);

        var row = new WrapPanel { Margin = new Thickness(-3, 10, -3, 0) };
        foreach (var m in g.Mates)
        {
            var mate = m; int n; var f = friends.FirstOrDefault(x => x.Id == m.Id);
            var coat = m.Id == c.Id ? Guests.MyCoat : f != null ? Coat.Load(f.Cat, out n) : null;
            var tile = new Grid { Width = 70, Margin = new Thickness(3) };
            var inside = new StackPanel();
            inside.Children.Add(new Portrait(.27) { Coat = coat ?? new Coat(m.Name, Fur.Plain, "#E9E2D8"), On = m.Id == c.Id || f != null && Guests.Alive(f), Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center });
            var name = Manager.Text((m.Id == g.Leader ? "👑 " : "") + called(m), 12.5, true); name.TextTrimming = TextTrimming.CharacterEllipsis; name.MaxWidth = 64; inside.Children.Add(name);
            tile.Children.Add(new Border { Child = inside, Background = Palette.Brush(g.Paper), CornerRadius = new CornerRadius(12), Padding = new Thickness(4, 4, 4, 7) });
            if (lead && m.Id != c.Id)
            {
                var drop = Twice("✕", "Mời ra?", "Mời " + called(m) + " ra khỏi hội", () => c.PutOutMate(mate.Id, Answer("out" + mate.Id)));
                drop.ToolTip = "Mời ra khỏi hội"; drop.Padding = new Thickness(6, 1, 6, 2); drop.Margin = new Thickness(3); drop.HorizontalAlignment = HorizontalAlignment.Right; drop.VerticalAlignment = VerticalAlignment.Top; drop.IsEnabled = !busy.Contains("out" + m.Id);
                tile.Children.Add(drop);
            }
            row.Children.Add(tile);
        }
        all.Children.Add(row);

        var free = friends.Where(f => c.FlagOf(f.Id) == null).ToList();
        if (!lead || g.Full || free.Count == 0) return;
        var ask = Manager.Hint("Mời thêm"); ask.Margin = new Thickness(0, 12, 0, 4); all.Children.Add(ask);
        var more = new WrapPanel { Margin = new Thickness(-3, 0, -3, 0) };
        foreach (var f in free)
        {
            var one = f; int n; bool asked = Guests.Invited.Contains(f.Id);
            var inside = new StackPanel { Orientation = Orientation.Horizontal };
            inside.Children.Add(new Portrait(.2) { Coat = Coat.Load(f.Cat, out n) ?? new Coat(f.Name, Fur.Plain, "#FFFFFF"), On = Guests.Alive(f), Rig = new Rig(2) });
            inside.Children.Add(Manager.Text(asked ? f.Name + " ✓" : f.Name, 13, true));
            var b = Manager.Press(inside, asked ? Manager.Lit : Brushes.White, (asked ? "Đã mời " : "Mời ") + f.Name, () => Guests.Invite(one.Id, one.Name));
            b.ToolTip = asked ? "Đã mời, chờ đồng ý" : "Mời vào hội"; b.IsEnabled = !asked; ToolTipService.SetShowOnDisabled(b, true); b.Padding = new Thickness(4, 1, 12, 1); b.Margin = new Thickness(3);
            more.Children.Add(b);
        }
        all.Children.Add(more);
    }

    // Name and flag, for a new guild or for mine.
    class GuildWindow : Window
    {
        readonly Flag flag; readonly Guild old;
        readonly StackPanel all = new StackPanel { Margin = new Thickness(18), Width = 372 };
        readonly ContentControl show = new ContentControl { Focusable = false, HorizontalAlignment = HorizontalAlignment.Center };
        readonly WrapPanel colours = new WrapPanel { Margin = new Thickness(-3, 0, -3, 10) }, marks = new WrapPanel { Margin = new Thickness(-3, 0, -3, 6) };
        readonly TextBox name; readonly Button go; readonly TextBlock note = Manager.Hint("");
        bool sending;

        public GuildWindow(Guild g)
        {
            old = g; flag = g == null ? new Flag { Name = "", Color = 0, Mark = 0 } : new Flag { Id = g.Id, Name = g.Name, Color = g.Color, Mark = g.Mark };
            Title = g == null ? "Lập hội" : "Sửa hội"; FontFamily = new FontFamily("Segoe UI"); Background = Manager.Cream;
            Resources.MergedDictionaries.Add(Manager.Look);
            SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            name = new TextBox { MaxLength = Guild.NameLength, FontSize = 16, Text = flag.Name, Margin = new Thickness(0, 10, 0, 14) };
            System.Windows.Automation.AutomationProperties.SetName(name, "Tên hội");
            go = Manager.Press(Manager.Text(g == null ? "Lập hội" : "Lưu", 14, true), Manager.Yellow, g == null ? "Lập hội" : "Lưu", Go);
            go.Padding = new Thickness(26, 8, 26, 8); go.HorizontalAlignment = HorizontalAlignment.Center;
            all.Children.Add(show); all.Children.Add(Label("Tên hội")); all.Children.Add(name); all.Children.Add(Label("Màu")); all.Children.Add(colours); all.Children.Add(Label("Hình trên cờ")); all.Children.Add(marks);
            if (g == null)
            {
                var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 12) };
                Closet.Price(Guild.Price, price); all.Children.Add(price);
            }
            all.Children.Add(go); note.HorizontalAlignment = HorizontalAlignment.Center; note.Margin = new Thickness(0, 8, 0, 0); all.Children.Add(note);
            Content = all;
            name.TextChanged += delegate { flag.Name = Guild.Clean(name.Text, Guild.NameLength); Ready(); };
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); if (e.Key == Key.Enter && go.IsEnabled) Go(); };
            Loaded += delegate { Activate(); name.Focus(); };
            Build();
        }
        static TextBlock Label(string s) { var t = Manager.Text(s, 14, true); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(0, 0, 0, 4); return t; }

        void Build()
        {
            show.Content = new Banner(flag, 2);
            colours.Children.Clear(); marks.Children.Clear();
            for (int i = 0; i < Flag.Strong.Length; i++)
            {
                int c = i;
                var b = Manager.Press(new System.Windows.Shapes.Ellipse { Width = 26, Height = 26, Fill = Palette.Brush(Flag.Strong[i]) }, Brushes.White, "Màu " + Flag.ColorNames[i], () => { flag.Color = c; Build(); });
                b.ToolTip = Flag.ColorNames[i]; b.Padding = new Thickness(4); b.Margin = new Thickness(3); Mark(b, i == flag.Color); colours.Children.Add(b);
            }
            for (int i = 0; i < Flag.Marks.Length; i++)
            {
                int m = i;
                var b = Manager.Press(new FishPage.Picture(.46) { Kind = Species.Find(Flag.Marks[i]), Known = true }, Brushes.White, "Hình " + Flag.Marks[i], () => { flag.Mark = m; Build(); });
                b.ToolTip = Flag.Marks[i]; b.Padding = new Thickness(2); b.Margin = new Thickness(3); Mark(b, i == flag.Mark); marks.Children.Add(b);
            }
            Ready();
        }
        static void Mark(Button b, bool chosen) { if (chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2.5); b.Background = Manager.Lit; } }
        void Ready()
        {
            bool paid = old != null || Fishing.Game.Enough(Guild.Price), up = old != null || !Account.Ready || Account.Up;
            go.IsEnabled = !sending && flag.Name != "" && paid && up;
            if (!sending) note.Text = !up ? "Đang mất mạng, chờ chút nha" : paid ? "" : "Chưa đủ cá, đi câu thêm nha";
        }

        void Go()
        {
            if (old == null && (!Fishing.Game.Enough(Guild.Price) || Account.Ready && !Account.Up)) { Ready(); return; }
            sending = true; note.Text = "Đang gửi..."; Ready();
            Action<string> done = wrong => Dispatcher.BeginInvoke(new Action(() =>
            {
                sending = false;
                if (wrong != null) { Ready(); note.Text = wrong; return; }
                if (old == null && Account.Ready)
                {
                    // shortcut: when the line breaks right here the guild is free, the founding moves to the server in step 2
                    Account.PayGuild(no => { if (no != null) Scenes.Remind("Hội lập xong rồi, mà chưa trừ được cá. " + no); });
                }
                else if (old == null) { Fishing.Game.Pay(Guild.Price); Fishing.Keep(); } // only now that it stands
                Guests.Changed(); Close();
            }));
            if (old == null) Guests.Cloud.Found(flag, done); else Guests.Cloud.Repaint(flag, done);
        }
    }

    class CryWindow : Window
    {
        public CryWindow(Guild g)
        {
            Title = "Hô khẩu hiệu"; FontFamily = new FontFamily("Segoe UI"); Background = Manager.Cream;
            Resources.MergedDictionaries.Add(Manager.Look);
            SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
            var box = new TextBox { Width = 330, MaxLength = Guild.CryLength, FontSize = 15, Text = Guild.Clean(g.Name + " muôn năm!", Guild.CryLength) };
            System.Windows.Automation.AutomationProperties.SetName(box, "Khẩu hiệu");
            var note = Manager.Hint("Hôm nay còn " + g.CriesLeft(Guild.Day(DateTime.Now)) + " lần"); note.Margin = new Thickness(2, 8, 0, 0);
            Button go = null;
            Action cry = () =>
            {
                string words = Guild.Clean(box.Text, Guild.CryLength); if (words == "" || !go.IsEnabled) return;
                go.IsEnabled = false;
                Guests.Cloud.CryOut(words, Guild.Day(DateTime.Now), wrong => Dispatcher.BeginInvoke(new Action(() => { if (wrong == null) { Close(); return; } note.Text = wrong; go.IsEnabled = true; })));
            };
            go = Manager.Press(Manager.Text("Hô!", 14, true), Manager.Yellow, "Hô", cry); go.Padding = new Thickness(18, 6, 18, 6); go.Margin = new Thickness(8, 0, 0, 0);
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) cry(); if (e.Key == Key.Escape) Close(); };
            var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(box); row.Children.Add(go);
            var all = new StackPanel { Margin = new Thickness(16) }; all.Children.Add(row); all.Children.Add(note);
            Content = all;
            Loaded += delegate { Activate(); box.Focus(); box.SelectAll(); };
        }
    }
}
