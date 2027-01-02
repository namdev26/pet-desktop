using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

// A picture from a friend in full size. Fetched here only when that did not work as it came.
class Photo : Sheet
{
    readonly Image image = new Image { StretchDirection = StretchDirection.DownOnly };
    readonly TextBlock state = Ui.Text("Đang tải...", 17);
    readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
    readonly string id;

    public Photo(string id, string from, string words, byte[] picture) : base("Ảnh từ " + from, from, double.NaN)
    {
        this.id = id; image.MaxWidth = SystemParameters.WorkArea.Width * .8; image.MaxHeight = SystemParameters.WorkArea.Height * .7;
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(image, System.Windows.Media.BitmapScalingMode.HighQuality); System.Windows.Automation.AutomationProperties.SetName(image, Title);
        var all = new StackPanel { MinWidth = 260 }; var said = Ui.Wrapped(words, 18); said.TextTrimming = TextTrimming.None; said.HorizontalAlignment = HorizontalAlignment.Center; said.TextAlignment = TextAlignment.Center; said.MaxWidth = 520; said.Margin = new Thickness(0, 0, 0, 10); said.Visibility = Ui.See(!string.IsNullOrEmpty(words));
        all.Children.Add(said); all.Children.Add(image); all.Children.Add(state); all.Children.Add(row); Inside = all;
        Loaded += delegate { if (picture == null) Load(); else Show(picture, null); };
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
        Add("Chép", () => { try { Clipboard.SetImage(b); Say("Đã chép"); } catch (System.Runtime.InteropServices.ExternalException) { Say("Clipboard đang bận, thử lại nha"); } });
        Add("Lưu", () =>
        {
            var ask = new Microsoft.Win32.SaveFileDialog { FileName = "meo-cung-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), DefaultExt = ".jpg", Filter = "Ảnh|*.jpg" };
            if (ask.ShowDialog(this) != true) return;
            try { File.WriteAllBytes(ask.FileName, picture); Say("Đã lưu"); }
            catch (IOException) { Say("Không lưu được vào đó"); }
            catch (UnauthorizedAccessException) { Say("Không lưu được vào đó"); }
        });
    }

    void Say(string words) { state.Text = words; state.Margin = new Thickness(0, 8, 0, 0); state.Visibility = Visibility.Visible; }
    void Add(string label, Action act)
    {
        var b = Ui.Go(label, label, act, 19); b.Margin = new Thickness(6, 0, 6, 0); if (row.Children.Count > 0) b.Background = System.Windows.Media.Brushes.White;
        row.Children.Add(b);
    }
}
