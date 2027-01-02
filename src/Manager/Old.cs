using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

// What the pages that are not redrawn yet still need. Goes away with the last of them.
partial class Manager
{
    public static bool Slim; public static Action<bool> Fitted = delegate { };
    public static readonly Brush Ink = Palette.Brush("#5A3A30"), Quiet = Palette.Brush("#8A6E62"), Yellow = Palette.Brush("#FFD766"), Cream = Palette.Brush("#FFFBF3");
    public static readonly Brush Edge = Palette.Brush("#EADCC6"); static readonly Brush Side = Palette.Brush("#FBF0DC");
    public static readonly Brush Lit = Palette.Brush("#FFF3CC");

    public static readonly ResourceDictionary Look = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='Flat' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='BorderThickness' Value='1.5'/><Setter Property='BorderBrush' Value='#E0CDB2'/><Setter Property='Background' Value='White'/>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='12' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C98F4A'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='.7'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.35'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Go' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Background' Value='#FFD766'/><Setter Property='BorderBrush' Value='#5A3A30'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid x:Name='all' Background='Transparent'>
        <Border x:Name='ledge' CornerRadius='14' Margin='0,5,0,0' Background='#D9A233' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='2'/>
        <Border x:Name='face' CornerRadius='14' Margin='0,0,0,5' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='2' Padding='{TemplateBinding Padding}'>
          <Border.RenderTransform><TranslateTransform/></Border.RenderTransform>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='0,0,0,1'/></Border>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='face' Property='RenderTransform'><Setter.Value><TranslateTransform Y='-1'/></Setter.Value></Setter></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='face' Property='RenderTransform'><Setter.Value><TranslateTransform Y='4'/></Setter.Value></Setter></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='face' Property='BorderThickness' Value='3'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='face' Property='Background' Value='#F3EADB'/><Setter TargetName='ledge' Property='Background' Value='#D8CAB4'/><Setter TargetName='face' Property='BorderBrush' Value='#A5907F'/><Setter TargetName='ledge' Property='BorderBrush' Value='#A5907F'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bare' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Background' Value='Transparent'/><Setter Property='Padding' Value='9,5,9,5'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='11' Background='{TemplateBinding Background}' BorderThickness='1.5' BorderBrush='Transparent' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#FFF3CC'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#FFE9A8'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.4'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Menu' TargetType='RadioButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <Border x:Name='b' CornerRadius='15' Background='Transparent' BorderThickness='2' BorderBrush='Transparent' Margin='0,2,0,2'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#F6E3BF'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C98F4A'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#FFD766'/><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Tab' TargetType='RadioButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Foreground' Value='#5A3A30'/><Setter Property='FontSize' Value='14'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Margin' Value='0,0,4,0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <Border x:Name='b' CornerRadius='11' Background='Transparent' BorderThickness='1.5' BorderBrush='Transparent' Padding='12,3,12,5'><ContentPresenter/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#F6E3BF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#5A3A30'/><Setter Property='Foreground' Value='White'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C98F4A'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <StackPanel Orientation='Horizontal' Background='Transparent'>
        <Border x:Name='track' Width='46' Height='26' CornerRadius='13' Background='#D9CDBD' BorderThickness='2' BorderBrush='Transparent' VerticalAlignment='Center'>
          <Border x:Name='knob' Width='18' Height='18' CornerRadius='9' Background='White' HorizontalAlignment='Left' Margin='2,0,2,0'/></Border>
        <ContentPresenter Margin='8,0,0,0' VerticalAlignment='Center'/></StackPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#6BBF7B'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='track' Property='BorderBrush' Value='#5A3A30'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Tick' TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border Background='Transparent' Padding='4'><Border x:Name='b' Width='26' Height='26' CornerRadius='8' Background='White' BorderThickness='2' BorderBrush='#D9C4A6'>
        <Path x:Name='v' Data='M5,11.5 L9.5,16 L17,6.5' Stroke='White' StrokeThickness='3' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Hidden'/></Border></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C98F4A'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#6BBF7B'/><Setter TargetName='b' Property='BorderBrush' Value='#6BBF7B'/><Setter TargetName='v' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='TextBox'>
    <Setter Property='Background' Value='White'/><Setter Property='BorderBrush' Value='#E0CDB2'/><Setter Property='Foreground' Value='#5A3A30'/><Setter Property='CaretBrush' Value='#5A3A30'/><Setter Property='FontSize' Value='14'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
      <Border x:Name='b' CornerRadius='9' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1.5' Padding='7,5'><ScrollViewer x:Name='PART_ContentHost'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#C98F4A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Nothing' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='11'/><Setter Property='MinWidth' Value='0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Nothing}' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Nothing}' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='4' Background='#E0CDB2' Margin='2,3,2,3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bar' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'>
      <Border Height='8' CornerRadius='4' Background='{TemplateBinding Background}'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
      <Track x:Name='PART_Track' Height='26'>
        <Track.DecreaseRepeatButton><RepeatButton Style='{StaticResource Bar}' Background='#FFD766' Command='Slider.DecreaseLarge'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Style='{StaticResource Bar}' Background='#EADCC6' Command='Slider.IncreaseLarge'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='22' Height='22' Fill='White' Stroke='#C98F4A' StrokeThickness='2.5'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>");

    // ---- small parts, also used by the pages ----

    public static TextBlock Text(string s, double size, bool bold)
    {
        return new TextBlock { Text = s, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }
    public static TextBlock Hint(string s)
    {
        return new TextBlock { Text = s, FontSize = 13, Foreground = Quiet, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Left, LineHeight = 19 };
    }
    public static Button Press(object content, Brush back, string name, Action act)
    {
        var b = new Button { Style = (Style)Look["Flat"], Content = content, Background = back };
        AutomationProperties.SetName(b, name);
        b.Click += delegate { act(); };
        return b;
    }
    // a white box around things that belong together
    public static Border Group(UIElement inside, double below = 14)
    {
        return new Border { Background = Brushes.White, BorderBrush = Edge, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, below), Child = inside };
    }
    // hint: a few words that are always there, may be empty. detail: the whole story, under the mouse.
    public static UIElement Switch(string title, string hint, string detail, bool on, Action<bool> changed)
    {
        var row = new DockPanel { Background = Brushes.Transparent, ToolTip = Tip(detail) };
        var box = new CheckBox { IsChecked = on, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 0, 0) };
        AutomationProperties.SetName(box, title);
        AutomationProperties.SetHelpText(box, detail);
        box.Checked += delegate { changed(true); };
        box.Unchecked += delegate { changed(false); };
        DockPanel.SetDock(box, Dock.Right);
        row.Children.Add(box);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var head = Text(title, 15, true); head.HorizontalAlignment = HorizontalAlignment.Left;
        words.Children.Add(head);
        if (hint != "") words.Children.Add(Hint(hint));
        row.Children.Add(words);
        return row;
    }
    static TextBlock Tip(string s) { return new TextBlock { Text = s, MaxWidth = 340, TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(3) }; }

    // the button that matters most on a page
    public static Button Big(string label, string name, Action act)
    {
        var b = new Button { Style = (Style)Look["Go"], Content = Text(label, 14.5, true), Padding = new Thickness(18, 6, 18, 7) };
        AutomationProperties.SetName(b, name); b.Click += delegate { act(); };
        return b;
    }
    // a drawing, and next to it what it does. Without a frame.
    public static Button Bare(string icon, string label, string name, Action act, Brush fill = null)
    {
        var inside = new StackPanel { Orientation = Orientation.Horizontal }; inside.Children.Add(new OldIcon(icon, 21, fill));
        if (label != "") { var t = Text(label, 14, true); t.Margin = new Thickness(6, 0, 0, 1); inside.Children.Add(t); }
        var b = new Button { Style = (Style)Look["Bare"], Content = inside };
        AutomationProperties.SetName(b, name); b.Click += delegate { act(); };
        if (label == "") b.ToolTip = name;
        return b;
    }
    // the same in a frame, small
    public static Button Small(string icon, string name, Action act)
    {
        var b = Press(new OldIcon(icon, 21), Brushes.White, name, act); b.ToolTip = name; b.Padding = new Thickness(7, 5, 7, 5); b.Margin = new Thickness(5, 0, 0, 0);
        return b;
    }
    // one of them is always chosen
    public static WrapPanel Tabs(string group, string[] names, int first, Action<int> chosen)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 11) };
        for (int i = 0; i < names.Length; i++)
        {
            int k = i; var b = new RadioButton { Style = (Style)Look["Tab"], Content = names[i], GroupName = group, IsChecked = i == first };
            AutomationProperties.SetName(b, names[i]); b.Checked += delegate { chosen(k); }; row.Children.Add(b);
        }
        return row;
    }
    public static TextBlock Label(string s) { var t = Text(s, 13.5, true); t.Foreground = Quiet; t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(3, 2, 0, 7); return t; }
    public static TextBlock Heading(string s) { var t = Text(s, 15, true); t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(0, 0, 0, 7); return t; }
    static TextBlock Badge() { return new TextBlock { FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, Margin = new Thickness(4, 0, 4, 1) }; }
    static Border Red(TextBlock number, double right) { return new Border { Child = number, Background = Palette.Brush("#E4574E"), CornerRadius = new CornerRadius(9), MinWidth = 18, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, right, 0), IsHitTestVisible = false, Visibility = Visibility.Collapsed }; }
    static void Count(TextBlock badge, int n) { badge.Text = n > 9 ? "9+" : n.ToString(); ((UIElement)badge.Parent).Visibility = See(n > 0); }
    public static Visibility See(bool v) { return v ? Visibility.Visible : Visibility.Collapsed; }

    // words in grey for as long as the box is empty
    public static void Ghost(TextBox b, string words)
    {
        var ghost = new VisualBrush(new TextBlock { Text = words, FontSize = 14, Foreground = Quiet, Background = Brushes.White, Padding = new Thickness(9, 6, 0, 6) }) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left };
        Action show = () => b.Background = b.Text == "" ? (Brush)ghost : Brushes.White;
        b.TextChanged += delegate { show(); }; show();
    }
    // Things of one size side by side, as many as there is room for, and never fewer than least.
    public static UniformGrid Tiles(double wide, int least)
    {
        var g = new UniformGrid { Columns = least, Margin = new Thickness(-4, 0, -4, 0), VerticalAlignment = VerticalAlignment.Top };
        g.SizeChanged += (s, e) => { if (e.WidthChanged) g.Columns = Math.Max(least, (int)(g.ActualWidth / wide)); };
        return g;
    }
    public static ScrollViewer Scroll(UIElement inside) { return new ScrollViewer { Content = inside, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; }
    // Two columns that scroll by themselves. In a narrow window one below the other.
    public static UIElement Columns(FrameworkElement left, FrameworkElement right, double wide)
    {
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var a = Scroll(null); var b = Scroll(null); var both = new StackPanel(); Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b);
        Action<bool> fit = slim =>
        {
            a.Content = b.Content = null; both.Children.Clear();
            left.Margin = new Thickness(0, 0, slim ? 0 : 6, 14); right.Margin = new Thickness(slim ? 0 : 8, 0, slim ? 0 : 4, 14); right.Width = slim ? double.NaN : wide;
            if (slim) { both.Children.Add(left); both.Children.Add(right); a.Content = both; } else { a.Content = left; b.Content = right; }
        };
        Fitted += fit; fit(Slim);
        return g;
    }
    public static Border Bubble(UIElement inside, double width)
    {
        var b = new Border { Child = inside, Width = width, Background = Brushes.White, BorderBrush = Ink, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(17), Padding = new Thickness(8) };
        TextBlock.SetFontFamily(b, new FontFamily("Segoe UI")); b.Resources.MergedDictionaries.Add(Look); // it is a window of its own
        return b;
    }
}
