using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The first page: who is here, at the shore, and below what everybody had to show.
class FeedPage
{
    public readonly View View;
    readonly Cast cast = new Cast(); readonly Tools tools = new Tools(); readonly Posts posts = new Posts(p => true, "Chưa có gì mới");
    readonly Shore shore = new Shore(176, 1000, .15);
    readonly ContentControl mine = new ContentControl { Focusable = false };
    readonly Popup menu = new Popup { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Bottom, VerticalOffset = 2 };
    readonly Border sheet, all, alone; // all: to write to everybody. alone: instead of it, while there is nobody
    readonly Button paw; bool open; string drawn;

    // where they sit, left to right, in a wide and in a narrow window
    static readonly double[] Seats = { .1, .26, .42, .58, .74, .9 }, Near = { .14, .38, .62, .86, -1, -1 };

    public FeedPage()
    {
        var left = new StackPanel(); shore.Margin = new Thickness(0, 0, 0, 12); left.Children.Add(shore);

        // to everybody
        var say = new DockPanel(); mine.Margin = new Thickness(0, 0, 10, 0); say.Children.Add(mine);
        var shoot = Manager.Bare("camera", "Đăng ảnh", "Đăng ảnh mèo", () => new Studio(Guests.MyCoat).Show()); shoot.ToolTip = "Chụp mèo của bạn rồi đăng cho mọi người xem"; shoot.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(shoot, Dock.Right); say.Children.Add(shoot);
        var ask = Manager.Text("Hôm nay mèo khoe gì?", 14, false); ask.Foreground = Manager.Quiet; ask.TextTrimming = TextTrimming.CharacterEllipsis;
        var write = new Button { Style = (Style)Manager.Look["Bare"], Content = ask, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Manager.Cream, Padding = new Thickness(13, 8, 13, 9) };
        AutomationProperties.SetName(write, "Viết cho mọi người"); write.Click += delegate { new Write(null, "tất cả bạn bè").Show(); }; say.Children.Add(write);
        var box = Manager.Group(say, 12); box.Padding = new Thickness(11, 8, 11, 8); left.Children.Add(box); all = box;
        var find = new DockPanel(); var go = FriendsPage.Button("Kết bạn", Manager.Yellow, () => Program.OpenPage(Tab.Friends)); DockPanel.SetDock(go, Dock.Right); find.Children.Add(go);
        var why = Manager.Text("Rủ đồng nghiệp vào, bảng tin mới có chuyện", 14.5, true); why.HorizontalAlignment = HorizontalAlignment.Left; why.TextWrapping = TextWrapping.Wrap; find.Children.Add(why); alone = Manager.Group(find, 12); left.Children.Add(alone);
        left.Children.Add(posts.Panel);

        // the right column, or a sheet that a paw brings up
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var scroll = Manager.Scroll(left); g.Children.Add(scroll); sheet = new Border { Child = Manager.Scroll(tools.Panel) }; g.Children.Add(sheet);
        paw = Manager.Big("", "Đi câu, đồ chơi, lời nhắc", () => { open = !open; Lay(); }); paw.Content = new OldIcon("paw", 28, Brushes.White); paw.ToolTip = "Đi câu, đồ chơi, lời nhắc"; paw.Padding = new Thickness(12, 7, 12, 8); paw.HorizontalAlignment = HorizontalAlignment.Right; paw.VerticalAlignment = VerticalAlignment.Bottom; paw.Margin = new Thickness(0, 0, 8, 10); g.Children.Add(paw);
        scroll.PreviewMouseDown += delegate { if (open && Manager.Slim) { open = false; Lay(); } };
        g.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape && open) { open = false; Lay(); } };
        Manager.Fitted += delegate { open = false; Lay(); }; Lay();
        posts.Panel.IsKeyboardFocusWithinChanged += delegate { Lay(); }; // not over the button of who is writing
        Action<bool> room = slim => left.Margin = new Thickness(0, 0, 6, slim ? 76 : 14); Manager.Fitted += room; room(Manager.Slim); // the last post is not under the paw

        View = new View { Title = "Bảng tin", Body = g, Sync = Sync, Tick = dt => { cast.Tick(dt); tools.Tick(dt); }, Shown = () => { open = false; Lay(); } };
        Guests.Changed += Sync;
    }

    public void Show(string id) { posts.Show(id); }

    void Lay()
    {
        bool slim = Manager.Slim; Grid.SetColumn(sheet, slim ? 0 : 1); paw.Visibility = Manager.See(slim && !open && !(posts.Panel.IsKeyboardFocusWithin && System.Windows.Input.Keyboard.FocusedElement is TextBox)); sheet.Visibility = Manager.See(!slim || open);
        sheet.Width = slim ? double.NaN : 246; sheet.VerticalAlignment = slim ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
        sheet.Background = slim ? Manager.Cream : null; sheet.BorderBrush = Manager.Ink; sheet.BorderThickness = new Thickness(slim ? 2 : 0); sheet.CornerRadius = new CornerRadius(19);
        sheet.Padding = slim ? new Thickness(11, 11, 5, 11) : new Thickness(0); sheet.Margin = slim ? new Thickness(0, 0, 6, 8) : new Thickness(8, 0, 0, 0); tools.Panel.Margin = new Thickness(0, 0, 4, slim ? 0 : 14);
        tools.Sync();
    }

    void Sync()
    {
        if (!View.Body.IsVisible) return;
        posts.Sync(); tools.Sync(); bool any = Guests.Cloud.Friends().Count > 0; all.Visibility = Manager.See(any); alone.Visibility = Manager.See(!any && Guests.Cloud.Connected);
        var here = Guests.Cloud.Friends().Where(Guests.Alive).OrderBy(f => f.Name, StringComparer.CurrentCulture).ToList(); // each keeps its place while the others come and go
        string look = Guests.MyCoat.Look + "|" + string.Join("|", here.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + f.Status + Guests.Doing(f, "") + Throne.Is(f.Id)));
        if (look == drawn || menu.IsOpen) return; // or the cat with the menu would go away under it
        drawn = look; shore.Clear(); cast.Clear();
        mine.Content = new Head(Guests.MyCoat, 38, "#FFF3D6");
        for (int i = 0; i < Math.Min(here.Count, Seats.Length); i++)
        {
            var f = here[i]; var inside = new StackPanel();
            var b = new Button { Style = (Style)Manager.Look["Bare"], Content = inside, Padding = new Thickness(0) }; b.Background = Brushes.Transparent;
            inside.Children.Add(FriendsPage.Stand(cast, f, .52, b)); inside.Children.Add(Shore.Plate(f.Name, false, FriendsPage.Light(f)));
            AutomationProperties.SetName(b, f.Name + ", " + FriendsPage.State(f)); b.ToolTip = FriendsPage.State(f);
            b.Click += delegate { Menu(b, f); };
            shore.Add(b, Seats[i], Near[i], new[] { 6, 12, 5, 11, 7, 12 }[i]);
        }
        if (here.Count == 0) // I am here, at least
        {
            var inside = new StackPanel(); inside.Children.Add(cast.Add(Guests.MyCoat, .56)); inside.Children.Add(Shore.Plate(Guests.Cloud.Connected ? "Chưa ai online" : "Đang nối mạng...", true)); shore.Add(inside, .5, .5, 8);
        }
    }

    void Menu(Button at, Friend f)
    {
        var all = new StackPanel(); string id = f.Id, name = f.Name;
        var head = new TextBlock { FontSize = 14, Foreground = Manager.Ink, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(6, 0, 6, 5) };
        head.Inlines.Add(new System.Windows.Documents.Run(name) { FontWeight = FontWeights.SemiBold }); head.Inlines.Add(new System.Windows.Documents.Run("  " + FriendsPage.State(f)) { Foreground = Manager.Quiet }); all.Children.Add(head);
        var row = new UniformGrid { Rows = 1 };
        Action<string, string, Action> add = (icon, label, act) =>
        {
            var inside = new StackPanel(); inside.Children.Add(new OldIcon(icon, 24)); inside.Children.Add(Manager.Text(label, 12, true));
            var b = new Button { Style = (Style)Manager.Look["Bare"], Content = inside, Padding = new Thickness(3, 5, 3, 5), Width = 58 };
            AutomationProperties.SetName(b, label + " " + name); b.Click += delegate { menu.IsOpen = false; act(); }; row.Children.Add(b);
        };
        add("paw", "Vuốt", () => Guests.Send(id, "pet")); add("talk", "Nhắn", () => new Write(id, name).Show()); add("gift", "Tặng", () => Give.Open(id, name)); add("poke", "Chọc", () => Guests.Send(id, "poke")); add("house", "Sang nhà", () => Program.Visit(id));
        all.Children.Add(row);
        menu.Child = Manager.Bubble(all, double.NaN); menu.PlacementTarget = at; menu.HorizontalOffset = -100; menu.IsOpen = true;
    }
}

