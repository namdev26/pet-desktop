using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Takes a picture of a cat to keep, to use as an avatar for example.
class Studio : Window
{
    class View : FrameworkElement
    {
        public Shot Shot;
        public View(double side) { Width = Height = side; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Shot.Back == null ? Squares : Brushes.White, null, new Rect(RenderSize));
            Shot.Paint(dc, Width);
        }
    }

    public static readonly Mood[] Poses = { Mood.Sit, Mood.Happy, Mood.Swat, Mood.Groom, Mood.Box, Mood.Yawn, Mood.Sleep, Mood.Roll };
    static readonly string[] PoseNames = { "Ngồi", "Vui", "Giơ tay", "Rửa mặt", "Trong thùng", "Ngáp", "Ngủ", "Lăn" };
    static readonly string[] Backs = { "#A9DAE3", "#FFD0DA", "#FFE08A", "#C4E8C2", "#D8CCF5", "#FFC9A3", "#FFFFFF", "#3A3745" };
    // the usual sign for see-through
    static readonly Brush Squares = Checks();
    static Brush Checks()
    {
        var two = new GeometryGroup(); two.Children.Add(new RectangleGeometry(new Rect(0, 0, 1, 1))); two.Children.Add(new RectangleGeometry(new Rect(1, 1, 1, 1)));
        var all = new DrawingGroup(); all.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, 2, 2)))); all.Children.Add(new GeometryDrawing(Palette.Brush("#E6E6E6"), null, two));
        var b = new DrawingBrush(all) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 20, 20), ViewportUnits = BrushMappingMode.Absolute };
        b.Freeze(); return b;
    }

    readonly Shot shot;
    readonly View big;
    readonly StackPanel choices = new StackPanel { Width = 372, Margin = new Thickness(18, 0, 0, 0) };
    readonly TextBlock state = Manager.Text("", 14, false);

    public Studio(Coat coat)
    {
        shot = new Shot { Coat = coat.Copy(), Back = Art.C(Backs[0]) };
        Title = "Khoe mèo " + coat.Name; FontFamily = new FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen;

        big = new View(360) { Shot = shot };
        System.Windows.Automation.AutomationProperties.SetName(big, Title);
        var copy = Wide("Copy", Brushes.White, Copy); copy.ToolTip = "Rồi dán vào Zalo, Telegram, Messenger...";
        var save = Wide("Lưu ảnh", Manager.Yellow, Save); save.ToolTip = "PNG vuông, " + Shot.Pixels + " × " + Shot.Pixels;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 8) };
        row.Children.Add(copy); row.Children.Add(save);
        var left = new StackPanel(); left.Children.Add(big);
        if (Guests.Online && Guests.Cloud.Friends().Count > 0)
        {
            var words = new TextBox { MaxLength = 120 - Guests.ToAll.Length - Guests.Camera.Length, FontSize = 15, Margin = new Thickness(0, 12, 0, 0), ToolTip = "Viết gì đó, bỏ trống cũng được" }; System.Windows.Automation.AutomationProperties.SetName(words, "Lời kèm ảnh"); Manager.Ghost(words, "Viết gì đó..."); left.Children.Add(words);
            var post = Manager.Big("Đăng", "Đăng lên bảng tin", () =>
            {
                byte[] picture; try { picture = Snap.Pack(shot.Print(900)); } catch (Exception e) { if (!Snap.Bad(e)) throw; state.Text = "Chưa đăng được, thử lại nha"; return; }
                Guests.Write(null, words.Text.Trim(), picture); Close(); Program.OpenPage(Tab.Feed);
            });
            post.ToolTip = "Gửi tới tất cả bạn bè, mèo của họ mang tới"; row.Children.Add(post); save.Background = Brushes.White; row.HorizontalAlignment = HorizontalAlignment.Stretch;
        }
        foreach (var e in new UIElement[] { row, state }) left.Children.Add(e);
        var all = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18) };
        all.Children.Add(left); all.Children.Add(choices);
        Content = all;
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        Build();
    }

    static Button Wide(string label, Brush back, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 14, true), back, label, act);
        b.Padding = new Thickness(22, 7, 22, 8); b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(4, 0, 4, 0);
        return b;
    }

    void Changed() { state.Text = ""; big.InvalidateVisual(); Build(); }

    void Build()
    {
        choices.Children.Clear();
        var poses = Box("Dáng");
        for (int i = 0; i < Poses.Length; i++) { var m = Poses[i]; Add(poses, shot.With(m, false), PoseNames[i], m == shot.Pose, () => shot.Pose = m); }

        var frame = Box("Khung");
        Add(frame, shot.With(shot.Pose, false), "Cả người", !shot.Close, () => shot.Close = false);
        Add(frame, shot.With(shot.Pose, true), "Cận mặt", shot.Close, () => shot.Close = true);
        var turn = Manager.Press(Manager.Text("⇄", 26, true), Brushes.White, "Quay mặt sang bên kia", () => { shot.Left = !shot.Left; Changed(); });
        turn.ToolTip = "Quay mặt sang bên kia"; turn.Width = 76; turn.Height = 76; turn.Margin = new Thickness(3); frame.Children.Add(turn);

        var back = Box("Nền");
        var none = Manager.Press(new Border { Child = Manager.Text("Xoá phông", 13.5, true), Padding = new Thickness(14, 4, 14, 5), Background = Squares, CornerRadius = new CornerRadius(8) }, Brushes.White, "Xoá phông", () => { shot.Back = null; Changed(); });
        none.ToolTip = "Chỉ có mèo, nền trong suốt"; none.Padding = new Thickness(3); none.Margin = new Thickness(3); Mark(none, shot.Back == null);
        back.Children.Add(none);
        back.Children.Add(Editor.OldDots("Màu nền", Backs, shot.Back, c => { shot.Back = c; Changed(); }));
        if (shot.Back != null)
        {
            var glow = Manager.Switch("Sáng ở giữa", "", "Nền sáng dần vào giữa. Tắt đi thì cả nền một màu.", shot.Glow, on => { shot.Glow = on; Changed(); });
            ((FrameworkElement)glow).Margin = new Thickness(3, 10, 0, 0);
            back.Children.Add(glow);
        }
    }

    WrapPanel Box(string title)
    {
        var inside = new StackPanel(); var row = new WrapPanel { Margin = new Thickness(-3, 0, -3, 0) };
        var head = Manager.Text(title, 15, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.Margin = new Thickness(0, 0, 0, 6);
        inside.Children.Add(head); inside.Children.Add(row);
        choices.Children.Add(Manager.Group(inside, 10));
        return row;
    }

    void Add(Panel row, Shot sample, string name, bool chosen, Action set)
    {
        var b = Manager.Press(new View(66) { Shot = sample }, Brushes.White, name, () => { set(); Changed(); });
        b.ToolTip = name; b.Width = b.Height = 76; b.Margin = new Thickness(3); Mark(b, chosen);
        row.Children.Add(b);
    }
    static void Mark(Button b, bool chosen) { if (chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2.5); } }

    static MemoryStream Png(BitmapSource b)
    {
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
        var m = new MemoryStream(); e.Save(m); m.Position = 0;
        return m;
    }

    // The plain picture on the clipboard knows nothing see-through, it would turn black: white there, and a PNG for all who take it.
    public static DataObject Pack(Shot shot)
    {
        var d = new DataObject();
        d.SetData("PNG", Png(shot.Print(Shot.Pixels)), false);
        var plain = shot.With(shot.Pose, shot.Close); if (plain.Back == null) { plain.Back = Colors.White; plain.Glow = false; }
        d.SetImage(plain.Print(Shot.Pixels));
        return d;
    }

    void Copy()
    {
        try { Clipboard.SetDataObject(Pack(shot), true); state.Text = "Đã copy"; }
        catch (System.Runtime.InteropServices.ExternalException) { state.Text = "Clipboard đang bận, thử lại nha"; }
    }

    void Save()
    {
        string name = string.Concat(shot.Coat.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        var ask = new Microsoft.Win32.SaveFileDialog { FileName = "Mèo " + name + " " + DateTime.Now.ToString("yyyyMMdd-HHmmss"), DefaultExt = ".png", Filter = "Ảnh PNG|*.png" };
        if (ask.ShowDialog(this) != true) return;
        try { File.WriteAllBytes(ask.FileName, Png(shot.Print(Shot.Pixels)).ToArray()); state.Text = "Đã lưu"; }
        catch (IOException) { state.Text = "Không lưu được vào đó"; }
        catch (UnauthorizedAccessException) { state.Text = "Không lưu được vào đó"; }
    }
}
