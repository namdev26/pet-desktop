using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

enum Tab { Feed, Friends, Fish, Closet, Shop, Home, Settings, Hours, House } // the last three have no button at the bottom

// One page of the window: what lies behind it, and on a canvas in the units of the stage what can be used.
class View
{
    public Canvas Body; public string Scene = "shore"; public Action<DrawingContext, Rect> Paint = (dc, all) => Backdrop.Shore(dc, all, 3000, -820, 30);
    public Tab Dock; public Action<double> Tick = delegate { }; public Action Sync = delegate { }, Shown = delegate { }; // Dock: the button that is lit for it
}

// The one window of the app: a stage that grows with it, things to use along the top, and the places to go at the bottom.
class Manager : Window
{
    public const double W = 1040, H = 702, Low = 84; // the stage, and the board at its foot
    public static double Fit(Size s) { return Math.Max(.1, Math.Min(s.Width / W, s.Height / H)); }

    public volatile bool Showing = true;

    readonly Dictionary<Tab, View> views = new Dictionary<Tab, View>(); readonly Dictionary<Tab, Door> docks = new Dictionary<Tab, Door>();
    readonly Backdrop behind = new Backdrop(); readonly Canvas stage = new Canvas { Width = W, Height = H, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Canvas page = new Canvas(), over = new Canvas(), bar = new Canvas(), layer = new Canvas(); // over: along the top. layer: what lies on top of everything
    bool turning; // the page is still coming in
    readonly Grid all = new Grid(); Welcome welcome; // welcome: there only while it is needed
    readonly ContentControl myHead = new ContentControl { Focusable = false }; string myLook;
    readonly System.Windows.Shapes.Ellipse light = new System.Windows.Shapes.Ellipse { Width = 20, Height = 20, Stroke = Brushes.White, StrokeThickness = 3, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, -2, -1), IsHitTestVisible = false };
    readonly Ui.Num time = new Ui.Num("00:00", 23), dried = new Ui.Num("0", 23); readonly Button mode, clock, bag, hide, bell, gear; readonly Border news = Ui.Badge(), fresh = Ui.Badge(), chosen;
    readonly Closet closet; readonly HomePage home; readonly HousePage house; readonly FeedPage feed;
    Tab now = (Tab)(-1); Action closed;

    // A place to go: its picture, and the yellow tab behind it while one is there.
    class Door
    {
        public readonly Button Button; public readonly Border Red = Ui.Badge(); readonly Border back = new Border { Background = Ui.Yellow, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick, Ui.Thick, Ui.Thick, 0), CornerRadius = new CornerRadius(16, 16, 0, 0), Child = new Border { BorderBrush = Ui.Lit, BorderThickness = new Thickness(0, 5, 0, 0), CornerRadius = new CornerRadius(12, 12, 0, 0) } };
        readonly FrameworkElement picture; bool? on;
        public Door(string name, FrameworkElement picture, Action go)
        {
            this.picture = picture; picture.HorizontalAlignment = HorizontalAlignment.Center; picture.VerticalAlignment = VerticalAlignment.Center; picture.RenderTransformOrigin = new Point(.5, .5);
            var all = new Grid { Width = 112, Height = 98 }; all.Children.Add(back); all.Children.Add(picture); Red.Margin = new Thickness(0, 14, 8, 0); all.Children.Add(Red);
            Button = Ui.Thing(all, name, go); Button.Margin = new Thickness(7, 0, 7, 0);
        }
        public bool On
        {
            set
            {
                if (on == value) return; on = value; back.Visibility = value ? Visibility.Visible : Visibility.Hidden; picture.Margin = new Thickness(0, value ? 4 : 18, 0, 0); AutomationProperties.SetItemStatus(Button, value ? "đang mở" : "");
                var size = new ScaleTransform(); picture.RenderTransform = size; if (!value) return; var rise = new TranslateTransform(); back.RenderTransform = rise;
                Ui.Glide(rise, TranslateTransform.YProperty, 40, 0, 200); Ui.Glide(size, ScaleTransform.ScaleXProperty, .95, 1.14, 300, true); Ui.Glide(size, ScaleTransform.ScaleYProperty, .95, 1.14, 300, true);
            }
        }
    }

    public Manager()
    {
        Title = "Mèo cưng"; FontFamily = Ui.Font; FontWeight = FontWeights.SemiBold; Background = Palette.Brush("#9CCB62"); Foreground = Ui.Ink; UseLayoutRounding = false;
        Resources.MergedDictionaries.Add(Ui.Look);
        MinWidth = 780; MinHeight = 560; Height = Math.Max(MinHeight, Math.Min(741, SystemParameters.WorkArea.Height - 20)); Width = Math.Max(MinWidth, Math.Min(1056, SystemParameters.WorkArea.Width - 20));
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // along the top
        var me = new Grid(); me.Children.Add(myHead); me.Children.Add(light);
        mode = Ui.Thing(me, "Bật tắt Online", () => SetMode(!Guests.Online)); mode.IsEnabled = Cloud.Ready; Ui.Put(over, mode, 17, 9);
        clock = Ui.Thing(Ui.Row(5, new Icon("clock", 38, true), time), "Giờ giấc và lời nhắc", () => Open(Tab.Hours)); Ui.Put(over, clock, 103, 24);
        bag = Ui.Thing(Ui.Row(7, Drawn.Toy(Kind.Fish, 54, 28, true), dried), "Cá khô của bạn", () => Open(Tab.Fish));
        hide = Ui.Pic("hidecat", 38, "Giấu mèo", Program.ToggleHidden, true); bell = Ui.Pic("bell", 40, "Thông báo", Ring, true); gear = Ui.Pic("gear", 38, "Cài đặt", () => Open(Tab.Settings), true);
        var bells = new Grid(); bells.Children.Add(bell); news.Margin = new Thickness(0, -9, -11, 0); bells.Children.Add(news);
        var gears = new Grid(); chosen = new Border { Background = Ui.Yellow, BorderBrush = Ui.Line, BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(12), Margin = new Thickness(-6), Visibility = Visibility.Collapsed }; gears.Children.Add(chosen); gears.Children.Add(gear); fresh.Margin = new Thickness(0, -9, -11, 0); ((TextBlock)fresh.Child).Text = "!"; gears.Children.Add(fresh);
        Ui.Put(over, Ui.Row(20, bag, hide, bells, gears), 1020, 32, 1, .5);

        // at the bottom
        bar.Children.Add(new Border { Width = 9000, Height = Low + 40, Background = Palette.Brush("#B5653A"), BorderBrush = Ui.Line, BorderThickness = new Thickness(0, Ui.Thick, 0, 0), Child = new Border { BorderBrush = Palette.Brush("#D4844F"), BorderThickness = new Thickness(0, 6, 0, 0) } });
        Canvas.SetLeft(bar.Children[0], -4000); Canvas.SetTop(bar.Children[0], H - Low);
        var row = new StackPanel { Orientation = Orientation.Horizontal }; Ui.Put(bar, row, W / 2, H, .5, 1);
        var both = new Grid { Width = 88, Height = 58 };
        both.Children.Add(new Head(Art.Coats[4], 48, "#E3D6F5", true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom }); both.Children.Add(new Head(Art.Coats[1], 56, "#CDEAF5", true) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        var rod = new Drawn(dc => { dc.DrawDrawing(global::Icon.Of("rod")); dc.PushTransform(new MatrixTransform(.36, 0, 0, .36, 56, 36)); Species.Find("Cá diếc").Draw(dc); dc.Pop(); }, 76, 62, true);
        foreach (var p in new[] { new { T = Tab.Feed, N = "Bảng tin", P = (FrameworkElement)new Icon("photos", 66, true) }, new { T = Tab.Friends, N = "Bạn bè", P = (FrameworkElement)both }, new { T = Tab.Fish, N = "Câu cá", P = (FrameworkElement)rod }, new { T = Tab.Closet, N = "Tủ đồ", P = (FrameworkElement)new Icon("shirt", 62, true) }, new { T = Tab.Shop, N = "Cửa hàng", P = (FrameworkElement)new Icon("shop", 64, true) }, new { T = Tab.Home, N = "Nhà mình", P = (FrameworkElement)new Icon("house", 62, true) } })
        { var to = p.T; docks[to] = new Door(p.N, p.P, () => Open(to)); row.Children.Add(docks[to].Button); }

        closet = new Closet(); home = new HomePage(this); house = new HousePage(this); feed = new FeedPage(this);
        views[Tab.Feed] = feed.View; views[Tab.Friends] = new FriendsPage(this).View; views[Tab.Fish] = new FishPage().View; views[Tab.Closet] = closet.View; views[Tab.Shop] = new ShopPage(closet).View; views[Tab.Home] = home.View; views[Tab.House] = house.View;
        views[Tab.Settings] = new SettingsPage(this).View; views[Tab.Hours] = new Planner().View;
        foreach (var v in views) v.Value.Dock = v.Key; house.View.Dock = Tab.Friends;

        stage.Children.Add(page); stage.Children.Add(bar); stage.Children.Add(over); stage.Children.Add(layer);
        all.Children.Add(behind); all.Children.Add(stage); var root = new Grid { ClipToBounds = true }; root.Children.Add(all); Content = root;
        root.SizeChanged += (s, e) => Grow(e.NewSize);

        KeyDown += (s, e) => { if (e.Key == Key.Escape && layer.Children.Count > 0) { e.Handled = true; CloseLayer(); } };
        Closing += (s, e) => { e.Cancel = true; Hide(); };
        Activated += delegate { Sync(); }; var often = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; often.Tick += delegate { if (Showing && IsVisible) Sync(); }; often.Start(); // friends also go silent without a word
        Open(Guests.Online ? Tab.Feed : Tab.Home);
        News.Changed += Sync; Feed.Changed += Sync; Guests.Changed += Sync; Fishing.Changed += Sync; Account.Changed += Greet; Greet();
    }

    void Grow(Size s) { double k = Fit(s); stage.LayoutTransform = new ScaleTransform(k, k); Canvas.SetTop(over, H - s.Height / k); } // in a tall window the sky gets higher, and what is along the top stays there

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
        var v = views[tab]; bool other = tab != now, turns = other && !Ui.Still && page.IsVisible; int side = tab > now ? 1 : -1; now = tab; CloseLayer();
        if (other)
        {
            page.Children.Clear(); behind.Show(v.Scene, v.Paint); page.Children.Add(v.Body); v.Shown(); if (turns) Turn(side);
        }
        foreach (var d in docks) d.Value.On = d.Key == v.Dock; chosen.Visibility = Ui.See(tab == Tab.Settings);
        Sync();
    }
    // The new page comes in from its side. It starts when everything on it is ready, or the work on that would swallow the first half.
    // What is behind it changes at once: to fade that, all of a large window would be mixed anew for every step, and there would be no more than ten a second.
    void Turn(int side)
    {
        var slide = new TranslateTransform(); turning = true; page.RenderTransform = slide; page.BeginAnimation(OpacityProperty, null); page.Opacity = 0;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
        {
            if (page.RenderTransform != slide) return; // already on to the next
            var cats = Ui.Inside(page).OfType<Portrait>().ToList(); foreach (var c in cats) c.CacheMode = Ui.Once; // they hold still meanwhile
            Ui.Glide(page, OpacityProperty, 0, 1, 180);
            Ui.Glide(slide, TranslateTransform.XProperty, 70 * side, 0, 280, false, () => { foreach (var c in cats) c.CacheMode = null; if (page.RenderTransform == slide) turning = false; });
        }));
    }
    // The page where a cat gets its looks, its clothes and its name.
    public void Edit(Coat coat, bool clothes = false) { closet.Choose(coat, clothes); Open(Tab.Closet); }
    public void ShowPost(string id) { feed.Show(id); }
    public void Visit(string friend) { house.Visit(friend); Open(Tab.House); }

    // ---- what lies on top of a page ----

    // shade: dark around it, so that nothing else is in the way. A click beside it puts it away.
    public void Layer(FrameworkElement what, double x, double y, bool shade, Action gone = null, Point? from = null)
    {
        CloseLayer(); closed = gone;
        var away = new Border { Width = 9000, Height = 9000, Background = shade ? Palette.Brush("#803A1E14") : Brushes.Transparent }; away.MouseLeftButtonDown += delegate { CloseLayer(); };
        Canvas.SetLeft(away, -4000); Canvas.SetTop(away, -4000); layer.Children.Add(away); Ui.Put(layer, what, x, y); Ui.Pop(what, from ?? new Point(.5, .5));
        KeyboardNavigation.SetTabNavigation(what, KeyboardNavigationMode.Cycle); what.Focusable = true; what.FocusVisualStyle = null; what.Loaded += delegate { if (!what.IsKeyboardFocusWithin) what.Focus(); };
    }
    public void CloseLayer() { if (layer.Children.Count == 0) return; layer.Children.Clear(); var gone = closed; closed = null; if (gone != null) gone(); }

    PostView reading;
    public void Show(Post p) { var v = new PostView(p, CloseLayer); Layer(v.Body, 0, 0, true, () => reading = null); reading = v; }

    // What one can do with a friend, in a ring around its cat. x, y: between its feet
    public void Ring(Friend f, double zoom, double x, double y)
    {
        string id = f.Id, name = f.Name; bool here = !Guests.Unpinned.Contains(id), left = x < 165, right = x > W - 165; var ring = new Canvas { Width = W, Height = H }; int i = 0;
        var away = new Border { Width = 9000, Height = 9000, Background = Palette.Brush("#4D3A1E14") }; away.MouseLeftButtonDown += delegate { CloseLayer(); }; Canvas.SetLeft(away, -4000); Canvas.SetTop(away, -4000); ring.Children.Add(away);
        var cat = Ui.Stand(ring, FriendsPage.Stand(new Cast(), f, zoom), zoom, x, y); cat.IsHitTestVisible = false; Ui.Put(ring, Ui.Tag(name + ", " + FriendsPage.State(f), null, 260), Math.Max(90, x), y + 7, .5);
        Action<string, string, Action> add = (icon, what, act) => { double a = (left ? 95 - 35 * i : right ? 85 + 35 * i : 200 - 44 * i) * Math.PI / 180; i++; Ui.Put(ring, Ui.Pic(icon, 54, what, () => { CloseLayer(); act(); }, true), x + 124 * Math.Cos(a), y - 50 - 124 * Math.Sin(a), .5, .5); };
        add("paw", "Vuốt mèo của " + name, () => Guests.Send(id, "pet")); add("talk", "Nhắn " + name, () => new Write(id, name).Show()); add("gift", "Tặng cá hoặc đồ cho " + name, () => Give.Open(id, name)); add("poke", "Chọc " + name, () => Guests.Send(id, "poke")); add("house", "Sang nhà " + name, () => Visit(id));
        add(here ? "hidecat" : "cat0", (here ? "Cất mèo của " : "Cho mèo của ") + name + (here ? " khỏi màn hình" : " ra màn hình"), () => Guests.Pin(new[] { id }, !here)); Layer(ring, 0, 0, false, null, new Point(x / W, (y - 50) / H));
    }

    // ---- the bell ----

    void Ring()
    {
        var c = Guests.Cloud; var list = new StackPanel();
        if (Guests.Online) foreach (var f in c.Asking()) { string id = f.Id; list.Children.Add(Letter(new Head(FriendsPage.CoatOf(f), 50, "#F5E6D0"), f.Name + " muốn kết bạn", Choice(() => c.Accept(id), () => c.Decline(id), f.Name), null)); }
        if (Guests.Online) foreach (var i in c.Invitations()) { string id = i.Id; list.Children.Add(Letter(new GuildCard.Banner(i, .84), Polaroid.NameOf(i.From, "") + " mời bạn vào hội " + i.Name, Choice(() => c.Join(id, wrong => Dispatcher.BeginInvoke(new Action(() => { if (wrong != null) Scenes.Remind(wrong); Guests.Changed(); }))), () => c.Refuse(id), "hội " + i.Name), null)); }
        foreach (var one in News.All.Take(20)) { var item = one; var when = Ui.Text(Feed.Ago(one.At, c.Now).Replace(" trước", ""), 15, Ui.Quiet); list.Children.Add(Letter(new Head(Guests.CoatOf(one.From), 50, "#CDEAF5"), one.Name + " " + one.Text, when, one.Open == null ? (Action)null : () => { CloseLayer(); item.Open(); })); }
        if (list.Children.Count == 0) { var none = Ui.Text("Chưa có gì mới", 18, Ui.Quiet); none.Margin = new Thickness(0, 26, 0, 28); list.Children.Add(none); } else ((Grid)list.Children[list.Children.Count - 1]).Children.RemoveAt(1);
        var board = Ui.Panel(new ScrollViewer { Content = list, MaxHeight = 462, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, 14); board.Width = 404;
        var whole = new Canvas { Width = 404 }; whole.Children.Add(board); whole.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape("M2,21 L15,4 L28,21"), Fill = Brushes.White, Stroke = Ui.Line, StrokeThickness = Ui.Thick, StrokeLineJoin = PenLineJoin.Round }); Canvas.SetLeft(whole.Children[1], 318); Canvas.SetTop(whole.Children[1], -17);
        Layer(whole, 606, 88 + Canvas.GetTop(over), false, null, new Point(.82, 0)); News.Fresh = 0; Sync();
    }
    UIElement Choice(Action yes, Action no, string who) { return Ui.Row(8, Ui.Pic("check", 42, "Đồng ý " + who, () => { CloseLayer(); yes(); }), Ui.Twice(new Icon("no", 42), "Bỏ?", "Bỏ " + who, () => { CloseLayer(); no(); })); }
    static Grid Letter(FrameworkElement who, string text, UIElement end, Action open)
    {
        var row = new DockPanel { MinHeight = 76, Margin = new Thickness(14, 0, 14, 0) }; who.Margin = new Thickness(0, 0, 12, 0); row.Children.Add(who); DockPanel.SetDock(end, Dock.Right); row.Children.Add(end);
        var words = Ui.Wrapped(text, 18); words.MaxHeight = 70; words.LineHeight = 22; words.Margin = new Thickness(0, 0, 8, 0); row.Children.Add(words);
        var all = new Grid(); if (open == null) all.Children.Add(row); else { var b = Ui.Tile(row, false, text, open); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.ToolTip = null; b.BorderThickness = new Thickness(0); all.Children.Add(b); }
        var line = Ui.Dotted(); line.VerticalAlignment = VerticalAlignment.Bottom; all.Children.Add(line); return all;
    }

    // ---- keeping up with the app ----

    public void Sync()
    {
        if (views.Count == 0 || now < 0) return; // not finished yet
        bool on = Guests.Online; var c = Guests.Cloud;
        light.Fill = Palette.Brush(!on ? "#C9BBA8" : c.Connected ? "#3FAE5A" : "#E8B84A");
        mode.ToolTip = !Cloud.Ready ? "Chưa nối server" : !on ? "Đang offline, không dùng mạng. Bấm để online, có thêm mèo của bạn bè. Người giữ server xem được lời nhắn, và ảnh cho tới khi ảnh tới máy người nhận" : (c.Connected ? "Đang online" : c.Problem ?? "Đang nối mạng...") + ". Bạn bè thấy mèo, tên và trạng thái của bạn, không thấy câu chat, tên app hay lời nhắc riêng. Người giữ server xem được lời nhắn, và ảnh cho tới khi ảnh tới máy người nhận. Bấm để tắt";
        AutomationProperties.SetItemStatus(mode, on ? "online" : "offline");
        dried.Text = Fishing.Game.Dried.ToString(); bag.Visibility = Ui.See(Account.Open); fresh.Visibility = Ui.See(Updater.Ready);
        hide.ToolTip = Program.Hidden ? "Hiện mèo" : "Giấu mèo"; AutomationProperties.SetName(hide, (string)hide.ToolTip); hide.Opacity = Program.Hidden ? .6 : 1;
        foreach (var t in new[] { Tab.Feed, Tab.Friends }) docks[t].Button.Visibility = Ui.See(on);
        int waiting = on ? c.Asking().Count + c.Invitations().Count : 0;
        if (now == Tab.Feed && IsActive) Feed.Fresh = 0;
        Ui.Count(docks[Tab.Feed].Red, on ? Feed.Fresh : 0); Ui.Count(docks[Tab.Friends].Red, waiting); Ui.Count(news, News.Fresh + waiting);
        if (myLook != Guests.MyCoat.Look) { myLook = Guests.MyCoat.Look; myHead.Content = new Head(Guests.MyCoat, 68, "#FFE58A", true); }
        Clock(); if (welcome != null) welcome.Fresh = Updater.Ready;
        views[now].Sync(); if (reading != null) { if (Feed.All.Contains(reading.Post)) reading.Sync(); else CloseLayer(); }
    }
    void Clock()
    {
        string t = Office.Show(DateTime.Now.TimeOfDay); if (t == time.Text) return; time.Text = t;
        var next = Scenes.Office.Coming(DateTime.Now); clock.ToolTip = next.Count == 0 ? "Hôm nay hết việc phải nhắc" : string.Join("\n", next.Select(p => Office.Show(p.Key) + "  " + p.Value));
    }

    public void Tick(double dt)
    {
        Showing = IsVisible && WindowState != WindowState.Minimized;
        if (!Showing || !IsActive) return; // the portraits hold still while you work elsewhere
        Cast.Every = Cast.Pace(ActualWidth * ActualHeight * Program.Scale * Program.Scale, Program.Strain); if (welcome != null) { welcome.Tick(dt); return; }
        Clock(); if (!turning) views[now].Tick(dt);
    }
}
