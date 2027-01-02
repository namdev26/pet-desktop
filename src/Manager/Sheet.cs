using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

// A small window of its own, over whatever is on the screen: a white board with its name and a way out on top.
class Sheet : Window
{
    const double Air = 22; // around it, for the shadow
    readonly ContentControl inside = new ContentControl { Focusable = false, Margin = new Thickness(18, 14, 18, 18) };

    // width: of the board. NaN: as wide as what is on it
    public Sheet(string title, string head, double width, bool top = false)
    {
        Title = title; FontFamily = Ui.Font; FontWeight = FontWeights.SemiBold; Foreground = Ui.Ink; Resources.MergedDictionaries.Add(Ui.Look); Topmost = top;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (double.IsNaN(width)) SizeToContent = SizeToContent.WidthAndHeight; else { SizeToContent = SizeToContent.Height; Width = width + 2 * Air; }
        var bar = new DockPanel { Height = 48, Background = Brushes.Transparent }; var go = Ui.Pic("no", 36, "Đóng", Close); go.Margin = new Thickness(8, 2, 10, 0); DockPanel.SetDock(go, Dock.Right); bar.Children.Add(go);
        var name = Ui.Text(head, 23); name.HorizontalAlignment = HorizontalAlignment.Left; name.Margin = new Thickness(18, 0, 0, 0); bar.Children.Add(name); bar.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        var line = Ui.Dotted(); var all = new DockPanel(); DockPanel.SetDock(bar, Dock.Top); DockPanel.SetDock(line, Dock.Top); all.Children.Add(bar); all.Children.Add(line); all.Children.Add(inside);
        // the shadow has a board of its own, or everything would be blurred again with every change on this one
        var both = new Grid(); both.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14), Effect = new DropShadowEffect { BlurRadius = 20, ShadowDepth = 5, Direction = 270, Opacity = .3 } }); both.Children.Add(Ui.Panel(all, 14)); Content = new Border { Child = both, Padding = new Thickness(Air) };
        if (double.IsNaN(width)) { line.Width = 0; inside.SizeChanged += delegate { line.Width = inside.ActualWidth + 36; }; } // it would take all there is
        PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && !(Keyboard.FocusedElement is Button)) { e.Handled = true; Close(); } }; KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); }; // a button that asks takes its question back first
        SizeChanged += (s, e) => { if (!IsLoaded) return; var a = SystemParameters.WorkArea; Top = Math.Max(a.Top - Air, Top - (e.NewSize.Height - e.PreviousSize.Height) / 2); Left -= (e.NewSize.Width - e.PreviousSize.Width) / 2; }; // it grows out of its middle
        Loaded += delegate { if (ShowActivated) Activate(); Ui.Glide((DependencyObject)Content, OpacityProperty, 0, 1, 130); };
    }
    protected object Inside { set { inside.Content = value; } }
}
