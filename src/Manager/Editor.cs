using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using D = System.Drawing;
using F = System.Windows.Forms;

// The page where a cat gets its looks and its name. Every change shows at once, here and on the screen.
class Editor
{
    static readonly Mood[] Poses = { Mood.Sit, Mood.Walk, Mood.Happy, Mood.Sleep, Mood.Roll };
    static readonly Random rnd = new Random();
    readonly Coat coat;
    readonly Manager owner;
    readonly Portrait big;
    readonly StackPanel choices = new StackPanel();
    int pose;

    public readonly UIElement Page;

    public Editor(Coat coat, Manager owner)
    {
        this.coat = coat; this.owner = owner;

        big = new Portrait(1) { Coat = coat, On = true, Rig = new Rig(2) };
        var stage = Manager.Press(big, Manager.Lit, "Xem dáng khác", () => pose = (pose + 1) % Poses.Length);
        stage.Padding = new Thickness(0, 6, 0, 6);

        var name = new TextBox { Text = coat.Name, MaxLength = 14, FontSize = 17, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 10, 0, 10) };
        AutomationProperties.SetName(name, "Tên mèo");
        name.TextChanged += delegate
        {
            string n = name.Text.Trim();
            name.Background = n == "" ? Palette.Brush("#FFD9D6") : Brushes.White;
            if (n == "") return;
            bool me = Guests.MyCoat == coat; // the one friends see is remembered by its name
            coat.Name = n; Program.SaveHerd();
            if (me) { Guests.MyCat = n; Guests.Save(); }
        };

        var dice = Wide("Ngẫu nhiên", Brushes.White, () => { coat.Shuffle(rnd); Changed(); });
        var photo = Wide("Chụp ảnh", Brushes.White, () => new Studio(coat).Show());
        photo.ToolTip = "Lưu ảnh nét cao để làm avatar";
        var done = Wide("Xong", Manager.Yellow, owner.CloseEditor);
        Button drop = null;
        bool sure = false;
        drop = Wide("Xoá", Brushes.White, () =>
        {
            if (!sure) { sure = true; ((TextBlock)drop.Content).Text = "Xoá thật?"; drop.Background = Palette.Brush("#FFD9D6"); return; }
            Program.RemoveCoat(coat);
            owner.CloseEditor();
        });
        drop.IsEnabled = Program.Coats.Count > 1;

        var left = new StackPanel { Width = 232, Margin = new Thickness(0, 0, 18, 0) };
        foreach (var e in coat.IsDog ? new UIElement[] { stage, name, photo, done } : new UIElement[] { stage, name, dice, photo, done, drop }) left.Children.Add(e); // there is no second dog
        var page = new DockPanel { Margin = new Thickness(26, 22, 8, 0) };
        DockPanel.SetDock(left, Dock.Left);
        page.Children.Add(left);
        // only the choices scroll, the cat stays in view
        choices.Margin = new Thickness(0, 0, 10, 12);
        page.Children.Add(new ScrollViewer { Content = choices, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        Page = page;
        Build();
    }

    static Button Wide(string label, Brush back, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 14, true), back, label, act);
        b.Padding = new Thickness(0, 8, 0, 8); b.Margin = new Thickness(0, 0, 0, 8);
        return b;
    }

    public void Tick(double dt)
    {
        var look = System.Windows.Input.Mouse.GetPosition(big) - new Point(Art.W / 2, 90);
        bool walk = Poses[pose] == Mood.Walk;
        steps += dt * 18;
        big.Rig.Update(dt, Poses[pose], walk ? steps : 0, walk ? 78 : 0, 0, false, look);
        big.InvalidateVisual();
    }
    double steps;

    void Changed()
    {
        coat.Changed();
        Program.CoatChanged();
        Build();
    }

    void Build()
    {
        choices.Children.Clear();
        if (!coat.IsDog) Looks();

        var extra = Box("Phụ kiện");
        extra.Children.Add(Pictures(Enum.GetValues(typeof(Extra)).Cast<Extra>(), new[] { "Không có", "Vòng cổ", "Nơ", "Kính", "Vương miện" }, x => x == coat.Extra, (c, x) => c.Extra = x));
        if (coat.Extra != Extra.None) extra.Children.Add(Colors("Màu phụ kiện", Coat.ExtraColors, coat.ExtraColor, c => coat.ExtraColor = c.Value));
    }

    void Looks()
    {
        var fur = Box("Lông");
        fur.Children.Add(Pictures(Enum.GetValues(typeof(Fur)).Cast<Fur>().Where(f => f != Fur.Dog), new[] { "Một màu", "Khoang", "Khoang lệch", "Tam thể", "Vằn" }, f => f == coat.Fur, (c, f) => c.Fur = f));
        fur.Children.Add(Colors("Màu lông", Coat.FurColors, coat.Base, c => coat.Base = c.Value));
        if (coat.Fur != Fur.Plain) fur.Children.Add(Colors("Màu khoang", Coat.FurColors, coat.A, c => coat.A = c.Value));
        if (coat.Fur == Fur.Calico) fur.Children.Add(Colors("Màu khoang thứ hai", Coat.FurColors, coat.B, c => coat.B = c.Value));

        var eyes = Box("Mắt");
        eyes.Children.Add(Colors("Màu mắt", Coat.EyeColors, coat.Iris, c => coat.Iris = c, true));
    }

    StackPanel Box(string title)
    {
        var inside = new StackPanel();
        var head = Manager.Text(title, 15, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.Margin = new Thickness(0, 0, 0, 6);
        inside.Children.Add(head);
        choices.Children.Add(Manager.Group(inside, 10));
        return inside;
    }

    // this very cat, once with each choice
    UIElement Pictures<T>(IEnumerable<T> all, string[] names, Func<T, bool> chosen, Action<Coat, T> set)
    {
        var row = new WrapPanel { Margin = new Thickness(-3, 0, -3, 2) };
        int i = 0;
        foreach (var one in all)
        {
            var value = one;
            var sample = coat.Copy(); set(sample, value);
            var b = Manager.Press(new Portrait(.225) { Coat = sample, On = true, Rig = new Rig(2) }, chosen(value) ? Manager.Lit : Brushes.White, names[i], () => { set(coat, value); Changed(); });
            b.ToolTip = names[i++];
            b.Margin = new Thickness(3);
            if (chosen(value)) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            row.Children.Add(b);
        }
        return row;
    }

    UIElement Colors(string what, string[] palette, Color? now, Action<Color?> set, bool none = false) { return Dots(what, palette, now, c => { set(c); Changed(); }, none); }

    // dots to pick a colour from. With none also "no colour", and at the end every colour there is.
    public static UIElement Dots(string what, string[] palette, Color? now, Action<Color?> set, bool none = false)
    {
        var row = new WrapPanel { Margin = new Thickness(-3, 4, -3, 0) };
        Action<Color?, string> dot = (c, label) =>
        {
            bool chosen = Equals(c, now);
            var face = new Grid { Width = 26, Height = 26 };
            face.Children.Add(new Ellipse { Fill = c == null ? Palette.Brush("#43201A") : new SolidColorBrush(c.Value), Stroke = chosen ? Manager.Ink : Palette.Brush("#D9C8B0"), StrokeThickness = chosen ? 3 : 1.2, Margin = c == null ? new Thickness(5) : new Thickness(0) });
            if (c == null && chosen) face.Children.Add(new Ellipse { Stroke = Manager.Ink, StrokeThickness = 2 });
            row.Children.Add(Dot(face, what + " " + label, () => set(c)));
        };
        if (none) dot(null, "tự nhiên");
        foreach (var hex in palette) dot(Art.C(hex), hex);
        if (now != null && !palette.Any(h => Art.C(h) == now.Value)) dot(now, "tự chọn");
        var plus = new Grid { Width = 26, Height = 26 };
        plus.Children.Add(new Ellipse { Fill = Brushes.White, Stroke = Manager.Ink, StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 3, 2 } });
        plus.Children.Add(Manager.Text("+", 16, true));
        row.Children.Add(Dot(plus, what + ", màu khác", () =>
        {
            var start = now ?? System.Windows.Media.Colors.Gold;
            using (var pick = new F.ColorDialog { FullOpen = true, Color = D.Color.FromArgb(start.R, start.G, start.B) })
            {
                if (pick.ShowDialog() != F.DialogResult.OK) return;
                set(Color.FromRgb(pick.Color.R, pick.Color.G, pick.Color.B));
            }
        }));
        return row;
    }

    static Button Dot(UIElement face, string name, Action act)
    {
        var b = Manager.Press(face, Brushes.Transparent, name, act);
        b.BorderBrush = Brushes.Transparent; b.Padding = new Thickness(1); b.Margin = new Thickness(1);
        return b;
    }
}
