using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Fish for a friend, out of my own bucket, or clothes paid with them.
class Give : Sheet
{
    readonly string id, name;
    readonly WrapPanel shelf = new WrapPanel(); readonly ScrollViewer scroll; readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
    readonly TextBlock many = Ui.Text("", 26), note = Ui.Text("", 16, Ui.Quiet), hurdle = Ui.Wrapped("", 20); readonly Button go; readonly DockPanel row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 12, 0, 0) }; readonly StackPanel counting;
    Species chosen; int n = 1; string drawn;
    bool clothes, sure, sending; Wardrobe suit; // sure: asked once already, the fish are gone after that. sending: there is no answer yet

    public static void Open(string id, string name) { new Give(id, name).Show(); }

    // Why no fish can go there right now, or null.
    string Hurdle()
    {
        if (!Guests.Cloud.Connected || Account.Ready && !Account.Up) return "Đang mất mạng, chờ chút nha";
        if (clothes ? !Guests.CanDress(id) : !Guests.CanTake(id)) return name + " còn bản cũ, chưa nhận " + (clothes ? "đồ" : "cá") + " được. Nhắn họ bấm Cập nhật nha";
        if (clothes) return null;
        if (Species.All.All(s => Fishing.Game.Stock(s.Name) == 0)) return "Kho chưa có cá. Đi câu trước nha";
        return null;
    }

    public Give(string id, string name) : base("Tặng quà " + name, "Tặng " + name, 520, true)
    {
        this.id = id; this.name = name;
        many.Width = 46; many.TextAlignment = TextAlignment.Center;
        var rest = Ui.Go("Hết", "Cho hết", () => { n = Angler.Largest; Draw(); }, 17); rest.Background = Brushes.White; rest.Padding = new Thickness(12, 2, 12, 4);
        counting = Ui.Row(8, Ui.Pic("less", 42, "Bớt một con", () => { n--; Draw(); }), many, Ui.Pic("more", 42, "Thêm một con", () => { n++; Draw(); }), rest); row.Children.Add(counting);
        go = Ui.Go("Tặng", "Tặng", Hand); go.Padding = new Thickness(34, 5, 34, 7); DockPanel.SetDock(go, Dock.Right); row.Children.Add(go);
        hurdle.TextTrimming = TextTrimming.None; hurdle.Margin = new Thickness(4, 30, 4, 40); note.HorizontalAlignment = HorizontalAlignment.Left; note.Height = 22; note.Margin = new Thickness(2, 8, 0, -8);
        scroll = new ScrollViewer { Content = shelf, Height = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        var all = new StackPanel(); all.Children.Add(tabs); all.Children.Add(hurdle); all.Children.Add(scroll); all.Children.Add(row); all.Children.Add(note); Inside = all;
        Action again = Draw;
        Fishing.Changed += again; Guests.Changed += again; Closed += delegate { Fishing.Changed -= again; Guests.Changed -= again; };
        Draw();
    }

    void Draw()
    {
        var g = Fishing.Game; Func<Wardrobe, bool> can = w => g.Enough(w) && Guests.Knows(id, w.Kind);
        if (suit != null && !can(suit)) suit = null;
        if (suit == null) sure = false;
        Ui.Say(go, sure ? "Tặng thật?" : "Tặng"); counting.Visibility = Ui.See(!clothes);
        var have = Species.All.Where(s => g.Stock(s.Name) > 0).ToList();
        if (!have.Contains(chosen)) { chosen = have.FirstOrDefault(); n = 1; }
        n = chosen == null ? 0 : Math.Max(1, Math.Min(Math.Min(Angler.Largest, g.Stock(chosen.Name)), n));
        many.Text = n.ToString(); go.IsEnabled = !sending && (clothes ? suit != null : n > 0);
        string why = Hurdle(); hurdle.Text = why ?? ""; hurdle.Visibility = Ui.See(why != null); row.Visibility = scroll.Visibility = Ui.See(why == null);
        // only what looks different is made anew, or a button would vanish under the mouse
        string look = clothes + why + (clothes ? (suit == null ? "" : suit.Name) + string.Join("", Wardrobe.All.Select(w => can(w) ? 1 : 0)) + Guests.MyCoat.Look : chosen == null ? "" : chosen.Name) + string.Join(",", have.Select(s => s.Name + g.Stock(s.Name)));
        if (look == drawn) return; drawn = look;
        Ui.Anew(tabs, () => { tabs.Children.Add(Side(false, Drawn.Toy(Kind.Fish, 56, 34), "Tặng cá")); tabs.Children.Add(Side(true, new Icon("shirt", 42), "Tặng đồ")); });
        if (why == null) Ui.Anew(shelf, () => { if (clothes) foreach (var w in Wardrobe.All.OrderBy(w => can(w) ? 0 : 1)) shelf.Children.Add(Suit(w)); else foreach (var s in have) shelf.Children.Add(Fish(s)); });
    }
    Button Side(bool to, FrameworkElement picture, string what)
    {
        var b = Ui.Tile(picture, to == clothes, what, () => { if (clothes == to) return; clothes = to; sure = false; note.Text = ""; scroll.ScrollToTop(); Draw(); }); b.Width = 92; b.Height = 50; b.Margin = new Thickness(0, 0, 8, 0); if (to == clothes) b.BorderBrush = Ui.Line; return b;
    }
    UIElement Fish(Species s)
    {
        var inside = new StackPanel(); inside.Children.Add(Drawn.Fish(s, 84, 46)); inside.Children.Add(Ui.Text("×" + Fishing.Game.Stock(s.Name), 17));
        var b = Ui.Tile(inside, s == chosen, s.Name, () => { if (chosen != s) n = 1; chosen = s; Draw(); }, true); b.Width = 106; b.Height = 98; b.Margin = new Thickness(0, 0, 8, 8); return b;
    }
    // The friend's own cat tries it on.
    UIElement Suit(Wardrobe w)
    {
        var sample = (Guests.CoatOf(id) ?? Guests.MyCoat).Copy(); sample.Clothes = w.Kind; sample.Changed(); bool known = Guests.Knows(id, w.Kind);
        var price = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, LayoutTransform = new ScaleTransform(Math.Min(.84, 2.5 / w.Price.Length), Math.Min(.84, 2.5 / w.Price.Length)) }; Closet.Price(w.Price, price);
        var inside = new StackPanel(); inside.Children.Add(Ui.Sample(sample, .84, false)); inside.Children.Add(price);
        var b = Ui.Tile(inside, w == suit, w.Name, () => { suit = w; sure = false; note.Text = ""; Draw(); }, true); b.Width = 145; b.Height = 190; b.Margin = new Thickness(0, 0, 8, 8);
        b.IsEnabled = known && Fishing.Game.Enough(w); b.ToolTip = known ? w.Name : name + " cần bấm Cập nhật mới nhận được bộ này"; ToolTipService.SetShowOnDisabled(b, true); return b;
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
