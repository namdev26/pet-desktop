using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Test.exe screens <folder> [only]: opens every page with made-up friends, fish and posts, far off the screen, checks that nothing sticks out and that
// every button has a name, and leaves a picture of each. Nothing of the user is read or written, and nothing goes over the network.
static class Screens
{
    static readonly Size Normal = new Size(W, H), Small = new Size(764, 521), Full = new Size(1920, 1009); const double W = Manager.W, H = Manager.H; // without the frame of Windows
    static string folder, only; static Manager window; static readonly List<string> wrong = new List<string>();

    static void Set(object on, Type type, string field, object value) { type.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).SetValue(on, value); }
    static void Check(bool ok, string what) { if (!ok) wrong.Add(what); }
    static object Get(object o, string field) { return o.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o); }
    public static void Settle() { var frame = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false)); Dispatcher.PushFrame(frame); }

    static readonly string[] Names = { "Linh", "Quân", "Hà", "cupbien", "Minh Anh", "Nguyễn Hoàng Bảo Ngọc", "Tú", "WWWWWWWWWWWWWWWW", "Vy", "Khoa", "Đức", "Trang", "Sơn", "Phương Thảo", "Bi", "Long", "Hạnh", "Nam", "Oanh", "Yến" };
    static Coat Dressed(Coat c, Outfit o, Extra extra = Extra.None) { c = c.Copy(); c.Clothes = o; c.Extra = extra; c.Changed(); return c; }
    static Coat Of(int i) { var all = new[] { Art.Coats[1], Art.Coats[4], Dressed(Art.Coats[2], Outfit.Office), Dressed(Art.Coats[0], Outfit.Pirate), Dressed(Art.Coats[3], Outfit.Bee), Dressed(Art.Coats[1], Outfit.King), Dressed(Art.Coats[2], Outfit.Swim), Art.Coats[0] }; return all[i % all.Length]; }
    static Dictionary<string, object> Map(params object[] p) { return Enumerable.Range(0, p.Length / 2).ToDictionary(i => (string)p[2 * i], i => p[2 * i + 1]); }

    // friends f0, f1... of whom every fifth is away
    public static void People(int friends, int asking = 0, bool connected = true, int guild = 0, int invited = 0)
    {
        var c = new Cloud("me\nr\n482913\n" + string.Join(" ", Enumerable.Range(0, friends).Select(i => "f" + i))) { Changed = delegate { } }; var who = Map(); var ask = Map(); var flags = Map(); var invite = Map();
        for (int i = 0; i < friends; i++) who["f" + i] = Map("n", Names[i % 20], "c", Of(i).Save(i == 2 ? 2 + 10 * 7 + 1000 * 12 : 1), "s", i == 3 ? "home" : i == 1 ? "meet" : i % 5 == 4 ? "off" : "on", "t", c.Now);
        for (int i = 0; i < asking; i++) ask["a" + i] = Map("n", i == 0 ? "Bảo" : "Người lạ số " + i, "c", Of(i + 3).Save(1), "t", c.Now);
        if (friends > 3) { flags["f0"] = Map("g", "g9", "n", "Cá Khô", "c", 3, "m", 7); flags["f3"] = Map("g", "g9", "n", "Cá Khô", "c", 3, "m", 7); }
        for (int i = 0; i < invited; i++) invite["g" + i] = Map("n", i == 0 ? "Mèo Lười" : "Hội dài tên " + i, "c", 1 + i, "m", 2 + i, "f", "f0");
        Set(c, typeof(Cloud), "feed", Map("who", who, "ask", ask, "flag", flags, "invite", invite)); Set(c, typeof(Cloud), "trusted", new HashSet<string>(who.Keys)); Set(c, typeof(Cloud), "connected", connected); Set(c, typeof(Cloud), "looked", true);
        if (!connected) typeof(Cloud).GetProperty("Problem").SetValue(c, "Mất mạng rồi, đang thử lại", null);
        if (guild > 0)
        {
            var g = new Guild { Id = "g1", Name = "Mèo Lười", Color = 1, Mark = 2, Leader = "me", Seen = c.Now, Cry = "Tối nay câu cá voi nha mọi người ơi", CriedAt = c.Now - 600000, CryDay = 0, Cried = 1 };
            for (int i = 0; i < guild; i++) g.Mates.Add(new Mate { Id = i == 0 ? "me" : "f" + (i - 1), Name = i == 0 ? "Banana" : Names[i - 1], Since = i });
            Set(c, typeof(Cloud), "guild", g);
        }
        Guests.Cloud = c;
    }
    public static void Cats(int n)
    {
        Program.Coats.Clear(); Program.Coats.Add(Dressed(new Coat("Sữa", Fur.Plain, "#FFFFFF", iris: "#6CB8F0"), Outfit.Banana)); Program.Coats.Add(new Coat("Cam", Fur.Patches, "#FFFDF8", "#F7B267")); Program.Coats.Add(new Coat("Noct", Fur.Plain, "#2B2831", iris: "#F2CF4A")); Program.Coats.Add(Dressed(Art.Coats[2], Outfit.Office));
        while (Program.Coats.Count < n) { var c = Of(Program.Coats.Count).Copy(); c.Name = Names[Program.Coats.Count % 20]; Program.Coats.Add(c); }
        while (Program.Coats.Count > n) Program.Coats.RemoveAt(n);
        Program.Counts = Program.Coats.Select((c, i) => i == 0 ? 2 : i == 3 ? 0 : 1).ToArray(); Guests.MyCat = "Sữa"; Guests.MyName = "Banana";
    }
    static void Posts(int n)
    {
        Feed.All.Clear(); long now = Guests.Cloud.Now; Directory.CreateDirectory(Path.Combine(Saves.Folder, "bang-tin"));
        for (int i = 0; i < n; i++)
        {
            var p = new Post { Id = "p" + i, From = i % 5 == 0 ? Feed.Me : "f" + i % 7, Name = Names[i % 7], At = now - 240000 * (long)Math.Pow(i + 1, 2), Text = new[] { "Hôm nay gặp bạch tuộc", "", "Ai ăn lẩu không?", "Giao cá ra đây", "Họp xong mất nửa ngày, còn nửa ngày ngồi nghĩ xem họp cái gì mà lâu dữ vậy trời ơi là trời luôn á" }[i % 5], Picture = i % 5 != 2 && i % 5 != 4 };
            if (i == 5) { p.Kind = "cry"; p.Name = "Cá Khô"; p.Color = 3; p.Mark = 7; p.Text = "Tối nay câu cá voi nha"; p.Picture = false; }
            if (i == 6) { p.Kind = "king"; p.Text = "Cá voi KPI"; p.Picture = false; }
            for (int k = 0; k < (i * 3 + 4) % 7; k++) p.Paws.Add("f" + k);
            if (i % 3 == 0) { p.Comments.Add(new Comment { Id = "c" + i, From = "f0", Name = "Linh", Text = "Đẹp quá trời", At = now - 100000 }); p.Comments.Add(new Comment { Id = "d" + i, From = "f1", Name = "Quân", Text = "Cho mượn cái vương miện đi, mai trả liền, hứa luôn đó", At = now - 50000 }); }
            if (p.Picture) File.WriteAllBytes(Path.Combine(Saves.Folder, "bang-tin", p.Id + ".jpg"), Photo(i));
            Feed.All.Add(p);
        }
    }
    static byte[] Photo(int i)
    {
        var v = new DrawingVisual(); using (var dc = v.RenderOpen()) new Shot { Coat = Of(i), Pose = new[] { Mood.Happy, Mood.Roll, Mood.Sit, Mood.Sleep }[i % 4], Back = Art.C(new[] { "#A9DCEB", "#F6C98A", "#BADF92", "#E3D6F5" }[i % 4]) }.Paint(dc, 480);
        var b = new RenderTargetBitmap(480, 480, 96, 96, PixelFormats.Pbgra32); b.Render(v); var e = new JpegBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); }
    }
    static void Bag()
    {
        var g = Fishing.Game; g.Dried = 495; g.Today = 12; g.Book.Clear(); int i = 0;
        foreach (var s in Species.All) { i++; if (i != 8 && i != 14 && i != 16 && i != 17) g.Book[s.Name] = new Angler.Entry { Count = i % 4 == 0 ? 3 : 60 - 2 * i, Best = s.Most * .8 }; }
        g.Owned.Clear(); foreach (var o in new[] { Outfit.Chef, Outfit.Straw, Outfit.Banana, Outfit.Office, Outfit.Winter, Outfit.Sleep }) g.Owned.Add(o);
    }
    static void Bell()
    {
        News.All.Clear(); long now = Guests.Cloud.Now;
        foreach (var t in new[] { "Linh\tthích bài của bạn", "Nguyễn Hoàng Bảo Ngọc\tbình luận: Cho mượn cái vương miện đi, mai trả liền, hứa luôn đó nha", "Quân\tcho bạn 5 Cá hồng nè!", "Hà\tvuốt mèo của bạn" }) News.All.Add(new News.Item { From = "f" + News.All.Count, Name = t.Split('\t')[0], Text = t.Split('\t')[1], At = now - 3600000 * News.All.Count, Open = delegate { } });
        News.Fresh = 2;
    }

    // ---- looking at it ----

    static IEnumerable<DependencyObject> Inside(DependencyObject o)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); var u = c as UIElement; if (u != null && (u.Visibility != Visibility.Visible || u.Opacity == 0)) continue; yield return c; foreach (var d in Inside(c)) yield return d; }
    }
    // root: what is drawn. Everything that can be used has to lie inside, and say what it is
    public static void Look(FrameworkElement root, string name)
    {
        var room = new Rect(-1, -1, root.ActualWidth + 2, root.ActualHeight + 2);
        foreach (var o in Inside(root))
        {
            var t = o as TextBlock; var b = o as Button; var e = o as FrameworkElement; if (t == null && b == null && !(o is TextBox) && !(o is CheckBox) || e.ActualWidth == 0) continue;
            string what = b != null ? "the button " + AutomationProperties.GetName(b) : t != null ? "the words " + t.Text : e.GetType().Name;
            bool scrolls = false; for (DependencyObject up = o; up != null && up != root; up = VisualTreeHelper.GetParent(up)) if (up is ScrollViewer && !(VisualTreeHelper.GetParent(up) is Grid && ((ScrollViewer)up).Name == "PART_ContentHost")) scrolls = true;
            var box = e.TransformToAncestor(root).TransformBounds(new Rect(e.RenderSize)); if (!scrolls && !room.Contains(box)) Check(false, name + ": " + what + " sticks out, " + box);
            if (b != null && AutomationProperties.GetName(b) == "" && !(b.Content is string)) Check(false, name + ": a button without a name at " + box);
            if (t != null && t.Text != "" && t.TextTrimming == TextTrimming.None) { var full = new TextBlock { Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, FontWeight = t.FontWeight, TextWrapping = t.TextWrapping, LineHeight = t.LineHeight, Padding = t.Padding }; full.Measure(new Size(t.TextWrapping == TextWrapping.NoWrap ? 9999 : t.ActualWidth + .5, 9999)); if (full.DesiredSize.Width > t.ActualWidth + 1.5 || full.DesiredSize.Height > t.ActualHeight + 1.5) Check(false, name + ": " + what + " is cut off"); }
        }
        var bit = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * 1.5), (int)Math.Ceiling(root.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); bit.Render(root);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bit)); using (var f = File.Create(Path.Combine(folder, name + ".png"))) png.Save(f);
    }
    public static T Find<T>(DependencyObject root, string name) where T : FrameworkElement { return Inside(root).OfType<T>().FirstOrDefault(e => AutomationProperties.GetName(e) == name); }
    public static void Press(DependencyObject root, string name) { var b = Find<Button>(root, name); if (b == null) { Check(false, "no button " + name); return; } b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Settle(); }

    static void Page(string name, Action open, params Size[] sizes)
    {
        if (only != null && !name.StartsWith(only)) return;
        foreach (var s in sizes.Length == 0 ? new[] { Normal } : sizes)
        {
            try
            {
                window.Width = s.Width + extra.Width; window.Height = s.Height + extra.Height; Settle(); open(); window.Sync(); Settle();
                Look((FrameworkElement)window.Content, name + (s == Normal ? "" : s == Small ? "-nho" : "-to"));
            }
            catch (Exception e) { Check(false, name + ": " + e); }
        }
    }
    static Size extra;
    // one of the small windows
    static void Sheet(string name, Func<Window> make, Action<Window> then = null)
    {
        if (only != null && !name.StartsWith(only)) return; Window w = null;
        try { w = make(); w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -9000; w.Top = 0; w.ShowActivated = false; w.ShowInTaskbar = false; w.Show(); Settle(); if (then != null) { then(w); Settle(); } Look((FrameworkElement)w.Content, name); }
        catch (Exception e) { Check(false, name + ": " + e); }
        if (w != null) w.Close();
    }

    public static void Run(string into, string part)
    {
        folder = into; only = part; Directory.CreateDirectory(folder); RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }.DispatcherUnhandledException += (o, e) => { Check(false, e.Exception.ToString()); e.Handled = true; };
        Scenes.Office = Office.Parse(""); Cats(4); Bag(); People(5, 1); Posts(8); Bell();
        Set(null, typeof(Account), "session", "x"); typeof(Account).GetProperty("Up").SetValue(null, true, null); typeof(Account).GetProperty("Left").SetValue(null, 88, null); Guests.Online = true;
        Ui.Still = true; window = new Manager { WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, Top = 0, ShowActivated = false, ShowInTaskbar = false }; window.Show(); Settle();
        var root = (FrameworkElement)window.Content; extra = new Size(window.ActualWidth - root.ActualWidth, window.ActualHeight - root.ActualHeight);
        All();
        window.Hide(); foreach (var w in wrong) Console.WriteLine("FAIL: " + w); if (wrong.Count == 0) Console.WriteLine("OK"); Environment.Exit(wrong.Count == 0 ? 0 : 1);
    }

    static void All()
    {
        Check(Cast.Pace(1056 * 741, 1) == 1 && Cast.Pace(1920 * 1080, 1) == 1 && Cast.Pace(3840 * 2160, 1) == 3 && Cast.Pace(1056 * 741, 2) == 2, "thirty pictures a second, fewer where they cost too much");
        Page("01-bang-tin", () => window.Open(Tab.Feed), Normal, Small, Full);
        Page("01-chuyen-trang", () =>
        {
            // the window grows and shrinks while the pages move: that brought WPF down once, without an exception
            Ui.Still = false; var r = new Random(1); for (int i = 0; i < 80; i++) { window.Open((Tab)r.Next(8)); window.Width = 800 + r.Next(900); window.Height = 600 + r.Next(400); System.Threading.Thread.Sleep(15); Settle(); }
            window.Width = Normal.Width + extra.Width; window.Height = Normal.Height + extra.Height;
            window.Open(Tab.Feed); Settle(); window.Open(Tab.Fish); window.Open(Tab.Closet); Settle(); window.Open(Tab.Home); var page = (Canvas)Get(window, "page"); Check((bool)Get(window, "turning") && page.Opacity == 0, "the new page waits until it is ready");
            var till = DateTime.Now.AddSeconds(1); while (DateTime.Now < till) { System.Threading.Thread.Sleep(5); Settle(); } Ui.Still = true;
            Check(!(bool)Get(window, "turning") && page.Opacity == 1 && page.RenderTransform.Value.IsIdentity && Inside(page).OfType<Portrait>().All(c => c.CacheMode == null) && page.Children.Count == 1, "then it stands where it belongs, also when one was quick");
        });
        Page("01-trang-2", () => { window.Open(Tab.Feed); Press(window, "Xem thêm bài"); });
        Page("01-dang-cau", () => { Fishing.On = true; window.Open(Tab.Feed); }); Fishing.On = false;
        Page("01-vong-nut", () => { window.Open(Tab.Feed); Press(window, "Linh, online"); }); Page("01-vong-nut-trai", () => { window.Open(Tab.Feed); Press(window, "cupbien, đã về"); });
        Page("02-xem-anh", () => { window.Open(Tab.Feed); window.ShowPost("p0"); }, Normal, Small, Full); Page("02-giay", () => window.ShowPost("p4"));
        Page("02-trum-ho", () => { People(8); window.Open(Tab.Home); window.Open(Tab.Feed); Press(window, "Xem thêm bài"); }); Page("02-trum-ho-to", () => window.ShowPost("p6")); People(5, 1);
        foreach (var k in new[] { 2, 5, 3 }) { string id = "p" + k; Page("02-bai-" + k, () => window.ShowPost(id)); }
        Page("02-dang-viet", () => { window.ShowPost("p0"); var box = Find<TextBox>(window, "Viết bình luận"); box.Text = "đang viết dở"; var p = Feed.All.First(x => x.Id == "p0"); p.Comments.Add(new Comment { Id = "new", From = "f1", Name = "Quân", Text = "mới tới", At = Guests.Cloud.Now }); window.Sync(); Check(Find<TextBox>(window, "Viết bình luận") == box && box.Text == "đang viết dở", "news do not take away what is being written"); });
        Page("01-40-bai", () => { People(20); Posts(40); window.Open(Tab.Home); window.Open(Tab.Feed); int n = 1; while (Find<Button>(window, "Xem thêm bài") != null && n < 20) { Press(window, "Xem thêm bài"); n++; } Check(n == 10, "40 posts are on 10 lines, not " + n); });
        Page("01-20-ban", () => { People(20); window.Open(Tab.Feed); });
        Page("01-khong-ban", () => { People(0); Posts(0); window.Open(Tab.Feed); }); Page("01-mat-mang", () => { People(5, 0, false); window.Open(Tab.Feed); }); People(5, 1); Posts(8);
        Page("03-chuong", () => { window.Open(Tab.Feed); Press(window, "Thông báo"); });
        Page("04-ban-be", () => window.Open(Tab.Friends), Normal, Small, Full); Page("04-vong-nut", () => { window.Open(Tab.Friends); Press(window, "Linh, online"); });
        Page("04-20-ban", () => { People(20); window.Open(Tab.Friends); int n = 1; while (Find<Button>(window, "Xem thêm bạn bè") != null && n < 20) { Press(window, "Xem thêm bạn bè"); n++; } Check(n == 4, "20 friends are on 4 pages, not " + n); });
        Page("04-khong-ban", () => { People(0); window.Open(Tab.Friends); }); Page("04-mat-mang", () => { People(5, 3, false); window.Open(Tab.Friends); }); Page("04-hoi", () => { People(6, 0, true, 4); window.Open(Tab.Friends); }); Page("04-hoi-moi", () => { People(6, 0, true, 0, 2); window.Open(Tab.Friends); }); People(5, 1);
        Page("05-nha-ban", () => window.Visit("f0"), Normal, Small, Full); Page("05-nha-ban-hop", () => window.Visit("f1")); Page("05-nha-ban-di-vang", () => window.Visit("f4")); Page("05-khong-con", () => window.Visit("zz")); Page("05-ten-dai", () => { People(8); window.Visit("f7"); }); People(5, 1);
        Sheet("06-hoi", () => { People(8, 0, true, 4); return new GuildCard(); }); Sheet("06-hoi-10", () => { People(20, 0, true, 10); return new GuildCard(); }); Sheet("06-hoi-nhieu-ban", () => { People(20, 0, true, 2); return new GuildCard(); }); Sheet("06-hoi-moi", () => { People(5, 0, true, 0, 2); return new GuildCard(); }); Sheet("06-hoi-trong", () => { People(5); return new GuildCard(); });
        Sheet("06-lap-hoi", () => new GuildCard.Founding(null)); Sheet("06-sua-hoi", () => { People(8, 0, true, 4); return new GuildCard.Founding(Guests.Cloud.Guild); }); Sheet("06-ho", () => new GuildCard.Crying(Guests.Cloud.Guild)); People(5, 1);
        Sheet("07-nhan", () => new Write("f0", "Linh")); Sheet("07-nhan-anh", () => new Write("f0", "Linh"), w => ((Write)w).Put(Snap.Read(Photo(1)))); Sheet("07-nhan-het", () => new Write(null, "tất cả bạn bè"));
        Sheet("07-tang-ca", () => new Give("f2", "Hà")); Sheet("07-tang-do", () => new Give("f2", "Hà"), w => Press(w, "Tặng đồ")); Sheet("07-tang-ban-cu", () => new Give("f0", "Linh")); Sheet("07-anh", () => new Photo("x", "Linh", "Hôm nay gặp bạch tuộc", Photo(0)));
        Page("08-cau-ca", () => { Fishing.On = true; window.Open(Tab.Fish); }, Normal, Small, Full); Page("08-sau-hon", () => { window.Open(Tab.Fish); Press(window, "Xem thêm cá"); Check(FishPage.Depths.SelectMany(d => d).Distinct().Count() == Species.All.Length + Species.Giants.Length, "every kind swims somewhere"); }); Fishing.On = false;
        Page("08-het-luot", () => { typeof(Account).GetProperty("Left").SetValue(null, 0, null); window.Open(Tab.Fish); }); typeof(Account).GetProperty("Left").SetValue(null, 12, null); Page("08-chua-gap", () => { Fishing.Game.Book.Clear(); window.Open(Tab.Fish); }); typeof(Account).GetProperty("Left").SetValue(null, 88, null); Bag();
        var g = Fishing.Game; Check(Closet.Shelf().Count == 7 && Closet.Shelf().Skip(1).All(g.Owned.Contains) && ShopPage.Shelf().All(w => !g.Owned.Contains(w.Kind)) && ShopPage.Shelf().Count + 6 == Wardrobe.All.Length, "what I have is in the closet, all the rest in the shop"); Check(!ShopPage.Shelf().SkipWhile(w => g.Enough(w)).Any(w => g.Enough(w)), "what I can pay comes first");
        var cam = Program.Coats[1]; cam.Clothes = Outfit.Chef; cam.Changed();
        Page("09-tu-do", () => window.Edit(cam, true), Normal, Small, Full);
        Page("10-long", () => window.Edit(cam));
        Page("10-long-tam-the", () => { cam.Fur = Fur.Calico; cam.Changed(); window.Edit(cam); });
        Page("11-mat", () => Press(window, "Mắt")); Page("12-phu-kien", () => { Press(window, "Phụ kiện"); Press(window, "Nơ"); }); cam.Fur = Fur.Patches; cam.Extra = Extra.None; cam.Changed();
        Page("09-cho", () => { var dog = Art.Dog; Program.Coats.Add(dog); Program.Counts = Program.Counts.Concat(new[] { 1 }).ToArray(); window.Edit(dog, true); }); Cats(4); cam = Program.Coats[1];
        Page("13-cua-hang", () => window.Open(Tab.Shop), Normal, Small, Full);
        Page("13-cua-hang-hoi", () => { window.Open(Tab.Shop); var b = Inside(window).OfType<Button>().First(x => AutomationProperties.GetName(x).StartsWith("Đổi ")); Press(window, AutomationProperties.GetName(b)); Check(((TextBlock)b.Content).Text == "Đổi thật?" && g.Owned.Count == 6, "the first click only asks"); });
        Page("13-cua-hang-trang-2", () => { window.Open(Tab.Shop); Press(window, "Xem thêm đồ"); });
        Page("09-du-do", () => { foreach (var w in Wardrobe.All) g.Owned.Add(w.Kind); window.Edit(cam, true); }); Page("13-het-hang", () => window.Open(Tab.Shop));
        Page("10-xoa-meo", () => { window.Edit(cam); var bin = Find<Button>(window, "Xoá Cam"); double w = bin.ActualWidth, h = bin.ActualHeight; Press(window, "Xoá Cam"); Check(Program.Coats.Contains(cam) && Find<Button>(window, "Xoá thật? Xoá Cam") == bin && bin.ActualWidth >= w && bin.ActualHeight >= h, "asks first, and the mouse is still on it"); });
        Page("09-30-meo", () => { Cats(30); window.Edit(Program.Coats[22], true); }); Cats(4); Bag();
        Page("13-chua-dang-nhap", () => { Set(null, typeof(Account), "session", null); Guests.Alone = true; window.Open(Tab.Shop); }); Page("09-chua-dang-nhap", () => window.Open(Tab.Closet)); Page("08-chua-dang-nhap", () => window.Open(Tab.Fish)); Set(null, typeof(Account), "session", "x"); Guests.Alone = false;
        Page("14-nha-minh", () => window.Open(Tab.Home), Normal, Small, Full); Page("14-chon-meo", () => { window.Open(Tab.Home); Press(window, "Cam"); }); Page("14-co-hoi", () => { People(8, 0, true, 4); window.Open(Tab.Home); }); People(5, 1);
        Page("14-sao-trang-2", () => { Cats(9); Guests.Online = false; window.Open(Tab.Home); Press(window, "Xem thêm mèo"); var star = Inside(window).OfType<Button>().First(b => AutomationProperties.GetName(b).EndsWith("đại diện cho bạn")); string who = AutomationProperties.GetName(star).Substring(4).Replace(" đại diện cho bạn", ""); Press(window, AutomationProperties.GetName(star)); Check(Guests.MyCat == who && Find<Button>(window, "Sửa " + who) != null, "the one with the star stays in the middle"); }); Cats(4); Guests.Online = true;
        Page("14-1-meo", () => { Cats(1); window.Open(Tab.Home); }); Page("14-30-meo", () => { Cats(30); window.Open(Tab.Home); int n = 1; while (Find<Button>(window, "Xem thêm mèo") != null && n < 20) { Press(window, "Xem thêm mèo"); n++; } Check(n == 8 && Find<Button>(window, "Thêm mèo mới") == null, "30 cats are on 8 pages and there is no room for more"); }); Cats(4);
        Sheet("15-chup-anh", () => new Studio(Guests.MyCoat)); Sheet("15-xoa-phong", () => new Studio(Program.Coats[1]), w => { Press(w, "Xoá phông"); Press(w, "Cận mặt"); }); Sheet("15-mot-minh", () => { People(0); return new Studio(Program.Coats[1]); }); People(5, 1);
        Page("16-cai-dat", () => window.Open(Tab.Settings), Normal, Small, Full); Page("16-co-ban-moi", () => { Updater.Ready = true; Updater.State = "Bản mới lạ quá, không tải nha"; People(0); window.Open(Tab.Settings); }); Updater.Ready = false; Updater.State = "Cập nhật"; People(5, 1);
        Page("16-tai-khoan", () => { typeof(Account).GetProperty("Sessions").SetValue(null, 3, null); window.Open(Tab.Settings); Press(window, "Tài khoản"); Check(Find<Button>(window, "Đăng xuất máy khác") != null, "the other computers can be signed out"); });
        Page("16-xoa-tai-khoan", () => { typeof(Account).GetProperty("Sessions").SetValue(null, 1, null); window.Open(Tab.Settings); Press(window, "Tài khoản"); Press(window, "Xoá tài khoản"); Check(Find<Button>(window, "Xoá thật?") != null && Account.SignedIn, "asks before the account is gone"); });
        Page("17-gio-giac", () => window.Open(Tab.Hours), Normal, Small, Full);
        Page("17-gio-sai", () =>
        {
            window.Open(Tab.Hours); var at = Find<TextBox>(window, "Vào làm"); var was = Scenes.Office.Start; at.Text = "8h3"; Check(at.Background == Ui.Wrong && Scenes.Office.Start == was, "a wrong time is red and the old one stays"); at.Text = "19:00"; Check(at.Background == Ui.Wrong && Scenes.Office.Start == was, "also one that comes after the others"); at.Text = "9h15"; Check(at.Background != Ui.Wrong && Scenes.Office.Start == new TimeSpan(9, 15, 0), "a right one is taken"); at.Text = "25:00";
            foreach (var what in new[] { "Uống nước đi", "Gọi khách hàng lúc ba giờ chiều nay, nhớ mang theo hợp đồng", "Tưới cây", "Đón con" }) { Find<TextBox>(window, "Lời nhắc mới").Text = what; Press(window, "Thêm lời nhắc"); } Press(window, "Nhắc cả cuối tuần");
            Check(Scenes.Office.Reminders.Count == 4 && Scenes.Office.Reminders[3].Text == "Đón con" && Scenes.Office.Reminders[0].Everyday, "four reminders, the first one also at the weekend"); Press(window, "Xoá lời nhắc"); Check(Scenes.Office.Reminders.Count == 3, "one less");
        });
        Page("17-tat", () => { window.Open(Tab.Hours); var on = Find<CheckBox>(window, "Chế độ văn phòng"); on.IsChecked = false; Check(!Scenes.Office.On, "the office is closed"); }); Scenes.Office.On = true;
        foreach (var s in new[] { "", "-dang-cho", "-loi", "-ban-moi" }) { string state = s; Page("18-dang-nhap" + s, () => { Set(null, typeof(Account), "session", null); Guests.Alone = false; typeof(Account).GetProperty("Busy").SetValue(null, state == "-dang-cho", null); typeof(Account).GetProperty("Problem").SetValue(null, state == "-loi" ? "Máy chưa cho đăng nhập, khởi động lại máy rồi thử lại nha" : null, null); Updater.Ready = state == "-ban-moi"; Account.Changed(); }, state == "" ? new[] { Normal, Small, Full } : new[] { Normal }); }
        Set(null, typeof(Account), "session", "x"); typeof(Account).GetProperty("Busy").SetValue(null, false, null); typeof(Account).GetProperty("Problem").SetValue(null, null, null); Updater.Ready = false; Account.Changed(); Guests.Online = true;
        Page("20-offline", () => { Guests.Online = false; window.Open(Tab.Feed); Check(Find<Button>(window, "Bảng tin") == null && Find<Button>(window, "Bạn bè") == null, "offline there is nobody to go to"); }); Guests.Online = true;
    }
}
