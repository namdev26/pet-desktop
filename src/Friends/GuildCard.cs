using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

// The guild, behind the flag on the meadow: get into one or found one, see who is in it, and what its leader can do.
class GuildCard : Sheet
{
    public class Banner : FrameworkElement
    {
        readonly Flag flag; readonly double zoom;
        public Banner(Flag flag, double zoom) { this.flag = flag; this.zoom = zoom; Width = 48 * zoom; Height = 62 * zoom; VerticalAlignment = VerticalAlignment.Center; }
        protected override void OnRender(DrawingContext dc) { dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 3 * zoom, 59 * zoom)); flag.Draw(dc); dc.Pop(); }
    }

    static GuildCard open;
    public static void Open() { if (!Guests.Online || !Guests.Cloud.HasGuilds) return; if (open == null) { open = new GuildCard(); open.Closed += delegate { open = null; }; open.Show(); } else open.Activate(); }

    readonly StackPanel all = new StackPanel(); readonly TextBlock note = Ui.Wrapped("", 16, Ui.Bad); string drawn;
    readonly HashSet<string> busy = new HashSet<string>(); // a request is on its way, the button waits for the answer

    public GuildCard() : base("Hội", "Hội", 460)
    {
        note.TextTrimming = TextTrimming.None; note.Margin = new Thickness(2, 10, 0, 0); var both = new StackPanel(); both.Children.Add(all); both.Children.Add(note); Inside = both;
        Action again = Draw; Guests.Changed += again; Closed += delegate { Guests.Changed -= again; }; Draw();
    }

    // After an answer of the server.
    Action<string> Answer(string what)
    {
        busy.Add(what); note.Text = "";
        return wrong => Dispatcher.BeginInvoke(new Action(() => { busy.Remove(what); note.Text = wrong ?? ""; if (wrong != null && !IsVisible) Scenes.Remind(wrong); Guests.Changed(); }));
    }

    void Draw()
    {
        var c = Guests.Cloud; var g = c.Guild; note.Visibility = Ui.See(note.Text != "");
        if (!Guests.Online || !c.HasGuilds) { Close(); return; } // gone offline meanwhile
        // drawn anew only when something on it changes
        string look = c.NoGuilds + (g == null ? "" : g.Look + g.Leader + g.Leaderless(c.Now) + g.CriesLeft(Guild.Day(DateTime.Now)) + string.Join(",", g.Mates.Select(m => m.Id + m.Name)))
            + "|" + string.Join(",", c.Invitations().Select(i => i.Look + i.From)) + "|" + string.Join(",", c.Friends().Select(f => f.Id + f.Name + FriendsPage.CoatOf(f).Look + (c.FlagOf(f.Id) == null) + Guests.Alive(f))) + string.Join(",", Guests.Invited) + "|" + string.Join(",", busy) + Guests.MyCoat.Look;
        if (look == drawn) return; drawn = look; Ui.Anew(all, () => { if (g == null) Without(c); else Within(c, g); });
    }

    static StackPanel Words(string title, double size, UIElement under)
    {
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 8, 0) }; var head = Ui.Text(title, size); head.HorizontalAlignment = HorizontalAlignment.Left; words.Children.Add(head); words.Children.Add(under); return words;
    }
    static FrameworkElement Line() { var d = Ui.Dotted(); d.Margin = new Thickness(0, 16, 0, 14); return d; }

    void Without(Cloud c)
    {
        foreach (var i in c.Invitations())
        {
            string id = i.Id; var from = c.Friends().FirstOrDefault(f => f.Id == i.From); var row = new DockPanel { Margin = new Thickness(0, 4, 0, 8) }; row.Children.Add(new Banner(i, 1.2));
            var join = Ui.Pic("check", 46, "Vào hội " + i.Name, () => { c.Join(id, Answer("join")); Guests.Changed(); }); join.IsEnabled = !busy.Contains("join"); var two = Ui.Row(10, join, Ui.Pic("no", 46, "Bỏ lời mời của hội " + i.Name, () => c.Refuse(id))); DockPanel.SetDock(two, Dock.Right); row.Children.Add(two);
            var who = Ui.Text((from == null ? "" : from.Name + " ") + "mời bạn vào", 16, Ui.Quiet); who.HorizontalAlignment = HorizontalAlignment.Left; row.Children.Add(Words(i.Name, 23, who)); all.Children.Add(row);
        }
        if (all.Children.Count > 0) all.Children.Add(Line());
        var empty = Ui.Text("Rủ bạn bè về chung một màu cờ", 18, Ui.Quiet); empty.Margin = new Thickness(0, 8, 0, 14); all.Children.Add(empty);
        var go = Ui.Go("Lập hội", "Lập hội", () => new Founding(null).Show()); go.Margin = new Thickness(0, 0, 0, 6); all.Children.Add(go);
    }

    void Within(Cloud c, Guild g)
    {
        bool lead = g.Leader == c.Id; var friends = c.Friends(); Func<Mate, string> called = m => { var f = friends.FirstOrDefault(x => x.Id == m.Id); return m.Id == c.Id ? Polaroid.NameOf(Feed.Me, "") : f != null ? f.Name : m.Name; };
        var top = new DockPanel(); top.Children.Add(new Banner(g, 1.95));
        if (lead) { var pen = Ui.Pic("pen", 42, "Sửa tên và cờ hội", () => new Founding(g).Show()); DockPanel.SetDock(pen, Dock.Right); top.Children.Add(pen); }
        var count = Ui.Row(6, new Icon("user", 24), Ui.Text(g.Mates.Count + "/" + Guild.Most, 19, Ui.Quiet)); count.HorizontalAlignment = HorizontalAlignment.Left; top.Children.Add(Words(g.Name, 30, count)); all.Children.Add(top);

        bool tight = g.Mates.Count > 8; var mates = new UniformGrid { Columns = tight ? 5 : 4, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Left }; double size = tight ? 60 : 74;
        foreach (var m in g.Mates)
        {
            string id = m.Id, name = called(m); var f = friends.FirstOrDefault(x => x.Id == id); var coat = id == c.Id ? Guests.MyCoat : f != null ? FriendsPage.CoatOf(f) : new Coat(m.Name, Fur.Plain, "#E9E2D8");
            var one = new Grid { Width = tight ? 84 : 105, Height = size + 52, ToolTip = name + (id == g.Leader ? ", chủ hội" : ""), Background = Brushes.Transparent }; one.Children.Add(new Head(coat, size, Polaroid.Back(id == c.Id ? Feed.Me : id)) { Opacity = id == c.Id || f != null && Guests.Alive(f) ? 1 : .55, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 16, 0, 0) });
            if (id == g.Leader) one.Children.Add(new Icon("crown", 34) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -6, 0, 0) });
            var tag = Ui.Tag(name, null, tight ? 58 : 78); tag.VerticalAlignment = VerticalAlignment.Bottom; tag.Margin = new Thickness(0, 0, 0, 6); one.Children.Add(tag);
            if (lead && id != c.Id)
            {
                var drop = Ui.Twice(new Icon("no", 26), "Mời ra?", "Mời " + name + " ra khỏi hội", () => c.PutOutMate(id, Answer("out" + id))); drop.ToolTip = "Mời ra khỏi hội"; drop.HorizontalAlignment = HorizontalAlignment.Right; drop.VerticalAlignment = VerticalAlignment.Top; drop.Margin = new Thickness(0, 12, 4, 0); drop.IsEnabled = !busy.Contains("out" + id); one.Children.Add(drop);
                Action see = () => drop.Opacity = one.IsMouseOver || drop.IsKeyboardFocused ? 1 : 0; see(); one.MouseEnter += delegate { see(); }; one.MouseLeave += delegate { see(); }; drop.GotKeyboardFocus += delegate { see(); }; drop.LostKeyboardFocus += delegate { see(); };
            }
            mates.Children.Add(one);
        }
        all.Children.Add(mates);

        var free = friends.Where(f => c.FlagOf(f.Id) == null && !g.Has(f.Id)).ToList();
        if (lead && !g.Full && free.Count > 0)
        {
            var more = new WrapPanel();
            foreach (var f in free)
            {
                string id = f.Id, name = f.Name; bool asked = Guests.Invited.Contains(id); var face = new Grid(); face.Children.Add(new Head(FriendsPage.CoatOf(f), 54, Polaroid.Back(id)) { Opacity = asked ? .5 : 1 }); if (asked) face.Children.Add(new Icon("check", 26) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom });
                var b = Ui.Thing(face, (asked ? "Đã mời " : "Mời ") + name, () => Guests.Invite(id, name), asked ? "Đã mời " + name + ", chờ đồng ý" : "Mời " + name + " vào hội"); b.IsEnabled = !asked; ToolTipService.SetShowOnDisabled(b, true); b.Margin = new Thickness(5); more.Children.Add(b);
            }
            var ask = new DockPanel(); ask.Children.Add(new Icon("plus", 42) { ToolTip = "Mời thêm", Margin = new Thickness(0, 0, 8, 0) }); ask.Children.Add(new ScrollViewer { Content = more, MaxHeight = 132, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); all.Children.Add(Line()); all.Children.Add(ask);
        }

        var low = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 18, 0, 0) };
        if (lead)
        {
            int left = g.CriesLeft(Guild.Day(DateTime.Now)); var cry = Ui.Go("horn", "Hô khẩu hiệu", "Hô khẩu hiệu", () => new Crying(g).Show());
            cry.IsEnabled = left > 0; cry.ToolTip = left > 0 ? "Mèo cả hội cùng hét. Hôm nay còn " + left + " lần" : "Hôm nay hô đủ rồi, mai nha"; ToolTipService.SetShowOnDisabled(cry, true); low.Children.Add(cry);
        }
        else if (g.Leaderless(c.Now)) { var take = Ui.Go("crown", "Nhận làm chủ hội", "Nhận làm chủ hội", () => { c.TakeOver(Answer("take")); Guests.Changed(); }); take.IsEnabled = !busy.Contains("take"); take.ToolTip = "Chủ hội vắng hơn 2 tuần rồi"; low.Children.Add(take); }
        bool last = g.Mates.Count == 1; var go = Ui.Twice(new Icon("leave", 46), last ? "Giải tán?" : "Rời thật?", "Rời hội", () => { c.Leave(Answer("leave")); Guests.Changed(); }); go.IsEnabled = !busy.Contains("leave"); go.ToolTip = last ? "Còn mình bạn, rời là hội tan, cá không trả lại" : "Rời hội"; DockPanel.SetDock(go, Dock.Right); low.Children.Add(go); all.Children.Add(low);
    }

    // Name and flag, for a new guild or for mine.
    public class Founding : Sheet
    {
        readonly Flag flag; readonly Guild old; readonly Grid show = new Grid { Width = 86, Height = 112 }; readonly WrapPanel colours = new WrapPanel { Margin = new Thickness(-4, 14, -4, 12) }, marks = new WrapPanel { Margin = new Thickness(-4, 0, -4, 0) };
        readonly Button go; readonly TextBlock note = Ui.Wrapped("", 16, Ui.Quiet); bool sending;

        public Founding(Guild g) : base(g == null ? "Lập hội" : "Sửa hội", g == null ? "Lập hội" : "Sửa hội", 460)
        {
            old = g; flag = g == null ? new Flag { Name = "", Color = 0, Mark = 0 } : new Flag { Id = g.Id, Name = g.Name, Color = g.Color, Mark = g.Mark };
            var name = Ui.Field("Tên hội", Guild.NameLength, "Tên hội"); name.Text = flag.Name; name.FontSize = 21; name.Height = 54; name.Margin = new Thickness(16, 0, 0, 0);
            go = Ui.Go(g == null ? "Lập hội" : "Lưu", g == null ? "Lập hội" : "Lưu", Go);
            var top = new DockPanel(); top.Children.Add(show); top.Children.Add(name); var low = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 14, 0, 0) }; DockPanel.SetDock(go, Dock.Right); low.Children.Add(go);
            if (g == null) { var price = new StackPanel { Orientation = Orientation.Horizontal }; Closet.Price(Guild.Price, price); low.Children.Add(price); }
            note.TextTrimming = TextTrimming.None; note.Margin = new Thickness(2, 10, 0, 0); var all = new StackPanel(); foreach (var e in new UIElement[] { top, colours, marks, low, note }) all.Children.Add(e); Inside = all;
            name.TextChanged += delegate { flag.Name = Guild.Clean(name.Text, Guild.NameLength); Ready(); }; name.KeyDown += (s, e) => { if (e.Key == Key.Enter && go.IsEnabled) Go(); };
            Loaded += delegate { name.Focus(); }; Build();
        }

        void Build()
        {
            show.Children.Clear(); show.Children.Add(new Banner(flag, 1.75));
            Ui.Anew(colours, () =>
            {
                for (int i = 0; i < Flag.Strong.Length; i++)
                {
                    int c = i; var dot = new Grid { Width = 42, Height = 42 }; if (i == flag.Color) { dot.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Ui.Yellow, Margin = new Thickness(-5) }); dot.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Brushes.White, Margin = new Thickness(-2) }); }
                    dot.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Palette.Brush(Flag.Strong[i]), Stroke = Ui.Line, StrokeThickness = 3 }); var b = Ui.Thing(dot, "Màu " + Flag.ColorNames[i], () => { flag.Color = c; Build(); }); AutomationProperties.SetItemStatus(b, i == flag.Color ? "đang chọn" : ""); b.Margin = new Thickness(5.5, 5, 5.5, 5); colours.Children.Add(b);
                }
            });
            Ui.Anew(marks, () =>
            {
                for (int i = 0; i < Flag.Marks.Length; i++) { int m = i; var b = Ui.Tile(new Banner(new Flag { Color = flag.Color, Mark = i, Name = "" }, .98), i == flag.Mark, "Hình " + Flag.Marks[i], () => { flag.Mark = m; Build(); }, true); b.ToolTip = Flag.Marks[i]; b.Width = 97; b.Height = 74; b.Margin = new Thickness(4); marks.Children.Add(b); }
            });
            Ready();
        }
        void Ready()
        {
            bool paid = old != null || Fishing.Game.Enough(Guild.Price), up = old != null || !Account.Ready || Account.Up; go.IsEnabled = !sending && flag.Name != "" && paid && up;
            if (!sending) Say(!up ? "Đang mất mạng, chờ chút nha" : paid ? "" : "Chưa đủ cá, đi câu thêm nha");
        }
        void Say(string what) { note.Text = what; note.Visibility = Ui.See(what != ""); }

        void Go()
        {
            if (old == null && (!Fishing.Game.Enough(Guild.Price) || Account.Ready && !Account.Up)) { Ready(); return; }
            sending = true; Say("Đang gửi..."); Ready();
            Action<string> done = wrong => Dispatcher.BeginInvoke(new Action(() =>
            {
                sending = false;
                if (wrong != null) { Ready(); Say(wrong); return; }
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

    public class Crying : Sheet
    {
        public Crying(Guild g) : base("Hô khẩu hiệu", "Hô khẩu hiệu", 420, true)
        {
            var box = Ui.Field("Hô gì nè?", Guild.CryLength, "Khẩu hiệu"); box.Text = Guild.Clean(g.Name + " muôn năm!", Guild.CryLength);
            var note = Ui.Wrapped("Hôm nay còn " + g.CriesLeft(Guild.Day(DateTime.Now)) + " lần", 16, Ui.Quiet); note.TextTrimming = TextTrimming.None; note.Margin = new Thickness(2, 0, 12, 0); Button go = null;
            Action cry = () =>
            {
                string words = Guild.Clean(box.Text, Guild.CryLength); if (words == "" || !go.IsEnabled) return;
                go.IsEnabled = false;
                Guests.Cloud.CryOut(words, Guild.Day(DateTime.Now), wrong => Dispatcher.BeginInvoke(new Action(() => { if (wrong == null) { Close(); return; } note.Text = wrong; go.IsEnabled = true; })));
            };
            go = Ui.Go("horn", "Hô!", "Hô", cry, 21); box.KeyDown += (s, e) => { if (e.Key == Key.Enter) cry(); };
            var row = new DockPanel { Margin = new Thickness(0, 14, 0, 0) }; DockPanel.SetDock(go, Dock.Right); row.Children.Add(go); row.Children.Add(note); var all = new StackPanel(); all.Children.Add(box); all.Children.Add(row); Inside = all;
            Loaded += delegate { box.Focus(); box.SelectAll(); };
        }
    }
}
