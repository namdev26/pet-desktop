using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// My house: the herd around the rug, what I posted on the wall, and my name at the door.
class HomePage
{
    public readonly View View;
    readonly Manager window; readonly Canvas body = new Canvas(), wall = new Canvas(), door = new Canvas(), herd = new Canvas(), floor = new Canvas(); readonly Cast cast = new Cast(); readonly Pager cats, posts; readonly Toybox toys; readonly TextBox name;
    Coat chosen; string hung, flown, sat;

    // between the feet, and how large: in the middle the one that is chosen, the last one sits at the window
    static readonly double[][] Seats = { new[] { 520, 543, 1.1 }, new[] { 292, 502, .96 }, new[] { 748, 502, .96 }, new[] { 496, 292, .62 } };

    public HomePage(Manager window)
    {
        this.window = window; body.Background = Brushes.Transparent; foreach (var c in new[] { wall, door, floor, herd }) body.Children.Add(c); // the window sill lies below the cat on it
        Ui.Put(body, Ui.Thing(Ui.Empty(new Icon("cam", 56), 112, 92, "#A8745A"), "Chụp ảnh mèo của bạn", () => new Studio(Guests.MyCoat).Show()), 40, 104);
        name = new TextBox { Style = (Style)Ui.Look["Plain"], FontSize = 21, MaxLength = 12, Width = 132, Height = 38, Tag = "Tên bạn", FontWeight = FontWeights.SemiBold, ToolTip = "Đổi tên, bạn bè thấy tên này" }; AutomationProperties.SetName(name, "Tên bạn");
        name.LostKeyboardFocus += delegate { Called(); }; name.KeyDown += (s, e) => { if (e.Key == Key.Enter) { Called(); Keyboard.ClearFocus(); } if (e.Key == Key.Escape) { name.Text = Guests.MyName; Keyboard.ClearFocus(); e.Handled = true; } };
        var plate = new Border { Width = 196, Height = 54, Background = Ui.Plate, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick), CornerRadius = new CornerRadius(8), Child = Ui.Row(2, name, Ui.Pic("pen", 28, "Đổi tên bạn", () => { name.Focus(); name.SelectAll(); })) }; ((FrameworkElement)plate.Child).HorizontalAlignment = HorizontalAlignment.Center; Ui.Put(body, plate, 690, 104);
        Ui.Put(body, Ui.Pic("sun", 56, "Gọi cả bầy ra chơi", () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] == 0) Program.SetCount(i, 1); }, true), 712, 176); Ui.Put(body, Ui.Pic("moon", 52, "Cho cả bầy đi ngủ", () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] > 0) Program.SetCount(i, 0); }, true), 806, 178);
        toys = new Toybox(floor, 70, 578, 150, 590, 950, 452, 344, 250);
        cats = new Pager(body, 4, 176, 826, 540, 40, "mèo", () => { chosen = null; Sync(); }); posts = new Pager(body, 3, 4, 292, 184, 34, "ảnh", Sync); cats.Wheel(herd); posts.Wheel(wall);
        View = new View { Body = body, Scene = "home", Paint = Paint, Sync = Sync, Tick = cast.Tick, Shown = () => { cats.At = posts.At = 0; chosen = null; } };
    }
    void Called() { string now = name.Text.Trim(); name.Text = now; if (now == Guests.MyName) return; Guests.MyName = now; Guests.Save(); Guests.Changed(); }

    static void Paint(DrawingContext dc, Rect all)
    {
        Backdrop.Room(dc, all); Backdrop.Rug(dc, 520, 548, 350, 66, "#9CCBC4", true); var edge = Palette.Pen(Ui.Line, Ui.Thick); Action<string, string> draw = (colour, shape) => dc.DrawGeometry(Palette.Brush(colour), edge, Palette.Shape(shape));
        dc.DrawLine(edge, new Point(345, all.Y), new Point(345, 72)); draw("#FFF3C4", "M332,113 a13,13 0 0 0 26,0Z"); draw("#F2A78C", "M318,112 q2,-42 27,-42 q25,0 27,42Z"); // the lamp
        dc.DrawRectangle(Brushes.White, edge, new Rect(403, 91, 234, 192)); var view = new Rect(413, 101, 214, 172); dc.PushClip(new RectangleGeometry(view)); Backdrop.Shore(dc, view, 900, -7, 333 - Manager.H); dc.Pop();
        foreach (var w in new[] { 13.0, 7 }) { var p = Palette.Pen(w > 10 ? Ui.Line : Brushes.White, w); dc.DrawLine(p, new Point(520, 107), new Point(520, 267)); dc.DrawLine(p, new Point(419, 183), new Point(621, 183)); } dc.DrawRectangle(null, edge, view);
        dc.DrawRoundedRectangle(Brushes.White, edge, new Rect(389, 289, 262, 18), 5, 5);
        draw("#8D9BE0", "M704,270 h15 v46 h-15Z"); draw("#E9736F", "M719,262 h17 v54 h-17Z"); draw("#8CC474", "M736,274 h13 v42 h-13Z"); draw("#6FB7DB", "M752,314 L762,272 l13,3 L766,317Z"); dc.PushTransform(new MatrixTransform(.8, 0, 0, .8, 832, 314)); Toys.Draw(dc, new Thing(Kind.Ball) { Angle = 20 }); dc.Pop(); dc.DrawRoundedRectangle(Brushes.White, edge, new Rect(685, 315, 204, 18), 5, 5);
        dc.PushTransform(new TranslateTransform(22, 338)); draw("#6FAE5C", "M55,112 C50,70 30,48 8,44 C10,76 30,104 55,112Z"); draw("#6FAE5C", "M55,112 C58,66 80,42 104,38 C102,76 82,104 55,112Z"); draw("#8CC474", "M55,112 C36,76 40,30 56,6 C74,32 74,80 55,112Z"); dc.DrawLine(Palette.Pen(Palette.Brush("#5B9A4B"), 3), new Point(56, 24), new Point(56, 100)); draw("#E58A6A", "M24,110 h62 l-8,54 q-1,4 -5,4 h-36 q-4,0 -5,-4Z"); draw("#F2A78C", "M19,104 h72 v16 h-72Z"); dc.Pop();
    }

    void Sync()
    {
        if (!body.IsVisible) return;
        if (!name.IsKeyboardFocused) name.Text = Guests.MyName; floor.Visibility = Ui.See(!Guests.Online); toys.Sync(); // online they lie at the shore of the first page

        var some = posts.Cut(Feed.All.Where(p => p.Kind != "cry" && p.From == Feed.Me).ToArray()); string look = string.Join("|", some.Select(p => p.Id)); if (look != hung) { hung = look; Ui.Anew(wall, () => { for (int i = 0; i < some.Count; i++) { var p = some[i]; Ui.Put(wall, HousePage.Framed(p, 90, 70, () => window.Show(p)), i == 1 ? 37 : 169, i == 0 ? 101 : 211); } }); }

        var g = Guests.Online && Guests.Cloud.HasGuilds ? Guests.Cloud.Guild : null; look = g == null ? "" : g.Look; if (look != flown) { flown = look; Ui.Anew(door, () => { if (g != null) Flagpole(g); }); }

        // who is chosen comes to the middle, one that sleeps lies at the window
        var here = cats.Cut(Program.Coats.OrderBy(c => c == Guests.MyCoat ? 0 : 1).ToList()); Func<Coat, int> count = c => Program.Counts[Program.Coats.IndexOf(c)]; if (chosen == null || !here.Contains(chosen)) chosen = here[0];
        var seats = new[] { chosen }.Concat(here.Where(c => c != chosen)).ToList(); var tired = seats.Skip(1).FirstOrDefault(c => count(c) == 0); if (seats.Count == 4 && tired != null) { seats.Remove(tired); seats.Add(tired); }
        look = string.Join("|", seats.Select(c => Program.Coats.IndexOf(c) + c.Name + c.Look + (count(c) > 0))) + count(chosen) + Guests.MyCat + Program.Coats.Count; if (look == sat) return;
        sat = look; cast.Clear(); Ui.Anew(herd, () => { for (int i = seats.Count - 1; i >= 0; i--) Seat(seats[i], i, count(seats[i])); Bed(); });
    }

    void Seat(Coat c, int i, int count)
    {
        double x = Seats[i][0], y = Seats[i][1], z = Seats[i][2]; bool on = count > 0; int at = Program.Coats.IndexOf(c); string called = c.Name;
        var b = Ui.Thing(null, called, () => { if (c == chosen) Program.SetCount(at, on ? 0 : 1); else { chosen = c; Sync(); } }, c != chosen ? called : on ? "Bấm để cho đi ngủ" : "Bấm để gọi ra chơi"); AutomationProperties.SetItemStatus(b, on ? count + " con đang chơi" : "đang ngủ");
        b.Content = Ui.Snug(cast.Add(c, z, on ? Mood.Sit : Mood.Sleep, Prop.None, false, b), z); Canvas.SetLeft(b, x - (Art.W / 2 - 44) * z); Canvas.SetTop(b, y - (Art.Floor - 26) * z); herd.Children.Add(b);
        if (i == 3) { Ui.Put(herd, Ui.Tag(called, null, 76), 594, 262, .5); return; }
        if (i > 0) { Ui.Put(herd, Ui.Tag(called), x, y + 7, .5); return; }

        bool me = c == Guests.MyCoat; var star = Ui.Thing(new Icon("star", 46, true) { Opacity = me ? 1 : .55 }, me ? called + " đang đại diện cho bạn" : "Cho " + called + " đại diện cho bạn", () => { cats.At = 0; chosen = c; Guests.MyCat = c.Name; Guests.WakeMine(); Guests.Save(); Guests.Changed(); }, me ? "Con này đại diện cho bạn: bạn bè thấy nó, và nó đi câu" : "Cho con này đại diện cho bạn");
        Ui.Put(herd, star, 412, 408, .5, .5); Ui.Put(herd, Ui.Pic("pen", 46, "Sửa " + called, () => Program.Edit(c), true), 520, 344, .5, .5); Ui.Put(herd, Ui.Pic("shirt", 46, "Thay đồ cho " + called, () => Program.Dress(c), true), 628, 408, .5, .5);
        var less = Ui.Pic("less", 32, "Bớt " + called, () => Program.SetCount(at, count - 1)); less.IsEnabled = on; var more = Ui.Pic("more", 32, "Thêm " + called, () => Program.SetCount(at, count + 1)); more.IsEnabled = count < c.Most;
        var title = Ui.Text(called, 20); title.MaxWidth = 150; title.Margin = new Thickness(4, 0, 4, 0); var line = Ui.Row(8, title, less, Ui.Text(count.ToString(), 20), more); if (c.IsDog) line.ToolTip = "Limited, chỉ có một con duy nhất";
        Ui.Put(herd, new Border { Child = line, Background = Ui.Cream, BorderBrush = Ui.Line, BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(12), Padding = new Thickness(9, 2, 9, 4) }, x, 551, .5);
    }

    // the basket for the next one
    void Bed()
    {
        if (Program.Coats.Count >= 30) return;
        var inside = new Grid(); inside.Children.Add(new Drawn(dc => { var edge = Palette.Pen(Ui.Line, Ui.Thick); dc.DrawGeometry(Palette.Brush("#F2B8B0"), edge, Palette.Shape("M8,70 q-8,-34 54,-34 q62,0 54,34 q4,28 -54,28 q-58,0 -54,-28Z")); dc.DrawGeometry(Palette.Brush("#F9D6D0"), edge, Palette.Shape("M18,62 q8,-16 44,-16 q36,0 44,16 q-6,16 -44,16 q-38,0 -44,-16Z")); }, 116, 68) { Margin = new Thickness(0, 30, 0, 0) }); inside.Children.Add(new Icon("plus", 50) { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top });
        Ui.Put(herd, Ui.Thing(inside, "Thêm mèo mới", () => Program.EditNew()), 880, 504);
    }
    void Flagpole(Guild g)
    {
        door.Children.Add(new Drawn(dc => { var edge = Palette.Pen(Ui.Line, Ui.Thick); dc.DrawLine(Palette.Pen(Ui.Line, 7.5), new Point(38, 6), new Point(38, 350)); dc.DrawGeometry(Palette.Brush("#8D9BE0"), edge, Palette.Shape("M12,340 h54 l-6,52 q-1,4 -5,4 h-32 q-4,0 -5,-4Z")); dc.DrawGeometry(Palette.Brush("#AEB8EE"), edge, Palette.Shape("M8,332 h62 v16 h-62Z")); }, 66, 398) { IsHitTestVisible = false }); Canvas.SetLeft(door.Children[0], 905); Canvas.SetTop(door.Children[0], 93);
        Ui.Put(door, Ui.Thing(new GuildCard.Banner(g, 1.9), "Hội " + g.Name, GuildCard.Open), 932, 94);
    }
}
