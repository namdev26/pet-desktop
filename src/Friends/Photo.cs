using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

// A picture from a friend in full size. Fetched here only when that did not work as it came.
class Photo : Window
{
    readonly Image image = new Image { StretchDirection = StretchDirection.DownOnly };
    readonly TextBlock state = Manager.Text("Đang tải...", 15, false);
    readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
    readonly string id;

    public Photo(string id, string from, string words, byte[] picture)
    {
        this.id = id;
        Title = "Ảnh từ " + from; FontFamily = new System.Windows.Media.FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; MinWidth = 260; MinHeight = 130;
        image.MaxWidth = SystemParameters.WorkArea.Width * .85; image.MaxHeight = SystemParameters.WorkArea.Height * .8;
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(image, System.Windows.Media.BitmapScalingMode.HighQuality);
        System.Windows.Automation.AutomationProperties.SetName(image, Title);
        var all = new StackPanel { Margin = new Thickness(16) };
        var said = Manager.Text(words, 15, true); said.TextWrapping = TextWrapping.Wrap; said.TextAlignment = TextAlignment.Center; said.MaxWidth = 520; said.Margin = new Thickness(0, 0, 0, 10);
        all.Children.Add(said); all.Children.Add(image); all.Children.Add(state); all.Children.Add(row);
        Content = all;
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += delegate { Activate(); if (picture == null) Load(); else Show(picture, null); };
    }

    void Load()
    {
        state.Text = "Đang tải..."; row.Children.Clear();
        Guests.Cloud.Fetch(id, (picture, why) => Dispatcher.BeginInvoke(new Action(() => Show(picture, why))));
    }

    public void Show(byte[] picture, string why)
    {
        BitmapSource b = null;
        if (picture != null) try { b = Snap.Read(picture); } catch (Exception e) { if (!Snap.Bad(e)) throw; why = "Ảnh bị hỏng"; }
        if (b == null) { state.Text = why; if (picture == null) Add("Thử lại", Load); return; }
        image.Source = b; state.Visibility = Visibility.Collapsed;
        Add("Copy", () => { try { Clipboard.SetImage(b); Say("Đã copy"); } catch (System.Runtime.InteropServices.ExternalException) { Say("Clipboard đang bận, thử lại nha"); } });
        Add("Lưu", () =>
        {
            var ask = new Microsoft.Win32.SaveFileDialog { FileName = "meo-cung-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), DefaultExt = ".jpg", Filter = "Ảnh|*.jpg" };
            if (ask.ShowDialog(this) != true) return;
            try { File.WriteAllBytes(ask.FileName, picture); Say("Đã lưu"); }
            catch (IOException) { Say("Không lưu được vào đó"); }
            catch (UnauthorizedAccessException) { Say("Không lưu được vào đó"); }
        });
        // it has grown out of the middle
        UpdateLayout(); var a = SystemParameters.WorkArea; Left = a.Left + (a.Width - ActualWidth) / 2; Top = a.Top + (a.Height - ActualHeight) / 2;
    }

    void Say(string words) { state.Text = words; state.Margin = new Thickness(0, 8, 0, 0); state.Visibility = Visibility.Visible; }
    void Add(string label, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 14, true), row.Children.Count == 0 ? Manager.Yellow : System.Windows.Media.Brushes.White, label, act);
        b.Padding = new Thickness(18, 6, 18, 6); b.Margin = new Thickness(4, 0, 4, 0);
        row.Children.Add(b);
    }
}
