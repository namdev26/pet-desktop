using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The first page: who is here, at the shore, and below what everybody had to show.
class FeedPage
{
    public readonly View View;
    readonly Cast cast = new Cast(); readonly Tools tools = new Tools(); readonly Posts posts = new Posts(p => true, "Chưa có gì mới");
    readonly Shore shore = new Shore(176, 1000, .15);
    readonly ContentControl mine = new ContentControl { Focusable = false };
    readonly Popup menu = new Popup { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Bottom, VerticalOffset = 2 };
    readonly Border sheet, all, alone; // all: to write to everybody. alone: instead of it, while there is nobody
    readonly Button paw; bool open; string drawn;

    // where they sit, left to right, in a wide and in a narrow window
    static readonly double[] Seats = { .1, .26, .42, .58, .74, .9 }, Near = { .14, .38, .62, .86, -1, -1 };

    public FeedPage()
    {
        var left = new StackPanel(); shore.Margin = new Thickness(0, 0, 0, 12); left.Children.Add(shore);

        // to everybody
        var say = new DockPanel(); mine.Margin = new Thickness(0, 0, 10, 0); say.Children.Add(mine);
        var shoot = Manager.Bare("camera", "Đăng ảnh", "Đăng ảnh mèo", () => new Studio(Guests.MyCoat).Show()); shoot.ToolTip = "Chụp mèo của bạn rồi đăng cho mọi người xem"; shoot.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(shoot, Dock.Right); say.Children.Add(shoot);
        var ask = Manager.Text("Hôm nay mèo khoe gì?", 14, false); ask.Foreground = Manager.Quiet; ask.TextTrimming = TextTrimming.CharacterEllipsis;
        var write = new Button { Style = (Style)Manager.Look["Bare"], Content = ask, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Manager.Cream, Padding = new Thickness(13, 8, 13, 9) };
        AutomationProperties.SetName(write, "Viết cho mọi người"); write.Click += delegate { new Write(null, "tất cả bạn bè").Show(); }; say.Children.Add(write);
        var box = Manager.Group(say, 12); box.Padding = new Thickness(11, 8, 11, 8); left.Children.Add(box); all = box;
        var find = new DockPanel(); var go = FriendsPage.Button("Kết bạn", Manager.Yellow, () => Program.OpenPage(Tab.Friends)); DockPanel.SetDock(go, Dock.Right); find.Children.Add(go);
        var why = Manager.Text("Rủ đồng nghiệp vào, bảng tin mới có chuyện", 14.5, true); why.HorizontalAlignment = HorizontalAlignment.Left; why.TextWrapping = TextWrapping.Wrap; find.Children.Add(why); alone = Manager.Group(find, 12); left.Children.Add(alone);
        left.Children.Add(posts.Panel);

        // the right column, or a sheet that a paw brings up
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var scroll = Manager.Scroll(left); g.Children.Add(scroll); sheet = new Border { Child = Manager.Scroll(tools.Panel) }; g.Children.Add(sheet);
        paw = Manager.Big("", "Đi câu, đồ chơi, lời nhắc", () => { open = !open; Lay(); }); paw.Content = new Icon("paw", 28, Brushes.White); paw.ToolTip = "Đi câu, đồ chơi, lời nhắc"; paw.Padding = new Thickness(12, 7, 12, 8); paw.HorizontalAlignment = HorizontalAlignment.Right; paw.VerticalAlignment = VerticalAlignment.Bottom; paw.Margin = new Thickness(0, 0, 8, 10); g.Children.Add(paw);
        scroll.PreviewMouseDown += delegate { if (open && Manager.Slim) { open = false; Lay(); } };
        g.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape && open) { open = false; Lay(); } };
        Manager.Fitted += delegate { open = false; Lay(); }; Lay();
        Action<bool> room = slim => left.Margin = new Thickness(0, 0, 6, slim ? 76 : 14); Manager.Fitted += room; room(Manager.Slim); // the last post is not under the paw

        View = new View { Title = "Bảng tin", Body = g, Sync = Sync, Tick = dt => { cast.Tick(dt); tools.Tick(dt); }, Shown = () => { open = false; Lay(); } };
        Guests.Changed += Sync;
    }

    void Lay()
    {
        bool slim = Manager.Slim; Grid.SetColumn(sheet, slim ? 0 : 1); paw.Visibility = Manager.See(slim && !open); sheet.Visibility = Manager.See(!slim || open);
        sheet.Width = slim ? double.NaN : 246; sheet.VerticalAlignment = slim ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
        sheet.Background = slim ? Manager.Cream : null; sheet.BorderBrush = Manager.Ink; sheet.BorderThickness = new Thickness(slim ? 2 : 0); sheet.CornerRadius = new CornerRadius(19);
        sheet.Padding = slim ? new Thickness(11, 11, 5, 11) : new Thickness(0); sheet.Margin = slim ? new Thickness(0, 0, 6, 8) : new Thickness(8, 0, 0, 0); tools.Panel.Margin = new Thickness(0, 0, 4, slim ? 0 : 14);
        tools.Sync();
    }

    void Sync()
    {
        if (!View.Body.IsVisible) return;
        posts.Sync(); tools.Sync(); bool any = Guests.Cloud.Friends().Count > 0; all.Visibility = Manager.See(any); alone.Visibility = Manager.See(!any && Guests.Cloud.Connected);
        var here = Guests.Cloud.Friends().Where(Guests.Alive).OrderBy(f => f.Name, StringComparer.CurrentCulture).ToList(); // each keeps its place while the others come and go
        string look = Guests.MyCoat.Look + "|" + string.Join("|", here.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + f.Status + Guests.Doing(f, "") + Throne.Is(f.Id)));
        if (look == drawn || menu.IsOpen) return; // or the cat with the menu would go away under it
        drawn = look; shore.Clear(); cast.Clear();
        mine.Content = new Head(Guests.MyCoat, 38, "#FFF3D6");
        for (int i = 0; i < Math.Min(here.Count, Seats.Length); i++)
        {
            var f = here[i]; var inside = new StackPanel();
            var b = new Button { Style = (Style)Manager.Look["Bare"], Content = inside, Padding = new Thickness(0) }; b.Background = Brushes.Transparent;
            inside.Children.Add(FriendsPage.Stand(cast, f, .52, b)); inside.Children.Add(Shore.Plate(f.Name, false, FriendsPage.Light(f)));
            AutomationProperties.SetName(b, f.Name + ", " + FriendsPage.State(f)); b.ToolTip = FriendsPage.State(f);
            b.Click += delegate { Menu(b, f); };
            shore.Add(b, Seats[i], Near[i], new[] { 6, 12, 5, 11, 7, 12 }[i]);
        }
        if (here.Count == 0) // I am here, at least
        {
            var inside = new StackPanel(); inside.Children.Add(cast.Add(Guests.MyCoat, .56)); inside.Children.Add(Shore.Plate(Guests.Cloud.Connected ? "Chưa ai online" : "Đang nối mạng...", true)); shore.Add(inside, .5, .5, 8);
        }
    }

    void Menu(Button at, Friend f)
    {
        var all = new StackPanel(); string id = f.Id, name = f.Name;
        var head = new TextBlock { FontSize = 14, Foreground = Manager.Ink, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 0, 6, 5) };
        head.Inlines.Add(new System.Windows.Documents.Run(name) { FontWeight = FontWeights.SemiBold }); head.Inlines.Add(new System.Windows.Documents.Run("  " + FriendsPage.State(f)) { Foreground = Manager.Quiet }); all.Children.Add(head);
        var row = new UniformGrid { Rows = 1 };
        Action<string, string, Action> add = (icon, label, act) =>
        {
            var inside = new StackPanel(); inside.Children.Add(new Icon(icon, 24)); inside.Children.Add(Manager.Text(label, 12, true));
            var b = new Button { Style = (Style)Manager.Look["Bare"], Content = inside, Padding = new Thickness(3, 5, 3, 5), Width = 58 };
            AutomationProperties.SetName(b, label + " " + name); b.Click += delegate { menu.IsOpen = false; act(); }; row.Children.Add(b);
        };
        add("paw", "Vuốt", () => Guests.Send(id, "pet")); add("talk", "Nhắn", () => new Write(id, name).Show()); add("gift", "Tặng", () => Give.Open(id, name)); add("poke", "Chọc", () => Guests.Send(id, "poke")); add("house", "Sang nhà", () => Program.Visit(id));
        all.Children.Add(row);
        menu.Child = Manager.Bubble(all, double.NaN); menu.PlacementTarget = at; menu.HorizontalOffset = -100; menu.IsOpen = true;
    }
}

// Posts one below the other: all of them, or those of one friend.
class Posts
{
    public readonly StackPanel Panel = new StackPanel();
    readonly Func<Post, bool> which; readonly string none; readonly Dictionary<string, BitmapSource> pictures = new Dictionary<string, BitmapSource>();
    readonly List<KeyValuePair<TextBlock, long>> times = new List<KeyValuePair<TextBlock, long>>();
    string drawn; int most = 10;
    public Posts(Func<Post, bool> which, string none) { this.which = which; this.none = none; Panel.IsVisibleChanged += delegate { if (Panel.IsVisible) { Sync(); return; } pictures.Clear(); most = 10; }; }

    // of a stranger nothing is shown, also when it was a friend once
    static bool Known(Post p) { return p.From == Feed.Me || p.Kind == "cry" || Guests.Cloud.Knows(p.From); }
    static Friend Of(string id) { return Guests.Cloud.Friends().FirstOrDefault(f => f.Id == id); }

    public void Sync()
    {
        if (!Panel.IsVisible) return;
        var all = Feed.All.Where(p => Known(p) && which(p)).ToList();
        string look = most + "|" + Guests.MyCoat.Look + Guests.MyName + string.Join("|", all.Take(most).Select(p => p.Id + string.Join(",", p.Paws) + (Of(p.From) ?? new Friend()).Cat)) + all.Count;
        if (look != drawn)
        {
            drawn = look; Panel.Children.Clear(); times.Clear();
            foreach (var p in all.Take(most)) Panel.Children.Add(Card(p));
            if (all.Count > most) { var more = FriendsPage.Button("Xem thêm", Brushes.White, () => { most += 10; Sync(); }); more.HorizontalAlignment = HorizontalAlignment.Center; more.Margin = new Thickness(0, 0, 0, 12); Panel.Children.Add(more); }
            if (all.Count == 0) { var t = Manager.Hint(none); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 22, 0, 20); Panel.Children.Add(t); }
        }
        foreach (var t in times) t.Key.Text = Feed.Ago(t.Value, Guests.Cloud.Now);
    }

    UIElement Card(Post p)
    {
        var f = Of(p.From); bool me = p.From == Feed.Me; int n; string name = me ? Guests.MyName == "" ? "Bạn" : Guests.MyName : f != null ? f.Name : p.Name;
        var coat = me ? Guests.MyCoat : f == null ? null : Coat.Load(f.Cat, out n);
        var all = new StackPanel();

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
        line.Children.Add(when); words.Children.Add(line); top.Children.Add(words); all.Children.Add(top);

        if (p.Kind == "king") King(all, p, coat);
        else
        {
            if (p.Text != "") { var t = new TextBlock { Text = p.Text, FontSize = p.Kind == "cry" ? 18 : 15, FontWeight = p.Kind == "cry" ? FontWeights.SemiBold : FontWeights.Normal, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 0, 14, 10) }; all.Children.Add(t); }
            if (p.Picture) Picture(all, p, name);
        }

        var foot = new DockPanel { LastChildFill = false, Margin = new Thickness(8, 5, 12, 7) };
        if (!me && Guests.Cloud.Knows(p.From))
        {
            bool did = p.Paws.Contains(Feed.Me);
            var pet = Manager.Bare("paw", did ? "Đã vuốt" : "Vuốt", (did ? "Đã vuốt " : "Vuốt ") + name, () => { if (Guests.Send(p.From, "pet", p.Kind == "note" ? p.Id : null)) Feed.Stroke(p); }, did ? null : Brushes.White); pet.IsHitTestVisible = pet.Focusable = !did; foot.Children.Add(pet);
            var talk = Manager.Bare("talk", "Meo", "Nhắn riêng cho " + name, () => new Write(p.From, name).Show()); talk.ToolTip = "Nhắn riêng cho " + name; foot.Children.Add(talk);
            foot.Children.Add(Manager.Bare("gift", Manager.Slim ? "Tặng" : "Tặng cá", "Tặng quà " + name, () => Give.Open(p.From, name)));
        }
        if (p.Paws.Count > 0)
        {
            var paws = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(0, 3, 0, 3) }; var names = new List<string>(); int i = 0;
            foreach (var id in p.Paws)
            {
                var one = Of(id); var fur = id == Feed.Me ? Guests.MyCoat : one == null ? null : Coat.Load(one.Cat, out n); names.Add(id == Feed.Me ? "Bạn" : one == null ? "Một bạn" : one.Name);
                if (i < 8) paws.Children.Add(new Icon("paw", 25, fur == null ? Brushes.White : Palette.Solid(fur.Fur == Fur.Plain || fur.IsDog ? fur.Base : fur.A)) { Margin = new Thickness(i == 0 ? 0 : -5, i % 2 == 0 ? 0 : -4, 0, 0), RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(i++ % 2 == 0 ? -14 : 12) });
            }
            paws.ToolTip = string.Join(", ", names) + " đã vuốt"; DockPanel.SetDock(paws, Dock.Right); foot.Children.Add(paws);
        }
        if (foot.Children.Count > 0) all.Children.Add(foot); else all.Margin = new Thickness(0, 0, 0, 4);
        var card = Manager.Group(all, 12); card.Padding = new Thickness(0); return card;
    }

    static void King(Panel all, Post p, Coat coat)
    {
        var place = new Grid { Height = 190 }; place.Children.Add(new Lake(1000, 1, 0, new CornerRadius(0)));
        var two = new UniformGrid { Columns = 2 };
        if (coat != null) two.Children.Add(new Cast().Add(coat, .8, Mood.Happy, Prop.None, true)); // holds still
        ((FrameworkElement)(two.Children.Count > 0 ? two.Children[0] : two)).VerticalAlignment = VerticalAlignment.Bottom;
        var fish = Species.Find(p.Text); if (fish != null) two.Children.Add(new FishPage.Picture(1.8) { Kind = fish, Known = true });
        place.Children.Add(two); all.Children.Add(place);
        var t = new TextBlock { FontSize = 15, Foreground = Manager.Ink, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(14, 10, 14, 3) }; t.Inlines.Add("Kéo được "); t.Inlines.Add(new System.Windows.Documents.Run(p.Text) { FontWeight = FontWeights.SemiBold }); all.Children.Add(t);
    }

    void Picture(Panel all, Post p, string name)
    {
        BitmapSource b;
        if (!pictures.TryGetValue(p.Id, out b))
        {
            var file = Feed.Picture(p);
            try { if (file != null) { b = Snap.Read(file); double z = Math.Min(1, 900.0 / Math.Max(b.PixelWidth, b.PixelHeight)); if (z < 1) { b = new CachedBitmap(new TransformedBitmap(b, new ScaleTransform(z, z)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); } } }
            catch (Exception e) { if (!Snap.Bad(e)) throw; b = null; }
            pictures[p.Id] = b;
        }
        if (b == null) { var gone = Manager.Hint("Ảnh không còn nữa"); gone.Margin = new Thickness(14, 0, 14, 10); all.Children.Add(gone); return; }
        var image = new Image { Source = b, MaxHeight = 270, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var frame = new Button { Style = (Style)Manager.Look["Bare"], Content = image, Background = Palette.Brush("#FBF0DC"), Padding = new Thickness(0) };
        AutomationProperties.SetName(frame, "Ảnh của " + name + ", xem lớn"); frame.ToolTip = "Xem lớn"; frame.Click += delegate { var file = Feed.Picture(p); if (file != null) new Photo(p.Id, name, p.Text, file).Show(); };
        all.Children.Add(frame);
    }
}
