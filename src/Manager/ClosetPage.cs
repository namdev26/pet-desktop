using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Everything about how a cat looks: clothes to try on and to pay with fish, the fur, the eyes, and what it wears besides.
class Closet
{
    public readonly View View;
    readonly StackPanel left = new StackPanel(), right = new StackPanel(), card = new StackPanel(), cats = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Grid mirror = new Grid { Height = 300 }; readonly ContentControl stand = new ContentControl { Focusable = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 24) };
    readonly StackPanel rack = new StackPanel(), looks = new StackPanel(); readonly ContentControl tabs = new ContentControl { Focusable = false }; readonly UIElement clothes;
    readonly Cast cast = new Cast(); readonly TextBlock note = Manager.Hint(""); readonly Random rnd = new Random();
    static readonly Mood[] Poses = { Mood.Sit, Mood.Walk, Mood.Happy, Mood.Sleep, Mood.Roll };
    int pose, tab; // tab: 0 clothes, 1 fur, 2 eyes, 3 extras
    Coat chosen; Outfit trying; string stood, hung, looked, carded, lined; string wrong = ""; bool asking; // wrong: why it could not be bought. asking: there is no answer yet

    public Closet()
    {
        var pose_ = new Button { Style = (Style)Manager.Look["Bare"], Content = stand, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, ToolTip = "Xem dáng khác", Background = Brushes.Transparent };
        AutomationProperties.SetName(pose_, "Xem dáng khác"); pose_.Click += delegate { pose = (pose + 1) % Poses.Length; stood = null; Sync(); };
        mirror.Children.Add(new Lake(1150, .08)); mirror.Children.Add(pose_);
        var shoot = new StackPanel { Orientation = Orientation.Horizontal }; shoot.Children.Add(new OldIcon("camera", 20)); var word = Manager.Text("Chụp", 13.5, true); word.Margin = new Thickness(6, 0, 0, 1); shoot.Children.Add(word);
        var photo = Manager.Press(shoot, Brushes.White, "Chụp ảnh mèo", () => new Studio(Dressed()).Show()); photo.ToolTip = "Lưu ảnh nét cao, hoặc đăng cho bạn bè xem"; photo.Padding = new Thickness(10, 3, 11, 4); photo.HorizontalAlignment = HorizontalAlignment.Right; photo.VerticalAlignment = VerticalAlignment.Top; photo.Margin = new Thickness(0, 10, 10, 0); mirror.Children.Add(photo);
        left.Children.Add(mirror);
        // many cats: this line is scrolled by itself
        var line = new ScrollViewer { Content = cats, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Margin = new Thickness(0, 8, 0, 8) }; line.PreviewMouseWheel += (s, e) => { if (line.ScrollableWidth <= 0) return; line.ScrollToHorizontalOffset(line.HorizontalOffset - e.Delta); e.Handled = true; }; left.Children.Add(line);
        var box = Manager.Group(card, 0); box.Padding = new Thickness(13, 11, 13, 11); left.Children.Add(box);

        note.Margin = new Thickness(3, 0, 0, 10); var shop = new StackPanel(); shop.Children.Add(note); shop.Children.Add(rack); clothes = AccountCard.Guard(shop);
        right.Children.Add(tabs); right.Children.Add(clothes); right.Children.Add(looks);

        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); var a = Manager.Scroll(null); var b = Manager.Scroll(null); Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b); var both = new StackPanel();
        Action<bool> fit = slim =>
        {
            a.Content = b.Content = null; both.Children.Clear(); left.Width = slim ? double.NaN : 300; left.Margin = new Thickness(0, 0, slim ? 6 : 10, 14); right.Margin = new Thickness(slim ? 0 : 8, 0, 6, 14); mirror.Height = slim ? 230 : 300;
            if (slim) { both.Children.Add(left); both.Children.Add(right); b.Content = both; } else { a.Content = left; b.Content = right; }
        };
        Manager.Fitted += fit; fit(Manager.Slim);

        View = new View { Title = "Tủ đồ", Body = g, Sync = Sync, Tick = cast.Tick, Shown = () => { wrong = ""; if (chosen == null) Choose(Guests.MyCoat, true); hung = null; } };
        Fishing.Changed += Sync; Account.Changed += Sync;
    }

    public void Choose(Coat coat, bool dress)
    {
        bool same = coat == chosen; chosen = coat; wrong = "";
        if (dress) tab = 0; else if (tab == 0) tab = coat.IsDog ? 3 : 1;
        if (coat.IsDog && (tab == 1 || tab == 2)) tab = 0;
        if (!same || dress) trying = coat.Clothes != Outfit.None ? coat.Clothes : Shelf().First().Kind;
        looked = stood = carded = lined = null; pose = 0; Sync();
    }
    Coat Dressed() { var c = chosen.Copy(); if (tab == 0) c.Clothes = trying; return c; }
    static System.Collections.Generic.IEnumerable<Wardrobe> Shelf() { var g = Fishing.Game; return Wardrobe.All.OrderBy(w => g.Owned.Contains(w.Kind) ? 0 : g.Enough(w) ? 1 : 2); }

    void Sync()
    {
        if (!View.Body.IsVisible) return;
        if (chosen == null || !Program.Coats.Contains(chosen)) { Choose(Guests.MyCoat, true); return; }
        // everything only when it looks different, or a button would vanish under the mouse
        string look = Dressed().Look + pose; if (look != stood) { stood = look; cast.Clear(); stand.Content = cast.Add(Dressed(), 1.2, Poses[pose], Prop.None, false, mirror); }
        look = chosen.IsDog + "" + tab; if (look != lined) { lined = look; Line(); }
        look = string.Join("|", Program.Coats.Select(c => c.Name + c.Look)) + Program.Coats.IndexOf(chosen);
        if (look != looked)
        {
            looked = look; cats.Children.Clear();
            foreach (var coat in Program.Coats)
            {
                var one = coat; bool on = coat == chosen;
                var b = Manager.Press(new Head(coat, 38, on ? "#FFF3CC" : "#D6ECFF"), on ? Manager.Yellow : Brushes.Transparent, "Chọn " + coat.Name, () => Choose(one, tab == 0)); b.ToolTip = coat.Name; b.Padding = new Thickness(3); b.Margin = new Thickness(1, 0, 1, 0); b.BorderBrush = on ? Manager.Ink : Brushes.Transparent; cats.Children.Add(b);
            }
        }
        clothes.Visibility = Manager.See(tab == 0); looks.Visibility = Manager.See(tab != 0);
        if (tab == 0) { Rack(); Pay(); } else { Name(); if (looks.Children.Count == 0) Paint(); }
    }

    void Line()
    {
        looks.Children.Clear(); carded = null;
        var names = chosen.IsDog ? new[] { "Trang phục", "Phụ kiện" } : new[] { "Trang phục", "Lông", "Mắt", "Phụ kiện" };
        tabs.Content = Manager.Tabs("closet", names, chosen.IsDog && tab == 3 ? 1 : tab, i => { tab = chosen.IsDog && i == 1 ? 3 : i; wrong = ""; Sync(); });
    }

    // ---- clothes ----

    void Rack()
    {
        var g = Fishing.Game;
        note.Text = wrong != "" ? wrong : AccountCard.Down("Đang mất mạng, có mạng lại mới đổi đồ được nha") ?? ""; note.Visibility = Manager.See(note.Text != "");
        string look = chosen.Look + trying + Program.Coats.IndexOf(chosen) + string.Join(" ", g.Owned) + string.Join(" ", Wardrobe.All.Select(w => g.Enough(w))); if (look == hung) return;
        hung = look; rack.Children.Clear(); var tiles = Manager.Tiles(138, 2); rack.Children.Add(tiles);
        foreach (var w in Shelf())
        {
            var one = w; bool mine = g.Owned.Contains(w.Kind), on = w.Kind == trying, worn = chosen.Clothes == w.Kind; var sample = chosen.Copy(); sample.Clothes = w.Kind;
            var inside = new StackPanel(); inside.Children.Add(new Portrait(.56) { Coat = sample, On = true, Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center });
            var name = Manager.Text(w.Name, 13, true); name.TextTrimming = TextTrimming.CharacterEllipsis; inside.Children.Add(name);
            var state = Manager.Text(worn ? "Đang mặc" : mine ? "Của bạn" : g.Enough(w) ? "Đủ cá, đổi được" : "Còn thiếu cá", 11.5, true); state.Foreground = worn || !mine && g.Enough(w) ? Palette.Brush("#2F7D45") : Manager.Quiet; inside.Children.Add(state);
            var b = Manager.Press(inside, on ? Manager.Lit : Brushes.White, "Thử " + w.Name, () => { trying = one.Kind; wrong = ""; Sync(); }); b.ToolTip = w.Say; b.Padding = new Thickness(2, 2, 2, 8); b.Margin = new Thickness(4, 0, 4, 8); b.BorderBrush = on ? Manager.Ink : Manager.Edge; if (on) b.BorderThickness = new Thickness(2);
            tiles.Children.Add(b);
        }
    }

    // What the one in the mirror costs, and the one button for it.
    void Pay()
    {
        var g = Fishing.Game; var w = Wardrobe.Of(trying); bool mine = g.Owned.Contains(trying), on = chosen.Clothes == trying, enough = g.Enough(w), up = !Account.Ready || Account.Up;
        string look = "clothes" + trying + mine + on + asking + up + Account.Open + string.Join(" ", w.Price.Select(p => g.Stock(p.Key))); if (look == carded) return;
        carded = look; card.Children.Clear(); card.Children.Add(Manager.Text(w.Name, 16, true));
        var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 50, Margin = new Thickness(0, 5, 0, 8) };
        if (mine) { var say = Manager.Hint(w.Say); say.MaxWidth = 250; say.TextAlignment = TextAlignment.Center; say.VerticalAlignment = VerticalAlignment.Center; price.Children.Add(say); } else Price(w.Price, price);
        card.Children.Add(price);
        Button b = null; bool sure = false;
        if (!Account.Open) { card.Children.Add(Manager.Big("Đăng nhập", "Đăng nhập", Program.AskWho)); return; } // clothes need an account
        b = Manager.Big(on ? "Cởi ra" : mine ? "Mặc" : asking ? "Đang đổi..." : enough ? "Đổi" : "Chưa đủ cá", (on ? "Cởi " : mine ? "Mặc " : "Đổi ") + w.Name, () =>
        {
            if (!mine)
            {
                if (!sure) { sure = true; ((TextBlock)b.Content).Text = "Đổi thật?"; return; } // the fish are gone then
                if (Account.Ready) { Ask(w); return; }
                if (!g.Buy(w)) return;
            }
            Dress(on ? Outfit.None : w.Kind, w);
        });
        b.IsEnabled = mine || enough && !asking && up; card.Children.Add(b);
    }

    public static void Price(System.Collections.Generic.KeyValuePair<string, int>[] price, Panel into)
    {
        foreach (var p in price)
        {
            var one = new StackPanel { Width = price.Length > 3 ? 43 : 56, ToolTip = p.Key };
            one.Children.Add(new FishPage.Picture(.44) { Kind = Species.Find(p.Key), Known = true, HorizontalAlignment = HorizontalAlignment.Center });
            int have = Fishing.Game.Stock(p.Key);
            var n = Manager.Text(Math.Min(have, p.Value) + "/" + p.Value, 12, true); n.Foreground = have >= p.Value ? Palette.Brush("#3F9A56") : Manager.Quiet;
            one.Children.Add(n);
            into.Children.Add(one);
        }
    }

    void Ask(Wardrobe w)
    {
        var who = chosen; asking = true; wrong = "";
        Account.Buy(w.Kind, no =>
        {
            asking = false; wrong = no ?? "";
            if (no == null && chosen == who) Dress(w.Kind, w); else Sync();
        });
        Sync();
    }

    void Dress(Outfit o, Wardrobe w)
    {
        chosen.Clothes = o; chosen.Changed();
        Program.CoatChanged();
        Guests.Save(); // friends see it as well
        if (o != Outfit.None)
        {
            var c = Program.cats.FirstOrDefault(x => x.Coat == chosen && x.Mind.Free);
            if (c != null) { c.Mind.Stay(Mood.Happy, 4, null); if (!c.Coat.IsDog) c.Mind.Tell(w.Say, 6); }
        }
        Fishing.Keep(); // draws this page anew
    }

    // ---- fur, eyes, extras ----

    void Changed() { chosen.Changed(); Program.CoatChanged(); Guests.Changed(); looks.Children.Clear(); Sync(); }

    void Paint()
    {
        Action<UIElement> add = e => looks.Children.Add(Manager.Group(e, 10));
        if (tab == 1)
        {
            var fur = new StackPanel(); fur.Children.Add(Manager.Heading("Kiểu lông"));
            fur.Children.Add(Editor.Pictures(chosen, Enum.GetValues(typeof(Fur)).Cast<Fur>().Where(f => f != Fur.Dog), new[] { "Một màu", "Khoang", "Khoang lệch", "Tam thể", "Vằn" }, f => f == chosen.Fur, (c, f) => c.Fur = f, Changed)); add(fur);
            var colours = new StackPanel();
            Colours(colours, "Màu lông", Coat.FurColors, chosen.Base, c => chosen.Base = c.Value);
            if (chosen.Fur != Fur.Plain) Colours(colours, "Màu khoang", Coat.FurColors, chosen.A, c => chosen.A = c.Value);
            if (chosen.Fur == Fur.Calico) Colours(colours, "Màu khoang thứ hai", Coat.FurColors, chosen.B, c => chosen.B = c.Value);
            add(colours);
        }
        if (tab == 2) { var eyes = new StackPanel(); Colours(eyes, "Màu mắt", Coat.EyeColors, chosen.Iris, c => chosen.Iris = c, true); add(eyes); }
        if (tab == 3)
        {
            var extra = new StackPanel(); extra.Children.Add(Manager.Heading("Phụ kiện"));
            extra.Children.Add(Editor.Pictures(chosen, Enum.GetValues(typeof(Extra)).Cast<Extra>(), new[] { "Không có", "Vòng cổ", "Nơ", "Kính", "Vương miện" }, x => x == chosen.Extra, (c, x) => c.Extra = x, Changed));
            if (chosen.Extra != Extra.None) Colours(extra, "Màu phụ kiện", Coat.ExtraColors, chosen.ExtraColor, c => chosen.ExtraColor = c.Value); add(extra);
        }
    }
    void Colours(Panel into, string what, string[] palette, Color? now, Action<Color?> set, bool none = false)
    {
        var head = Manager.Heading(what); head.Margin = new Thickness(0, into.Children.Count > 0 ? 12 : 0, 0, 2); into.Children.Add(head); into.Children.Add(Editor.Dots(what, palette, now, c => { set(c); Changed(); }, none));
    }

    // The name, all by chance, and away with it.
    void Name()
    {
        string look = "looks" + Program.Coats.IndexOf(chosen) + (Program.Coats.Count > 1); if (look == carded) return;
        carded = look; card.Children.Clear(); var coat = chosen;
        var name = new TextBox { Text = coat.Name, MaxLength = 14, FontSize = 16, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 9), ToolTip = "Tên mèo" }; AutomationProperties.SetName(name, "Tên mèo");
        name.TextChanged += delegate
        {
            string n = name.Text.Trim(); name.Background = n == "" ? Palette.Brush("#FFD9D6") : Brushes.White; if (n == "") return;
            bool me = Guests.MyCoat == coat; // the one friends see is remembered by its name
            coat.Name = n; Program.SaveHerd(); if (me) { Guests.MyCat = n; Guests.Save(); }
        };
        card.Children.Add(name); if (coat.IsDog) return; // it stays as it is, and there is no second one
        var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        var dice = FriendsPage.Button("Ngẫu nhiên", Brushes.White, () => { coat.Shuffle(rnd); Changed(); }); dice.Margin = new Thickness(0, 0, 4, 0);
        Button drop = null; bool sure = false;
        drop = FriendsPage.Button("Xoá mèo", Brushes.White, () => { if (!sure) { sure = true; ((TextBlock)drop.Content).Text = "Xoá thật?"; drop.Background = Palette.Brush("#FFD9D6"); return; } Program.RemoveCoat(coat); chosen = null; Program.OpenPage(Tab.Home); }, "Xoá " + coat.Name); drop.Margin = new Thickness(4, 0, 0, 0); drop.IsEnabled = Program.Coats.Count > 1;
        row.Children.Add(dice); row.Children.Add(drop); card.Children.Add(row);
    }
}
