using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Takes a picture of a cat to keep, to use as an avatar for example.
class Studio : Sheet
{
    class View : FrameworkElement
    {
        public Shot Shot; public bool Only; // Only: the cat without what is behind it
        public View(double side) { Width = Height = side; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Only ? Brushes.Transparent : Shot.Back == null ? Squares : Brushes.White, null, new Rect(RenderSize));
            if (Only) { Shot = Shot.With(Shot.Pose, Shot.Close); Shot.Back = null; } Shot.Paint(dc, Width);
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

    readonly Shot shot; readonly View big; readonly StackPanel choices = new StackPanel { Width = 428, Margin = new Thickness(22, 0, 0, 0) }; readonly TextBlock state = Ui.Text("", 16, Ui.Quiet);

    public Studio(Coat coat) : base("Khoe mèo " + coat.Name, "Khoe mèo", 900)
    {
        shot = new Shot { Coat = coat.Copy(), Back = Art.C(Backs[0]) }; big = new View(404) { Shot = shot }; System.Windows.Automation.AutomationProperties.SetName(big, Title);
        var left = new StackPanel { Width = 410 }; left.Children.Add(new Border { Child = big, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick), CornerRadius = new CornerRadius(6) }); var row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 14, 0, 0) };
        var copy = Ui.Pic("copy", 46, "Chép ảnh", Copy); copy.ToolTip = "Chép ảnh, rồi dán vào Zalo, Telegram, Messenger..."; var save = Ui.Pic("new", 50, "Lưu ảnh", Save); save.ToolTip = "Lưu ảnh PNG vuông, " + Shot.Pixels + " × " + Shot.Pixels; var two = Ui.Row(14, copy, save); DockPanel.SetDock(two, Dock.Right); row.Children.Add(two);
        if (Guests.Online && Guests.Cloud.Friends().Count > 0)
        {
            var words = Ui.Field("Viết gì đó...", 120 - Guests.ToAll.Length - Guests.Camera.Length, "Lời kèm ảnh"); words.Margin = new Thickness(0, 14, 0, 0); words.ToolTip = "Bỏ trống cũng được"; left.Children.Add(words);
            var post = Ui.Go("Đăng", "Đăng lên bảng tin", () =>
            {
                byte[] picture; try { picture = Snap.Pack(shot.Print(900)); } catch (Exception e) { if (!Snap.Bad(e)) throw; state.Text = "Chưa đăng được, thử lại nha"; return; }
                Guests.Write(null, words.Text.Trim(), picture); Close(); Program.OpenPage(Tab.Feed);
            });
            post.Padding = new Thickness(46, 6, 46, 8); post.ToolTip = "Gửi tới tất cả bạn bè, mèo của họ mang tới"; row.Children.Add(post);
        }
        state.Height = 22; state.HorizontalAlignment = HorizontalAlignment.Right; state.Margin = new Thickness(0, 4, 0, -8); left.Children.Add(row); left.Children.Add(state);
        var all = new StackPanel { Orientation = Orientation.Horizontal }; all.Children.Add(left); all.Children.Add(choices); Inside = all; Build();
    }

    void Changed() { state.Text = ""; big.InvalidateVisual(); Build(); }

    void Build()
    {
        var had = choices.IsKeyboardFocusWithin ? System.Windows.Automation.AutomationProperties.GetName((DependencyObject)Keyboard.FocusedElement) : null; choices.Children.Clear();
        var poses = new WrapPanel { Margin = new Thickness(-4, -4, -4, 0) }; for (int i = 0; i < Poses.Length; i++) { var m = Poses[i]; poses.Children.Add(One(shot.With(m, false), PoseNames[i], m == shot.Pose, () => shot.Pose = m)); }
        var flip = Ui.Pic("flip", 60, "Quay mặt sang bên kia", () => { shot.Left = !shot.Left; Changed(); }); flip.Margin = new Thickness(24, 0, 0, 0);
        var frame = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 0, 0, 0) }; frame.Children.Add(One(shot.With(shot.Pose, false), "Cả người", !shot.Close, () => shot.Close = false)); frame.Children.Add(One(shot.With(shot.Pose, true), "Cận mặt", shot.Close, () => shot.Close = true)); frame.Children.Add(flip);

        var clear = new Grid { Width = 50, Height = 50 }; if (shot.Back == null) { clear.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Ui.Yellow, Margin = new Thickness(-6) }); clear.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Brushes.White, Margin = new Thickness(-2.5) }); } clear.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Squares, Stroke = Ui.Line, StrokeThickness = 3 });
        var none = Ui.Thing(clear, "Xoá phông", () => { shot.Back = null; Changed(); }, "Xoá phông, chỉ có mèo"); none.Margin = new Thickness(0, 7, 0, 15); var glow = Ui.Pic("sun", 52, "Sáng ở giữa", () => { shot.Glow = !shot.Glow; Changed(); }); glow.ToolTip = shot.Glow ? "Nền sáng dần vào giữa, bấm để tắt" : "Nền một màu, bấm cho sáng ở giữa"; glow.Opacity = shot.Glow ? 1 : .45; glow.IsEnabled = shot.Back != null;
        System.Windows.Automation.AutomationProperties.SetItemStatus(glow, shot.Glow ? "đang bật" : "đang tắt"); var own = new StackPanel { Margin = new Thickness(0, 0, 14, 0) }; own.Children.Add(none); own.Children.Add(glow);
        var back = new StackPanel { Orientation = Orientation.Horizontal }; back.Children.Add(own); back.Children.Add(Editor.Dots("Màu nền", Backs, shot.Back, c => { shot.Back = c; Changed(); }, 50, 5));
        foreach (var e in new UIElement[] { poses, Line(), frame, Line(), back }) choices.Children.Add(e);
        if (had != null) { choices.UpdateLayout(); Again(choices, had); }
    }
    static bool Again(DependencyObject o, string name) // the keyboard stays where it was
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is Button && System.Windows.Automation.AutomationProperties.GetName(c) == name) return ((Button)c).Focus(); if (Again(c, name)) return true; }
        return false;
    }
    static FrameworkElement Line() { var d = Ui.Dotted(); d.Margin = new Thickness(0, 12, 0, 12); return d; }
    Button One(Shot sample, string name, bool chosen, Action set)
    {
        var b = Ui.Tile(new View(88) { Shot = sample, Only = true }, chosen, name, () => { set(); Changed(); }, true); b.Width = 99; b.Height = 102; b.Margin = new Thickness(4); return b;
    }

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
        try { Clipboard.SetDataObject(Pack(shot), true); state.Text = "Đã chép"; }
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
