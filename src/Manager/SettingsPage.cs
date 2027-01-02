using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

// Everything that is set once and then left alone: how large the cats are, what they may do, and the account.
class SettingsPage
{
    public readonly View View;
    readonly Canvas body = new Canvas(), cat = new Canvas(); readonly Cast cast = new Cast(); readonly Grid hidden; readonly TextBlock version; readonly Border fresh = Ui.Badge(); readonly Slider slide; readonly ContentControl small = new ContentControl { Focusable = false }, large = new ContentControl { Focusable = false }; string stood;

    public SettingsPage(Manager window)
    {
        body.Children.Add(cat);
        slide = new Slider { Width = 222, Minimum = Herd.Smallest, Maximum = Herd.Biggest, TickFrequency = 5, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, SmallChange = 5, LargeChange = 5, Value = Math.Round(Brain.Size * 100) }; AutomationProperties.SetName(slide, "Cỡ mèo"); slide.ToolTip = "Cỡ mèo " + slide.Value + "%";
        slide.ValueChanged += delegate { slide.ToolTip = "Cỡ mèo " + slide.Value + "%"; Program.SetSize((int)slide.Value); };
        var board = Ui.Panel(Ui.Row(10, small, slide, large), 14); ((FrameworkElement)board.Child).HorizontalAlignment = HorizontalAlignment.Center; board.Width = 350; board.Height = 58; Ui.Put(body, board, 225, 540, .5);

        var rows = new StackPanel { Margin = new Thickness(26, 8, 26, 0), Height = 352 };
        rows.Children.Add(One("sound", "Tiếng mèo", "", "Meo khi bạn bè nhắn, gừ gừ khi được vuốt. Đang họp thì mèo im.", !Guests.Mute, on => { Guests.Mute = !on; Guests.Save(); if (on) Voice.Meow(); }));
        rows.Children.Add(One("keys", "Trêu khi gõ chữ", "", "Gõ trong Telegram, Zalo, Messenger, ChatGPT... là mèo tới chọc. Mèo chỉ biết bạn đang gõ, không biết gõ gì.", Program.Chat.Teasing, on => Program.SetChat(on, Program.Chat.Reading)));
        rows.Children.Add(One("echo", "Nhại câu chat", "Đọc ô bạn đang gõ, chỉ trong máy này", "Mèo đọc ô bạn đang gõ (trừ ô mật khẩu) và tin mới trong lịch sử Claude Code để đáp đúng chuyện, nhại lại, báo khi Claude làm xong. Không lưu, không gửi đi đâu. Nên tắt khi chia sẻ màn hình.", Program.Chat.Reading, on => Program.SetChat(Program.Chat.Teasing, on)));
        rows.Children.Add(hidden = One("mask", "Ẩn trạng thái", "", "Bạn bè chỉ thấy online hoặc offline, không biết bạn đang họp, đi ăn hay đi vắng.", Guests.Quiet, q => { Guests.Quiet = q; Guests.Save(); }));

        var low = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Height = 132 }; low.Children.Add(Go("clock", "Giờ giấc", "Giờ làm và lời nhắc", () => window.Open(Tab.Hours)));
        if (Account.Ready) low.Children.Add(Go("user", "Tài khoản", "Tài khoản", () => window.Layer(AccountCard.Board(window.CloseLayer), 300, 190, true)));
        var renew = Go("new", "Cập nhật", "Cập nhật app", Manager.Renew); version = (TextBlock)((Panel)renew.Content).Children[1]; version.TextWrapping = TextWrapping.Wrap; version.TextAlignment = TextAlignment.Center; version.MaxWidth = 138; fresh.Margin = new Thickness(0, -4, 12, 0); ((TextBlock)fresh.Child).Text = "!"; var both = new Grid { HorizontalAlignment = HorizontalAlignment.Center }; both.Children.Add(renew); both.Children.Add(fresh); low.Children.Add(both);
        low.Children.Add(Go("off", "Tắt hẳn", "Đóng cửa sổ thì mèo vẫn chơi. Bấm đây là mèo về hết", Program.Quit));
        var all = new StackPanel(); all.Children.Add(rows); all.Children.Add(Ui.Dotted()); all.Children.Add(low); var panel = Ui.Panel(all); panel.Width = 570; panel.Height = 506; Ui.Put(body, panel, 450, 92);
        View = new View { Body = body, Scene = "settings", Paint = (dc, a) => { Backdrop.Room(dc, a); Backdrop.Rug(dc, 225, 528, 190, 38, "#9CCBC4"); }, Sync = Sync, Tick = cast.Tick };
    }

    static Grid One(string icon, string name, string hint, string tip, bool on, Action<bool> changed)
    {
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(72, 0, 0, 0) }; var title = Ui.Text(name, 21); title.HorizontalAlignment = HorizontalAlignment.Left; words.Children.Add(title); if (hint != "") { var h = Ui.Text(hint, 15, Ui.Quiet); h.HorizontalAlignment = HorizontalAlignment.Left; words.Children.Add(h); }
        var row = new Grid { Height = 88, Background = Brushes.Transparent, ToolTip = tip }; row.Children.Add(new Icon(icon, 56) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(words); var turn = Ui.Switch(name, tip, on, changed); turn.HorizontalAlignment = HorizontalAlignment.Right; row.Children.Add(turn); return row;
    }
    static Button Go(string icon, string label, string tip, Action act)
    {
        var inside = new StackPanel(); inside.Children.Add(new Icon(icon, 60) { HorizontalAlignment = HorizontalAlignment.Center }); var t = Ui.Text(label, 18); t.Margin = new Thickness(0, 5, 0, 0); inside.Children.Add(t); var b = Ui.Thing(inside, label, act, tip); b.VerticalAlignment = VerticalAlignment.Center; b.HorizontalAlignment = HorizontalAlignment.Center; return b;
    }

    void Sync()
    {
        if (!body.IsVisible) return;
        hidden.IsEnabled = Guests.Online; hidden.Opacity = Guests.Online ? 1 : .4; version.Text = Updater.State; fresh.Visibility = Ui.See(Updater.Ready);
        if (stood == Guests.MyCoat.Look) return; stood = Guests.MyCoat.Look; cast.Clear(); cat.Children.Clear(); Ui.Stand(cat, cast.Add(Guests.MyCoat, 1.85, Mood.Sit, Prop.None), 1.85, 225, 526).IsHitTestVisible = false; small.Content = new Head(Guests.MyCoat, 30); large.Content = new Head(Guests.MyCoat, 46);
    }
}
