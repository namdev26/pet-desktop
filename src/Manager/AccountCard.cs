using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

// The account on the pages: the way in, in front of everything that needs one, and how it stands, at the end of the friends.
static class AccountCard
{
    // Who plays alone finds here what an account is good for, and the way to it. Without a server it stays as it is.
    public static UIElement Guard(UIElement rest)
    {
        if (!Account.Ready) return rest;
        var row = new DockPanel();
        var enter = FriendsPage.Button("Đăng nhập", Manager.Yellow, Program.AskWho); DockPanel.SetDock(enter, Dock.Right); row.Children.Add(enter);
        var why = Manager.Text("Đăng nhập để giữ cá, đồ và bạn bè, máy nào cũng chơi tiếp được", 15, true); why.TextWrapping = TextWrapping.Wrap; why.HorizontalAlignment = HorizontalAlignment.Left; row.Children.Add(why);
        var card = Manager.Group(row);
        var page = new StackPanel(); page.Children.Add(card); page.Children.Add(rest);

        Action show = () => { card.Visibility = See(!Account.SignedIn); rest.Visibility = See(Account.SignedIn); };
        Account.Changed += show; show();
        return page;
    }

    // the same in the middle of a board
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

    public static UIElement State()
    {
        var head = Manager.Text("Tài khoản", 15, true); head.HorizontalAlignment = HorizontalAlignment.Left;
        var dot = new Ellipse { Width = 9, Height = 9, Margin = new Thickness(0, 2, 6, 0) }; var state = Manager.Hint("");
        var line = new StackPanel { Orientation = Orientation.Horizontal }; line.Children.Add(dot); line.Children.Add(state);
        var note = Manager.Hint(""); note.Margin = new Thickness(0, 8, 0, 0);
        string said = null; bool sure = false, asking = false; // said: the answer to the last button. asking: there is none yet
        Action show = null;
        Func<Action, Action<string>> answer = worked => { asking = true; said = null; return wrong => { asking = false; said = wrong; if (wrong == null) worked(); show(); note.UpdateLayout(); note.BringIntoView(); }; };

        var leave = FriendsPage.Button("Đăng xuất", Brushes.White, Account.SignOut);
        var others = FriendsPage.Button("Đăng xuất máy khác", Brushes.White, () => { Account.SignOutOthers(answer(() => said = "Các máy khác đã đăng xuất")); show(); });
        var erase = FriendsPage.Button("Xoá tài khoản", Brushes.White, () =>
        {
            if (!sure) sure = true; else { sure = false; Account.Erase(answer(() => { })); }
            show(); note.UpdateLayout(); note.BringIntoView();
        });
        Action calm = () => { if (!sure) return; sure = false; show(); };
        erase.LostKeyboardFocus += delegate { calm(); };
        erase.KeyDown += (s, e) => { if (e.Key == Key.Escape) calm(); };
        var row = new WrapPanel { Margin = new Thickness(-8, 4, 0, 0) };
        foreach (var b in new[] { leave, others, erase }) { b.Margin = new Thickness(8, 8, 0, 0); row.Children.Add(b); }
        var all = new StackPanel(); all.Children.Add(head); all.Children.Add(line); all.Children.Add(row); all.Children.Add(note);
        var card = Manager.Group(all);
        card.IsVisibleChanged += delegate { sure = false; said = null; show(); };

        show = () =>
        {
            dot.Fill = Palette.Brush(Account.Up ? "#6BBF7B" : "#E8B84A");
            state.Text = !Account.Up ? Account.Problem ?? "Đang nối mạng..." : Account.Sessions > 1 ? "Đã nối, " + Account.Sessions + " máy đang đăng nhập" : "Đã nối, chỉ có máy này đăng nhập";
            others.Visibility = See(Account.Sessions > 1);
            others.IsEnabled = erase.IsEnabled = Account.Up && !asking; leave.IsEnabled = !asking;
            ((TextBlock)erase.Content).Text = sure ? "Xoá thật?" : "Xoá tài khoản"; erase.BorderBrush = sure ? Alarm : Palette.Brush("#E0CDB2");
            note.Text = sure ? "Cá, đồ và bạn bè mất luôn, không lấy lại được đâu. Vẫn muốn xoá thì bấm lần nữa nha." : said ?? (Account.Up ? Account.Problem : null) ?? "";
            note.Foreground = sure ? Alarm : Manager.Quiet; note.Visibility = See(note.Text != "");
        };
        Account.Changed += show; show();
        return card;
    }

    static readonly Brush Alarm = Palette.Brush("#B8443C");
    static Visibility See(bool v) { return v ? Visibility.Visible : Visibility.Collapsed; }
}
