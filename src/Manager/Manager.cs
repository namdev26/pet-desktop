using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

// The one window of the app: a menu on the left, one page per subject, and what is always needed at the bottom.
class Manager : Window
{
    class Picture : FrameworkElement
    {
        public Kind Kind;
        public Picture() { Width = 150; Height = 100; }
        protected override void OnRender(DrawingContext dc)
        {
            double z = Kind == Kind.Box ? 1.05 : Kind == Kind.Fish ? 1.9 : 1.6;
            dc.PushTransform(new MatrixTransform(z, 0, 0, z, 75 + (Kind == Kind.Ball ? 14 : 0), 84));
            Toys.Draw(dc, new Thing(Kind) { VX = 1, Angle = 20 });
            dc.Pop();
        }
    }

    class Card { public Button Cat, Less, More; public Border Frame; public Portrait Portrait; public TextBlock Count, State; public double Waited; }

    public static readonly Brush Ink = Palette.Brush("#5A3A30"), Quiet = Palette.Brush("#8A6E62"), Yellow = Palette.Brush("#FFD766"), Cream = Palette.Brush("#FFFBF3");
    static readonly Brush Edge = Palette.Brush("#EADCC6"), Side = Palette.Brush("#FBF0DC");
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
  <Style x:Key='Menu' TargetType='RadioButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Margin' Value='0,0,0,6'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <Border x:Name='b' CornerRadius='12' Background='Transparent' BorderThickness='1.5' BorderBrush='Transparent' Padding='12,10'><ContentPresenter/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#F6E3BF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#FFD766'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/></Trigger>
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
    <Setter Property='Width' Value='12'/>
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
    readonly List<Card> cards = new List<Card>();
    readonly List<RadioButton> menu = new List<RadioButton>();
    readonly List<UIElement> pages = new List<UIElement>();
    readonly Dictionary<Kind, TextBlock> toyStates = new Dictionary<Kind, TextBlock>();
    readonly Border stage = new Border();
    Button hide, update, offline, online;
    TextBlock herdTitle;
    TextBlock status;
    int turn;
    readonly DockPanel all = new DockPanel(); Welcome welcome; // welcome: there only while it is needed

    // ---- small parts, also used by the planner ----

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

    public static StackPanel Page(string title)
    {
        var p = new StackPanel { Margin = new Thickness(26, 22, 26, 12) };
        var head = Text(title, 23, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.Margin = new Thickness(0, 0, 0, 16);
        p.Children.Add(head);
        return p;
    }

    // ---- the window ----

    public Manager()
    {
        Title = "Mèo cưng"; FontFamily = new FontFamily("Segoe UI"); Background = Cream;
        Resources.MergedDictionaries.Add(Look);
        Width = 880; Height = Math.Min(672, SystemParameters.WorkArea.Height - 20); MinWidth = 700; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var side = new StackPanel { Width = 172, Margin = new Thickness(12, 18, 12, 12) };
        // two modes, one always lit
        var modes = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        modes.ColumnDefinitions.Add(new ColumnDefinition()); modes.ColumnDefinitions.Add(new ColumnDefinition());
        offline = Press(Text("Offline", 14, true), Brushes.White, "Chế độ Offline", () => SetMode(false));
        offline.ToolTip = Tip("Chỉ có mèo của bạn. Không dùng mạng.");
        online = Press(Text("Online", 14, true), Brushes.White, "Chế độ Online", () => SetMode(true));
        online.ToolTip = Tip(Cloud.Ready ? "Có thêm mèo của bạn bè. Bạn bè thấy mèo, tên và trạng thái của bạn: online, đi vắng, đang họp, đi ăn, đi về. Không gửi câu chat, tên app hay lời nhắc riêng. Người giữ server xem được lời nhắn, và ảnh cho tới khi ảnh tới máy người nhận." : "Chưa nối server");
        online.IsEnabled = Cloud.Ready;
        foreach (var b in new[] { offline, online }) { b.Padding = new Thickness(0, 9, 0, 9); modes.Children.Add(b); }
        offline.Margin = new Thickness(0, 0, 3, 0); online.Margin = new Thickness(3, 0, 0, 0); Grid.SetColumn(online, 1);
        side.Children.Add(modes);
        Add(side, "Bầy mèo", "M12,13.5 C15,13.5 18.4,16.4 17.4,19.2 C16.4,21.8 13.8,20.4 12,20.4 C10.2,20.4 7.6,21.8 6.6,19.2 C5.6,16.4 9,13.5 12,13.5Z M5.4,9.4 a1.9,2.5 -20 1 0 .1,0Z M9.6,5.4 a2,2.7 0 1 0 .1,0Z M14.4,5.4 a2,2.7 0 1 0 .1,0Z M18.6,9.4 a1.9,2.5 20 1 0 .1,0Z", CatsPage());
        Add(side, "Đồ chơi", "M12,4 a8,8 0 1 0 .1,0Z M5.5,9 C9,7.6 15,7.6 18.6,9.4 L18.9,10.6 C15,8.9 9,8.9 5,10.4Z M4.3,13 C9,11 15,11 19.8,13.2 L19.6,14.6 C15,12.4 9,12.4 4.5,14.4Z", ToysPage());
        Add(side, "Bạn bè", "M12,20.5 C5,15.5 2.5,12 2.5,8.7 C2.5,5.9 4.6,4 7,4 C9,4 10.9,5.1 12,7 C13.1,5.1 15,4 17,4 C19.4,4 21.5,5.9 21.5,8.7 C21.5,12 19,15.5 12,20.5Z", FriendsPage.Make());
        side.Children.Remove(menu[2]); side.Children.Insert(1, menu[2]); // friends come first, when they are there at all
        Add(side, "Trò chuyện", "M5,5 L19,5 C20.6,5 21.5,6 21.5,7.4 L21.5,14.6 C21.5,16 20.6,17 19,17 L11.5,17 L7,21 L7,17 L5,17 C3.4,17 2.5,16 2.5,14.6 L2.5,7.4 C2.5,6 3.4,5 5,5Z", ChatPage());
        Add(side, "Giờ giấc", "M12,3.5 a8.5,8.5 0 1 0 .1,0Z M11.2,7.5 L12.8,7.5 L12.8,11.7 L15.8,13.5 L15,14.9 L11.2,12.6Z", Planner.Make());

        Add(side, "Câu cá", "M3,12 C7,5.5 14,5.5 17,10 L21.5,6.5 L20.5,12 L21.5,17.5 L17,14 C14,18.5 7,18.5 3,12Z M8,10 a1.3,1.3 0 1 0 .1,0Z", FishPage.Make());
        side.Children.Remove(menu[5]); side.Children.Insert(side.Children.IndexOf(menu[1]) + 1, menu[5]);

        Add(side, "Tủ đồ", "M8,3.5 C9.2,6 14.8,6 16,3.5 L22,7 L19.6,12 L17.5,11 L17.5,20.5 L6.5,20.5 L6.5,11 L4.4,12 L2,7Z", ClosetPage.Make());
        side.Children.Remove(menu[6]); side.Children.Insert(side.Children.IndexOf(menu[5]) + 1, menu[6]);

        var foot = new DockPanel { Margin = new Thickness(20, 11, 20, 11), LastChildFill = false };
        status = Text("", 13.5, false); status.Foreground = Quiet;
        foot.Children.Add(status);
        var quit = Press(Text("Tắt hẳn", 13.5, true), Brushes.White, "Tắt hẳn app", Program.Quit);
        hide = Press(Text("", 13.5, true), Brushes.White, "Giấu hoặc hiện mèo", Program.ToggleHidden);
        update = Press(Text("", 13.5, true), Brushes.White, "Cập nhật app", Renew);
        update.ToolTip = Tip("Tải bản mới nhất từ GitHub, tự thay và mở lại. Mèo, bạn bè và cài đặt giữ nguyên.");
        foreach (var b in new[] { quit, hide, update }) { b.Padding = new Thickness(16, 7, 16, 7); b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); foot.Children.Add(b); }

        var bottom = new Border { Child = foot, Background = Brushes.White, BorderBrush = Edge, BorderThickness = new Thickness(0, 1.5, 0, 0) };
        var left = new Border { Child = side, Background = Side };
        DockPanel.SetDock(bottom, Dock.Bottom); DockPanel.SetDock(left, Dock.Left);
        all.Children.Add(bottom); all.Children.Add(left); all.Children.Add(stage);
        var both = new Grid(); both.Children.Add(all); Content = both;

        Closing += (s, e) => { e.Cancel = true; Hide(); };
        Open(Guests.Online ? 2 : 0);
        Sync();
        Account.Changed += Greet; Greet();
    }

    // The way in fills the window. Who plays alone does not see it again until they ask for it.
    void Greet()
    {
        bool wanted = Account.Ready && !Account.SignedIn && !Guests.Alone;
        if (wanted && welcome == null)
        {
            welcome = new Welcome { SignIn = Account.SignIn, Cancel = Account.CancelSignIn, Offline = () => { Guests.Alone = true; SetMode(false); Guests.Save(); Greet(); }, Update = Renew };
            ((Grid)Content).Children.Add(welcome); all.Visibility = Visibility.Collapsed;
        }
        else if (!wanted && welcome != null)
        {
            ((Grid)Content).Children.Remove(welcome); welcome = null; all.Visibility = Visibility.Visible;
            if (Account.SignedIn) { SetMode(Cloud.Ready); if (editor != null) CloseEditor(); }
        }
        if (welcome != null) { welcome.Problem = Account.Problem; welcome.Waiting = Account.Busy; welcome.Fresh = Updater.Ready; }
    }
    public void AskWho() { Guests.Alone = false; Guests.Save(); Greet(); if (welcome != null) welcome.Problem = null; } // what went wrong last time is over

    void Renew() { if (Updater.Ready) Updater.Install(() => Dispatcher.BeginInvoke(new Action(Program.Quit))); else Updater.Check(); }

    void SetMode(bool on)
    {
        if (on && !Account.Open) { AskWho(); return; }
        if (on != Guests.Online) Guests.Switch(on);
        if (on) Open(2); else if (menu[2].IsChecked == true) Open(0);
        Sync();
    }

    void Add(Panel side, string name, string icon, UIElement page)
    {
        int index = pages.Count;
        pages.Add(new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(icon), Fill = Ink, Width = 24, Height = 24, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(Text(name, 15, true));
        var b = new RadioButton { Style = (Style)Look["Menu"], Content = row, GroupName = "menu" };
        AutomationProperties.SetName(b, name);
        b.Checked += delegate { editor = null; stage.Child = pages[index]; };
        b.Click += delegate { if (editor != null) CloseEditor(); }; // the way back from the editor
        menu.Add(b); side.Children.Add(b);
    }

    Editor editor;
    public void Edit(Coat coat) { editor = new Editor(coat, this); stage.Child = editor.Page; }
    public void CloseEditor() { editor = null; ShowCats(); stage.Child = pages[Math.Max(0, menu.FindIndex(b => b.IsChecked == true))]; } // back to where it was opened

    public void Open(int page) { menu[page].IsChecked = true; }

    // ---- pages ----

    UIElement CatsPage()
    {
        var page = Page("Bầy mèo");
        // for the whole herd at once, next to the title
        var wake = Press(Text("Gọi cả bầy", 13.5, true), Yellow, "Gọi cả bầy ra chơi", () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] == 0) Program.SetCount(i, 1); });
        var sleep = Press(Text("Cho ngủ hết", 13.5, true), Brushes.White, "Cho cả bầy đi ngủ", () => { for (int i = 0; i < Program.Counts.Length; i++) if (Program.Counts[i] > 0) Program.SetCount(i, 0); });
        var top = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 14) };
        var title = herdTitle = (TextBlock)page.Children[0]; page.Children.RemoveAt(0); title.Margin = new Thickness(0);
        top.Children.Add(title);
        foreach (var b in new[] { sleep, wake }) { b.Padding = new Thickness(14, 6, 14, 6); b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); top.Children.Add(b); }
        page.Children.Add(top);
        page.Children.Add(yard);
        ShowCats();

        var row = new DockPanel();
        var label = Text("Cỡ mèo", 15, true); label.Margin = new Thickness(0, 0, 18, 0);
        var percent = Text("", 14, true); percent.Width = 52; percent.TextAlignment = TextAlignment.Right;
        DockPanel.SetDock(percent, Dock.Right);
        var size = new Slider { Minimum = Herd.Smallest, Maximum = Herd.Biggest, TickFrequency = 5, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, SmallChange = 5, LargeChange = 5, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(size, "Cỡ mèo");
        size.Value = Math.Round(Brain.Size * 100);
        percent.Text = size.Value + "%";
        size.ValueChanged += delegate { percent.Text = size.Value + "%"; Program.SetSize((int)size.Value); };
        foreach (var e in new UIElement[] { label, percent, size }) row.Children.Add(e);
        page.Children.Add(Group(row));
        page.Children.Add(Group(Switch("Tiếng mèo", "", "Meo khi bạn bè nhắn, gừ gừ khi được vuốt. Đang họp thì mèo im.", !Guests.Mute, on => { Guests.Mute = !on; Guests.Save(); if (on) Voice.Meow(); })));
        return page;
    }

    readonly WrapPanel yard = new WrapPanel { Margin = new Thickness(-6, 0, -6, 4) };

    void ShowCats()
    {
        cards.Clear(); yard.Children.Clear();
        for (int i = 0; i < Program.Coats.Count; i++) yard.Children.Add(MakeCard(i));
        if (Program.Coats.Count < 30)
        {
            var plus = Text("+", 44, false); plus.Foreground = Quiet;
            var add = Press(plus, Brushes.Transparent, "Thêm mèo mới", () => Program.EditNew());
            add.Width = 190; add.MinHeight = 190; add.Margin = new Thickness(6, 0, 6, 12); add.ToolTip = "Mèo mới";
            yard.Children.Add(add);
        }
        if (status != null) Sync();
    }

    UIElement MakeCard(int i)
    {
        string name = Program.Coats[i].Name;
        var c = new Card { State = new TextBlock(), Portrait = new Portrait(.62) { Coat = Program.Coats[i], Rig = new Rig(i * 1.3) } };
        c.Cat = Press(c.Portrait, Brushes.Transparent, name, () => Program.SetCount(i, Program.Counts[i] > 0 ? 0 : 1));
        c.Cat.BorderThickness = new Thickness(0);
        c.Less = Press(Text("−", 17, true), Brushes.White, "Bớt " + name, () => Program.SetCount(i, Program.Counts[i] - 1));
        c.More = Press(Text("+", 17, true), Yellow, "Thêm " + name, () => Program.SetCount(i, Program.Counts[i] + 1));
        c.Less.Width = c.More.Width = 38; c.Less.Height = c.More.Height = 32;
        c.Count = Text("", 16, true); c.Count.Width = 34; c.Count.TextAlignment = TextAlignment.Center;
        var many = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 7, 0, 2) };
        many.Children.Add(c.Less); many.Children.Add(c.Count); many.Children.Add(c.More);
        var inside = new StackPanel();
        inside.Children.Add(c.Cat); inside.Children.Add(Text(name, 16, true)); inside.Children.Add(many);
        cards.Add(c);
        // a pencil in the corner: change this cat
        var coat = Program.Coats[i];
        var pencil = Press(new System.Windows.Shapes.Path { Data = Geometry.Parse("M2,14 L3,10 L11,2 C11.8,1.2 13,1.2 13.8,2 L14,2.2 C14.8,3 14.8,4.2 14,5 L6,13Z M10,3.6 L12.6,6.2"), Fill = Yellow, Stroke = Ink, StrokeThickness = 1.4, Width = 17, Height = 16 }, Brushes.White, "Sửa " + name, () => Edit(coat));
        pencil.Width = pencil.Height = 32; pencil.HorizontalAlignment = HorizontalAlignment.Right; pencil.VerticalAlignment = VerticalAlignment.Top; pencil.Margin = new Thickness(0, 4, 2, 0); pencil.ToolTip = "Sửa";
        var both = new Grid();
        both.Children.Add(inside); both.Children.Add(pencil);
        if (coat.IsDog) both.Children.Add(new Border { Child = Text("Limited", 11.5, true), Background = Yellow, CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 1, 9, 3), Margin = new Thickness(4, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, ToolTip = "Chỉ có một con duy nhất" });
        return c.Frame = new Border { Child = both, Width = 190, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(18), Padding = new Thickness(6, 4, 6, 9), Margin = new Thickness(6, 0, 6, 12) };
    }

    UIElement ToysPage()
    {
        var page = Page("Đồ chơi");
        var row = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
        row.Children.Add(Toy(Kind.Fish, "Cá", Program.DropFish));
        row.Children.Add(Toy(Kind.Ball, "Cuộn len", () => Program.Toggle(Kind.Ball)));
        row.Children.Add(Toy(Kind.Box, "Thùng giấy", () => Program.Toggle(Kind.Box)));
        page.Children.Add(row);
        return page;
    }

    UIElement Toy(Kind kind, string name, Action act)
    {
        var inside = new StackPanel();
        inside.Children.Add(new Picture { Kind = kind });
        var head = Text(name, 16, true); head.Margin = new Thickness(0, 4, 0, 10);
        inside.Children.Add(head);
        var label = Text("", 14, true);
        toyStates[kind] = label;
        var b = Press(label, Yellow, name, act); b.Padding = new Thickness(0, 7, 0, 7);
        inside.Children.Add(b);
        return new Border { Child = inside, Width = 190, Background = Brushes.White, BorderBrush = Edge, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(18), Padding = new Thickness(14, 8, 14, 14), Margin = new Thickness(6, 0, 6, 12) };
    }

    UIElement ChatPage()
    {
        var page = Page("Trò chuyện");
        page.Children.Add(Group(Switch("Trêu khi nhắn tin", "", "Gõ trong Telegram, Zalo, Messenger, ChatGPT... là mèo tới chọc. Mèo chỉ biết bạn đang gõ, không biết gõ gì.",
            Program.Chat.Teasing, on => Program.SetChat(on, Program.Chat.Reading))));
        page.Children.Add(Group(Switch("Nhại câu chat", "Đọc ô bạn đang gõ, chỉ trong máy này", "Mèo đọc ô bạn đang gõ (trừ ô mật khẩu) và tin mới trong lịch sử Claude Code để đáp đúng chuyện, nhại lại, báo khi Claude làm xong. Không lưu, không gửi đi đâu. Nên tắt khi chia sẻ màn hình.",
            Program.Chat.Reading, on => Program.SetChat(Program.Chat.Teasing, on))));
        return page;
    }

    // ---- keeping up with the app ----

    public void Sync()
    {
        int playing = Program.Counts.Sum();
        int guests = Guests.Windows.Count();
        status.Text = Program.Hidden ? "Đang trốn" : Guests.Online ? playing + " mèo của bạn, " + guests + " mèo bạn bè" : playing == 0 ? "Đang ngủ hết" : playing + " con đang chơi";
        offline.Background = Guests.Online ? Brushes.White : Yellow; online.Background = Guests.Online ? Palette.Brush("#BFE3FF") : Brushes.White;
        AutomationProperties.SetItemStatus(offline, Guests.Online ? "" : "đang chọn"); AutomationProperties.SetItemStatus(online, Guests.Online ? "đang chọn" : "");
        menu[2].Visibility = Guests.Online ? Visibility.Visible : Visibility.Collapsed;
        ((TextBlock)((Panel)menu[0].Content).Children[1]).Text = herdTitle.Text = Guests.Online ? "Mèo của bạn" : "Bầy mèo";
        if (cards.Count != Program.Coats.Count) return; // a cat was just added or removed, the page is about to be made anew
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i]; int n = Program.Counts[i];
            c.Portrait.On = n > 0;
            c.Portrait.InvalidateVisual();
            c.Frame.Background = n > 0 ? Lit : Brushes.White;
            c.Frame.BorderBrush = n > 0 ? Yellow : Edge;
            c.State.Text = n == 0 ? "đang ngủ" : n == 1 ? "đang chơi" : n + " con đang chơi";
            AutomationProperties.SetItemStatus(c.Cat, c.State.Text);
            c.Count.Text = n.ToString();
            c.Less.IsEnabled = n > 0;
            c.More.IsEnabled = n < Program.Coats[i].Most;
        }
        toyStates[Kind.Fish].Text = "Thả";
        toyStates[Kind.Ball].Text = Program.IsOut(Kind.Ball) ? "Cất" : "Thả";
        toyStates[Kind.Box].Text = Program.IsOut(Kind.Box) ? "Cất" : "Đặt";
        ((TextBlock)update.Content).Text = Updater.State;
        update.Background = Updater.Ready ? Yellow : Brushes.White;
        if (welcome != null) welcome.Fresh = Updater.Ready;
        ((TextBlock)hide.Content).Text = Program.Hidden ? "Hiện mèo" : "Giấu mèo";
    }

    public void Tick(double dt)
    {
        Showing = IsVisible && WindowState != WindowState.Minimized;
        if (!Showing || !IsActive) return; // the portraits hold still while you work elsewhere
        if (welcome != null) { welcome.Tick(dt); return; }
        if (editor != null) { editor.Tick(dt); return; }
        if (menu[0].IsChecked != true) return;
        turn++;
        for (int i = 0; i < cards.Count; i++)
        {
            // the one under the mouse moves, the others only stir now and then
            var c = cards[i];
            c.Waited += dt;
            if (!c.Cat.IsMouseOver && (turn + i) % 6 != 0) continue;
            double passed = c.Waited; c.Waited = 0;
            var look = System.Windows.Input.Mouse.GetPosition(c.Portrait) - new Point(Art.W * .31, 55);
            c.Portrait.Rig.Update(passed, !c.Portrait.On ? Mood.Sleep : c.Cat.IsMouseOver ? Mood.Happy : Mood.Sit, 0, 0, 0, false, look);
            c.Portrait.InvalidateVisual();
        }
    }
}
