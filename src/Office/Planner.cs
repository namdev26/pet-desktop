using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

// The page with the user's own reminders, the hours of the working day and what the cats say then.
class Planner
{
    static readonly Brush Bad = Palette.Brush("#FFD9D6");
    readonly TextBox[] times = new TextBox[4];
    readonly TextBox payday;
    readonly StackPanel list = new StackPanel();

    public static UIElement Make() { return new Planner().page; }
    readonly StackPanel page = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };

    Planner()
    {
        var office = Scenes.Office; Manager.Fitted += slim => room.Visibility = Manager.See(!slim);

        var mine = new StackPanel();
        var head = Manager.Text("Lời nhắc", 15, true); head.HorizontalAlignment = HorizontalAlignment.Left; head.Margin = new Thickness(0, 0, 0, 6);
        mine.Children.Add(head);
        foreach (var r in office.Reminders) list.Children.Add(MakeRow(r));
        mine.Children.Add(list);
        var add = Manager.Press(Manager.Text("+ Thêm", 14, true), Manager.Yellow, "Thêm lời nhắc", () =>
        {
            var t = DateTime.Now.AddMinutes(30);
            var r = new Reminder { At = new TimeSpan(t.Hour, t.Minute / 5 * 5, 0), Text = "" };
            office.Reminders.Add(r);
            var row = MakeRow(r);
            list.Children.Add(row);
            row.Loaded += delegate { ((Panel)row).Children.OfType<TextBox>().Last().Focus(); };
        });
        add.Padding = new Thickness(16, 7, 16, 7); add.HorizontalAlignment = HorizontalAlignment.Left; add.Margin = new Thickness(0, 8, 0, 0);
        mine.Children.Add(add);
        page.Children.Add(Manager.Group(mine));

        var hours = new StackPanel { Margin = new Thickness(0, 12, 0, 0), IsEnabled = office.On, Opacity = office.On ? 1 : .45 };
        var day = new StackPanel();
        day.Children.Add(Manager.Switch("Chế độ văn phòng", "", "Canh giờ ăn trưa, giờ về, ngày lương, nhắc đứng dậy mỗi tiếng, trốn khi bạn họp. Mèo có xem tên cửa sổ đang mở và mic, camera có đang bật không.", office.On, on =>
        {
            office.On = on; Program.SaveOffice();
            hours.IsEnabled = on; hours.Opacity = on ? 1 : .45;
        }));
        day.Children.Add(hours);

        string[] names = { "Vào làm", "Ăn trưa", "Vào chiều", "Đi về" };
        string[] now = { Office.Show(office.Start), Office.Show(office.Lunch), Office.Show(office.Afternoon), Office.Show(office.End) };
        payday = Box(office.Payday.ToString(), 64, "Ngày lương", 2, "");
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            times[i] = Box(now[i], 64, names[i], 5, "");
            times[i].TextChanged += delegate { SaveHours(); };
            var note = Box(office.Notes[i], double.NaN, "Câu mèo nói lúc " + names[i], 120, "mèo tự nói");
            note.TextChanged += delegate { office.Notes[k] = note.Text.Trim(); Program.SaveNotes(); };
            hours.Children.Add(Row(note, Label(names[i]), times[i], Wide(Small("Thử", "Thử " + names[i], () =>
            {
                if (k == 1 || k == 3) Scenes.Rehearse(k == 1 ? Scene.Lunch : Scene.Home); // these say the note themselves
                else if (note.Text.Trim() != "") Scenes.Remind(note.Text.Trim());
                else Scenes.Rehearse(k == 0 ? Scene.Monday : Scene.Yawns);
            }))));
        }
        payday.TextChanged += delegate { SaveHours(); };
        hours.Children.Add(Row(new TextBlock(), Label("Ngày lương"), payday));
        page.Children.Add(Manager.Group(day));
    }

    void SaveHours()
    {
        bool good = Scenes.Office.SetHours(times[0].Text, times[1].Text, times[2].Text, times[3].Text, payday.Text);
        foreach (var b in times.Concat(new[] { payday })) b.Background = good ? Brushes.White : Bad; // red until the hours make sense, the old ones stay
        if (good) Program.SaveOffice();
    }

    FrameworkElement MakeRow(Reminder r)
    {
        var time = Box(Office.Show(r.At), 64, "Giờ nhắc", 5, "");
        var text = Box(r.Text, double.NaN, "Nội dung nhắc", 120, "nhắc gì nè?");
        var days = Manager.Text("T7, CN", 13, false); Wide(days);
        var weekend = new CheckBox { Content = days, ToolTip = "Nhắc cả thứ Bảy, Chủ nhật", IsChecked = r.Everyday, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        AutomationProperties.SetName(weekend, "Nhắc cả cuối tuần");
        time.TextChanged += delegate
        {
            TimeSpan t;
            bool good = Office.Time(time.Text, out t);
            time.Background = good ? Brushes.White : Bad;
            if (!good) return;
            r.Move(t, DateTime.Now);
            Program.SaveNotes();
        };
        text.TextChanged += delegate { r.Text = text.Text.Trim(); Program.SaveNotes(); };
        weekend.Checked += delegate { r.Everyday = true; Program.SaveNotes(); };
        weekend.Unchecked += delegate { r.Everyday = false; Program.SaveNotes(); };
        FrameworkElement row = null;
        var drop = Small("Xoá", "Xoá lời nhắc", () => { Scenes.Office.Reminders.Remove(r); list.Children.Remove(row); Program.SaveNotes(); });
        return row = Row(text, time, null, drop, Try(() => text.Text.Trim()), weekend);
    }

    // The first one gets all the room that is left. Those up to a null, or up to the third, stand left of it, the others right.
    static FrameworkElement Row(FrameworkElement wide, params FrameworkElement[] parts)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        int gap = Array.IndexOf(parts, null);
        if (gap < 0) gap = 2;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == null) continue;
            DockPanel.SetDock(parts[i], i < gap ? Dock.Left : Dock.Right);
            row.Children.Add(parts[i]);
        }
        wide.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(wide);
        return row;
    }
    static TextBlock Label(string s) { var t = Manager.Text(s, 14, false); t.Width = 82; return t; }

    // empty: what a grey hint in the empty box says
    static TextBox Box(string value, double width, string name, int longest, string empty)
    {
        bool time = width < 100;
        var b = new TextBox { Text = value, Width = width, MaxLength = longest, Margin = new Thickness(0, 0, time ? 10 : 0, 0), TextAlignment = time ? TextAlignment.Center : TextAlignment.Left };
        AutomationProperties.SetName(b, name);
        if (empty != "") Manager.Ghost(b, empty);
        return b;
    }
    static Button Small(string label, string name, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 13, true), Brushes.White, name, act);
        b.Padding = new Thickness(11, 5, 11, 5); b.Margin = new Thickness(8, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }
    static Button Try(Func<string> words) { return Wide(Small("Thử", "Thử xem mèo nói", () => { if (words() != "") Scenes.Remind(words()); })); }
    // a narrow window needs the room for the words
    static T Wide<T>(T b) where T : FrameworkElement { b.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding { Source = room, Path = new PropertyPath("Visibility") }); return b; }
    static readonly Border room = new Border();
}
