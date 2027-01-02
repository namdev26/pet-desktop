using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

// The pond from the side: my cat on the shore, and below it all that was caught so far. Who was never met is a shadow.
class FishPage
{
    // One kind, in the water: its colours, or only its shadow.
    class Swimmer : FrameworkElement
    {
        readonly Drawing what; readonly Matrix at;
        public Swimmer(Species s, double width, double height, bool known, bool turned)
        {
            var d = new DrawingGroup(); using (var on = d.Open()) { if (Species.Giants.Contains(s)) GiantArt.Draw(on, s.Shape); else s.Draw(on, turned); }
            var b = d.Bounds; if (s.Extra == "glow" || s.Extra == "crown") b.Intersect(new Rect(-36, -27, 76, 52)); double z = Math.Min(width / b.Width, height / b.Height); Width = width; Height = z * b.Height; at = new Matrix(turned ? -z : z, 0, 0, z, width / 2 + (turned ? z : -z) * (b.X + b.Width / 2), -z * b.Y);
            if (!known) { var dark = new DrawingGroup { OpacityMask = new DrawingBrush(d) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = d.Bounds, ViewportUnits = BrushMappingMode.Absolute, Viewport = d.Bounds }, Opacity = .24 }; using (var on = dark.Open()) on.DrawRectangle(Palette.Brush("#082B45"), null, d.Bounds); d = dark; }
            d.Freeze(); what = d; CacheMode = new BitmapCache(1.5); // it moves, its picture does not
        }
        protected override void OnRender(DrawingContext dc) { dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); dc.PushTransform(new MatrixTransform(at)); dc.DrawDrawing(what); dc.Pop(); }
    }

    public const string About = "Mèo đại diện của bạn ra một góc ngồi câu trong lúc bạn làm việc bình thường. App chỉ biết có người vừa đụng phím hay chuột, không biết phím nào. Nghỉ tay một lúc thì dễ gặp cá hiếm. Kéo hồ câu đi chỗ khác được.";

    public readonly View View;
    readonly Canvas body = new Canvas(), water = new Canvas(), shore = new Canvas(); readonly Cast cast = new Cast(); readonly Pager depth; readonly TextBlock tell = Ui.Wrapped("", 17); readonly List<TranslateTransform> swim = new List<TranslateTransform>();
    string sat, drawn; double t; int turn;

    // The deeper, the rarer. Every kind is on one of the two.
    public static readonly Species[][] Depths = { Species.All.Where(s => s.Rank == Rank.Common || s.Rank == Rank.Good).Concat(Species.Giants.Skip(2)).ToArray(), Species.All.Where(s => s.Rank >= Rank.Rare || s.Rank == Rank.Junk).Concat(Species.Giants.Take(2)).ToArray() };
    // the middle of each, and its width. The big ones have places of their own
    static readonly double[][] Places = { new[] { 150, 286, 92.0 }, new[] { 330, 300, 88.0 }, new[] { 512, 282, 90.0 }, new[] { 700, 298, 92.0 }, new[] { 890, 284, 92.0 }, new[] { 236, 378, 88.0 }, new[] { 424, 390, 92.0 }, new[] { 608, 376, 92.0 }, new[] { 800, 392, 96.0 }, new[] { 420, 490, 92.0 }, new[] { 566, 478, 88.0 }, new[] { 930, 400, 80.0 } },
        Large = { new[] { 160, 510, 190.0 }, new[] { 806, 516, 220.0 } };

    public FishPage()
    {
        body.Background = Brushes.Transparent; body.Children.Add(shore); body.Children.Add(water); tell.TextAlignment = TextAlignment.Center; tell.MaxWidth = 300;
        var board = Ui.Panel(tell); board.Padding = new Thickness(14, 4, 14, 6); Ui.Put(body, board, 236, 134, .5, 1);
        depth = new Pager(body, 1, 6, 988, 400, 46, "cá", Sync); depth.Wheel(body);
        View = new View { Body = body, Scene = "water", Paint = Paint, Sync = Sync, Tick = Tick, Shown = () => depth.At = 0 };
    }

    // ---- what never moves ----

    static Geometry Wave(Rect all, double y, double high, double length, double phase, bool closed)
    {
        var g = new StreamGeometry(); using (var on = g.Open()) { on.BeginFigure(new Point(all.X - 9, closed ? 720 : y), closed, closed); for (double x = all.X - 9; x < all.Right + 20; x += 10) on.LineTo(new Point(x, y + high * Math.Sin(x / length * 2 * Math.PI + phase)), true, true); if (closed) on.LineTo(new Point(all.Right + 20, 720), true, true); } g.Freeze(); return g;
    }
    static void Paint(DrawingContext dc, Rect all)
    {
        double wide = Math.Max(1900, (all.Right - 477) / .328), z = wide / 1700; Backdrop.Shore(dc, all, wide, 477 - .672 * wide, 212 + 44 * z - Manager.H); // the cat always sits on the same spot of the grass
        var blue = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Art.C("#62C4DF"), 0), new GradientStop(Art.C("#3397BF"), .45), new GradientStop(Art.C("#1C5F8C"), 1) }, new Point(0, 213), new Point(0, 702)) { MappingMode = BrushMappingMode.Absolute };
        dc.DrawGeometry(blue, null, Wave(all, 226, 6.5, 260, 0, true)); var ray = Palette.Brush("#17FFFFFF"); foreach (var s in new[] { "M330,234 L450,234 L250,702 L60,702Z", "M560,234 L620,234 L540,702 L420,702Z", "M760,234 L880,234 L900,702 L700,702Z" }) dc.DrawGeometry(ray, null, Palette.Shape(s));
        dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#E4F8FC"), 5), Wave(all, 226, 6.5, 260, 0, false)); dc.DrawGeometry(Palette.Brush("#D9BE86"), null, Wave(all, 592, 10, 430, 1, true)); dc.DrawGeometry(Palette.Brush("#C4A56C"), null, Wave(all, 614, 7, 560, 3, true));
        Weed(dc, 40, 190, "#2E8C6A"); Weed(dc, 78, 130, "#3FA377"); Weed(dc, 980, 210, "#2E8C6A"); Weed(dc, 940, 120, "#3FA377"); Weed(dc, 1012, 100, "#55B586"); if (all.X < -60) Weed(dc, -70, 150, "#3FA377"); if (all.Right > 1110) Weed(dc, 1096, 160, "#3FA377");
        var ring = Palette.Pen(Palette.Brush("#CCCFF1FA"), 2.5); foreach (var b in new[] { new Point(600, 330), new Point(612, 306), new Point(296, 440), new Point(304, 418), new Point(880, 462) }) dc.DrawEllipse(null, ring, b, 5, 5);
    }
    static void Weed(DrawingContext dc, double x, double h, string colour) { dc.PushTransform(new TranslateTransform(x, 702)); dc.DrawGeometry(Palette.Brush(colour), null, Palette.Shape(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M0,0 C-26,{0} 24,{1} -4,{2} C34,{3} 0,{0} 22,0Z", -h * .3, -h * .55, -h, -h * .6))); dc.Pop(); }

    // ---- what does ----

    void Tick(double dt)
    {
        cast.Tick(dt); t += dt; if (++turn % 3 != 0) return;
        for (int i = 0; i < swim.Count; i++) { swim[i].X = 5 * Math.Sin(t * .7 + i * 1.9); swim[i].Y = 3 * Math.Sin(t * 1.1 + i * 2.7); }
    }

    void Sync()
    {
        if (!body.IsVisible) return;
        var g = Fishing.Game; bool fishes = Fishing.On && Account.Open;
        tell.Text = !Account.Open ? "Đăng nhập là câu được cá" : AccountCard.Down("Đang mất mạng, có mạng lại thì cá mới cắn nha") ?? (Account.Up && Account.Left <= 0 ? "Hôm nay câu đủ rồi, mai câu tiếp nha" : "Hôm nay " + g.Today + " con" + (Account.Up && Account.Left < 50 ? ", còn câu được " + Account.Left : "") + "\nĐã gặp " + Species.All.Count(s => g.Book.ContainsKey(s.Name)) + "/" + Species.All.Length + " loài");
        string look = Guests.MyCoat.Look + fishes + Throne.Mine; if (look != sat) { sat = look; cast.Clear(); Ui.Anew(shore, () => Shore(fishes)); }

        var here = depth.Cut(Account.Open ? Depths : new Species[][] { new Species[0] })[0]; look = Account.Open + string.Join("|", here.Select(s => { Angler.Entry e; return s.Name + g.Stock(s.Name) + (g.Book.TryGetValue(s.Name, out e) ? " " + e.Count + " " + e.Best : ""); })); if (look == drawn) return;
        drawn = look; swim.Clear(); Ui.Anew(water, () => { if (Account.Open) Water(here); else { var way = Ui.Panel(AccountCard.Way(), 14); way.Padding = new Thickness(26, 24, 26, 26); Ui.Put(water, way, 520, 420, .5, .5); } });
    }

    void Shore(bool fishes)
    {
        Ui.Stand(shore, cast.Add(Guests.MyCoat, 1, Mood.Sit, fishes ? Prop.Rod : Prop.None, Throne.Mine), 1, 477, 208).IsHitTestVisible = false;
        if (fishes)
        {
            shore.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M564,110 Q704,114 772,226 V300"), Stroke = Brushes.White, StrokeThickness = 1.8, IsHitTestVisible = false });
            shore.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M765,227 a7,7 0 1 0 14,0 a7,7 0 1 0 -14,0Z"), Fill = Palette.Brush("#E0463F"), Stroke = Ui.Line, StrokeThickness = 2.4, IsHitTestVisible = false });
        }
        var go = Ui.Pic(fishes ? "pause" : "play", 54, fishes ? "Nghỉ câu" : "Đi câu", () => { if (!Account.Open) Program.AskWho(); else Fishing.Switch(!Fishing.On); }, true); go.ToolTip = (fishes ? "Nghỉ câu. " : "Đi câu. ") + About; Ui.Put(shore, go, 200, 146);
        Ui.Put(shore, Ui.Thing(new Icon("flip", 44, true), "Đổi hướng câu", Fishing.TurnAround, "Hồ ở bên trái hay bên phải mèo"), 274, 152);
    }

    static readonly string[] Ranks = { "đồ linh tinh", "thường", "ngon", "hiếm", "huyền thoại" };
    void Water(Species[] here)
    {
        int small = 0, large = here.Any(s => s.Shape == "octopus") ? 0 : here.Count(s => Species.Giants.Contains(s)) - 1;
        for (int i = 0; i < here.Length; i++)
        {
            var s = here[i]; bool giant = Species.Giants.Contains(s), turned = giant ? s.Shape == "whale" : i % 3 == 1; var p = giant ? Large[large--] : Places[small++]; Angler.Entry e; bool met = Fishing.Game.Book.TryGetValue(s.Name, out e); int have = Fishing.Game.Stock(s.Name);
            bool seen = met || have > 0; // a present shows as well, but only what was caught counts as met
            string what = !seen ? "Chưa gặp, " + Ranks[(int)s.Rank] : s.Name + ", " + Ranks[(int)s.Rank] + "\n" + (met ? "Đã câu " + e.Count + " con" + (s.Rank == Rank.Junk ? "" : ", to nhất " + Species.Kilos(e.Best)) : "Được cho, chưa tự câu") + "\n" + s.Say + (giant ? "" : ", " + s.Worth + " cá khô");
            if (giant) what += "\nCả nhóm cùng kéo. Bật Online và Đi câu, cứ 5-10 phút có một con cắn câu. Một mình cũng kéo được, bạn bè bấm bàn chân mèo thì kéo phụ";
            var inside = new StackPanel(); inside.Children.Add(new Swimmer(s, giant ? p[2] : p[2] * Math.Min(1.15, Math.Max(.75, s.Long)), giant ? 130 : 62, seen, turned) { HorizontalAlignment = HorizontalAlignment.Center }); if (seen) inside.Children.Add(new Ui.Num("×" + have, 18) { Margin = new Thickness(0, 2, 0, 0) });
            var tip = new ToolTip { Content = what }; Button b = null; b = Ui.Thing(inside, what.Replace('\n', ','), () => { tip.PlacementTarget = b; tip.IsOpen = true; }); b.ToolTip = tip; b.MouseLeave += delegate { tip.IsOpen = false; }; b.LostKeyboardFocus += delegate { tip.IsOpen = false; };
            var move = new TranslateTransform(); b.RenderTransform = move; swim.Add(move); Ui.Put(water, b, p[0], p[1], .5, .5);
        }
    }
}
