using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

// The colours, the writing and the small parts that every page and window is made of.
static class Ui
{
    public static readonly Brush Ink = Palette.Brush("#4A2A20"), Line = Palette.Brush("#7B4030"), Quiet = Palette.Brush("#8A6A58"), Yellow = Palette.Brush("#FFCF4A"), Lit = Palette.Brush("#FFE58A"), Plate = Palette.Brush("#E7B36B"),
        Cream = Palette.Brush("#FFF8EA"), Faint = Palette.Brush("#E3CFB8"), Dots = Palette.Brush("#D9C3AE"), Sunk = Palette.Brush("#EFE7DE"), Red = Palette.Brush("#DB3F4A"), Good = Palette.Brush("#2F7D45"), Bad = Palette.Brush("#C23B3B"), Wrong = Palette.Brush("#FFD9D6");
    public const double Thick = 3.2, Thin = 2.6;
    public static readonly FontFamily Font = Load();
    static readonly Typeface Bold = new Typeface(Font, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    // WPF reads a font only from a folder or from resources made by its own compiler, so it is put next to the saves.
    static FontFamily Load()
    {
        try
        {
            string folder = Path.Combine(Saves.Folder, "font"); Directory.CreateDirectory(folder);
            foreach (var name in new[] { "Signika-SemiBold.ttf", "Signika-Bold.ttf" })
                using (var from = typeof(Ui).Assembly.GetManifestResourceStream(name))
                {
                    string to = Path.Combine(folder, name); if (File.Exists(to) && new FileInfo(to).Length == from.Length) continue;
                    using (var file = File.Create(to)) from.CopyTo(file);
                }
            return new FontFamily(new Uri(folder + Path.DirectorySeparatorChar), "./#Signika, Segoe UI");
        }
        catch (IOException e) { Trouble.Note("font", e); } catch (UnauthorizedAccessException e) { Trouble.Note("font", e); }
        return new FontFamily("Segoe UI");
    }

    public static readonly ResourceDictionary Look = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='Thing' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid Background='{TemplateBinding Background}'>
        <VisualStateManager.VisualStateGroups><VisualStateGroup x:Name='CommonStates'><VisualStateGroup.Transitions><VisualTransition GeneratedDuration='0:0:0.12'><VisualTransition.GeneratedEasingFunction><QuadraticEase EasingMode='EaseOut'/></VisualTransition.GeneratedEasingFunction></VisualTransition></VisualStateGroup.Transitions>
          <VisualState x:Name='Normal'></VisualState>
          <VisualState x:Name='MouseOver'><Storyboard><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.07' Duration='0'/><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1.07' Duration='0'/></Storyboard></VisualState>
          <VisualState x:Name='Pressed'><Storyboard><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='.92' Duration='0'/><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='.92' Duration='0'/></Storyboard></VisualState>
          <VisualState x:Name='Disabled'></VisualState></VisualStateGroup></VisualStateManager.VisualStateGroups>
        <Rectangle x:Name='ring' Margin='-5' RadiusX='12' RadiusY='12' Stroke='Transparent' StrokeThickness='3' StrokeDashArray='3,2'/>
        <ContentPresenter x:Name='c' RenderTransformOrigin='.5,.6' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'><ContentPresenter.RenderTransform><ScaleTransform/></ContentPresenter.RenderTransform></ContentPresenter></Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='ring' Property='Stroke' Value='#7B4030'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='c' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Go' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Background' Value='#FFCF4A'/><Setter Property='Padding' Value='24,5,24,7'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid Background='Transparent'>
        <Border x:Name='ring' Margin='-4' CornerRadius='15' BorderThickness='3' BorderBrush='Transparent'/>
        <Border x:Name='b' CornerRadius='12' Background='{TemplateBinding Background}' BorderBrush='#7B4030' BorderThickness='3.2,3.2,3.2,7'><Border x:Name='lit' CornerRadius='8' Padding='{TemplateBinding Padding}'><ContentPresenter x:Name='c' HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></Border></Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='lit' Property='Background' Value='#40FFFFFF'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='BorderThickness' Value='3.2'/><Setter TargetName='b' Property='Margin' Value='0,3.8,0,0'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='ring' Property='BorderBrush' Value='#FFE58A'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Background' Value='#EFE7DE'/><Setter TargetName='c' Property='Opacity' Value='.5'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Tile' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Background' Value='Transparent'/><Setter Property='BorderBrush' Value='Transparent'/><Setter Property='BorderThickness' Value='2.6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='10' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}'>
        <VisualStateManager.VisualStateGroups><VisualStateGroup x:Name='CommonStates'><VisualStateGroup.Transitions><VisualTransition GeneratedDuration='0:0:0.12'><VisualTransition.GeneratedEasingFunction><QuadraticEase EasingMode='EaseOut'/></VisualTransition.GeneratedEasingFunction></VisualTransition></VisualStateGroup.Transitions>
          <VisualState x:Name='Normal'></VisualState>
          <VisualState x:Name='MouseOver'></VisualState>
          <VisualState x:Name='Pressed'><Storyboard><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1.03' Duration='0'/><DoubleAnimation Storyboard.TargetName='c' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='.95' Duration='0'/></Storyboard></VisualState>
          <VisualState x:Name='Disabled'></VisualState></VisualStateGroup></VisualStateManager.VisualStateGroups>
        <Border x:Name='lit' CornerRadius='8'><ContentPresenter x:Name='c' RenderTransformOrigin='.5,1' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'><ContentPresenter.RenderTransform><ScaleTransform/></ContentPresenter.RenderTransform></ContentPresenter></Border></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='lit' Property='Background' Value='#50FFE58A'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#7B4030'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='c' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border x:Name='track' Width='58' Height='32' CornerRadius='16' Background='#D9CDBF' BorderThickness='3' BorderBrush='#7B4030'>
        <VisualStateManager.VisualStateGroups><VisualStateGroup x:Name='CheckStates'><VisualStateGroup.Transitions><VisualTransition GeneratedDuration='0:0:0.12'><VisualTransition.GeneratedEasingFunction><QuadraticEase EasingMode='EaseOut'/></VisualTransition.GeneratedEasingFunction></VisualTransition></VisualStateGroup.Transitions>
          <VisualState x:Name='Unchecked'></VisualState>
          <VisualState x:Name='Checked'><Storyboard><DoubleAnimation Storyboard.TargetName='knob' Storyboard.TargetProperty='(UIElement.RenderTransform).(TranslateTransform.X)' To='26' Duration='0'/></Storyboard></VisualState></VisualStateGroup></VisualStateManager.VisualStateGroups>
        <Ellipse x:Name='knob' Width='24' Height='24' Fill='White' Stroke='#7B4030' StrokeThickness='3' HorizontalAlignment='Left' Margin='1,0,1,0'><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#6DB85C'/></Trigger>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='knob' Property='Fill' Value='#FFE58A'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='knob' Property='Fill' Value='#FFCF4A'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='track' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Background' Value='White'/><Setter Property='Foreground' Value='#4A2A20'/><Setter Property='CaretBrush' Value='#4A2A20'/><Setter Property='FontSize' Value='17'/><Setter Property='Height' Value='46'/><Setter Property='VerticalContentAlignment' Value='Center'/><Setter Property='Padding' Value='11,0,11,2'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' CornerRadius='10' Background='{TemplateBinding Background}' BorderBrush='#7B4030' BorderThickness='2.6'>
        <Grid><TextBlock x:Name='hint' Text='{TemplateBinding Tag}' Foreground='#A58B78' Margin='{TemplateBinding Padding}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' TextTrimming='CharacterEllipsis' Visibility='Collapsed' IsHitTestVisible='False'/><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/></Grid></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='Text' Value=''><Setter TargetName='hint' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#D9932B'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Plain' TargetType='TextBox'>
    <Setter Property='Foreground' Value='#4A2A20'/><Setter Property='CaretBrush' Value='#4A2A20'/><Setter Property='TextAlignment' Value='Center'/><Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' Background='Transparent' CornerRadius='6'><Grid><TextBlock x:Name='hint' Text='{TemplateBinding Tag}' Opacity='.6' Margin='3,0,3,0' VerticalAlignment='Center' HorizontalAlignment='Center' Visibility='Collapsed' IsHitTestVisible='False'/><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/></Grid></Border>
      <ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='hint' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#90FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Nothing' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='14'/><Setter Property='MinWidth' Value='0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Nothing}' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Nothing}' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='5' Background='#E7B36B' BorderBrush='#7B4030' BorderThickness='2' Margin='2,3,1,3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bar' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'>
      <Border Height='13' CornerRadius='6' Background='{TemplateBinding Background}' BorderBrush='#7B4030' BorderThickness='2.6' Margin='-8,0,-8,0'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
      <Track x:Name='PART_Track' Height='28'>
        <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Bar}' Background='#FFCF4A' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Bar}' Background='#E6D8C8' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='26' Height='26' Fill='White' Stroke='#7B4030' StrokeThickness='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ToolTip'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'>
      <Border CornerRadius='8' Background='#FFF8EA' BorderBrush='#7B4030' BorderThickness='2.4' Padding='9,3,9,5'><ContentPresenter><ContentPresenter.Resources><Style TargetType='TextBlock'><Setter Property='TextWrapping' Value='Wrap'/><Setter Property='MaxWidth' Value='340'/></Style></ContentPresenter.Resources></ContentPresenter></Border></ControlTemplate></Setter.Value></Setter>
    <Setter Property='Foreground' Value='#4A2A20'/><Setter Property='FontSize' Value='14'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='HasDropShadow' Value='False'/>
  </Style>
</ResourceDictionary>");
    static Ui() { var tip = (Style)Look[typeof(ToolTip)]; tip.Setters.Add(new Setter(Control.FontFamilyProperty, Font)); }

    // ---- writing ----

    public static TextBlock Text(string s, double size, Brush colour = null)
    {
        return new TextBlock { Text = s, FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = colour ?? Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    }
    public static TextBlock Wrapped(string s, double size, Brush colour = null) { var t = Text(s, size, colour); t.TextWrapping = TextWrapping.Wrap; t.HorizontalAlignment = HorizontalAlignment.Left; return t; }

    // A number or a word with a white edge, for where there is no board behind it.
    public class Num : FrameworkElement
    {
        readonly double size; string text; Geometry shape; public Brush Fill = Ink;
        public Num(string text, double size) { this.size = size; Text = text; VerticalAlignment = VerticalAlignment.Center; HorizontalAlignment = HorizontalAlignment.Center; IsHitTestVisible = false; CacheMode = Once; }
        public string Text
        {
            get { return text; }
            set
            {
                if (text == value) return; text = value; var t = new FormattedText(value, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Bold, size, Fill);
                shape = t.BuildGeometry(new Point(3, 0)); shape.Freeze(); Width = t.WidthIncludingTrailingWhitespace + 6; Height = t.Height; InvalidateVisual();
            }
        }
        protected override void OnRender(DrawingContext dc) { dc.DrawGeometry(Brushes.White, Palette.Pen(Brushes.White, size * .26), shape); dc.DrawGeometry(Fill, null, shape); }
    }

    // the name under the feet, as on the screen
    public static Border Tag(string name, string dot = null, double most = 130)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        if (dot != null) row.Children.Add(new System.Windows.Shapes.Ellipse { Width = 10, Height = 10, Fill = Palette.Brush(dot), Margin = new Thickness(0, 1, 5, 0) });
        var t = Text(name, 15); t.MaxWidth = most; row.Children.Add(t);
        return new Border { Child = row, Background = Cream, BorderBrush = Line, BorderThickness = new Thickness(2.4), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 0, 8, 1.5), HorizontalAlignment = HorizontalAlignment.Center };
    }
    // a red number on the corner of something
    public static Border Badge() { return new Border { Child = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, Margin = new Thickness(5, 1, 5, 2) }, Background = Red, BorderBrush = Brushes.White, BorderThickness = new Thickness(2.5), CornerRadius = new CornerRadius(12.5), MinWidth = 25, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Visibility = Visibility.Collapsed }; }
    public static void Count(Border badge, int n) { ((TextBlock)badge.Child).Text = n > 9 ? "9+" : n.ToString(); badge.Visibility = See(n > 0); }

    // ---- motion ----

    // For what is slow to draw and never changes, as all with a white edge: drawn once, then only its picture is put down.
    // Half as large again as on the page of a small window, to do for a large one too. Frozen: changing the size of one that is in use, as when the window grows, brings WPF down (no exception, the app is gone)
    public static readonly BitmapCache Once = Kept();
    static BitmapCache Kept() { var c = new BitmapCache(1.5 * Program.Scale) { SnapsToDevicePixels = true }; c.Freeze(); return c; }
    public static bool Still = !SystemParameters.ClientAreaAnimation; // for who has switched movement off in Windows, and for pictures of the pages
    static readonly IEasingFunction Soft = new CubicEase(), Springy = new BackEase { Amplitude = .45 };
    public static void Glide(DependencyObject what, DependencyProperty p, double from, double to, int ms, bool springs = false, Action done = null)
    {
        what.SetValue(p, to); if (Still) { if (done != null) done(); return; }
        var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = springs ? Springy : Soft, FillBehavior = FillBehavior.Stop }; if (done != null) a.Completed += delegate { done(); };
        ((IAnimatable)what).BeginAnimation(p, a);
    }
    public static IEnumerable<DependencyObject> Inside(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); yield return c; foreach (var more in Inside(c)) yield return more; } }
    // from: the point it grows out of, 0 to 1
    public static void Pop(FrameworkElement what, Point from)
    {
        var size = new ScaleTransform(); what.RenderTransformOrigin = from; what.RenderTransform = size;
        Glide(size, ScaleTransform.ScaleXProperty, .9, 1, 230, true); Glide(size, ScaleTransform.ScaleYProperty, .9, 1, 230, true); Glide(what, UIElement.OpacityProperty, 0, 1, 110);
    }

    // ---- boards ----

    public static Border Panel(UIElement inside, double round = 10) { return new Border { Child = inside, Background = Brushes.White, BorderBrush = Line, BorderThickness = new Thickness(Thick), CornerRadius = new CornerRadius(round) }; }
    public static FrameworkElement Dotted() { return new System.Windows.Shapes.Line { X2 = 1, Stretch = Stretch.Fill, Stroke = Dots, StrokeThickness = 3, StrokeDashArray = new DoubleCollection { .1, 2 }, StrokeDashCap = PenLineCap.Round, StrokeStartLineCap = PenLineCap.Round }; }
    // what a cat says, with the point at the bottom
    public static Grid Bubble(UIElement inside)
    {
        var g = new Grid(); var b = Panel(inside, 14); b.Padding = new Thickness(15, 6, 15, 8); b.Margin = new Thickness(0, 0, 0, 16); g.Children.Add(b);
        g.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M2,0 L13,15 L24,0"), Fill = Brushes.White, Stroke = Line, StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom }); return g;
    }
    // a place for something that is not there yet
    public static Grid Empty(UIElement inside, double width, double height, string colour = "#C9A68F", Brush back = null)
    {
        var g = new Grid { Width = width, Height = height }; g.Children.Add(new System.Windows.Shapes.Rectangle { RadiusX = 10, RadiusY = 10, Stroke = Palette.Brush(colour), StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 2.6, 1.8 }, Fill = back ?? Brushes.Transparent }); g.Children.Add(inside); return g;
    }

    // ---- what can be pressed ----

    static Button Button(string style, object content, string name, Action act)
    {
        var b = new Button { Style = (Style)Look[style], Content = content }; AutomationProperties.SetName(b, name); b.Click += delegate { act(); }; return b;
    }
    // a thing in the scene
    public static Button Thing(object content, string name, Action act, string tip = null) { var b = Button("Thing", content, name, act); b.ToolTip = tip ?? name; return b; }
    public static Button Pic(string icon, double size, string name, Action act, bool edge = false) { return Thing(new Icon(icon, size, edge), name, act); }
    public static Button Go(string label, string name, Action act, double size = 21) { var t = Text(label, size); t.TextTrimming = TextTrimming.None; var b = Button("Go", t, name, act); b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Center; return b; }
    public static Button Go(string icon, string label, string name, Action act, double size = 19) { var b = Go(label, name, act, size); var t = (TextBlock)b.Content; b.Content = null; b.Content = Row(8, new Icon(icon, size * 1.6), t); return b; }
    public static void Say(Button go, string label) { ((TextBlock)go.Content).Text = label; }
    // one of several to choose from. framed: with a line around it also while it is not chosen
    public static Button Tile(object content, bool chosen, string name, Action act, bool framed = false)
    {
        var b = Button("Tile", content, name, act); b.ToolTip = name; if (chosen) { b.Background = Lit; AutomationProperties.SetItemStatus(b, "đang chọn"); }
        if (framed) { b.BorderBrush = chosen ? Line : Faint; if (!chosen) b.Background = Brushes.White; }
        return b;
    }
    // What cannot be taken back asks first. The question goes away when the mouse or the keyboard does.
    public static Button Twice(FrameworkElement calm, string sure, string name, Action act)
    {
        Button b = null; var red = new Grid(); red.Children.Add(new Border { VerticalAlignment = VerticalAlignment.Center, Child = Text(sure, 15, Brushes.White), Background = Red, BorderBrush = Line, BorderThickness = new Thickness(Thin), CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 3, 9, 5) });
        b = Thing(calm, name, () => { if (b.Content == red) act(); else { red.MinWidth = b.ActualWidth; red.MinHeight = b.ActualHeight; b.Content = red; /* never smaller, or the mouse would be outside */ AutomationProperties.SetName(b, sure + " " + name); } });
        Action back = () => { b.Content = calm; AutomationProperties.SetName(b, name); }; b.MouseLeave += delegate { back(); }; b.LostKeyboardFocus += delegate { back(); };
        b.KeyDown += (s, e) => { if (e.Key == Key.Escape && b.Content == red) { e.Handled = true; back(); } };
        return b;
    }
    public static TextBox Field(string hint, int most, string name) { var b = new TextBox { Tag = hint, MaxLength = most, FontWeight = FontWeights.SemiBold }; AutomationProperties.SetName(b, name); return b; }
    public static CheckBox Switch(string name, string tip, bool on, Action<bool> changed)
    {
        var c = new CheckBox { IsChecked = on, VerticalAlignment = VerticalAlignment.Center, ToolTip = tip }; AutomationProperties.SetName(c, name); AutomationProperties.SetHelpText(c, tip ?? ""); c.Checked += delegate { changed(true); }; c.Unchecked += delegate { changed(false); }; return c;
    }

    // ---- where things go ----

    public static Visibility See(bool v) { return v ? Visibility.Visible : Visibility.Collapsed; }
    public static StackPanel Row(double gap, params FrameworkElement[] all)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var e in all) { if (row.Children.Count > 0) e.Margin = new Thickness(e.Margin.Left + gap, e.Margin.Top, e.Margin.Right, e.Margin.Bottom); e.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(e); }
        return row;
    }
    // Puts something into the scene and keeps it there when its size changes. ax, ay: which point of it is at x, y, from 0 to 1
    public static T Put<T>(Canvas into, T e, double x, double y, double ax = 0, double ay = 0) where T : FrameworkElement
    {
        Action place = () => { Canvas.SetLeft(e, x - ax * e.ActualWidth); Canvas.SetTop(e, y - ay * e.ActualHeight); };
        if (ax != 0 || ay != 0) e.SizeChanged += delegate { place(); }; place(); into.Children.Add(e); return e;
    }
    // A cat with its feet at x, y.
    public static T Stand<T>(Canvas into, T cat, double zoom, double x, double y) where T : FrameworkElement
    {
        Canvas.SetLeft(cat, x - Art.W / 2 * zoom); Canvas.SetTop(cat, y - (Art.Floor - 22) * zoom); into.Children.Add(cat); return cat;
    }
    // Builds a part of the page anew. Who is there with the keyboard stays there.
    public static void Anew(Panel part, Action build)
    {
        var had = part.IsKeyboardFocusWithin ? Keyboard.FocusedElement as DependencyObject : null; string name = had == null ? null : AutomationProperties.GetName(had); part.Children.Clear(); build();
        if (had != null && !string.IsNullOrEmpty(name)) Again(part, name);
    }
    static bool Again(DependencyObject o, string name)
    {
        foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { var u = c as Control; if (u != null && AutomationProperties.GetName(u) == name && u.Focus() || Again(c, name)) return true; } return false;
    }
    static readonly string[] Faces = { "#CDEAF5", "#FFE58A", "#E3D6F5", "#D9EDC2", "#FFD9C9", "#FBE3BD" };
    public static string Face(int i) { return Faces[i % Faces.Length]; } // what is behind a head; yellow is me
    // a yellow ring around the one that is chosen
    public static Grid Ringed(FrameworkElement head, bool on) { var g = new Grid(); if (on) g.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Yellow, Margin = new Thickness(-4) }); g.Children.Add(head); return g; }
    // one cat in a cell to choose from, with a tick when it is the one
    public static Grid Sample(Coat coat, double zoom, bool ticked)
    {
        var p = Snug(new Portrait(zoom) { Coat = coat, On = true, Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center }, zoom); p.IsHitTestVisible = false; var g = new Grid(); g.Children.Add(p);
        if (ticked) g.Children.Add(new Icon("check", 34) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 8, 6) }); return g;
    }
    // without the empty space that is left around every cat for its tail and its jumps
    public static Portrait Snug(Portrait p, double zoom) { p.Margin = new Thickness(-44 * zoom, -4 * zoom, -44 * zoom, -14 * zoom); return p; }
}

// Turns the pages when there is more than fits: an arrow on either side, and the wheel.
class Pager
{
    public int Per, At; readonly Button back, next; readonly Action turned; int pages = 1;
    public Pager(Canvas on, int per, double left, double right, double y, double size, string what, Action turned)
    {
        Per = per; this.turned = turned;
        back = Ui.Thing(new Icon("next", size, true) { RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(-1, 1) }, "Xem " + what + " trước", () => Turn(-1)); next = Ui.Pic("next", size, "Xem thêm " + what, () => Turn(1), true);
        Panel.SetZIndex(back, 5); Panel.SetZIndex(next, 5); Ui.Put(on, back, left, y); Ui.Put(on, next, right, y);
    }
    public void Turn(int by) { int to = Math.Max(0, Math.Min(pages - 1, At + by)); if (to == At) return; At = to; turned(); }
    public void Wheel(params UIElement[] over) { foreach (var e in over) e.MouseWheel += (s, a) => { a.Handled = true; Turn(a.Delta > 0 ? -1 : 1); }; }
    public System.Collections.Generic.List<T> Cut<T>(System.Collections.Generic.IList<T> all)
    {
        pages = Math.Max(1, (all.Count + Per - 1) / Per); At = Math.Max(0, Math.Min(pages - 1, At)); back.Visibility = Ui.See(At > 0); next.Visibility = Ui.See(At < pages - 1);
        return System.Linq.Enumerable.ToList(System.Linq.Enumerable.Take(System.Linq.Enumerable.Skip(all, At * Per), Per));
    }
}
