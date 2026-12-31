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

    public const string About = "Mèo đại diện của bạn ra một góc ngồi câu trong lúc bạn làm việc bình thường. App chỉ biết có người vừa đụng phím hay chuột, không biết phím nào. Nghỉ tay một lúc thì dễ gặp cá hiếm. Kéo hồ câu đi chỗ khác được.";

    readonly StackPanel page = new StackPanel { Margin = new Thickness(0, 0, 6, 4) };
    readonly System.Windows.Controls.Primitives.UniformGrid book = Manager.Tiles(126, 2);
    readonly TextBlock money = Manager.Text("", 20, true), known = Manager.Text("", 20, true), today = Manager.Text("", 20, true), more = Manager.Hint(""); // more: what stands in the way of the next fish
    readonly ContentControl angler = new ContentControl { Focusable = false, VerticalAlignment = VerticalAlignment.Bottom }; string sat, drawn;
    readonly CheckBox on; bool busy; int kind; // kind: which part of the book

    FishPage()
    {
        // the lake, with what there is to know on a board
        var lake = new Grid { Margin = new Thickness(0, 0, 0, 12) }; lake.Children.Add(new Lake(1100, .5)); lake.Children.Add(angler);
        var turn = (DockPanel)Manager.Switch("Đi câu", "", About, Fishing.On, v => { if (busy) return; if (v && !Account.Open) { Draw(); Program.AskWho(); } else Fishing.Switch(v); }); on = turn.Children.OfType<CheckBox>().First();
        var turnRound = FriendsPage.Button("Đổi hướng", Brushes.White, Fishing.TurnAround, "Đổi hướng câu"); turnRound.ToolTip = "Hồ ở bên trái hay bên phải mèo"; turnRound.Padding = new Thickness(10, 2, 10, 4); DockPanel.SetDock(turnRound, Dock.Right); turn.Children.Insert(1, turnRound);
        var numbers = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 10, 0, 0) };
        foreach (var n in new[] { new { What = today, Name = "hôm nay" }, new { What = money, Name = "cá khô" }, new { What = known, Name = "đã gặp" } }) { var one = new StackPanel(); one.Children.Add(n.What); var t = Manager.Hint(n.Name); t.HorizontalAlignment = HorizontalAlignment.Center; one.Children.Add(t); numbers.Children.Add(one); }
        var inside = new StackPanel(); inside.Children.Add(turn); inside.Children.Add(numbers); more.Margin = new Thickness(0, 6, 0, 0); more.HorizontalAlignment = HorizontalAlignment.Center; more.TextAlignment = TextAlignment.Center; inside.Children.Add(more);
        var board = new Border { Child = inside, Background = Palette.Brush("#FFFDF6"), BorderBrush = Manager.Ink, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(15), Padding = new Thickness(14, 11, 14, 11) }; lake.Children.Add(board);
        Action<bool> fit = slim =>
        {
            lake.Height = slim ? 262 : 182; board.Width = slim ? double.NaN : 312; board.HorizontalAlignment = slim ? HorizontalAlignment.Stretch : HorizontalAlignment.Right; board.VerticalAlignment = VerticalAlignment.Top; board.Margin = slim ? new Thickness(10) : new Thickness(0, 16, 16, 0);
            angler.HorizontalAlignment = slim ? HorizontalAlignment.Center : HorizontalAlignment.Left; angler.Margin = new Thickness(slim ? 0 : 90, 0, 0, 12);
        };
        Manager.Fitted += fit; fit(Manager.Slim);
        page.Children.Add(lake); var all = new StackPanel();
        all.Children.Add(Manager.Tabs("book", new[] { "Tất cả", "Khổng lồ", "Hiếm", "Thường", "Linh tinh" }, 0, i => { kind = i; drawn = null; Draw(); })); all.Children.Add(book);
        page.Children.Add(AccountCard.Guard(all));
        page.IsVisibleChanged += delegate
        {
            light.BeginAnimation(RotateTransform.AngleProperty, page.IsVisible ? new DoubleAnimation(0, 360, TimeSpan.FromSeconds(3.5)) { RepeatBehavior = RepeatBehavior.Forever } : null); // costs nothing while nobody looks
            Draw();
        };
        Fishing.Changed += Draw; Account.Changed += Draw; Guests.Changed += Draw;
    }

    static bool Fits(Species s, int kind)
    {
        bool giant = Species.Giants.Contains(s);
        return kind == 0 || (kind == 1 ? giant : !giant && (kind == 2 ? s.Rank >= Rank.Rare : kind == 3 ? s.Rank == Rank.Common || s.Rank == Rank.Good : s.Rank == Rank.Junk));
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
        busy = true; on.IsChecked = Fishing.On && Account.Open; busy = false; // stopped at the pond
        today.Text = g.Today.ToString(); money.Text = g.Dried.ToString(); known.Text = Species.All.Count(s => g.Book.ContainsKey(s.Name)) + "/" + Species.All.Length;
        more.Text = AccountCard.Down("Đang mất mạng, có mạng lại thì cá mới cắn nha") ?? (!Account.Up || Account.Left >= 50 ? "" : Account.Left > 0 ? "Hôm nay còn câu được " + Account.Left + " con nữa" : "Hôm nay câu đủ rồi, mai câu tiếp nha");
        more.Visibility = Manager.See(more.Text != "");
        string look = Guests.MyCoat.Look + Fishing.On; if (look != sat) { sat = look; angler.Content = new Cast().Add(Guests.MyCoat, .8, Mood.Sit, Fishing.On ? Prop.Rod : Prop.None); }
        look = kind + string.Join("|", Species.Giants.Concat(Species.All).Select(s => { Angler.Entry e; return g.Stock(s.Name) + (g.Book.TryGetValue(s.Name, out e) ? " " + e.Count + " " + e.Best : ""); })); if (look == drawn) return;
        drawn = look; book.Children.Clear();
        foreach (var s in Species.Giants.Concat(Species.All).Where(s => Fits(s, kind)))
        {
            bool giant = Species.Giants.Contains(s);
            Angler.Entry e; bool met = g.Book.TryGetValue(s.Name, out e); int have = g.Stock(s.Name);
            bool seen = met || have > 0; // a present shows as well, but only what was caught counts as met
            var inside = new StackPanel();
            inside.Children.Add(new Picture { Kind = s, Known = seen });
            var name = Manager.Text(seen ? s.Name : "Chưa gặp", 12.5, true); if (!seen) name.Foreground = Manager.Quiet; name.TextWrapping = TextWrapping.Wrap; name.TextAlignment = TextAlignment.Center;
            inside.Children.Add(name);
            var line = Manager.Hint(met ? "×" + have + (s.Rank == Rank.Junk ? "" : "  " + Species.Kilos(e.Best)) : seen ? "×" + have + "  được cho" : giant ? "cả nhóm cùng kéo" : Ranks[(int)s.Rank]); line.FontSize = 12; line.HorizontalAlignment = HorizontalAlignment.Center;
            inside.Children.Add(line);
            book.Children.Add(new Border { Child = inside, Background = seen ? Brushes.White : Manager.Cream, BorderBrush = seen && s.Rank >= Rank.Rare ? Glitter(Frames[(int)s.Rank]) : Palette.Brush(Frames[(int)s.Rank]), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(14), Padding = new Thickness(4, 2, 4, 8), Margin = new Thickness(4, 0, 4, 8), ToolTip = giant ? (seen ? s.Say + ". " : "") + "Bật Online và Đi câu, cứ 5-10 phút có một con cắn câu ở hồ của một người. Một mình cũng kéo được, bạn bè bấm bàn chân mèo thì kéo phụ." : seen ? s.Say + "  (" + Ranks[(int)s.Rank] + ", " + s.Worth + " cá khô). " + (met ? "Đã câu " + e.Count + " con." : "Được cho, chưa tự câu.") : null });
        }
    }
}
