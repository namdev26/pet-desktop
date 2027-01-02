using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// The house of a friend: their cat on the rug, what they posted on the wall, and what one can do for them.
class HousePage
{
    public readonly View View;
    readonly Manager window; readonly Canvas body = new Canvas(), home = new Canvas(), wall = new Canvas(); readonly Cast cast = new Cast(); readonly Pager pager; string friend = "", drawn, hung;

    public HousePage(Manager window)
    {
        this.window = window; body.Background = Brushes.Transparent; body.Children.Add(wall); body.Children.Add(home); Ui.Put(body, Ui.Pic("back", 62, "Về trang bạn bè", () => window.Open(Tab.Friends)), 36, 96);
        pager = new Pager(body, 3, 200, 962, 166, 42, "bài", Sync); pager.Wheel(wall);
        View = new View { Body = body, Scene = "house", Paint = (dc, all) => { Backdrop.Room(dc, all, "#E6F3F0", "#DCEEEA"); Backdrop.Rug(dc, 420, 556, 270, 50, "#F2B8B0"); }, Sync = Sync, Tick = cast.Tick };
    }
    public void Visit(string id) { friend = id; pager.At = 0; }

    // A picture on the wall. Also in my own house.
    public static Button Framed(Post p, double w, double h, Action act)
    {
        var inside = Polaroid.Picture(p, w, h); if (inside == null) { var t = Ui.Wrapped(Polaroid.Words(p), h > 120 ? 18 : 13); t.LineHeight = t.FontSize * 1.2; t.MaxHeight = Math.Floor((h - 12) / t.LineHeight) * t.LineHeight; t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; inside = new Border { Child = t, Width = w, Height = h, Padding = new Thickness(8, 4, 8, 6), Background = Palette.Brush("#FFE27A") }; }
        return Ui.Thing(new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(3), Background = Brushes.White, Padding = new Thickness(8), Child = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(3), Child = inside } }, Polaroid.Title(p), act, Polaroid.Title(p) + "\n" + Feed.Ago(p.At, Guests.Cloud.Now));
    }

    void Sync()
    {
        if (!body.IsVisible) return;
        var f = Guests.Cloud.Friends().FirstOrDefault(x => x.Id == friend); var g = f == null ? null : Guests.Cloud.FlagOf(f.Id);
        string look = f == null ? "" : FriendsPage.LookOf(f) + (g == null ? "" : g.Look); if (look != drawn) { drawn = look; cast.Clear(); Ui.Anew(home, () => { if (f == null) Ui.Put(home, Ui.Bubble(Ui.Text("Không thấy nhà này nữa", 20)), 420, 500, .5, 1); else Home(f, g); }); }

        var some = pager.Cut(f == null ? new Post[0] : Feed.All.Where(p => p.Kind != "cry" && p.From == friend).ToArray()); look = f == null ? "-" : friend + string.Join("|", some.Select(p => p.Id)); if (look == hung) return; hung = look;
        Ui.Anew(wall, () =>
        {
            for (int i = 0; i < some.Count; i++) { var p = some[i]; Ui.Put(wall, Framed(p, 184, 128, () => window.Show(p)), 247 + 240 * i, 107); }
            if (f != null && some.Count == 0) { var none = Ui.Empty(new Icon("photos", 74) { Opacity = .5 }, 206, 150); none.ToolTip = "Chưa thấy bài nào"; Ui.Put(wall, none, 487, 107); }
        });
    }

    void Home(Friend f, Flag g)
    {
        string id = f.Id, name = f.Name; const double z = 1.85, x = 420;
        Ui.Stand(home, FriendsPage.Stand(cast, f, z), z, x, 568).IsHitTestVisible = false;
        var words = Ui.Text(name, 24); words.MaxWidth = 138; var plate = Ui.Row(9, new System.Windows.Shapes.Ellipse { Width = 17, Height = 17, Fill = Palette.Brush(FriendsPage.Light(f)), Stroke = Brushes.White, StrokeThickness = 2.5 }, words); home.Children.Add(new Border { Child = plate, Background = Ui.Plate, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick), CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 7, 18, 9), ToolTip = name + ", " + FriendsPage.State(f) }); Canvas.SetLeft(home.Children[1], 34); Canvas.SetTop(home.Children[1], 188);
        if (g != null) Ui.Put(home, new GuildCard.Banner(g, 1.75) { ToolTip = "Hội " + g.Name }, 40, 264);
        Ui.Put(home, Ui.Pic("paw", 68, "Vuốt mèo của " + name, () => Guests.Send(id, "pet"), true), 650, 367, .5, .5); Ui.Put(home, Ui.Pic("gift", 70, "Tặng cá hoặc đồ cho " + name, () => Give.Open(id, name), true), 760, 365, .5, .5); Ui.Put(home, Ui.Pic("poke", 74, "Chọc " + name, () => Guests.Send(id, "poke"), true), 870, 365, .5, .5);
        var talk = Ui.Go("Nhắn", "Nhắn " + name, () => new Write(id, name).Show(), 27); talk.Width = 246; talk.Height = 68; Ui.Put(home, talk, 616, 436);
        Ui.Put(home, Ui.Twice(new Icon("unfriend", 50, true), "Xoá bạn?", "Xoá bạn " + name, () => { Guests.Cloud.Unfriend(id); window.Open(Tab.Friends); }), 974, 545, .5, .5);
    }
}
