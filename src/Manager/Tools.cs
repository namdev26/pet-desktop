using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

// What one wants at hand while working: fishing, toys, the next reminders, and all cats out of the way.
class Tools
{
    // a toy, fitted into the space there is for it
    public class Picture : FrameworkElement
    {
        readonly Kind kind;
        public Picture(Kind kind, double width, double height) { this.kind = kind; Width = width; Height = height; VerticalAlignment = VerticalAlignment.Center; }
        protected override void OnRender(DrawingContext dc)
        {
            var d = new DrawingGroup(); using (var on = d.Open()) Toys.Draw(on, new Thing(kind) { VX = 1, Angle = 20 });
            var b = d.Bounds; double z = Math.Min(Width / b.Width, Height / b.Height);
            dc.PushTransform(new MatrixTransform(z, 0, 0, z, Width / 2 - z * (b.X + b.Width / 2), Height / 2 - z * (b.Y + b.Height / 2))); dc.DrawDrawing(d); dc.Pop();
        }
    }

    public readonly StackPanel Panel = new StackPanel();
    readonly Cast cast = new Cast();
    readonly CheckBox fishing; readonly ContentControl angler = new ContentControl { Focusable = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(18, 0, 0, 2) };
    readonly Dictionary<Kind, Button> toys = new Dictionary<Kind, Button>();
    readonly StackPanel notes = new StackPanel(); readonly Button hide, more;
    string drawn, planned; bool busy;

    public Tools()
    {
        var pond = new StackPanel(); var water = new Grid { Height = 92, ClipToBounds = true };
        water.Children.Add(new Lake(620, .78, 0, new CornerRadius(14, 14, 0, 0))); water.Children.Add(angler); pond.Children.Add(water);
        var turn = (DockPanel)Manager.Switch("Đi câu", "", FishPage.About, Fishing.On, Go); turn.Margin = new Thickness(13, 9, 13, 9);
        fishing = turn.Children.OfType<CheckBox>().First(); pond.Children.Add(turn);
        Add(pond, new Thickness(0));

        var out_ = new StackPanel(); out_.Children.Add(Manager.Heading("Thả ra màn hình"));
        var grid = new UniformGrid { Columns = 2, Margin = new Thickness(-3, 0, -3, -3) };
        Toy(grid, Kind.Fish, "Cá", new Picture(Kind.Fish, 52, 30), Program.DropFish);
        Toy(grid, Kind.Ball, "Cuộn len", new Picture(Kind.Ball, 52, 32), () => Program.Toggle(Kind.Ball));
        Toy(grid, Kind.Box, "Thùng giấy", new Picture(Kind.Box, 52, 32), () => Program.Toggle(Kind.Box));
        var rain = Toy(grid, null, "Mây mưa", new OldIcon("cloud", 36), () => Weather.Call()); rain.ToolTip = "Một đám mây bay tới, tìm mèo mà trút. Bạn bè đang online cũng thấy";
        out_.Children.Add(grid); Add(out_, new Thickness(12, 10, 12, 12));

        var plan = new StackPanel(); var top = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 4) };
        var plus = FriendsPage.Button("+", Brushes.White, () => Program.OpenPage(Tab.Hours), "Thêm lời nhắc"); plus.ToolTip = "Thêm lời nhắc"; plus.Padding = new Thickness(10, 1, 10, 3); DockPanel.SetDock(plus, Dock.Right); top.Children.Add(plus);
        top.Children.Add(Manager.Text("Lời nhắc", 15, true)); plan.Children.Add(top); plan.Children.Add(notes); Add(plan, new Thickness(13, 10, 13, 10));

        var row = new Grid(); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var inside = new StackPanel { Orientation = Orientation.Horizontal }; inside.Children.Add(new OldIcon("hidden", 20)); var words = Manager.Text("", 14, true); words.Margin = new Thickness(7, 0, 0, 1); inside.Children.Add(words);
        hide = Manager.Press(inside, Brushes.White, "Giấu hoặc hiện mèo", Program.ToggleHidden); hide.Padding = new Thickness(0, 7, 0, 8); row.Children.Add(hide);
        more = Manager.Small("gear", "Cài đặt", () => Program.OpenPage(Tab.Settings)); Grid.SetColumn(more, 1); row.Children.Add(more); // the menu of a narrow window has no room for it
        Panel.Children.Add(row);
        Fishing.Changed += Sync; Panel.IsVisibleChanged += delegate { Sync(); };
    }
    void Add(UIElement inside, Thickness room) { var g = Manager.Group(inside, 11); g.Padding = room; Panel.Children.Add(g); }

    Button Toy(Panel into, Kind? kind, string name, FrameworkElement picture, Action act)
    {
        var inside = new StackPanel(); var frame = new Grid { Height = 38 }; picture.HorizontalAlignment = HorizontalAlignment.Center; frame.Children.Add(picture); inside.Children.Add(frame); inside.Children.Add(Manager.Text(name, 12.5, true));
        var b = Manager.Press(inside, Manager.Cream, name, () => { act(); Sync(); }); b.BorderBrush = Manager.Edge; b.Padding = new Thickness(2, 4, 2, 6); b.Margin = new Thickness(3);
        into.Children.Add(b); if (kind != null) toys[kind.Value] = b;
        return b;
    }

    void Go(bool on)
    {
        if (busy) return;
        if (on && !Account.Open) { busy = true; fishing.IsChecked = false; busy = false; Program.AskWho(); return; }
        Fishing.Switch(on);
    }

    public void Sync()
    {
        if (!Panel.IsVisible) return;
        busy = true; fishing.IsChecked = Fishing.On && Account.Open; busy = false;
        string look = Guests.MyCoat.Look + Fishing.On;
        if (look != drawn) { drawn = look; cast.Clear(); angler.Content = cast.Add(Guests.MyCoat, .43, Mood.Sit, Fishing.On ? Prop.Rod : Prop.None); }
        foreach (var t in toys)
        {
            bool there = t.Key != Kind.Fish && Program.IsOut(t.Key); t.Value.Background = there ? Manager.Lit : Manager.Cream; t.Value.BorderBrush = there ? Manager.Yellow : Manager.Edge;
            t.Value.ToolTip = t.Key == Kind.Fish ? "Thả một con cá" : there ? "Bấm để cất" : "Bấm để thả";
        }
        ((TextBlock)((Panel)hide.Content).Children[1]).Text = Program.Hidden ? "Hiện mèo" : "Giấu mèo"; hide.Background = Program.Hidden ? Manager.Yellow : Brushes.White;
        more.Visibility = Manager.See(Manager.Slim);

        var all = Next(Scenes.Office, DateTime.Now); string plan = string.Join("|", all.Select(p => p.Key + p.Value));
        if (plan == planned) return;
        planned = plan; notes.Children.Clear();
        foreach (var p in all)
        {
            var line = new DockPanel { Margin = new Thickness(0, 3, 0, 3) }; var time = Manager.Text(Office.Show(p.Key), 13.5, true); time.Width = 46; time.TextAlignment = TextAlignment.Left; line.Children.Add(time);
            var what = Manager.Text(p.Value, 13.5, false); what.HorizontalAlignment = HorizontalAlignment.Left; what.TextTrimming = TextTrimming.CharacterEllipsis; what.ToolTip = p.Value; line.Children.Add(what); notes.Children.Add(line);
        }
        if (all.Count == 0) notes.Children.Add(Manager.Hint("Hôm nay hết việc phải nhắc"));
    }
    // What is still to come today, the next one first.
    public static List<KeyValuePair<TimeSpan, string>> Next(Office o, DateTime now)
    {
        bool weekend = now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday; var all = new List<KeyValuePair<TimeSpan, string>>();
        foreach (var r in o.Reminders.Where(r => r.Text != "" && (r.Everyday || !weekend))) all.Add(new KeyValuePair<TimeSpan, string>(r.At, r.Text));
        if (o.On && !weekend) { all.Add(new KeyValuePair<TimeSpan, string>(o.Lunch, "Ăn trưa")); all.Add(new KeyValuePair<TimeSpan, string>(o.End, "Đi về")); }
        return all.Where(p => p.Key >= now.TimeOfDay).OrderBy(p => p.Key).Take(4).ToList();
    }

    public void Tick(double dt) { if (Panel.IsVisible) cast.Tick(dt); }
}
