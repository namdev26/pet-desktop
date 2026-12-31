using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

// The book: what has been caught so far, and shadows of the rest.
class FishPage
{
    public class Picture : FrameworkElement
    {
        public Species Kind; public bool Known;
        static readonly Brush Shadow = Palette.Brush("#C4B9AC");
        readonly double zoom;
        public Picture(double zoom = 1) { this.zoom = zoom; Width = 104 * zoom; Height = 64 * zoom; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 50 * zoom, 34 * zoom));
            if (Known) Kind.Draw(dc);
            else
            {
                // only its shadow
                var shape = new DrawingGroup();
                using (var inside = shape.Open()) Kind.Draw(inside);
                var all = shape.Bounds;
                dc.PushOpacityMask(new DrawingBrush(shape) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = all, ViewportUnits = BrushMappingMode.Absolute, Viewport = all });
                dc.DrawRectangle(Shadow, null, all);
                dc.Pop();
            }
            dc.Pop();
        }
    }

    public static UIElement Make() { return new FishPage().page; }

    readonly StackPanel page = Manager.Page("Câu cá");
    readonly WrapPanel book = new WrapPanel { Margin = new Thickness(-5, 0, -5, 0) };
    readonly TextBlock money = Manager.Text("", 17, true), known = Manager.Hint(""), state = Manager.Hint(""), more = Manager.Hint(""); // more: what stands in the way of the next fish
    CheckBox on;

    FishPage()
    {
        var turn = (DockPanel)Manager.Switch("Đi câu", "Làm việc bình thường là mèo câu cá", "Mèo đại diện của bạn ra một góc ngồi câu. App chỉ biết có người vừa đụng phím hay chuột, không biết phím nào. Nghỉ tay một lúc thì dễ gặp cá hiếm. Kéo hồ câu đi chỗ khác được.", Fishing.On, Fishing.Switch);
        on = turn.Children.OfType<CheckBox>().First();
        page.Children.Add(Manager.Group(turn));
        var row = new DockPanel { LastChildFill = false, Margin = new Thickness(4, 0, 4, 12) };
        var left = new StackPanel(); money.HorizontalAlignment = HorizontalAlignment.Left; left.Children.Add(money); left.Children.Add(state);
        row.Children.Add(left);
        var turnRound = Manager.Press(Manager.Text("Đổi hướng", 13.5, true), Brushes.White, "Đổi hướng câu", Fishing.TurnAround);
        turnRound.Padding = new Thickness(13, 6, 13, 6); turnRound.Margin = new Thickness(14, 0, 0, 0); turnRound.VerticalAlignment = VerticalAlignment.Center; turnRound.ToolTip = "Hồ ở bên trái hay bên phải mèo";
        DockPanel.SetDock(turnRound, Dock.Right); row.Children.Add(turnRound);
        DockPanel.SetDock(known, Dock.Right); known.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(known);
        page.Children.Add(row);
        more.Margin = new Thickness(4, -4, 4, 12); page.Children.Add(more);
        page.Children.Add(book);
        if (Account.Ready)
        {
            // it is at the end of the friends too, but they are only in the menu while Online is on
            var account = AccountCard.State(); page.Children.Add(account);
            Action show = () => account.Visibility = Guests.Online ? Visibility.Collapsed : Visibility.Visible;
            Guests.Changed += show; show();
        }
        AccountCard.Guard(page);
        page.IsVisibleChanged += delegate
        {
            light.BeginAnimation(RotateTransform.AngleProperty, page.IsVisible ? new DoubleAnimation(0, 360, TimeSpan.FromSeconds(3.5)) { RepeatBehavior = RepeatBehavior.Forever } : null); // costs nothing while nobody looks
            Draw();
        };
        Fishing.Changed += Draw; Account.Changed += Draw;
    }

    static readonly string[] Frames = { "#D9CDBD", "#CFE3B4", "#A9D3EE", "#C9A7F0", "#FFC94D" }, Ranks = { "đồ linh tinh", "thường", "ngon", "hiếm", "huyền thoại" };

    // A light that runs around the frame of the precious ones.
    readonly RotateTransform light = new RotateTransform(0, .5, .5);
    Brush Glitter(string color)
    {
        var c = Art.C(color);
        return new LinearGradientBrush(new GradientStopCollection { new GradientStop(c, 0), new GradientStop(c, .4), new GradientStop(Colors.White, .5), new GradientStop(c, .6), new GradientStop(c, 1) }, new Point(0, .5), new Point(1, .5)) { RelativeTransform = light };
    }

    void Draw()
    {
        if (!page.IsVisible) return;
        var g = Fishing.Game;
        if (on.IsChecked != Fishing.On) on.IsChecked = Fishing.On; // stopped at the pond
        money.Text = g.Dried + " cá khô";
        state.Text = "Hôm nay câu được " + g.Today;
        more.Text = AccountCard.Down("Đang mất mạng, có mạng lại thì cá mới cắn nha") ?? (!Account.Up || Account.Left >= 50 ? "" : Account.Left > 0 ? "Hôm nay còn câu được " + Account.Left + " con nữa" : "Hôm nay câu đủ rồi, mai câu tiếp nha");
        more.Visibility = more.Text == "" ? Visibility.Collapsed : Visibility.Visible;
        known.Text = "Đã gặp " + Species.All.Count(s => g.Book.ContainsKey(s.Name)) + "/" + Species.All.Length;
        book.Children.Clear();
        foreach (var s in Species.Giants.Concat(Species.All))
        {
            bool giant = Species.Giants.Contains(s);
            Angler.Entry e; bool met = g.Book.TryGetValue(s.Name, out e); int have = g.Stock(s.Name);
            bool seen = met || have > 0; // a present shows as well, but only what was caught counts as met
            var inside = new StackPanel();
            inside.Children.Add(new Picture { Kind = s, Known = seen });
            var name = Manager.Text(seen ? s.Name : "Chưa gặp", 12.5, true); if (!seen) name.Foreground = Manager.Quiet; name.TextWrapping = TextWrapping.Wrap; name.TextAlignment = TextAlignment.Center; name.Height = 34;
            inside.Children.Add(name);
            var line = Manager.Hint(met ? "×" + have + (s.Rank == Rank.Junk ? "" : "  " + Species.Kilos(e.Best)) : seen ? "×" + have + "  được cho" : giant ? "cả nhóm cùng kéo" : Ranks[(int)s.Rank]); line.FontSize = 12; line.HorizontalAlignment = HorizontalAlignment.Center;
            inside.Children.Add(line);
            book.Children.Add(new Border { Child = inside, Width = 118, Background = seen ? Brushes.White : Manager.Cream, BorderBrush = seen && s.Rank >= Rank.Rare ? Glitter(Frames[(int)s.Rank]) : Palette.Brush(Frames[(int)s.Rank]), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(4, 2, 4, 8), Margin = new Thickness(5, 0, 5, 10), ToolTip = giant ? (seen ? s.Say + ". " : "") + "Bật Online và Đi câu, cứ 5-10 phút có một con cắn câu ở hồ của một người. Một mình cũng kéo được, bạn bè bấm bàn chân mèo thì kéo phụ." : seen ? s.Say + "  (" + Ranks[(int)s.Rank] + ", " + s.Worth + " cá khô). " + (met ? "Đã câu " + e.Count + " con." : "Được cho, chưa tự câu.") : null });
        }
    }
}
