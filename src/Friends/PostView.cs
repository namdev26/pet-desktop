using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A post as it hangs on the line: a photo, or a note.
static class Polaroid
{
    public static bool Known(Post p) { return p.From == Feed.Me || p.Kind == "cry" || Guests.Cloud.Knows(p.From); } // of a stranger nothing is shown, also when it was a friend once
    public static string NameOf(string id, string otherwise) { if (id == Feed.Me) return Guests.MyName == "" ? "Bạn" : Guests.MyName; var f = Guests.Cloud.Friends().FirstOrDefault(x => x.Id == id); return f != null ? f.Name : string.IsNullOrEmpty(otherwise) ? "Một bạn" : otherwise; }
    public static Coat CoatOf(string id) { return id == Feed.Me ? Guests.MyCoat : Guests.CoatOf(id); }
    public static string LookOf(string id) { var c = CoatOf(id); return id + (c == null ? "" : c.Look) + NameOf(id, ""); }
    public static string Back(string id) { return id == Feed.Me ? "#FFE58A" : Ui.Face(2 * (id.Sum(c => c) % 3)); } // everybody keeps the same colour
    public static FrameworkElement Face(Post p, double size) { return p.Kind == "cry" ? (FrameworkElement)new GuildCard.Banner(new Flag { Name = p.Name, Color = p.Color, Mark = p.Mark }, size / 62) : new Head(CoatOf(p.From), size, Back(p.From)); }
    public static string Title(Post p) { return p.Kind == "cry" ? "Hội " + p.Name + ": " + p.Text : NameOf(p.From, p.Name) + (p.Kind == "king" ? " kéo được " + p.Text : p.Text == "" ? "" : ": " + p.Text); }

    static readonly Dictionary<string, BitmapSource> small = new Dictionary<string, BitmapSource>();
    // most: pixels of the longer side. Null when it is gone
    public static BitmapSource Load(Post p, double most)
    {
        string key = p.Id + "|" + most; BitmapSource b; if (small.TryGetValue(key, out b)) return b; var file = Feed.Picture(p);
        try { if (file != null) { b = Snap.Read(file); double z = Math.Min(1, most / Math.Max(b.PixelWidth, b.PixelHeight)); if (z < 1) { b = new CachedBitmap(new TransformedBitmap(b, new ScaleTransform(z, z)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); b.Freeze(); } } }
        catch (Exception e) { if (!Snap.Bad(e)) throw; b = null; }
        if (small.Count > 24) small.Clear(); if (b != null) small[key] = b; return b;
    }
    // What is on the photo, or null when there are only words.
    public static FrameworkElement Picture(Post p, double w, double h)
    {
        if (p.Kind == "king")
        {
            var all = new Canvas { Width = w, Height = h, ClipToBounds = true, Background = Palette.Brush("#A9DCEB") }; var coat = CoatOf(p.From); var fish = Species.Find(p.Text); double z = h / 190;
            if (fish != null) { var art = new Drawn(dc => { if (Species.Giants.Contains(fish)) GiantArt.Draw(dc, fish.Shape); else fish.Draw(dc); }, w * .62, h * .72); Canvas.SetLeft(art, w * .36); Canvas.SetTop(art, h * .16); all.Children.Add(art); }
            if (coat != null) Ui.Stand(all, new Cast().Add(coat, z, Mood.Happy, Prop.None, true), z, w * .27, h * .93); return all; // holds still
        }
        var b = p.Picture ? Load(p, Math.Max(w, h) > 300 ? 1100 : 420) : null; if (b == null) return null; double shape = b.Width / b.Height / (w / h);
        var image = new Image { Source = b, Width = w, Height = h, Stretch = shape > .72 && shape < 1.4 ? Stretch.UniformToFill : Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); return new Border { Child = image, Background = Palette.Brush("#F3E7D6"), Width = w, Height = h, ClipToBounds = true };
    }
    public static string Words(Post p) { return p.Text != "" ? p.Text : p.Picture ? "Ảnh không còn nữa" : ""; }
    static readonly Geometry Peg = Palette.Shape("M3,2 h10 l-1.5,26 h-7Z M3,12 h10");
    public static FrameworkElement Clip() { return new System.Windows.Shapes.Path { Data = Peg, Fill = Ui.Plate, Stroke = Ui.Line, StrokeThickness = 2.4, StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -15, 0, 0) }; }

    // w: of the picture
    public static Grid Card(Post p, double w, double h)
    {
        var foot = new DockPanel { Height = 38, LastChildFill = false }; var who = Face(p, p.Kind == "cry" ? 44 : 32); foot.Children.Add(who);
        if (p.Comments.Count > 0) { var talk = Ui.Row(4, new Icon("talk", 21), Ui.Text(p.Comments.Count.ToString(), 16)); talk.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(talk, Dock.Right); foot.Children.Add(talk); }
        if (p.Paws.Count > 0) { var paws = Ui.Row(4, new Icon("paw", 22), Ui.Text(p.Paws.Count.ToString(), 16)); DockPanel.SetDock(paws, Dock.Right); foot.Children.Add(paws); }
        var picture = Picture(p, w, h); var inside = new StackPanel(); var all = new Grid(); bool note = picture == null;
        if (note) { var t = Ui.Wrapped(Words(p), p.Text.Length > 40 ? 17 : 20); t.LineHeight = t.FontSize * 1.2; t.MaxHeight = Math.Floor((h - 14) / t.LineHeight) * t.LineHeight; t.VerticalAlignment = VerticalAlignment.Top; inside.Children.Add(new Border { Child = t, Width = w, Height = h, Padding = new Thickness(6, 14, 4, 0) }); } else inside.Children.Add(picture);
        inside.Children.Add(foot); all.Children.Add(new Border { Child = inside, Background = note ? Palette.Brush(p.Kind == "cry" ? "#FFDDBB" : "#FFE27A") : Brushes.White, BorderBrush = Ui.Line, BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 8, 8, 0) }); all.Children.Add(Clip()); return all;
    }
}

// One post, opened: large, with everything that was said about it, and the line to say something.
class PostView
{
    public readonly Canvas Body = new Canvas { Width = Manager.W, Height = Manager.H }; public readonly Post Post;
    readonly Post p; readonly Canvas left = new Canvas(); readonly DockPanel liked = new DockPanel { LastChildFill = false, Height = 50 }; readonly StackPanel said = new StackPanel(); readonly TextBox box; readonly ScrollViewer scroll;
    readonly List<KeyValuePair<TextBlock, KeyValuePair<string, long>>> times = new List<KeyValuePair<TextBlock, KeyValuePair<string, long>>>(); string drawn, pawed, heard;
    static readonly Dictionary<string, string> drafts = new Dictionary<string, string>(); // what was being written when it was put away

    public PostView(Post post, Action close)
    {
        Post = p = post; Ui.Put(Body, left, 70, 64); left.RenderTransform = new RotateTransform(-1.5, 250, 285);
        string draft; drafts.TryGetValue(p.Id, out draft); box = Ui.Field("Bình luận", Math.Max(20, Guests.Room(p)), "Viết bình luận"); box.Text = draft ?? ""; box.TextChanged += delegate { if (box.Text == "") drafts.Remove(p.Id); else drafts[p.Id] = box.Text; };
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; Say(); } };
        var write = new DockPanel { Margin = new Thickness(0, 10, 0, 0) }; var go = Ui.Pic("next", 46, "Gửi bình luận", Say); go.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(go, Dock.Right); write.Children.Add(go); write.Children.Add(box);
        var line = Ui.Dotted(); line.Margin = new Thickness(0, 10, 0, 4); scroll = new ScrollViewer { Content = said, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        var all = new DockPanel(); DockPanel.SetDock(liked, Dock.Top); DockPanel.SetDock(line, Dock.Top); DockPanel.SetDock(write, Dock.Bottom); all.Children.Add(liked); all.Children.Add(line); all.Children.Add(write); all.Children.Add(scroll);
        var panel = Ui.Panel(all, 14); panel.Width = 380; panel.Height = 534; panel.Padding = new Thickness(14, 12, 14, 14); Ui.Put(Body, panel, 606, 96); Ui.Put(Body, Ui.Pic("no", 46, "Đóng", close), 962, 72);
        Sync(); scroll.Loaded += delegate { scroll.ScrollToEnd(); };
    }
    void Say() { string words = Guild.Clean(box.Text, Guests.Room(p)); if (words == "") return; box.Text = ""; Guests.React(p, 'c', words); Sync(); scroll.ScrollToEnd(); }

    // Only what is different is made anew: somebody may be writing, or about to press something.
    public void Sync()
    {
        string look = Polaroid.LookOf(p.From) + Guests.Cloud.Knows(p.From); if (look != drawn) { drawn = look; times.RemoveAll(t => t.Value.Key == ""); Ui.Anew(left, Left); }
        look = string.Join("|", p.Paws.Select(Polaroid.LookOf)); if (look != pawed) { bool had = liked.IsKeyboardFocusWithin; pawed = look; liked.Children.Clear(); Liked(); if (had) ((UIElement)liked.Children[0]).Focus(); }
        look = string.Join("|", p.Comments.Select(c => c.Id + Polaroid.LookOf(c.From))); if (look != heard) { heard = look; times.RemoveAll(t => t.Value.Key != ""); said.Children.Clear(); foreach (var c in p.Comments) said.Children.Add(One(c)); }
        foreach (var t in times) t.Key.Text = (t.Value.Key == "" ? Author : t.Value.Key) + ", " + Feed.Ago(t.Value.Value, Guests.Cloud.Now);
    }
    string Author { get { return p.Kind == "cry" ? "Hội " + p.Name + (p.From == Feed.Me || Guests.Cloud.Knows(p.From) ? ", " + Polaroid.NameOf(p.From, "") + " hô" : "") : Polaroid.NameOf(p.From, p.Name) + (p.Kind == "king" ? ", trùm hồ" : ""); } }

    void Left()
    {
        bool me = p.From == Feed.Me; var big = Polaroid.Picture(p, 464, 440); string words = p.Kind == "king" ? "Kéo được " + p.Text : Polaroid.Words(p); var paper = new Border { Width = 500, Height = 570, Background = big == null ? Palette.Brush(p.Kind == "cry" ? "#FFDDBB" : "#FFE27A") : Brushes.White, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick), CornerRadius = new CornerRadius(6) }; left.Children.Add(paper);
        if (big == null) { var t = Ui.Wrapped(words, words.Length > 60 ? 30 : 38); t.Width = 420; t.TextTrimming = TextTrimming.None; t.TextAlignment = TextAlignment.Center; Ui.Put(left, t, 250, 235, .5, .5); if (p.Picture && p.Text != "") Ui.Put(left, Ui.Text("Ảnh không còn nữa", 18, Ui.Quiet), 250, 440, .5, .5); }
        else if (p.Kind == "king" ) Ui.Put(left, big, 18, 18);
        else { var open = Ui.Tile(big, false, "Xem ảnh lớn", () => { var again = Feed.Picture(p); if (again != null) new Photo(p.Id, Polaroid.NameOf(p.From, p.Name), p.Text, again).Show(); }); open.BorderThickness = new Thickness(0); Ui.Put(left, open, 18, 18); }
        Ui.Put(left, Polaroid.Face(p, 54), 18, 485);
        var under = new StackPanel { Width = 346 }; if (big != null && words != "") { var t = Ui.Wrapped(words, words.Length > 70 ? 16 : words.Length > 26 ? 19 : 24); t.TextTrimming = TextTrimming.None; under.Children.Add(t); }
        var when = Ui.Text("", 15, Ui.Quiet); when.HorizontalAlignment = HorizontalAlignment.Left; under.Children.Add(when); times.Add(new KeyValuePair<TextBlock, KeyValuePair<string, long>>(when, new KeyValuePair<string, long>("", p.At))); Ui.Put(left, under, 84, 512, 0, .5);
        if (me && p.Kind == "note") { var drop = Ui.Twice(new Icon("bin", 40), "Bỏ thật?", "Bỏ khỏi bảng tin", () => Feed.Remove(p)); drop.ToolTip = "Bỏ khỏi bảng tin của bạn. Bạn bè đã nhận rồi thì vẫn thấy"; Ui.Put(left, drop, 458, 512, .5, .5); }
        else if (!me && Guests.Cloud.Knows(p.From)) Ui.Put(left, Ui.Pic("gift", 46, "Tặng quà " + Polaroid.NameOf(p.From, p.Name), () => Give.Open(p.From, Polaroid.NameOf(p.From, p.Name))), 458, 512, .5, .5);
    }

    void Liked()
    {
        bool mine = p.Paws.Contains(Feed.Me); var paw = Ui.Thing(new Icon("paw", 48) { Opacity = mine ? 1 : .35 }, mine ? "Bỏ vuốt" : "Vuốt bài này", () => { Guests.React(p, mine ? 'u' : 'l'); Sync(); }); liked.Children.Add(paw);
        var ids = p.Paws.OrderBy(i => i == Feed.Me ? 0 : 1).ToList(); if (ids.Count == 0) return; var n = Ui.Text(ids.Count.ToString(), 24); n.Margin = new Thickness(10, 0, 14, 0); liked.Children.Add(n);
        var heads = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, ToolTip = string.Join(", ", ids.Select(i => i == Feed.Me ? "Bạn" : Polaroid.NameOf(i, ""))) }; foreach (var i in ids.Take(7)) heads.Children.Add(new Head(Polaroid.CoatOf(i), 42, Polaroid.Back(i), true) { Margin = new Thickness(0, 0, -11, 0) }); liked.Children.Add(heads);
    }
    UIElement One(Comment c)
    {
        var row = new DockPanel { Margin = new Thickness(0, 8, 2, 2) }; row.Children.Add(new Head(Polaroid.CoatOf(c.From), 48, Polaroid.Back(c.From)) { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 9, 0) });
        var words = Ui.Wrapped(c.Text, 18); words.TextTrimming = TextTrimming.None; var bubble = Ui.Panel(words, 14); bubble.BorderThickness = new Thickness(Ui.Thin); bubble.Padding = new Thickness(13, 7, 13, 9); bubble.HorizontalAlignment = HorizontalAlignment.Left;
        var under = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 1, 0, 0), Height = 26 }; var when = Ui.Text("", 14, Ui.Quiet); when.MaxWidth = 200; under.Children.Add(when); times.Add(new KeyValuePair<TextBlock, KeyValuePair<string, long>>(when, new KeyValuePair<string, long>(Polaroid.NameOf(c.From, c.Name), c.At)));
        if (c.From == Feed.Me || p.From == Feed.Me) { var drop = Ui.Twice(new Icon("bin", 20), "Xoá?", "Xoá bình luận: " + c.Text, () => { Guests.React(p, 'd', c.Id); Sync(); }); drop.ToolTip = "Xoá bình luận"; drop.Margin = new Thickness(8, 0, 0, 0); under.Children.Add(drop); }
        var all = new StackPanel(); all.Children.Add(bubble); all.Children.Add(under); row.Children.Add(all); return row;
    }
}
