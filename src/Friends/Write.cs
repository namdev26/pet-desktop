using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A line to write to a friend, or to all of them when there is no id.
class Write : Sheet
{
    public Write(string id, string name) : base("Nhắn " + name, id == null ? "Tất cả bạn bè" : name, 420, true)
    {
        var box = Ui.Field("Nhắn gì nè?", 120 - Guests.Camera.Length - (id == null ? Guests.ToAll.Length : 0), "Lời nhắn"); byte[] picture = null;
        var small = new Image { Width = 376, Height = 200, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly }; RenderOptions.SetBitmapScalingMode(small, BitmapScalingMode.HighQuality);
        var shown = new Grid { Margin = new Thickness(0, 0, 0, 14), Visibility = Visibility.Collapsed };
        var wrong = Ui.Wrapped("Không mở được ảnh này", 16, Ui.Bad); wrong.Margin = new Thickness(2, 0, 0, 10); wrong.Visibility = Visibility.Collapsed;
        // false when get has no picture to give
        Func<Func<BitmapSource>, bool> take = get =>
        {
            wrong.Visibility = Visibility.Collapsed;
            try { var b = get(); if (b == null) return false; picture = Snap.Pack(b); small.Source = Snap.Read(picture); shown.Visibility = Visibility.Visible; }
            catch (Exception e) { if (!Snap.Bad(e)) throw; wrong.Visibility = Visibility.Visible; }
            box.Focus();
            return true;
        };
        shown.Children.Add(new Border { Child = small, Background = Ui.Sunk, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thin), CornerRadius = new CornerRadius(10), Padding = new Thickness(0, 2, 0, 2) });
        var drop = Ui.Pic("no", 34, "Bỏ ảnh", () => { picture = null; small.Source = null; shown.Visibility = Visibility.Collapsed; box.Focus(); }); drop.Margin = new Thickness(8); drop.HorizontalAlignment = HorizontalAlignment.Right; drop.VerticalAlignment = VerticalAlignment.Top; shown.Children.Add(drop);
        var pick = Ui.Pic("pic", 42, "Chọn ảnh", () =>
        {
            var ask = new Microsoft.Win32.OpenFileDialog { Title = "Chọn ảnh", Filter = "Ảnh|" + string.Join(";", Snap.Endings.Select(e => "*" + e)) };
            if (ask.ShowDialog(this) == true) take(() => Snap.Read(File.ReadAllBytes(ask.FileName)));
        });
        pick.Margin = new Thickness(10, 0, 0, 0); pick.ToolTip = "Chọn ảnh. Hoặc chụp màn hình rồi Ctrl+V";
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control) e.Handled = take(() => Snap.From(Clipboard.GetDataObject())); }; // words go into the box as always
        Action send = () => { if (box.Text.Trim() == "" && picture == null) return; Guests.Write(id, box.Text.Trim(), picture); Close(); };
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) send(); };
        var row = new DockPanel(); DockPanel.SetDock(pick, Dock.Right); row.Children.Add(pick); row.Children.Add(box);
        var go = Ui.Go("Gửi", "Gửi", send); go.HorizontalAlignment = HorizontalAlignment.Right; go.Margin = new Thickness(0, 12, 0, 0); go.Padding = new Thickness(34, 5, 34, 7);
        var all = new StackPanel(); all.Children.Add(shown); all.Children.Add(wrong); all.Children.Add(row); all.Children.Add(go); Inside = all;
        Loaded += delegate { box.Focus(); };
        Put = b => take(() => b);
    }
    public readonly Func<BitmapSource, bool> Put; // a picture to go with it
}
