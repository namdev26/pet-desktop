using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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
    bool clothes, sure, sending; Wardrobe suit; // sure: asked once already, the fish are gone after that. sending: there is no answer yet

    public static void Open(string id, string name) { new Give(id, name).Show(); }

    // Why no fish can go there right now, or null.
    string Hurdle()
    {
        if (!Guests.Cloud.Connected || Account.Ready && !Account.Up) return "Đang mất mạng, chờ chút nha.";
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
        if (suit != null && !(g.Enough(suit) && Guests.Knows(id, suit.Kind))) suit = null;
        if (suit == null) sure = false;
        ((TextBlock)go.Content).Text = sure ? "Tặng thật?" : "Tặng";
        fish.Width = clothes ? 594 : 480;
        var have = Species.All.Where(s => g.Stock(s.Name) > 0).ToList();
        if (!have.Contains(chosen)) { chosen = have.FirstOrDefault(); n = 1; }
        n = chosen == null ? 0 : Math.Max(1, Math.Min(Math.Min(Angler.Largest, g.Stock(chosen.Name)), n));
        many.Text = n.ToString(); go.IsEnabled = !sending && (clothes ? suit != null : n > 0);
        string why = Hurdle();
        hurdle.Text = why ?? ""; hurdle.Visibility = why == null ? Visibility.Collapsed : Visibility.Visible;
        row.Visibility = fish.Visibility = why == null ? Visibility.Visible : Visibility.Collapsed;
        if (why != null) return;
        fish.Children.Clear();
        if (clothes) { foreach (var w in Wardrobe.All.OrderBy(w => g.Enough(w) && Guests.Knows(id, w.Kind) ? 0 : 1)) fish.Children.Add(Suit(w)); return; }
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
        bool known = Guests.Knows(id, w.Kind), enough = known && Fishing.Game.Enough(w);
        var inside = new StackPanel { Width = 176 };
        inside.Children.Add(new Portrait(.56) { Coat = sample, On = true, Rig = new Rig(2), HorizontalAlignment = HorizontalAlignment.Center });
        inside.Children.Add(Manager.Text(w.Name, 14, true));
        var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        ClosetPage.Price(w.Price, price); inside.Children.Add(price);
        var b = Manager.Press(inside, w == suit ? Manager.Lit : Brushes.White, w.Name, () => { suit = w; sure = false; note.Text = ""; Draw(); });
        b.IsEnabled = enough; if (!known) { b.ToolTip = name + " cần bấm Cập nhật mới nhận được bộ này"; ToolTipService.SetShowOnDisabled(b, true); } b.Padding = new Thickness(3, 2, 3, 8); b.Margin = new Thickness(4);
        if (w == suit) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
        return b;
    }

    void Hand()
    {
        if (sending) return;
        if (Hurdle() != null) { Draw(); return; } // the fish would be gone here and never get there
        if (clothes)
        {
            if (suit == null || !Fishing.Game.Enough(suit) || !Guests.Knows(id, suit.Kind)) return;
            if (!sure) { sure = true; Draw(); return; }
            if (Account.Ready) { var one = suit; Wait("Đã tặng bộ " + one.Name, done => Account.Give(id, one, done)); return; }
            if (!Guests.Send(id, "fish", Angler.PackClothes(suit))) return; // clicked twice
            Fishing.Game.Pay(suit);
            note.Text = "Đã tặng bộ " + suit.Name; suit = null;
            Fishing.Keep();
            return;
        }
        if (chosen == null) return;
        if (Account.Ready) { var kind = chosen; int count = n; Wait("Đã cho " + count + " " + kind.Name, done => Account.Give(id, kind, count, done)); return; }
        if (!Guests.Send(id, "fish", Angler.Pack(chosen.Name, n))) return; // clicked twice
        Fishing.Game.Move(chosen.Name, -n);
        note.Text = "Đã cho " + n + " " + chosen.Name;
        Fishing.Keep();
    }

    // The server takes it out of my bag and puts it into the other one, or says why not.
    void Wait(string worked, Action<Action<string>> give)
    {
        sending = true; note.Text = "Đang gửi...";
        give(wrong =>
        {
            sending = sure = false; note.Text = wrong ?? worked;
            if (wrong == null) suit = null; else if (!IsVisible) Scenes.Remind("Quà cho " + name + " chưa tới: " + wrong);
            Draw();
        });
        Draw();
    }
}
