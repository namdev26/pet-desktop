using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

// Everything that is set once and then left alone.
class SettingsPage
{
    public readonly View View;
    readonly TextBlock version = Manager.Hint(""); readonly Button look; readonly Border friends;

    public SettingsPage()
    {
        var left = new StackPanel(); var right = new StackPanel();

        var size = new DockPanel { Margin = new Thickness(0, 2, 0, 10) }; var label = Manager.Text("Cỡ mèo", 15, true); label.Margin = new Thickness(0, 0, 10, 0);
        var percent = Manager.Text("", 14, true); percent.Width = 48; percent.TextAlignment = TextAlignment.Right; DockPanel.SetDock(percent, Dock.Right);
        var slide = new Slider { Minimum = Herd.Smallest, Maximum = Herd.Biggest, TickFrequency = 5, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, SmallChange = 5, LargeChange = 5, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(slide, "Cỡ mèo"); slide.Value = Math.Round(Brain.Size * 100); percent.Text = slide.Value + "%";
        slide.ValueChanged += delegate { percent.Text = slide.Value + "%"; Program.SetSize((int)slide.Value); };
        foreach (var e in new UIElement[] { label, percent, slide }) size.Children.Add(e);
        Add(left, "Mèo trên màn hình", size, Manager.Switch("Tiếng mèo", "", "Meo khi bạn bè nhắn, gừ gừ khi được vuốt. Đang họp thì mèo im.", !Guests.Mute, on => { Guests.Mute = !on; Guests.Save(); if (on) Voice.Meow(); }));

        Add(left, "Khi bạn gõ chữ",
            Manager.Switch("Trêu khi nhắn tin", "", "Gõ trong Telegram, Zalo, Messenger, ChatGPT... là mèo tới chọc. Mèo chỉ biết bạn đang gõ, không biết gõ gì.", Program.Chat.Teasing, on => Program.SetChat(on, Program.Chat.Reading)),
            Manager.Switch("Nhại câu chat", "Đọc ô bạn đang gõ, chỉ trong máy này", "Mèo đọc ô bạn đang gõ (trừ ô mật khẩu) và tin mới trong lịch sử Claude Code để đáp đúng chuyện, nhại lại, báo khi Claude làm xong. Không lưu, không gửi đi đâu. Nên tắt khi chia sẻ màn hình.", Program.Chat.Reading, on => Program.SetChat(Program.Chat.Teasing, on)));

        var hours = new DockPanel(); var open = FriendsPage.Button("Mở", Brushes.White, () => Program.OpenPage(Tab.Hours), "Mở giờ giấc và lời nhắc"); DockPanel.SetDock(open, Dock.Right); hours.Children.Add(open);
        var what = Manager.Text("Giờ làm và lời nhắc", 15, true); what.HorizontalAlignment = HorizontalAlignment.Left; hours.Children.Add(what);
        Add(left, "Giờ giấc", hours);

        friends = Add(right, "Riêng tư", Manager.Switch("Ẩn trạng thái", "Bạn bè chỉ thấy online hoặc offline", "Không cho biết bạn đang họp, đi ăn hay đi vắng.", Guests.Quiet, q => { Guests.Quiet = q; Guests.Save(); }));
        if (Account.Ready) right.Children.Add(AccountCard.Guard(AccountCard.State()));

        var app = new DockPanel { Margin = new Thickness(0, 0, 0, 10) }; look = FriendsPage.Button("", Brushes.White, Manager.Renew, "Cập nhật app"); DockPanel.SetDock(look, Dock.Right); app.Children.Add(look); version.VerticalAlignment = VerticalAlignment.Center; app.Children.Add(version);
        var quit = FriendsPage.Button("Tắt hẳn", Brushes.White, Program.Quit, "Tắt hẳn app"); quit.HorizontalAlignment = HorizontalAlignment.Left; quit.Margin = new Thickness(0); quit.ToolTip = "Đóng cửa sổ thì mèo vẫn chơi. Bấm đây là mèo về hết";
        Add(right, "App", app, quit);

        View = new View { Title = "Cài đặt", Body = Both(left, right), Sync = Sync };
    }

    static Border Add(Panel into, string title, params UIElement[] rows)
    {
        var inside = new StackPanel(); inside.Children.Add(Manager.Heading(title)); ((TextBlock)inside.Children[0]).Foreground = Manager.Quiet; ((TextBlock)inside.Children[0]).FontSize = 13.5;
        foreach (var r in rows) { var f = (FrameworkElement)r; if (f.Margin == new Thickness(0)) f.Margin = new Thickness(0, 3, 0, 5); inside.Children.Add(r); }
        var g = Manager.Group(inside, 12); into.Children.Add(g); return g;
    }

    // two columns of the same width, or one
    static UIElement Both(StackPanel left, StackPanel right)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 6, 4) }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.Children.Add(left); g.Children.Add(right);
        Action<bool> fit = slim => { Grid.SetColumn(right, slim ? 0 : 1); Grid.SetRow(right, slim ? 1 : 0); Grid.SetColumnSpan(left, slim ? 2 : 1); Grid.SetColumnSpan(right, slim ? 2 : 1); right.Margin = new Thickness(slim ? 0 : 6, 0, 0, 0); left.Margin = new Thickness(0, 0, slim ? 0 : 6, 0); };
        Manager.Fitted += fit; fit(Manager.Slim); return Manager.Scroll(g);
    }

    void Sync()
    {
        friends.Visibility = Manager.See(Guests.Online);
        ((TextBlock)look.Content).Text = Updater.State; look.Background = Updater.Ready ? Manager.Yellow : Brushes.White;
        version.Text = Updater.Ready ? "Có bản mới" : "Bản mới tự báo khi có";
    }
}
