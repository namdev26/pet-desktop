using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

// What can be let out onto the screen: a click lets it out, another one puts it away again.
class Toybox
{
    readonly Dictionary<Kind, Button> all = new Dictionary<Kind, Button>();
    // at: where the middle of ball, fish, box and cloud are
    public Toybox(Canvas on, params double[] at)
    {
        Put(on, Kind.Ball, "Cuộn len", Drawn.Toy(Kind.Ball, 76, 43), () => Program.Toggle(Kind.Ball), at[0], at[1]); Put(on, Kind.Fish, "Thả một con cá", Drawn.Toy(Kind.Fish, 66, 46, false, -14), Program.DropFish, at[2], at[3]); Put(on, Kind.Box, "Thùng giấy", Drawn.Toy(Kind.Box, 104, 49), () => Program.Toggle(Kind.Box), at[4], at[5]);
        var cloud = Ui.Thing(new Drawn(dc => StormArt.Cloud(dc, Face.Calm, 0, 0, 0), 104, 67), "Mây mưa", () => Weather.Call(), "Một đám mây bay tới, tìm mèo mà trút. Bạn bè đang online cũng thấy"); Ui.Put(on, cloud, at[6], at[7], .5, .5);
    }
    void Put(Canvas on, Kind kind, string name, FrameworkElement picture, Action act, double x, double y) { all[kind] = Ui.Put(on, Ui.Thing(picture, name, () => { act(); Sync(); }), x, y, .5, .5); }
    public void Sync()
    {
        foreach (var t in all) if (t.Key != Kind.Fish) { bool there = Program.IsOut(t.Key); ((UIElement)t.Value.Content).Opacity = there ? .4 : 1; t.Value.ToolTip = there ? "Đang ở ngoài, bấm để cất" : "Bấm để thả ra màn hình"; AutomationProperties.SetItemStatus(t.Value, there ? "đang ở ngoài" : ""); }
    }
}

// The first page: what everybody had to show hangs on a line, and who is here sits below it at the shore.
class FeedPage
{
    public readonly View View;
    readonly Manager window; readonly Canvas body = new Canvas(), line = new Canvas(), shore = new Canvas(), pond = new Canvas(); readonly Cast cast = new Cast(); readonly Toybox toys; readonly Pager posts, friends; readonly Button write; readonly Grid bubble; readonly StackPanel say = new StackPanel();
    string hung, sat, fished, said;

    // between the feet of the friends, and how large they are
    static readonly double[][] Seats = { new[] { 105, 512, .8 }, new[] { 262, 449, .76 }, new[] { 404, 530, .8 }, new[] { 536, 508, .78 } };
    const double Wide = 158, High = 136;
    static double Rope(double x) { double t = (x + 10) / 1060; return x < -10 ? 96 + (x + 10) * .087 : x > 1050 ? 92 - (x - 1050) * .094 : 96 * (1 - t) * (1 - t) + 284 * t * (1 - t) + 92 * t * t; }

    public FeedPage(Manager window)
    {
        this.window = window; body.Background = Brushes.Transparent; body.Children.Add(shore); body.Children.Add(pond); body.Children.Add(line);
        var camera = new Grid(); camera.Children.Add(Ui.Empty(new Icon("cam", 74, true), 126, 154, "#7B4030", Palette.Brush("#B8FFFFFF"))); camera.Children.Add(Polaroid.Clip());
        var shoot = Ui.Thing(camera, "Đăng ảnh mèo", () => new Studio(Guests.MyCoat).Show(), "Chụp mèo của bạn rồi đăng cho mọi người xem"); shoot.RenderTransform = new RotateTransform(-2); Ui.Put(body, shoot, 34, 117);
        write = Ui.Put(body, Ui.Pic("pen", 44, "Viết cho mọi người", () => new Write(null, "tất cả bạn bè").Show(), true), 142, 262, .5, .5);
        toys = new Toybox(body, 72, 582, 158, 588, 256, 562, 950, 390);
        posts = new Pager(body, 4, 156, 992, 196, 42, "bài", Sync); friends = new Pager(body, 4, 6, 606, 444, 36, "bạn bè", Sync); friends.Wheel(shore); body.MouseWheel += (s, e) => { if (e.GetPosition(body).Y < 330) posts.Turn(e.Delta > 0 ? -1 : 1); };
        bubble = Ui.Put(body, Ui.Bubble(say), 700, 412, .5, 1);
        View = new View { Body = body, Scene = "line", Paint = Paint, Sync = Sync, Tick = cast.Tick, Shown = () => { posts.At = 0; } };
    }
    static void Paint(DrawingContext dc, Rect all)
    {
        Backdrop.Shore(dc, all, 3230, -1520, 0); var rope = new StreamGeometry(); using (var on = rope.Open()) { on.BeginFigure(new Point(all.X - 5, Rope(all.X - 5)), false, false); for (double x = all.X; x < all.Right + 20; x += 15) on.LineTo(new Point(x, Rope(x)), true, true); } rope.Freeze(); dc.DrawGeometry(null, Palette.Pen(Ui.Line, 3.4), rope);
    }

    static List<Post> Known() { return Feed.All.Where(Polaroid.Known).ToList(); }
    // Opens one of them, and turns the line to where it hangs.
    public void Show(string id) { var all = Known(); int at = all.FindIndex(p => p.Id == id); if (at < 0) return; posts.At = at / posts.Per; Sync(); window.Show(all[at]); }

    void Sync()
    {
        if (!body.IsVisible) return;
        var c = Guests.Cloud; var all = c.Friends(); toys.Sync(); write.Visibility = Ui.See(all.Count > 0); long now = c.Now;
        var here = posts.Cut(Known()); string look = string.Join("|", here.Select(p => p.Id + Polaroid.LookOf(p.From) + p.Paws.Count + "," + p.Comments.Count)); if (look != hung) { hung = look; Ui.Anew(line, () => Line(here)); }
        for (int i = 0; i < here.Count; i++) ((Button)line.Children[i]).ToolTip = Polaroid.Title(here[i]) + "\n" + Feed.Ago(here[i].At, now);

        var awake = all.Where(Guests.Alive).OrderBy(f => f.Name, StringComparer.CurrentCulture).ToList(); var some = friends.Cut(awake); // each keeps its place while the others come and go
        look = string.Join("|", some.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + f.Status + Guests.Doing(f, "") + Throne.Is(f.Id))); string mine = Guests.MyCoat.Look + (Fishing.On && Account.Open);
        if (look != sat || mine != fished) { sat = look; fished = mine; cast.Clear(); Ui.Anew(shore, () => Shore(some)); Ui.Anew(pond, Me); }

        look = all.Count == 0 && c.Connected ? "alone" : !c.Connected ? c.Problem ?? "Đang nối mạng..." : awake.Count == 0 ? "Chưa ai online" : ""; if (look == said) return;
        said = look; say.Children.Clear(); bubble.Visibility = Ui.See(look != ""); var words = Ui.Wrapped(look == "alone" ? "Rủ đồng nghiệp vào, bảng tin mới có chuyện" : look, 19); words.TextAlignment = TextAlignment.Center; words.MaxWidth = 250; say.Children.Add(words);
        if (look == "alone") { var go = Ui.Go("Kết bạn", "Kết bạn", () => Program.OpenPage(Tab.Friends), 19); go.Margin = new Thickness(0, 8, 0, 2); say.Children.Add(go); }
    }

    void Line(List<Post> here)
    {
        for (int i = 0; i < here.Count; i++)
        {
            var p = here[i]; double x = 190 + i * 202; var b = Ui.Thing(Polaroid.Card(p, Wide, High), Polaroid.Title(p), () => window.Show(p)); b.RenderTransformOrigin = new Point(.5, 0); b.RenderTransform = new RotateTransform(new[] { 2, -2.5, 2, -1.5 }[i]);
            Ui.Put(line, b, x, Rope(x + 90) + 12);
        }
    }
    void Shore(List<Friend> some)
    {
        for (int i = 0; i < some.Count; i++)
        {
            var f = some[i]; double x = Seats[i][0], y = Seats[i][1], z = Seats[i][2]; var b = Ui.Thing(null, f.Name + ", " + FriendsPage.State(f), () => window.Ring(f, z, x, y)); b.Content = Ui.Snug(FriendsPage.Stand(cast, f, z, b), z);
            Canvas.SetLeft(b, x - (Art.W / 2 - 44) * z); Canvas.SetTop(b, y - (Art.Floor - 26) * z); shore.Children.Add(b); Ui.Put(shore, Ui.Tag(f.Name), x, y + 7, .5);
        }
    }
    void Me()
    {
        bool fishes = Fishing.On && Account.Open; const double z = 1.12, x = 690, y = 590;
        if (fishes) { pond.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M786,484 Q880,478 926,550"), Stroke = Brushes.White, StrokeThickness = 1.8, IsHitTestVisible = false }); pond.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M906,554 a20,5.5 0 1 0 40,0 a20,5.5 0 1 0 -40,0Z"), Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false }); pond.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M919.5,549 a6.5,6.5 0 1 0 13,0 a6.5,6.5 0 1 0 -13,0Z"), Fill = Palette.Brush("#E0463F"), Stroke = Ui.Line, StrokeThickness = 2.4, IsHitTestVisible = false }); }
        var b = Ui.Thing(null, fishes ? "Đang câu cá" : "Đi câu cá", () => Program.OpenPage(Tab.Fish)); b.Content = Ui.Snug(cast.Add(Guests.MyCoat, z, Mood.Sit, fishes ? Prop.Rod : Prop.None, Throne.Mine, b), z); Canvas.SetLeft(b, x - (Art.W / 2 - 44) * z); Canvas.SetTop(b, y - (Art.Floor - 26) * z); pond.Children.Add(b);
    }
}
