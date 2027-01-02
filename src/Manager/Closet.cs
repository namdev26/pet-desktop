using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// One cat, large, on the grass, and what it says. A click shows it in another pose.
class Mirror
{
    static readonly Mood[] Poses = { Mood.Sit, Mood.Walk, Mood.Happy, Mood.Sleep, Mood.Roll };
    readonly Cast cast = new Cast(); readonly Canvas on; readonly double zoom, x, y; readonly Button cat; readonly Grid bubble; readonly TextBlock words = Ui.Wrapped("", 20); int pose; Coat coat; string stood;

    // x, y: between its feet
    public Mirror(Canvas on, double zoom, double x, double y, double head)
    {
        this.on = on; this.zoom = zoom; this.x = x; this.y = y;
        cat = Ui.Thing(null, "Xem dáng khác", () => { pose = (pose + 1) % Poses.Length; stood = null; Show(coat, words.Text); }); Canvas.SetLeft(cat, x - (Art.W / 2 - 44) * zoom); Canvas.SetTop(cat, y - (Art.Floor - 26) * zoom); on.Children.Add(cat);
        words.MaxWidth = 340; words.TextAlignment = TextAlignment.Center; bubble = Ui.Put(on, Ui.Bubble(words), x, head, .5, 1); bubble.IsHitTestVisible = false;
    }
    public void Show(Coat coat, string say)
    {
        words.Text = say ?? ""; bubble.Visibility = Ui.See(words.Text != ""); this.coat = coat;
        if (coat.Look == stood) return; stood = coat.Look; cast.Clear(); cat.Content = Ui.Snug(cast.Add(coat, zoom, Poses[pose], Prop.None, false, cat), zoom);
    }
    public void Calm() { pose = 0; stood = null; }
    public void Tick(double dt) { cast.Tick(dt); }
}

// Everything about how a cat looks: the clothes there are already, the fur, the eyes, and what it wears besides.
class Closet
{
    public readonly View View; public Coat Chosen { get; private set; }
    readonly Canvas body = new Canvas(), faces = new Canvas(), tabs = new Canvas(), board = new Canvas(), name = new Canvas(); readonly Mirror mirror; readonly Pager cats, clothes; readonly Random rnd = new Random();
    int tab; string faced, lined, hung, named; // tab: 0 clothes, 1 fur, 2 eyes, 3 extras
    static readonly string[] Names = { "Trang phục", "Lông", "Mắt", "Phụ kiện" }, Icons = { "shirt", "brush", "eye", "glasses" };

    public Closet()
    {
        mirror = new Mirror(body, 2, 225, 510, 152); body.Children.Add(faces); body.Children.Add(name);
        Ui.Put(body, Ui.Pic("cam", 50, "Chụp ảnh mèo", () => new Studio(Chosen.Copy()).Show(), true), 380, 470);
        var panel = Ui.Panel(null); panel.Width = 570; panel.Height = 508; Ui.Put(body, panel, 450, 88); body.Children.Add(board); body.Children.Add(tabs);
        cats = new Pager(body, 4, 22, 356, 553, 34, "mèo", Sync); clothes = new Pager(body, 9, 430, 990, 340, 48, "đồ", Sync); clothes.Wheel(panel, board); cats.Wheel(faces);
        View = new View { Body = body, Sync = Sync, Tick = mirror.Tick, Shown = () => { if (Chosen == null) Choose(Guests.MyCoat, true); } };
        Fishing.Changed += Sync; Account.Changed += Sync;
    }

    public void Choose(Coat coat, bool dress)
    {
        Chosen = coat; if (dress) tab = 0; else if (tab == 0) tab = coat.IsDog ? 3 : 1;
        if (coat.IsDog && (tab == 1 || tab == 2)) tab = 0;
        cats.At = Program.Coats.IndexOf(coat) / cats.Per; clothes.At = 0; mirror.Calm(); Sync();
    }
    public static List<Outfit> Shelf() { return new[] { Outfit.None }.Concat(Wardrobe.All.Where(w => Fishing.Game.Owned.Contains(w.Kind)).Select(w => w.Kind)).ToList(); }

    void Sync()
    {
        if (!body.IsVisible) return;
        if (Chosen == null || !Program.Coats.Contains(Chosen)) { Choose(Guests.MyCoat, true); return; }
        var worn = Wardrobe.Of(Chosen.Clothes); var bare = Chosen.Copy(); if (tab != 0) { bare.Clothes = Outfit.None; bare.Changed(); } // a hat would hide the bow
        mirror.Show(bare, tab != 0 ? null : AccountCard.Down("Đang mất mạng, đồ có sẵn vẫn mặc được nha") ?? (worn == null ? "Hôm nay mặc gì đây?" : worn.Say));
        // everything only when it looks different, or a button would vanish under the mouse
        var here = cats.Cut(Program.Coats); string look = string.Join("|", here.Select(c => c.Name + c.Look)) + Program.Coats.IndexOf(Chosen);
        if (look != faced) { faced = look; Ui.Anew(faces, () => { for (int i = 0; i < here.Count; i++) { var c = here[i]; Ui.Put(faces, Ui.Thing(Ui.Ringed(new Head(c, 60, Ui.Face(c == Guests.MyCoat ? 1 : Program.Coats.IndexOf(c) * 2), true), c == Chosen), c.Name, () => Choose(c, tab == 0)), 63 + i * 74, 539); } }); }
        look = Chosen.IsDog + "" + tab; if (look != lined) { lined = look; Ui.Anew(tabs, Line); }
        look = tab == 0 ? "" : Program.Coats.IndexOf(Chosen) + "," + Program.Coats.Count; if (look != named) { named = look; name.Children.Clear(); if (tab != 0) Name(); }
        var shelf = tab == 0 && Account.Open ? clothes.Cut(Shelf().Concat(new[] { (Outfit)(-1) }).ToList()) : clothes.Cut(new Outfit[0]); look = tab + Chosen.Look + Account.Open + string.Join(" ", shelf);
        if (look != hung) { hung = look; Ui.Anew(board, () => { if (tab == 1) Fur(); else if (tab == 2) Eyes(); else if (tab == 3) Extras(); else if (Account.Open) Rack(shelf); else Ui.Put(board, AccountCard.Way(), 735, 340, .5, .5); }); }
    }

    void Line()
    {
        double x = 474;
        for (int i = 0; i < 4; i++)
        {
            if (Chosen.IsDog && (i == 1 || i == 2)) continue; int to = i; double size = i == tab ? 66 : 54;
            var b = Ui.Pic(Icons[i], size, Names[i], () => { tab = to; clothes.At = 0; Sync(); }, true); if (i == tab) System.Windows.Automation.AutomationProperties.SetItemStatus(b, "đang mở"); Ui.Put(tabs, b, x + 27 - size / 2, 120 - size); x += 72;
        }
    }

    // ---- clothes ----

    void Rack(List<Outfit> shelf)
    {
        for (int i = 0; i < shelf.Count; i++)
        {
            var o = shelf[i]; var w = Wardrobe.Of(o); double x = 468 + i % 3 * 180, y = 132 + i / 3 * 152; Button b;
            if ((int)o < 0) { Ui.Put(board, Ui.Thing(Ui.Empty(new Icon("shop", 70), 112, 118), "Cửa hàng", () => Program.OpenPage(Tab.Shop)), x + 31, y + 18); continue; } // the way to more of them
            var sample = Chosen.Copy(); sample.Clothes = o; sample.Changed(); bool on = o == Chosen.Clothes;
            b = Ui.Tile(Ui.Sample(sample, .8, on), on, w == null ? "Không mặc gì" : w.Name, () => Dress(Chosen, o)); b.Width = 174; b.Height = 150; b.VerticalContentAlignment = VerticalAlignment.Bottom; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; Ui.Put(board, b, x, y);
        }
    }

    // the fish a thing costs: green when there are enough
    public static void Price(KeyValuePair<string, int>[] price, Panel into)
    {
        foreach (var p in price)
        {
            int have = Fishing.Game.Stock(p.Key); var n = Ui.Text(p.Value.ToString(), 18, have >= p.Value ? Ui.Good : Ui.Bad); n.FontWeight = FontWeights.Bold;
            var one = new StackPanel { Width = 54, ToolTip = p.Key + ": cần " + p.Value + ", có " + have, Background = Brushes.Transparent }; one.Children.Add(Drawn.Fish(Species.Find(p.Key), 46, 32)); one.Children.Add(n); into.Children.Add(one);
        }
    }

    public static void Dress(Coat coat, Outfit o)
    {
        if (coat.Clothes == o) return; coat.Clothes = o; coat.Changed();
        Program.CoatChanged();
        Guests.Save(); // friends see it as well
        if (o != Outfit.None)
        {
            var c = Program.cats.FirstOrDefault(x => x.Coat == coat && x.Mind.Free);
            if (c != null) { c.Mind.Stay(Mood.Happy, 4, null); if (!c.Coat.IsDog) c.Mind.Tell(Wardrobe.Of(o).Say, 6); }
        }
        Fishing.Keep(); // draws this page anew
    }

    // ---- fur, eyes, extras ----

    void Changed() { Chosen.Changed(); Program.CoatChanged(); Guests.Changed(); Sync(); }

    void Choice(Action<Coat> with, bool on, string what, double zoom, double x, double y, double w, double h)
    {
        var sample = Chosen.Copy(); with(sample); sample.Clothes = Outfit.None; sample.Changed(); var b = Ui.Tile(Ui.Sample(sample, zoom, false), on, what, () => { with(Chosen); Changed(); });
        b.Width = w; b.Height = h; b.VerticalContentAlignment = VerticalAlignment.Bottom; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; Ui.Put(board, b, x, y);
    }
    void Fur()
    {
        var furs = new[] { "Một màu", "Khoang", "Khoang lệch", "Tam thể", "Vằn" }; for (int i = 0; i < 5; i++) { var f = (Fur)i; Choice(c => c.Fur = f, f == Chosen.Fur, furs[i], .67, 466 + i * 107, 134, 106, 130); }
        var rows = new List<Action<double, double>>(); Action<string, string, Color, Action<Color>> row = (icon, what, now, set) => rows.Add((y, size) => { Ui.Put(board, new Icon(icon, 62, false, icon == "brush" ? null : new SolidColorBrush(now)), 474, y + size - 25); Ui.Put(board, Editor.Dots(what, Coat.FurColors, now, c => { set(c.Value); Changed(); }, size), 556, y); });
        row("brush", "Màu lông", Chosen.Base, c => Chosen.Base = c); if (Chosen.Fur != global::Fur.Plain) row("patch", "Màu khoang", Chosen.A, c => Chosen.A = c); if (Chosen.Fur == global::Fur.Calico) row("patch", "Màu khoang thứ hai", Chosen.B, c => Chosen.B = c);
        double high = rows.Count == 3 ? 104 : 142, dot = rows.Count == 3 ? 34 : 40;
        for (int i = 0; i < rows.Count; i++) { if (i > 0) Dotted(286 + i * high - 14); rows[i](288 + i * high, dot); }
    }
    void Dotted(double y) { var line = Ui.Dotted(); line.Width = 530; Ui.Put(board, line, 470, y); }
    void Eyes()
    {
        var all = new Color?[] { null }.Concat(Coat.EyeColors.Select(c => (Color?)Art.C(c))).ToList(); bool own = !all.Contains(Chosen.Iris);
        for (int i = 0; i < 9; i++)
        {
            bool other = i == 8; Color? eye = other ? Chosen.Iris : all[i]; var sample = Chosen.Copy(); sample.Iris = eye; sample.Clothes = Outfit.None; sample.Changed(); var face = new Grid(); face.Children.Add(other && !own ? (UIElement)Ui.Empty(new Icon("plus", 44), 118, 118) : new Head(sample, 124, "#CDEAF5"));
            var b = Ui.Tile(face, other ? own : eye == Chosen.Iris, other ? "Màu mắt khác" : i == 0 ? "Mắt tự nhiên" : "Màu mắt " + Coat.EyeColors[i - 1], () => { if (!other) { Chosen.Iris = eye; Changed(); return; } var c = Editor.Ask(Chosen.Iris); if (c != null) { Chosen.Iris = c; Changed(); } });
            if (i > 0 && !other) b.ToolTip = null; b.Width = 174; b.Height = 146; Ui.Put(board, b, 468 + i % 3 * 180, 138 + i / 3 * 150);
        }
    }
    void Extras()
    {
        var extras = new[] { "Không có", "Vòng cổ", "Nơ", "Kính", "Vương miện" }; for (int i = 0; i < 5; i++) { var x = (Extra)i; Choice(c => c.Extra = x, x == Chosen.Extra, extras[i], .88, 468 + i % 3 * 180, 134 + i / 3 * 168, 174, 164); }
        if (Chosen.Extra != Extra.None) { Dotted(482); Ui.Put(board, Editor.Dots("Màu phụ kiện", Coat.ExtraColors, Chosen.ExtraColor, c => { Chosen.ExtraColor = c.Value; Changed(); }, 44, 9), 735, 540, .5, .5); }
    }

    // The name, all by chance, and away with it.
    void Name()
    {
        var coat = Chosen; var field = new TextBox { Style = (Style)Ui.Look["Plain"], Text = coat.Name, MaxLength = 14, FontSize = 22, MinWidth = 50, ToolTip = "Tên mèo" }; System.Windows.Automation.AutomationProperties.SetName(field, "Tên mèo");
        var plate = new Border { Background = Ui.Plate, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thick), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 4, 10, 6), Cursor = Cursors.IBeam, Child = Ui.Row(6, field, new Icon("pen", 28)) }; plate.MouseLeftButtonUp += delegate { field.Focus(); field.SelectAll(); };
        field.TextChanged += delegate
        {
            string n = field.Text.Trim(); plate.Background = n == "" ? Ui.Wrong : Ui.Plate; if (n == "") return;
            bool me = Guests.MyCoat == coat; // the one friends see is remembered by its name
            coat.Name = n; Program.SaveHerd(); if (me) { Guests.MyCat = n; Guests.Save(); }
        };
        field.KeyDown += (s, e) => { if (e.Key == Key.Enter) Keyboard.ClearFocus(); };
        Ui.Put(name, plate, 225, 112, .5); if (coat.IsDog) return; // it stays as it is, and there is no second one
        Ui.Put(name, Ui.Pic("dice", 54, "Ngẫu nhiên", () => { coat.Shuffle(rnd); Changed(); }, true), 390, 138, .5, .5);
        var bin = Ui.Twice(new Icon("bin", 46, true), "Xoá thật?", "Xoá " + coat.Name, () => { Program.RemoveCoat(coat); Chosen = null; Program.OpenPage(Tab.Home); }); bin.IsEnabled = Program.Coats.Count > 1; Ui.Put(name, bin, 62, 138, .5, .5);
    }
}
