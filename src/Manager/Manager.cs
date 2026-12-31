using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

enum Tab { Feed, Friends, Fish, Closet, Home, Settings, Hours, House } // the last two have no button of their own

// One page of the window.
class View { public UIElement Body; public string Title = ""; public Tab Back; public Action<double> Tick = delegate { }; public Action Sync = delegate { }; public Action Shown = delegate { }; } // Back: itself when there is nothing to go back to

// The one window of the app: a menu on the left, or below when it is narrow, and one page per subject.
class Manager : Window
{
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

    public volatile bool Showing = true;
    public static bool Slim; // a narrow window: one column, the menu below
    public static Action<bool> Fitted = delegate { }; // for the pages, when that changes

    readonly Dictionary<Tab, View> views = new Dictionary<Tab, View>();
    readonly Dictionary<Tab, RadioButton> menu = new Dictionary<Tab, RadioButton>();
    readonly Dictionary<Tab, TextBlock> badges = new Dictionary<Tab, TextBlock>();
    readonly Border stage = new Border(), side = new Border { Background = Side };
    readonly UniformGrid row = new UniformGrid { VerticalAlignment = VerticalAlignment.Top };
    readonly DockPanel all = new DockPanel(), rail = new DockPanel { LastChildFill = true }; Welcome welcome; // welcome: there only while it is needed
    readonly TextBlock title = Text("", 21, true), dried = Text("", 14, true), online = Text("", 14, true), news = Badge();
    readonly System.Windows.Shapes.Ellipse light = new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, Margin = new Thickness(0, 1, 7, 0) };
    readonly ContentControl myHead = new ContentControl { Focusable = false }; string myLook;
    readonly Button back, bag, mode, bell, update; readonly FrameworkElement logo;
    readonly Popup letters = new Popup { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Bottom };
    readonly Closet closet; readonly HomePage home, house; readonly FeedPage feed;
    Tab now = (Tab)(-1);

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
        var inside = new StackPanel { Orientation = Orientation.Horizontal }; inside.Children.Add(new Icon(icon, 21, fill));
        if (label != "") { var t = Text(label, 14, true); t.Margin = new Thickness(6, 0, 0, 1); inside.Children.Add(t); }
        var b = new Button { Style = (Style)Look["Bare"], Content = inside };
        AutomationProperties.SetName(b, name); b.Click += delegate { act(); };
        if (label == "") b.ToolTip = name;
        return b;
    }
    // the same in a frame, small
    public static Button Small(string icon, string name, Action act)
    {
        var b = Press(new Icon(icon, 21), Brushes.White, name, act); b.ToolTip = name; b.Padding = new Thickness(7, 5, 7, 5); b.Margin = new Thickness(5, 0, 0, 0);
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

    // ---- the window ----

    public Manager()
    {
        Title = "Mèo cưng"; FontFamily = new FontFamily("Segoe UI"); Background = Cream;
        Resources.MergedDictionaries.Add(Look);
        Width = 1040; Height = Math.Min(732, SystemParameters.WorkArea.Height - 20); MinWidth = 384; MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // the menu
        logo = new Image { Source = Sign(), Width = 72, Height = 54, Margin = new Thickness(0, 6, 0, 8) };
        Item(Tab.Feed, "Bảng tin", new Icon("feed", 27)); Item(Tab.Friends, "Bạn bè", new Icon("friends", 27)); Item(Tab.Fish, "Câu cá", new Icon("fish", 27)); Item(Tab.Closet, "Tủ đồ", new Icon("closet", 27)); Item(Tab.Home, "Nhà mình", myHead);
        foreach (var t in new[] { Tab.Feed, Tab.Friends, Tab.Fish, Tab.Closet, Tab.Home }) row.Children.Add((UIElement)menu[t].Parent);
        Item(Tab.Settings, "Cài đặt", new Icon("gear", 27));
        var gear = (FrameworkElement)menu[Tab.Settings].Parent;
        DockPanel.SetDock(logo, Dock.Top); DockPanel.SetDock(gear, Dock.Bottom);
        rail.Children.Add(logo); rail.Children.Add(gear); rail.Children.Add(row); side.Child = rail;

        // the line above every page
        title.HorizontalAlignment = HorizontalAlignment.Left; title.TextTrimming = TextTrimming.CharacterEllipsis;
        var way = new StackPanel { Orientation = Orientation.Horizontal }; way.Children.Add(Text("‹ ", 19, true)); way.Children.Add(Text("", 17, true));
        back = new Button { Style = (Style)Look["Bare"], Content = way, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-9, 0, 0, 0) }; back.Click += delegate { Open(views[now].Back); };
        var fish = new StackPanel { Orientation = Orientation.Horizontal }; fish.Children.Add(new Tools.Picture(Kind.Fish, 30, 20)); dried.Margin = new Thickness(6, 0, 0, 1); fish.Children.Add(dried);
        bag = Pill(fish, "Cá khô của bạn", () => Open(Tab.Fish)); bag.ToolTip = "Cá khô của bạn";
        var state = new StackPanel { Orientation = Orientation.Horizontal }; state.Children.Add(light); online.Margin = new Thickness(0, 0, 0, 1); state.Children.Add(online);
        mode = Pill(state, "Bật tắt Online", () => SetMode(!Guests.Online)); mode.IsEnabled = Cloud.Ready;
        mode.ToolTip = Tip(Cloud.Ready ? "Online: có thêm mèo của bạn bè. Bạn bè thấy mèo, tên và trạng thái của bạn: online, đi vắng, đang họp, đi ăn, đi về. Không gửi câu chat, tên app hay lời nhắc riêng. Người giữ server xem được lời nhắn, và ảnh cho tới khi ảnh tới máy người nhận.\n\nOffline: chỉ có mèo của bạn, không dùng mạng." : "Chưa nối server");
        update = Pill(Text("Cập nhật", 14, true), "Cập nhật app", Renew); update.Background = Yellow; update.ToolTip = Tip("Tải bản mới nhất từ GitHub, tự thay và mở lại. Mèo, bạn bè và cài đặt giữ nguyên.");
        bell = Pill(new Icon("bell", 20), "Thông báo", Ring); bell.Width = 36; bell.Padding = new Thickness(0); bell.ToolTip = "Thông báo";
        var bells = new Grid(); bells.Children.Add(bell); var red = Red(news, -5); red.Margin = new Thickness(0, -5, -5, 0); bells.Children.Add(red); letters.PlacementTarget = bell;
        var top = new DockPanel { Height = 54, Margin = new Thickness(18, 0, 18, 0) };
        foreach (var e in new FrameworkElement[] { bells, mode, bag, update }) { if (e != bells) e.Margin = new Thickness(0, 0, 8, 0); e.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(e, Dock.Right); top.Children.Add(e); }
        var names = new Grid(); names.Children.Add(title); names.Children.Add(back); top.Children.Add(names);

        closet = new Closet(); home = new HomePage(null); house = new HomePage("");
        feed = new FeedPage(); views[Tab.Feed] = feed.View;
        views[Tab.Friends] = new FriendsPage().View;
        views[Tab.Fish] = new View { Title = "Câu cá", Body = Scroll(FishPage.Make()) };
        views[Tab.Closet] = closet.View; views[Tab.Home] = home.View; views[Tab.House] = house.View;
        views[Tab.Settings] = new SettingsPage().View;
        views[Tab.Hours] = new View { Title = "Giờ giấc", Body = Scroll(Planner.Make()), Back = Tab.Settings };
        foreach (var v in views.Where(v => v.Key != Tab.House && v.Key != Tab.Hours)) v.Value.Back = v.Key;

        var main = new DockPanel(); DockPanel.SetDock(top, Dock.Top); main.Children.Add(top); main.Children.Add(stage);
        all.Children.Add(side); all.Children.Add(main);
        var both = new Grid(); both.Children.Add(all); Content = both;
        SizeChanged += (s, e) => { if (e.WidthChanged) Fit(ActualWidth); }; Fit(Width);

        Closing += (s, e) => { e.Cancel = true; Hide(); };
        Open(Guests.Online ? Tab.Feed : Tab.Home);
        Sync();
        News.Changed += Sync; Feed.Changed += Sync; Guests.Changed += Sync; Fishing.Changed += Sync;
        Account.Changed += Greet; Greet();
    }

    static BitmapSource Sign()
    {
        var v = new DrawingVisual(); using (var dc = v.RenderOpen()) { dc.PushTransform(new ScaleTransform(.4, .4)); dc.PushTransform(new TranslateTransform(12, 16)); Welcome.Logo.Draw(dc); dc.Pop(); dc.Pop(); }
        var b = new RenderTargetBitmap(188, 141, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b;
    }

    static Button Pill(object content, string name, Action act)
    {
        var b = Press(content, Brushes.White, name, act); b.Height = 36; b.Padding = new Thickness(12, 0, 12, 0); b.BorderBrush = Edge;
        return b;
    }

    void Item(Tab tab, string name, FrameworkElement picture)
    {
        var inside = new StackPanel(); picture.HorizontalAlignment = HorizontalAlignment.Center; inside.Children.Add(picture);
        var words = Text(name, 12, true); words.Margin = new Thickness(0, 2, 0, 0); inside.Children.Add(words);
        var b = new RadioButton { Style = (Style)Look["Menu"], Content = inside, GroupName = "menu", Height = 66 };
        AutomationProperties.SetName(b, name);
        b.Click += delegate { Open(tab); };
        var number = badges[tab] = Badge(); var both = new Grid(); both.Children.Add(b); both.Children.Add(Red(number, 6));
        menu[tab] = b;
    }

    // Wide or narrow. Also called by the test, which has no window on the screen.
    public void Fit(double width)
    {
        bool slim = width < 760; bool first = side.Width.Equals(double.NaN) && side.Height.Equals(double.NaN);
        if (slim == Slim && !first) return;
        Slim = slim;
        DockPanel.SetDock(side, slim ? Dock.Bottom : Dock.Left);
        side.Width = slim ? double.NaN : 94; side.Height = slim ? 68 : double.NaN; side.Padding = slim ? new Thickness(6, 0, 6, 0) : new Thickness(9, 4, 9, 8);
        row.Rows = slim ? 1 : 0; row.Columns = slim ? 0 : 1;
        logo.Visibility = ((UIElement)menu[Tab.Settings].Parent).Visibility = See(!slim);
        stage.Margin = new Thickness(slim ? 12 : 18, 0, slim ? 6 : 12, 0); title.FontSize = slim ? 18 : 21;
        Fitted(slim); Sync();
    }

    // The way in fills the window. Who plays alone does not see it again until they ask for it.
    void Greet()
    {
        bool wanted = Account.Ready && !Account.SignedIn && !Guests.Alone;
        if (wanted && welcome == null)
        {
            welcome = new Welcome { SignIn = Account.SignIn, Cancel = Account.CancelSignIn, Offline = () => { Guests.Alone = true; SetMode(false); Guests.Save(); Greet(); }, Update = Renew };
            ((Grid)Content).Children.Add(welcome); all.Visibility = Visibility.Collapsed; MinWidth = 700; // the picture needs the room
        }
        else if (!wanted && welcome != null)
        {
            ((Grid)Content).Children.Remove(welcome); welcome = null; all.Visibility = Visibility.Visible; MinWidth = 384;
            if (Account.SignedIn) SetMode(Cloud.Ready);
        }
        if (welcome != null) { welcome.Problem = Account.Problem; welcome.Waiting = Account.Busy; welcome.Fresh = Updater.Ready; }
        Sync();
    }
    public void AskWho() { Guests.Alone = false; Guests.Save(); Greet(); if (welcome != null) welcome.Problem = null; } // what went wrong last time is over

    public static void Renew() { if (Updater.Ready) Updater.Install(() => Application.Current.Dispatcher.BeginInvoke(new Action(Program.Quit))); else Updater.Check(); }

    void SetMode(bool on)
    {
        if (on && !Account.Open) { AskWho(); return; }
        if (on != Guests.Online) Guests.Switch(on);
        if (on) Open(Tab.Feed); else if (now == Tab.Feed || now == Tab.Friends || now == Tab.House) Open(Tab.Home);
        Sync();
    }

    public void Open(Tab tab)
    {
        if (!Guests.Online && (tab == Tab.Feed || tab == Tab.Friends || tab == Tab.House)) tab = Tab.Home; // nobody is there
        var v = views[tab]; bool other = tab != now; now = tab;
        foreach (var b in menu) b.Value.IsChecked = b.Key == v.Back;
        if (other) { stage.Child = v.Body; v.Shown(); }
        Sync();
    }
    // The page where a cat gets its looks, its clothes and its name.
    public void Edit(Coat coat, bool clothes = false) { closet.Choose(coat, clothes); Open(Tab.Closet); }
    public void ShowPost(string id) { feed.Show(id); }
    public void Visit(string friend) { house.Visit(friend); Open(Tab.House); }

    // ---- the bell ----

    void Ring()
    {
        var c = Guests.Cloud; var list = new StackPanel();
        if (Guests.Online) foreach (var f in c.Asking())
        {
            string id = f.Id; int n;
            list.Children.Add(Letter(new Head(Coat.Load(f.Cat, out n), 36), f.Name, "muốn kết bạn", FriendsPage.Button("Đồng ý", Yellow, () => { letters.IsOpen = false; c.Accept(id); }, "Đồng ý " + f.Name), null));
        }
        if (Guests.Online) foreach (var i in c.Invitations()) list.Children.Add(Letter(new GuildCard.Banner(i, .6), "Hội " + i.Name, "mời bạn vào", FriendsPage.Button("Xem", Yellow, () => { letters.IsOpen = false; Open(Tab.Friends); }), null));
        foreach (var one in News.All.Take(20)) { var item = one; list.Children.Add(Letter(new Head(Guests.CoatOf(one.From), 36), one.Name, one.Text, null, one.Open == null ? (Action)null : () => { letters.IsOpen = false; item.Open(); }, Feed.Ago(one.At, c.Now))); }
        if (list.Children.Count == 0) { var none = Hint("Chưa có gì mới"); none.Margin = new Thickness(12, 10, 12, 12); list.Children.Add(none); }
        var scroll = Scroll(list); scroll.MaxHeight = 380;
        letters.Child = Bubble(scroll, 336); letters.HorizontalOffset = -300; letters.VerticalOffset = 6; letters.IsOpen = true;
        News.Fresh = 0; Sync();
    }
    public static Border Bubble(UIElement inside, double width)
    {
        var b = new Border { Child = inside, Width = width, Background = Brushes.White, BorderBrush = Ink, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(17), Padding = new Thickness(8) };
        TextBlock.SetFontFamily(b, new FontFamily("Segoe UI")); b.Resources.MergedDictionaries.Add(Look); // it is a window of its own
        return b;
    }
    static UIElement Letter(FrameworkElement who, string name, string text, Button act, Action open, string when = null)
    {
        var row = new DockPanel(); who.Margin = new Thickness(0, 0, 10, 0); row.Children.Add(who);
        if (act != null) { DockPanel.SetDock(act, Dock.Right); row.Children.Add(act); }
        var words = new TextBlock { FontSize = 13.5, Foreground = Ink, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 58, VerticalAlignment = VerticalAlignment.Center };
        words.Inlines.Add(new System.Windows.Documents.Run(name + " ") { FontWeight = FontWeights.SemiBold }); words.Inlines.Add(text);
        if (when != null) words.Inlines.Add(new System.Windows.Documents.Run("  " + when) { Foreground = Quiet, FontSize = 12 });
        row.Children.Add(words);
        if (open == null) return new Border { Child = row, Padding = new Thickness(9.5, 6.5, 9.5, 6.5) };
        var b = new Button { Style = (Style)Look["Bare"], Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch }; AutomationProperties.SetName(b, name + " " + text); b.Click += delegate { open(); };
        return b;
    }

    // ---- keeping up with the app ----

    public void Sync()
    {
        if (views.Count == 0 || now < 0) return; // not finished yet
        bool on = Guests.Online;
        light.Fill = Palette.Brush(!on ? "#C9BBA8" : Guests.Cloud.Connected ? "#3FAE5A" : "#E8B84A"); online.Text = on ? "Online" : "Offline";
        dried.Text = Fishing.Game.Dried.ToString(); update.Visibility = See(Updater.Ready); ((TextBlock)update.Content).Text = Updater.State == "Có bản mới" ? "Cập nhật" : Updater.State; bag.Visibility = See(Account.Open && !(Slim && Updater.Ready));
        foreach (var t in new[] { Tab.Feed, Tab.Friends }) ((UIElement)menu[t].Parent).Visibility = See(on);
        int waiting = on ? Guests.Cloud.Asking().Count + Guests.Cloud.Invitations().Count : 0;
        if (now == Tab.Feed && IsActive) Feed.Fresh = 0;
        Count(badges[Tab.Feed], on ? Feed.Fresh : 0); Count(badges[Tab.Friends], waiting); Count(news, News.Fresh + waiting);
        var v = views[now]; bool sub = v.Back != now; title.Text = v.Title; title.Visibility = See(!sub); back.Visibility = See(sub);
        if (sub) { ((TextBlock)((Panel)back.Content).Children[1]).Text = views[v.Back].Title; AutomationProperties.SetName(back, "Về " + views[v.Back].Title); }
        if (myLook != Guests.MyCoat.Look) { myLook = Guests.MyCoat.Look; myHead.Content = new Head(Guests.MyCoat, 29, "#FFF3D6"); }
        if (welcome != null) welcome.Fresh = Updater.Ready;
        v.Sync();
    }

    public void Tick(double dt)
    {
        Showing = IsVisible && WindowState != WindowState.Minimized;
        if (!Showing || !IsActive) return; // the portraits hold still while you work elsewhere
        if (welcome != null) { welcome.Tick(dt); return; }
        views[now].Tick(dt);
    }
}
