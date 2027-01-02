using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

// The account on the pages: the way in, in front of everything that needs one, and how it stands, at the end of the friends.
static class AccountCard
{
    // Who plays alone finds here what an account is good for, and the way to it.
    public static FrameworkElement Way()
    {
        var all = new StackPanel { Width = 380 }; var why = Ui.Wrapped("Đăng nhập để giữ cá, đồ và bạn bè, máy nào cũng chơi tiếp được", 20); why.TextAlignment = TextAlignment.Center; why.Margin = new Thickness(0, 0, 0, 20); all.Children.Add(why);
        all.Children.Add(Ui.Go("Đăng nhập", "Đăng nhập", Program.AskWho, 24)); return all;
    }

    // Why nothing comes from the server right now, or null. wait: what to say while the line is broken.
    public static string Down(string wait)
    {
        if (!Account.SignedIn || Account.Up) return null;
        if (!Account.Trying) return Account.Problem;
        return Account.Id == null ? "Đang nối mạng, nối xong là thấy lại cá và đồ nha" : wait; // nothing is known yet after a start, that looks like an empty bag
    }

    // gone: puts the board away
    public static FrameworkElement Board(Action gone)
    {
        var all = new StackPanel { Width = 384 }; var board = Ui.Panel(all, 14); board.Padding = new Thickness(26, 20, 26, 22);
        if (!Account.SignedIn) { all.Children.Add(Way()); return board; }
        var dot = new Ellipse { Width = 13, Height = 13 }; var state = Ui.Text("", 17); state.TextTrimming = TextTrimming.None; var line = Ui.Row(8, dot, state); line.HorizontalAlignment = HorizontalAlignment.Center; line.Margin = new Thickness(0, 6, 0, 16);
        var note = Ui.Wrapped("", 16); note.TextAlignment = TextAlignment.Center; note.HorizontalAlignment = HorizontalAlignment.Center; note.Margin = new Thickness(0, 12, 0, 0); note.Height = 46; AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
        string said = null; bool sure = false, asking = false; Action show = null; // said: the answer to the last button. asking: there is none yet
        Func<Action, Action<string>> answer = worked => { asking = true; said = null; return wrong => { asking = false; said = wrong; if (wrong == null) worked(); else if (!board.IsLoaded) Scenes.Remind(wrong); show(); }; };

        var leave = Ui.Go("Đăng xuất", "Đăng xuất", Account.SignOut, 19); var others = Ui.Go("Đăng xuất máy khác", "Đăng xuất máy khác", () => { Account.SignOutOthers(answer(() => said = "Các máy khác đã đăng xuất")); show(); }, 19);
        var erase = Ui.Go("Xoá tài khoản", "Xoá tài khoản", () => { if (!sure) sure = true; else { sure = false; Account.Erase(answer(() => { })); } show(); }, 19);
        Action calm = () => { if (!sure) return; sure = false; show(); }; erase.LostKeyboardFocus += delegate { calm(); }; erase.KeyDown += (s, e) => { if (e.Key == Key.Escape && sure) { e.Handled = true; calm(); } };
        foreach (var e in new UIElement[] { new Icon("user", 66) { HorizontalAlignment = HorizontalAlignment.Center }, line, leave, others, erase, note }) all.Children.Add(e);
        foreach (var b in new[] { leave, others, erase }) { b.Width = 250; b.Margin = new Thickness(0, 0, 0, 8); }

        show = () =>
        {
            if (!Account.SignedIn) { if (board.IsLoaded) gone(); return; } // it may be put away already, and something else be there
            dot.Fill = Palette.Brush(Account.Up ? "#3FAE5A" : "#E8B84A"); state.Text = !Account.Up ? Account.Trying ? "Đang nối mạng..." : "Chưa nối được" : Account.Sessions > 1 ? Account.Sessions + " máy đang đăng nhập" : "Chỉ có máy này đăng nhập";
            others.Visibility = Ui.See(Account.Sessions > 1); others.IsEnabled = erase.IsEnabled = Account.Up && !asking; leave.IsEnabled = !asking;
            Ui.Say(erase, sure ? "Xoá thật?" : "Xoá tài khoản"); AutomationProperties.SetName(erase, sure ? "Xoá thật?" : "Xoá tài khoản"); erase.Background = sure ? Ui.Red : Brushes.White; ((TextBlock)erase.Content).Foreground = sure ? Brushes.White : Ui.Bad;
            note.Text = sure ? "Cá, đồ và bạn bè mất luôn, không lấy lại được. Vẫn muốn xoá thì bấm lần nữa" : said ?? Account.Problem ?? ""; note.Foreground = sure ? Ui.Bad : Ui.Quiet;
        };
        board.Loaded += delegate { Account.Changed += show; show(); }; board.Unloaded += delegate { Account.Changed -= show; }; show();
        return board;
    }
}
