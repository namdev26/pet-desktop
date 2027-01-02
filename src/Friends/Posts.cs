using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Posts one below the other: all of them, or those of one friend.
class Posts
{
    public readonly StackPanel Panel = new StackPanel();
    readonly Func<Post, bool> which; readonly StackPanel tail = new StackPanel(); readonly string none; string ended;
    readonly Dictionary<string, PostCard> cards = new Dictionary<string, PostCard>(); readonly Dictionary<string, string> drafts = new Dictionary<string, string>(); // drafts: what was being written when the page was left
    int most = 10;
    public Posts(Func<Post, bool> which, string none)
    {
        this.which = which; this.none = none;
        Panel.IsVisibleChanged += delegate
        {
            if (Panel.IsVisible) { Sync(); return; }
            foreach (var c in cards) drafts[c.Key] = c.Value.Draft; // the pictures are not kept for a page nobody looks at
            cards.Clear(); Panel.Children.Clear(); most = 10;
        };
    }

    // of a stranger nothing is shown, also when it was a friend once
    static bool Known(Post p) { return p.From == Feed.Me || p.Kind == "cry" || Guests.Cloud.Knows(p.From); }

    public void Sync()
    {
        if (!Panel.IsVisible) return;
        var all = Feed.All.Where(p => Known(p) && which(p)).ToList(); var now = all.Take(most).ToList();
        // a card that stays is never taken out: somebody may be writing in it
        foreach (var gone in cards.Where(c => now.All(p => p.Id != c.Key)).ToList()) { cards.Remove(gone.Key); Panel.Children.Remove(gone.Value.Frame); }
        if (tail.Parent == null) Panel.Children.Add(tail);
        for (int i = 0; i < now.Count; i++)
        {
            PostCard c; string draft; if (!cards.TryGetValue(now[i].Id, out c)) { drafts.TryGetValue(now[i].Id, out draft); drafts.Remove(now[i].Id); cards[now[i].Id] = c = new PostCard(now[i], draft); }
            int at = Panel.Children.IndexOf(c.Frame); if (at != i) { if (at >= 0) Panel.Children.RemoveAt(at); Panel.Children.Insert(i, c.Frame); }
            c.Draw();
        }
        string end = all.Count == 0 ? "none" : all.Count > most ? "more" : ""; if (end == ended) return;
        ended = end; tail.Children.Clear();
        if (end == "more") { var more = FriendsPage.Button("Xem thêm", Brushes.White, () => { most += 10; Sync(); }); more.HorizontalAlignment = HorizontalAlignment.Center; more.Margin = new Thickness(0, 0, 0, 12); tail.Children.Add(more); }
        if (end == "none") { var t = Manager.Hint(none); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 22, 0, 20); tail.Children.Add(t); }
    }

    // Brings one of them into view, with everything that was said about it.
    public void Show(string id)
    {
        int at = Feed.All.FindIndex(p => p.Id == id); if (at < 0) return;
        most = Math.Max(most, at + 1); Panel.UpdateLayout(); Sync(); PostCard c; if (!cards.TryGetValue(id, out c)) return;
        c.Unfold(); Panel.UpdateLayout(); c.Frame.BringIntoView();
    }
}

// One post: who and what, how many liked it, what was said, and the line to say something.
class PostCard
{
    public readonly Border Frame;
    readonly Post p; readonly StackPanel what = new StackPanel(), said = new StackPanel(); readonly DockPanel write = new DockPanel { Margin = new Thickness(14, 2, 14, 12) };
    readonly TextBox box; readonly ContentControl myHead = new ContentControl { Focusable = false };
    readonly List<KeyValuePair<TextBlock, long>> times = new List<KeyValuePair<TextBlock, long>>(), later = new List<KeyValuePair<TextBlock, long>>(); // of the post, and of the comments
    string drawn, heard, sat; bool open, unfolded; // open: the line to write is there. unfolded: all comments are

    public PostCard(Post post, string draft)
    {
        p = post; var all = new StackPanel(); all.Children.Add(what); all.Children.Add(said); all.Children.Add(write);
        box = new TextBox { MaxLength = Math.Max(20, Guests.Room(p)), Text = draft ?? "", TextWrapping = TextWrapping.Wrap }; open = box.Text != ""; AutomationProperties.SetName(box, "Viết bình luận"); Manager.Ghost(box, "Viết bình luận...");
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; Say(); } };
        var go = FriendsPage.Button("Gửi", Manager.Yellow, Say, "Gửi bình luận"); DockPanel.SetDock(go, Dock.Right); myHead.Margin = new Thickness(0, 0, 8, 0);
        write.Children.Add(myHead); write.Children.Add(go); write.Children.Add(box);
        Frame = Manager.Group(all, 12); Frame.Padding = new Thickness(0);
    }
    public string Draft { get { return box.Text; } }
    public void Unfold() { unfolded = true; Draw(); }

    void Say()
    {
        string words = Guild.Clean(box.Text, Guests.Room(p)); if (words == "") return;
        box.Text = ""; unfolded = unfolded || p.Comments.Count >= Few; Guests.React(p, 'c', words);
    }

    static Friend Of(string id) { return Guests.Cloud.Friends().FirstOrDefault(f => f.Id == id); }
    static string NameOf(string id, string otherwise) { if (id == Feed.Me) return Guests.MyName == "" ? "Bạn" : Guests.MyName; var f = Of(id); return f != null ? f.Name : string.IsNullOrEmpty(otherwise) ? "Một bạn" : otherwise; }
    static Coat CoatOf(string id) { return id == Feed.Me ? Guests.MyCoat : Guests.CoatOf(id); }
    static string LookOf(string id) { var c = CoatOf(id); return id + (c == null ? "" : c.Look) + NameOf(id, ""); }

    // Only what is different is made anew.
    public void Draw()
    {
        string look = LookOf(p.From) + Manager.Slim; if (look != drawn) { drawn = look; What(); }
        look = Manager.Slim + "|" + unfolded + "|" + string.Join("|", p.Paws.Select(LookOf)) + "||" + string.Join("|", p.Comments.Select(c => c.Id + LookOf(c.From))); if (look != heard) { heard = look; Said(); }
        if (sat != Guests.MyCoat.Look) { sat = Guests.MyCoat.Look; myHead.Content = new Head(Guests.MyCoat, 30, "#FFF3D6"); }
        write.Visibility = Manager.See(open || p.Comments.Count > 0);
        foreach (var t in times.Concat(later)) t.Key.Text = Feed.Ago(t.Value, Guests.Cloud.Now);
    }

    // ---- the post ----

    void What()
    {
        what.Children.Clear(); times.Clear(); bool me = p.From == Feed.Me; string name = p.Kind == "cry" && Of(p.From) == null && !me ? "" : NameOf(p.From, p.Name); var coat = CoatOf(p.From);
        var top = new DockPanel { Margin = new Thickness(14, 11, 8, 9) };
        FrameworkElement who = p.Kind == "cry" ? (FrameworkElement)new GuildCard.Banner(new Flag { Name = p.Name, Color = p.Color, Mark = p.Mark }, .66) : new Head(coat, 40, me ? "#FFF3D6" : "#D6ECFF");
        who.Margin = new Thickness(0, 0, 10, 0); top.Children.Add(who);
        if (me && p.Kind == "note")
        {
            Button drop = null; bool sure = false;
            drop = Manager.Bare("pencil", "", "Bỏ khỏi bảng tin", () => { if (sure) { Feed.Remove(p); return; } sure = true; drop.Content = Manager.Text("Bỏ thật?", 13, true); });
            drop.Content = Manager.Text("✕", 13, true); drop.ToolTip = "Bỏ khỏi bảng tin của bạn. Bạn bè đã nhận rồi thì vẫn thấy"; DockPanel.SetDock(drop, Dock.Right); top.Children.Add(drop);
        }
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var head = Manager.Text(p.Kind == "cry" ? "Hội " + p.Name : name, 15, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.TextTrimming = TextTrimming.CharacterEllipsis; words.Children.Add(head);
        var line = new StackPanel { Orientation = Orientation.Horizontal }; var when = Manager.Hint(""); times.Add(new KeyValuePair<TextBlock, long>(when, p.At));
        if (p.Kind != "note") line.Children.Add(Manager.Hint((p.Kind == "king" ? "trùm hồ hiện tại" : name == "" ? "chủ hội hô" : name + " hô cả hội") + ", "));
        line.Children.Add(when); words.Children.Add(line); top.Children.Add(words); what.Children.Add(top);
        if (p.Kind == "king") { King(coat); return; }
        if (p.Text != "") what.Children.Add(new TextBlock { Text = p.Text, FontSize = p.Kind == "cry" ? 18 : 15, FontWeight = p.Kind == "cry" ? FontWeights.SemiBold : FontWeights.Normal, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 0, 14, 10) });
        if (p.Picture) Picture(name);
    }

    void King(Coat coat)
    {
        var place = new Grid { Height = 190 }; place.Children.Add(new Lake(1000, 1, 0, new CornerRadius(0)));
        var two = new UniformGrid { Columns = 2 };
        if (coat != null) { var cat = new Cast().Add(coat, .8, Mood.Happy, Prop.None, true); cat.VerticalAlignment = VerticalAlignment.Bottom; two.Children.Add(cat); } // holds still
        var fish = Species.Find(p.Text); if (fish != null) two.Children.Add(new FishPage.Picture(1.8) { Kind = fish, Known = true });
        place.Children.Add(two); what.Children.Add(place);
        var t = new TextBlock { FontSize = 15, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 10, 14, 3) }; t.Inlines.Add("Kéo được "); t.Inlines.Add(new System.Windows.Documents.Run(p.Text) { FontWeight = FontWeights.SemiBold }); what.Children.Add(t);
    }

    void Picture(string name)
    {
        BitmapSource b = null; var file = Feed.Picture(p);
        try { if (file != null) { b = Snap.Read(file); double z = Math.Min(1, 900.0 / Math.Max(b.PixelWidth, b.PixelHeight)); if (z < 1) { b = new CachedBitmap(new TransformedBitmap(b, new ScaleTransform(z, z)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); } } }
        catch (Exception e) { if (!Snap.Bad(e)) throw; b = null; }
        if (b == null) { var gone = Manager.Hint("Ảnh không còn nữa"); gone.Margin = new Thickness(14, 0, 14, 10); what.Children.Add(gone); return; }
        var image = new Image { Source = b, MaxHeight = 270, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var frame = new Button { Style = (Style)Manager.Look["Bare"], Content = image, Background = Palette.Brush("#FBF0DC"), Padding = new Thickness(0) };
        AutomationProperties.SetName(frame, "Ảnh của " + name + ", xem lớn"); frame.ToolTip = "Xem lớn"; frame.Click += delegate { var again = Feed.Picture(p); if (again != null) new Photo(p.Id, name, p.Text, again).Show(); };
        what.Children.Add(frame);
    }

    // ---- what the others think of it ----

    const int Few = 3; // comments that are shown at once

    public static string Who(IList<string> names)
    {
        return names.Count <= 2 ? string.Join(" và ", names) : names[0] + ", " + names[1] + " và " + (names.Count - 2) + " bạn khác";
    }

    void Said()
    {
        said.Children.Clear(); later.Clear(); bool me = p.From == Feed.Me, mine = p.Paws.Contains(Feed.Me);
        if (p.Paws.Count > 0 || p.Comments.Count > 0)
        {
            var sum = new DockPanel { Margin = new Thickness(14, 7, 14, 2), MinHeight = 24 };
            if (p.Comments.Count > 0) { var n = Manager.Hint(p.Comments.Count + " bình luận"); n.VerticalAlignment = VerticalAlignment.Center; n.TextWrapping = TextWrapping.NoWrap; DockPanel.SetDock(n, Dock.Right); sum.Children.Add(n); }
            var ids = p.Paws.OrderBy(i => i == Feed.Me ? 0 : 1).ToList(); var paws = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 6, 0) };
            for (int i = 0; i < Math.Min(5, ids.Count); i++)
            {
                var fur = CoatOf(ids[i]);
                paws.Children.Add(new OldIcon("paw", 23, fur == null ? Brushes.White : Palette.Solid(fur.Fur == Fur.Plain || fur.IsDog ? fur.Base : fur.A)) { Margin = new Thickness(i == 0 ? 0 : -5, i % 2 == 0 ? 0 : -3, 0, 0), RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(i % 2 == 0 ? -14 : 12) });
            }
            sum.Children.Add(paws); var names = ids.Select(i => i == Feed.Me ? "Bạn" : NameOf(i, "")).ToList();
            var who = Manager.Hint(names.Count == 0 ? "" : Who(names)); who.TextWrapping = TextWrapping.NoWrap; who.TextTrimming = TextTrimming.CharacterEllipsis; who.VerticalAlignment = VerticalAlignment.Center; if (names.Count > 0) who.ToolTip = string.Join("\n", names); sum.Children.Add(who);
            said.Children.Add(sum);
        }

        var foot = new UniformGrid { Rows = 1, Margin = new Thickness(8, 3, 8, 5) };
        var pet = Manager.Bare("paw", mine ? "Đã vuốt" : "Vuốt", mine ? "Bỏ vuốt" : "Vuốt bài này", () => Guests.React(p, mine ? 'u' : 'l'), mine ? null : Brushes.White); if (mine) ((TextBlock)((Panel)pet.Content).Children[1]).Foreground = Palette.Brush("#D2567A"); foot.Children.Add(pet);
        foot.Children.Add(Manager.Bare("talk", "Bình luận", "Bình luận bài này", () => { open = true; Draw(); box.Focus(); }));
        if (!me && Guests.Cloud.Knows(p.From)) { string name = NameOf(p.From, p.Name); foot.Children.Add(Manager.Bare("gift", Manager.Slim ? "Tặng" : "Tặng quà", "Tặng quà " + name, () => Give.Open(p.From, name))); }
        said.Children.Add(new Border { Height = 1.5, Background = Manager.Edge, Opacity = .7, Margin = new Thickness(14, 4, 14, 0) }); said.Children.Add(foot);

        int hidden = unfolded ? 0 : Math.Max(0, p.Comments.Count - Few);
        if (hidden > 0) { var more = FriendsPage.Button("Xem " + hidden + " bình luận trước", Brushes.Transparent, Unfold); more.BorderBrush = Brushes.Transparent; more.HorizontalAlignment = HorizontalAlignment.Left; more.Margin = new Thickness(6, 0, 0, 2); said.Children.Add(more); }
        foreach (var c in p.Comments.Skip(hidden)) said.Children.Add(One(c));
    }

    UIElement One(Comment c)
    {
        bool own = c.From == Feed.Me; var row = new DockPanel { Margin = new Thickness(14, 2, 14, 7) };
        var head = new Head(CoatOf(c.From), 30, own ? "#FFF3D6" : "#D6ECFF") { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 8, 0) }; row.Children.Add(head);
        var inside = new StackPanel(); var name = Manager.Text(NameOf(c.From, c.Name), 13, true); name.HorizontalAlignment = HorizontalAlignment.Left; inside.Children.Add(name);
        inside.Children.Add(new TextBlock { Text = c.Text, FontSize = 14, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap });
        var all = new StackPanel(); all.Children.Add(new Border { Child = inside, Background = Manager.Cream, BorderBrush = Manager.Edge, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(4, 14, 14, 14), Padding = new Thickness(11, 4, 12, 6), HorizontalAlignment = HorizontalAlignment.Left });
        var under = new StackPanel { Orientation = Orientation.Horizontal }; var when = Manager.Hint(""); when.FontSize = 12; when.Margin = new Thickness(12, 1, 6, 0); under.Children.Add(when); later.Add(new KeyValuePair<TextBlock, long>(when, c.At));
        if (own || p.From == Feed.Me)
        {
            Button drop = null; bool sure = false; var words = Manager.Text("Xoá", 12, true); words.Foreground = Manager.Quiet;
            drop = new Button { Style = (Style)Manager.Look["Bare"], Content = words, Padding = new Thickness(6, 0, 6, 1) }; AutomationProperties.SetName(drop, "Xoá bình luận: " + c.Text);
            drop.Click += delegate { if (!sure) { sure = true; words.Text = "Xoá thật?"; return; } Guests.React(p, 'd', c.Id); }; under.Children.Add(drop);
        }
        all.Children.Add(under); row.Children.Add(all); return row;
    }
}
