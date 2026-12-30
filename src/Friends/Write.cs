using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

// A line to write to a friend, or to all of them when there is no id.
class Write : Window
{
    public Write(string id, string name)
    {
        Title = "Nhắn " + name; FontFamily = new System.Windows.Media.FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        var box = new TextBox { Width = 330, MaxLength = 120 - Guests.Camera.Length - (id == null ? Guests.ToAll.Length : 0), FontSize = 15 };
        System.Windows.Automation.AutomationProperties.SetName(box, "Lời nhắn");
        byte[] picture = null;
        var small = new Image { MaxWidth = 420, MaxHeight = 220, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(small, System.Windows.Media.BitmapScalingMode.HighQuality);
        var shown = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
        var wrong = Manager.Hint("Không mở được ảnh này"); wrong.Margin = new Thickness(0, 0, 0, 8); wrong.Visibility = Visibility.Collapsed;
        // false when get has no picture to give
        Func<Func<BitmapSource>, bool> take = get =>
        {
            wrong.Visibility = Visibility.Collapsed;
            try { var b = get(); if (b == null) return false; picture = Snap.Pack(b); small.Source = Snap.Read(picture); shown.Visibility = Visibility.Visible; }
            catch (Exception e) { if (!Snap.Bad(e)) throw; wrong.Visibility = Visibility.Visible; }
            box.Focus();
            return true;
        };
        var drop = Manager.Press(Manager.Text("✕", 13, true), Manager.Cream, "Bỏ ảnh", () => { picture = null; small.Source = null; shown.Visibility = Visibility.Collapsed; box.Focus(); });
        drop.Padding = new Thickness(8, 3, 8, 3); drop.Margin = new Thickness(6); drop.HorizontalAlignment = HorizontalAlignment.Right; drop.VerticalAlignment = VerticalAlignment.Top; drop.ToolTip = "Bỏ ảnh";
        shown.Children.Add(small); shown.Children.Add(drop);
        var pick = Manager.Press(Manager.Text("🖼", 16, false), System.Windows.Media.Brushes.White, "Chọn ảnh", () =>
        {
            var ask = new Microsoft.Win32.OpenFileDialog { Title = "Chọn ảnh", Filter = "Ảnh|" + string.Join(";", Snap.Endings.Select(e => "*" + e)) };
            if (ask.ShowDialog(this) == true) take(() => Snap.Read(File.ReadAllBytes(ask.FileName)));
        });
        pick.Padding = new Thickness(10, 4, 10, 4); pick.Margin = new Thickness(8, 0, 0, 0); pick.ToolTip = "Chọn ảnh. Hoặc chụp màn hình rồi Ctrl+V";
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control) e.Handled = take(() => Snap.From(Clipboard.GetDataObject())); }; // words go into the box as always
        Action send = () => { if (box.Text.Trim() == "" && picture == null) return; Guests.Write(id, box.Text.Trim(), picture); Close(); };
        var go = Manager.Press(Manager.Text("Gửi", 14, true), Manager.Yellow, "Gửi", send);
        go.Padding = new Thickness(18, 6, 18, 6); go.Margin = new Thickness(8, 0, 0, 0);
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) send(); if (e.Key == Key.Escape) Close(); };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(box); row.Children.Add(pick); row.Children.Add(go);
        var all = new StackPanel { Margin = new Thickness(16) };
        all.Children.Add(shown); all.Children.Add(wrong); all.Children.Add(row);
        Content = all;
        Loaded += delegate { Activate(); box.Focus(); };
    }
}
