using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// The page where fish become clothes, and any cat puts them on.
class ClosetPage
{
    public static UIElement Make() { return new ClosetPage().page; }

    readonly StackPanel page = Manager.Page("Tủ đồ");
    readonly WrapPanel cats = new WrapPanel { Margin = new Thickness(-3, -4, -3, 12) }, clothes = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
    Coat chosen;
    string drawn;
    readonly TextBlock note = Manager.Hint(""); string wrong = ""; bool asking; // wrong: why it could not be bought. asking: there is no answer yet

    ClosetPage()
    {
        note.Margin = new Thickness(2, 0, 0, 10); note.Visibility = Visibility.Collapsed;
        page.Children.Add(cats); page.Children.Add(note); page.Children.Add(clothes);
        AccountCard.Guard(page);
        page.IsVisibleChanged += delegate { drawn = null; wrong = ""; Draw(); };
        Fishing.Changed += Draw; Account.Changed += Draw;
    }

    void Draw()
    {
        if (!page.IsVisible) return;
        if (chosen == null || !Program.Coats.Contains(chosen)) chosen = Guests.MyCoat;
        var g = Fishing.Game;
        note.Text = wrong != "" ? wrong : AccountCard.Down("Đang mất mạng, có mạng lại mới đổi đồ được nha") ?? "";
        // only when something looks different, or a button would vanish under the mouse
        string look = chosen.Name + string.Join("|", Program.Coats.Select(c => c.Name + c.Look)) + string.Join(" ", g.Owned) + string.Join(" ", Species.All.Select(s => g.Stock(s.Name))) + asking + Account.Up + note.Text;
        if (look == drawn) return;
        drawn = look;
        note.Visibility = note.Text == "" ? Visibility.Collapsed : Visibility.Visible;

        cats.Children.Clear();
        foreach (var coat in Program.Coats)
        {
            var one = coat;
            var b = Manager.Press(new Portrait(.29) { Coat = coat, On = true, Rig = new Rig(2) }, coat == chosen ? Manager.Lit : Brushes.White, "Chọn " + coat.Name, () => { chosen = one; Draw(); });
            b.Margin = new Thickness(3); b.ToolTip = coat.Name;
            if (coat == chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            cats.Children.Add(b);
        }
        var photo = Manager.Press(Manager.Text("Chụp ảnh", 14, true), Brushes.White, "Chụp ảnh " + chosen.Name, () => new Studio(chosen).Show());
        photo.ToolTip = "Lưu ảnh nét cao để làm avatar"; photo.Padding = new Thickness(14, 0, 14, 0); photo.Margin = new Thickness(3); cats.Children.Add(photo);
        clothes.Children.Clear();
        foreach (var w in Wardrobe.All.OrderBy(w => g.Owned.Contains(w.Kind) ? 0 : g.Enough(w) ? 1 : 2)) clothes.Children.Add(Card(w));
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
        else Price(w.Price, price);
        inside.Children.Add(price);
        Button b = null; bool sure = false;
        b = Manager.Press(Manager.Text(on ? "Cởi ra" : mine ? "Mặc" : "Đổi", 14, true), on || !mine && !enough ? Brushes.White : Manager.Yellow, (on ? "Cởi " : mine ? "Mặc " : "Đổi ") + w.Name, () =>
        {
            if (!mine)
            {
                if (!sure) { sure = true; ((TextBlock)b.Content).Text = "Đổi thật?"; return; } // the fish are gone then
                if (Account.Ready) { Ask(w); return; }
                if (!g.Buy(w)) return;
            }
            Dress(on ? Outfit.None : w.Kind, w);
        });
        b.IsEnabled = mine || enough && !asking && (!Account.Ready || Account.Up); b.Padding = new Thickness(0, 7, 0, 7);
        inside.Children.Add(b);
        return new Border { Child = inside, Width = 190, Background = on ? Manager.Lit : Brushes.White, BorderBrush = on ? Manager.Yellow : Palette.Brush("#EADCC6"), BorderThickness = new Thickness(on ? 2 : 1.5), CornerRadius = new CornerRadius(18), Padding = new Thickness(10, 4, 10, 12), Margin = new Thickness(6, 0, 6, 12), ToolTip = mine ? null : w.Say };
    }

    void Ask(Wardrobe w)
    {
        var who = chosen; asking = true; wrong = "";
        Account.Buy(w.Kind, no =>
        {
            asking = false; wrong = no ?? "";
            if (no == null && chosen == who) Dress(w.Kind, w); else Draw();
        });
        Draw();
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
