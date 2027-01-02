using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// The clothes there are not yet, to try on and to pay with fish.
class ShopPage
{
    public readonly View View;
    readonly Canvas body = new Canvas(), board = new Canvas(), till = new Canvas(); readonly Mirror mirror; readonly Pager pages; readonly Closet closet;
    Outfit trying; string hung, paid, wrong; bool asking; // wrong: why it could not be bought. asking: there is no answer yet

    public ShopPage(Closet closet)
    {
        this.closet = closet; mirror = new Mirror(body, 1.75, 225, 510, 194); body.Children.Add(till);
        var panel = Ui.Panel(null); panel.Width = 570; panel.Height = 492; panel.CornerRadius = new CornerRadius(0, 0, 10, 10); Ui.Put(body, panel, 450, 112); body.Children.Add(board);
        var awning = new DrawingGroup(); for (int i = 0; i < 10; i++) awning.Children.Add(new GeometryDrawing(i % 2 == 0 ? Palette.Brush("#E5534F") : Brushes.White, Palette.Pen(Ui.Line, Ui.Thick), new PathGeometry(Palette.Shape("M0,0 h59.4 v34 a29.7,20 0 0 1 -59.4,0Z").GetFlattenedPathGeometry().Figures, FillRule.Nonzero, new TranslateTransform(i * 59.4, 0))));
        Ui.Put(body, new Drawn(dc => dc.DrawDrawing(awning), 597.2, 57.2) { IsHitTestVisible = false }, 436.4, 76.4);
        pages = new Pager(body, 8, 430, 986, 340, 48, "đồ", Sync); pages.Wheel(panel, board);
        View = new View { Body = body, Sync = Sync, Tick = mirror.Tick, Shown = () => { trying = Shelf().Select(w => w.Kind).FirstOrDefault(); wrong = null; pages.At = 0; paid = null; mirror.Calm(); } };
        Fishing.Changed += Sync; Account.Changed += Sync;
    }

    // what can be had right now comes first
    public static List<Wardrobe> Shelf() { var g = Fishing.Game; return Wardrobe.All.Where(w => !g.Owned.Contains(w.Kind)).OrderBy(w => g.Enough(w) ? 0 : 1).ToList(); }
    Coat Who { get { return closet.Chosen != null && Program.Coats.Contains(closet.Chosen) ? closet.Chosen : Guests.MyCoat; } }

    void Sync()
    {
        if (!body.IsVisible) return; var g = Fishing.Game; var shelf = Shelf(); if (g.Owned.Contains(trying)) trying = Outfit.None;
        var coat = Who.Copy(); if (trying != Outfit.None) { coat.Clothes = trying; coat.Changed(); } var on = Wardrobe.Of(coat.Clothes);
        mirror.Show(coat, wrong ?? AccountCard.Down("Đang mất mạng, có mạng lại mới đổi đồ được nha") ?? (shelf.Count == 0 && Account.Open ? "Có đủ hết đồ rồi!" : on == null ? "Thử bộ nào đây?" : on.Say));
        var here = Account.Open ? pages.Cut(shelf) : pages.Cut(new Wardrobe[0]);
        string look = Who.Look + trying + Account.Open + string.Join(" ", here.Select(w => w.Kind + "" + g.Enough(w) + string.Join(",", w.Price.Select(p => g.Stock(p.Key) >= p.Value)))); if (look != hung) { hung = look; Ui.Anew(board, () => { if (!Account.Open) Ui.Put(board, AccountCard.Way(), 735, 360, .5, .5); else Stall(here); }); }
        look = trying + "," + asking + Up + Account.Open + (trying == Outfit.None ? "" : string.Join(" ", Wardrobe.Of(trying).Price.Select(p => g.Stock(p.Key)))); if (look != paid) { paid = look; Ui.Anew(till, Pay); }
    }
    static bool Up { get { return !Account.Ready || Account.Up; } }

    void Stall(List<Wardrobe> here)
    {
        var g = Fishing.Game; if (here.Count == 0) { Ui.Put(board, Ui.Thing(new Icon("shirt", 120), "Mở tủ đồ", () => Program.OpenPage(Tab.Closet)), 735, 360, .5, .5); return; }
        for (int i = 0; i < here.Count; i++)
        {
            var w = here[i]; double x = 466 + i % 4 * 137, y = 156 + i / 4 * 222; var sample = Who.Copy(); sample.Clothes = w.Kind; sample.Changed(); bool on = w.Kind == trying;
            var miss = w.Price.Where(p => g.Stock(p.Key) < p.Value).ToList(); var inside = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; if (miss.Count == 0) inside.Children.Add(new Icon("check", 32)); else foreach (var p in miss) inside.Children.Add(Drawn.Fish(Species.Find(p.Key), miss.Count > 2 ? 34 : 40, 28));
            foreach (FrameworkElement e in inside.Children) e.Margin = new Thickness(2, 0, 2, 0);
            var mark = new Border { Child = inside, Background = miss.Count == 0 ? Brushes.White : Ui.Sunk, BorderBrush = Ui.Line, BorderThickness = new Thickness(Ui.Thin), CornerRadius = new CornerRadius(9), Height = 40, MinWidth = 58, Padding = new Thickness(6, 0, 6, 0), IsHitTestVisible = false };
            string say = miss.Count == 0 ? "đủ cá rồi" : "còn thiếu " + string.Join(", ", miss.Select(p => p.Value - g.Stock(p.Key) + " " + p.Key));
            var b = Ui.Tile(Ui.Sample(sample, .8, false), on, w.Name + ", " + say, () => { trying = w.Kind; wrong = null; Sync(); }); b.Width = 128; b.Height = 152; b.VerticalContentAlignment = VerticalAlignment.Bottom; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; Ui.Put(board, b, x, y); Ui.Put(board, mark, x + 64, y + 164, .5);
        }
    }

    // What the one in front costs, and the one button for it.
    void Pay()
    {
        var w = Wardrobe.Of(trying); if (w == null || !Account.Open) return; var row = new StackPanel { Orientation = Orientation.Horizontal }; Closet.Price(w.Price, row); Button b = null; bool sure = false;
        b = Ui.Go(asking ? "Đang đổi..." : "Đổi", "Đổi " + w.Name, () =>
        {
            if (!sure) { sure = true; Ui.Say(b, "Đổi thật?"); return; } // the fish are gone then
            var who = Who; wrong = null; if (!Account.Ready) { if (Fishing.Game.Buy(w)) Closet.Dress(who, w.Kind); return; }
            asking = true; Account.Buy(w.Kind, no => { asking = false; wrong = no; if (no == null && Who == who) Closet.Dress(who, w.Kind); Sync(); }); Sync();
        }, 23); b.Margin = new Thickness(14, 0, 0, 0); b.IsEnabled = Fishing.Game.Enough(w) && !asking && Up; System.Action calm = () => { if (sure) { sure = false; Ui.Say(b, "Đổi"); } }; b.MouseLeave += delegate { calm(); }; b.LostKeyboardFocus += delegate { calm(); };
        row.Children.Add(b); var panel = Ui.Panel(row, 14); panel.Padding = new Thickness(12, 6, 9, 7); Ui.Put(till, panel, 225, 596, .5, 1);
    }
}
