using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The page where fish become clothes, and any cat puts them on.
class ClosetPage
{
    public static UIElement Make() { return new ClosetPage().page; }

    readonly StackPanel page = Manager.Page("Tủ đồ");
    readonly WrapPanel cats = new WrapPanel { Margin = new Thickness(-3, -4, -3, 12) }, clothes = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
    Coat chosen;
    string drawn;

    ClosetPage()
    {
        page.Children.Add(cats); page.Children.Add(clothes);
        page.IsVisibleChanged += delegate { drawn = null; Draw(); };
        Fishing.Changed += Draw;
    }

    void Draw()
    {
        if (!page.IsVisible) return;
        if (chosen == null || !Program.Coats.Contains(chosen)) chosen = Guests.MyCoat;
        var g = Fishing.Game;
        // only when something looks different, or a button would vanish under the mouse
        string look = chosen.Name + string.Join("|", Program.Coats.Select(c => c.Name + c.Look)) + string.Join(" ", g.Owned) + string.Join(" ", Species.All.Select(s => g.Stock(s.Name)));
        if (look == drawn) return;
        drawn = look;

        cats.Children.Clear();
        foreach (var coat in Program.Coats)
        {
            var one = coat;
            var b = Manager.Press(new Portrait(.29) { Coat = coat, On = true, Rig = new Rig(2) }, coat == chosen ? Manager.Lit : Brushes.White, "Chọn " + coat.Name, () => { chosen = one; Draw(); });
            b.Margin = new Thickness(3); b.ToolTip = coat.Name;
            if (coat == chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            cats.Children.Add(b);
        }
        clothes.Children.Clear();
        foreach (var w in Wardrobe.All.OrderBy(w => g.Owned.Contains(w.Kind) ? 0 : g.Enough(w) ? 1 : 2)) clothes.Children.Add(Card(w));
    }

    public static void Price(Wardrobe w, Panel into)
    {
        foreach (var p in w.Price)
        {
            var one = new StackPanel { Width = w.Price.Length > 3 ? 43 : 56, ToolTip = p.Key };
            one.Children.Add(new FishPage.Picture(.44) { Kind = Species.Find(p.Key), Known = true, HorizontalAlignment = HorizontalAlignment.Center });
            int have = Fishing.Game.Stock(p.Key);
            var n = Manager.Text(Math.Min(have, p.Value) + "/" + p.Value, 12, true); n.Foreground = have >= p.Value ? Manager.Paint("#3F9A56") : Manager.Quiet;
            one.Children.Add(n);
            into.Children.Add(one);
        }
    }

    UIElement Card(Wardrobe w)
    {
        var g = Fishing.Game;
        bool mine = g.Owned.Contains(w.Kind), on = chosen.Clothes == w.Kind, enough = g.Enough(w);
        var sample = chosen.Copy(); sample.Clothes = w.Kind;
        var inside = new StackPanel();
        inside.Children.Add(new Portrait(.68) { Coat = sample, On = true, Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center });
        inside.Children.Add(Manager.Text(w.Name, 15, true));
        var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 50, Margin = new Thickness(0, 4, 0, 6) };
        if (mine) { var say = Manager.Hint(w.Say); say.TextAlignment = TextAlignment.Center; say.VerticalAlignment = VerticalAlignment.Center; price.Children.Add(say); say.MaxWidth = 160; }
        else Price(w, price);
        inside.Children.Add(price);
        Button b = null; bool sure = false;
        b = Manager.Press(Manager.Text(on ? "Cởi ra" : mine ? "Mặc" : "Đổi", 14, true), on || !mine && !enough ? Brushes.White : Manager.Yellow, (on ? "Cởi " : mine ? "Mặc " : "Đổi ") + w.Name, () =>
        {
            if (!mine)
            {
                if (!sure) { sure = true; ((TextBlock)b.Content).Text = "Đổi thật?"; return; } // the fish are gone then
                if (!g.Buy(w)) return;
            }
            Dress(on ? Outfit.None : w.Kind, w);
        });
        b.IsEnabled = mine || enough; b.Padding = new Thickness(0, 7, 0, 7);
        inside.Children.Add(b);
        return new Border { Child = inside, Width = 190, Background = on ? Manager.Lit : Brushes.White, BorderBrush = on ? Manager.Yellow : Manager.Paint("#EADCC6"), BorderThickness = new Thickness(on ? 2 : 1.5), CornerRadius = new CornerRadius(18), Padding = new Thickness(10, 4, 10, 12), Margin = new Thickness(6, 0, 6, 12), ToolTip = mine ? null : w.Say };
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
}

// Fish for a friend, out of my own bucket, or clothes paid with them.
class Give : Window
{
    readonly string id, name;
    readonly WrapPanel fish = new WrapPanel { Width = 480 };
    readonly TextBlock many = Manager.Text("", 17, true), note = Manager.Hint(""), hurdle = Manager.Text("", 14, true);
    readonly Button go;
    readonly DockPanel row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 12, 0, 0) };
    readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
    readonly List<UIElement> counting = new List<UIElement>(); // only for fish
    Species chosen; int n = 1;
    bool clothes, sure; Wardrobe suit; // sure: asked once already, the fish are gone after that

    public static void Open(string id, string name) { new Give(id, name).Show(); }

    // Why no fish can go there right now, or null.
    string Hurdle()
    {
        if (!Guests.Cloud.Connected) return "Đang mất mạng, chờ chút nha.";
        if (clothes ? !Guests.CanDress(id) : !Guests.CanTake(id)) return name + " còn bản cũ, chưa nhận " + (clothes ? "đồ" : "cá") + " được. Nhắn họ bấm Cập nhật nha.";
        if (clothes) return null;
        if (Species.All.All(s => Fishing.Game.Stock(s.Name) == 0)) return "Kho chưa có cá. Vào Câu cá, bật Đi câu trước nha.";
        return null;
    }

    Give(string id, string name)
    {
        this.id = id; this.name = name;
        Title = "Tặng quà " + name; FontFamily = new FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        var all = new StackPanel { Margin = new Thickness(16) };
        all.Children.Add(new ScrollViewer { Content = fish, MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        hurdle.TextWrapping = TextWrapping.Wrap; hurdle.MaxWidth = 440; hurdle.HorizontalAlignment = HorizontalAlignment.Left; all.Children.Insert(0, hurdle); all.Children.Insert(0, tabs);
        many.Width = 46; many.TextAlignment = TextAlignment.Center;
        counting.AddRange(new UIElement[] { Small("−", "Bớt một con", () => n--), many, Small("+", "Thêm một con", () => n++), Small("Hết", "Cho hết", () => n = Angler.Largest) }); foreach (var c in counting) row.Children.Add(c);
        go = Manager.Press(Manager.Text("Tặng", 14, true), Manager.Yellow, "Tặng", Hand); go.Padding = new Thickness(22, 7, 22, 7);
        DockPanel.SetDock(go, Dock.Right); row.Children.Add(go);
        note.Margin = new Thickness(12, 0, 0, 0); note.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(note);
        all.Children.Add(row);
        Content = all;
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += delegate { Activate(); };
        Action again = Draw;
        Fishing.Changed += again; Guests.Changed += again; Closed += delegate { Fishing.Changed -= again; Guests.Changed -= again; };
        Draw();
    }

    Button Small(string label, string what, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 14, true), Brushes.White, what, () => { act(); Draw(); });
        b.MinWidth = 38; b.Height = 34; b.Padding = new Thickness(9, 0, 9, 0); b.Margin = new Thickness(0, 0, 4, 0);
        return b;
    }

    void Draw()
    {
        var g = Fishing.Game;
        tabs.Children.Clear();
        foreach (bool side in new[] { false, true })
        {
            bool to = side;
            var b = Manager.Press(Manager.Text(side ? "Đồ" : "Cá", 14, true), side == clothes ? Manager.Lit : Brushes.White, side ? "Tặng đồ" : "Tặng cá", () => { clothes = to; sure = false; note.Text = ""; Draw(); });
            b.Padding = new Thickness(20, 6, 20, 6); b.Margin = new Thickness(0, 0, 6, 0); if (side == clothes) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            tabs.Children.Add(b);
        }
        foreach (var c in counting) c.Visibility = clothes ? Visibility.Collapsed : Visibility.Visible;
        if (suit != null && !g.Enough(suit)) suit = null;
        if (suit == null) sure = false;
        ((TextBlock)go.Content).Text = sure ? "Tặng thật?" : "Tặng";
        fish.Width = clothes ? 594 : 480;
        var have = Species.All.Where(s => g.Stock(s.Name) > 0).ToList();
        if (!have.Contains(chosen)) { chosen = have.FirstOrDefault(); n = 1; }
        n = chosen == null ? 0 : Math.Max(1, Math.Min(Math.Min(Angler.Largest, g.Stock(chosen.Name)), n));
        many.Text = n.ToString(); go.IsEnabled = clothes ? suit != null : n > 0;
        string why = Hurdle();
        hurdle.Text = why ?? ""; hurdle.Visibility = why == null ? Visibility.Collapsed : Visibility.Visible;
        row.Visibility = fish.Visibility = why == null ? Visibility.Visible : Visibility.Collapsed;
        if (why != null) return;
        fish.Children.Clear();
        if (clothes) { foreach (var w in Wardrobe.All.OrderBy(w => g.Enough(w) ? 0 : 1)) fish.Children.Add(Suit(w)); return; }
        foreach (var s in have)
        {
            var one = s;
            var inside = new StackPanel { Width = 98 };
            inside.Children.Add(new FishPage.Picture(.8) { Kind = s, Known = true, HorizontalAlignment = HorizontalAlignment.Center });
            var title = Manager.Text(s.Name, 12, true); title.TextWrapping = TextWrapping.Wrap; title.TextAlignment = TextAlignment.Center; title.Height = 32; inside.Children.Add(title);
            inside.Children.Add(Manager.Text("còn " + g.Stock(s.Name), 12, false));
            var b = Manager.Press(inside, s == chosen ? Manager.Lit : Brushes.White, s.Name, () => { if (chosen != one) n = 1; chosen = one; Draw(); });
            b.Padding = new Thickness(4, 2, 4, 6); b.Margin = new Thickness(4);
            if (s == chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            fish.Children.Add(b);
        }
    }

    // The friend's own cat tries it on.
    UIElement Suit(Wardrobe w)
    {
        var sample = (Guests.CoatOf(id) ?? Guests.MyCoat).Copy(); sample.Clothes = w.Kind; sample.Changed();
        bool enough = Fishing.Game.Enough(w);
        var inside = new StackPanel { Width = 176 };
        inside.Children.Add(new Portrait(.56) { Coat = sample, On = true, Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center });
        inside.Children.Add(Manager.Text(w.Name, 14, true));
        var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        ClosetPage.Price(w, price); inside.Children.Add(price);
        var b = Manager.Press(inside, w == suit ? Manager.Lit : Brushes.White, w.Name, () => { suit = w; sure = false; note.Text = ""; Draw(); });
        b.IsEnabled = enough; b.Padding = new Thickness(3, 2, 3, 8); b.Margin = new Thickness(4);
        if (w == suit) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
        return b;
    }

    void Hand()
    {
        if (Hurdle() != null) { Draw(); return; } // the fish would be gone here and never get there
        if (clothes)
        {
            if (suit == null || !Fishing.Game.Enough(suit)) return;
            if (!sure) { sure = true; Draw(); return; }
            if (!Guests.Send(id, "fish", Angler.PackClothes(suit))) return; // clicked twice
            Fishing.Game.Pay(suit);
            note.Text = "Đã tặng bộ " + suit.Name; suit = null;
            Fishing.Keep();
            return;
        }
        if (chosen == null) return;
        if (!Guests.Send(id, "fish", Angler.Pack(chosen.Name, n))) return; // clicked twice
        Fishing.Game.Move(chosen.Name, -n);
        note.Text = "Đã cho " + n + " " + chosen.Name;
        Fishing.Keep();
    }
}
