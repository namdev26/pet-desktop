using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The page with the hours of the working day, what the cats say then, and the user's own reminders.
class Planner
{
    // The time it is, large on the wall.
    class Dial : FrameworkElement
    {
        static readonly Pen Edge = Palette.Pen(Ui.Line, Ui.Thick);
        public Dial() { Width = Height = 306; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new TranslateTransform(153, 153)); var o = new Point(); dc.DrawEllipse(Palette.Brush("#E8837F"), Edge, o, 151, 151); dc.DrawEllipse(Brushes.White, Edge, o, 132, 132);
            var now = DateTime.Now; for (int i = 0; i < 12; i++) Hand(dc, i * 30, 106, 118, 5); Hand(dc, now.Hour % 12 * 30 + now.Minute * .5, 0, 66, 10); Hand(dc, now.Minute * 6, 0, 96, 7); dc.DrawEllipse(Palette.Brush("#E5534F"), Edge, o, 9, 9); dc.Pop();
        }
        static void Hand(DrawingContext dc, double degrees, double from, double to, double wide) { var way = new Vector(Math.Sin(degrees * Math.PI / 180), -Math.Cos(degrees * Math.PI / 180)); dc.DrawLine(Palette.Pen(Ui.Line, wide), new Point() + way * from, new Point() + way * to); }
    }

    public readonly View View;
    readonly Canvas body = new Canvas(), cat = new Canvas(); readonly Cast cast = new Cast(); readonly Dial dial = new Dial(); readonly TextBox[] times = new TextBox[5]; readonly StackPanel list = new StackPanel(); readonly ScrollViewer scroll; string stood; int minute = -1;
    static readonly string[] Names = { "Vào làm", "Ăn trưa", "Vào chiều", "Đi về", "Ngày lương" }, Icons = { "sun", "food", "moon", "house", "pay" };

    public Planner()
    {
        var office = Scenes.Office; Ui.Put(body, dial, 59, 93); body.Children.Add(cat);
        var all = new StackPanel { Margin = new Thickness(18, 2, 18, 0) }; var hours = new StackPanel { IsEnabled = office.On, Opacity = office.On ? 1 : .45 };
        var head = new DockPanel { Height = 54, ToolTip = "Canh giờ ăn trưa, giờ về, ngày lương, nhắc đứng dậy mỗi tiếng, trốn khi bạn họp. Mèo có xem tên cửa sổ đang mở và mic, camera có đang bật không.", Background = Brushes.Transparent };
        var turn = Ui.Switch("Chế độ văn phòng", (string)head.ToolTip, office.On, on => { office.On = on; Program.SaveOffice(); hours.IsEnabled = on; hours.Opacity = on ? 1 : .45; }); DockPanel.SetDock(turn, Dock.Right); head.Children.Add(turn); var title = Ui.Row(12, new Icon("work", 42), Ui.Text("Chế độ văn phòng", 21)); title.HorizontalAlignment = HorizontalAlignment.Left; head.Children.Add(title); all.Children.Add(head);

        string[] now = { Office.Show(office.Start), Office.Show(office.Lunch), Office.Show(office.Afternoon), Office.Show(office.End), office.Payday.ToString() };
        for (int i = 0; i < 5; i++)
        {
            int k = i; var label = Ui.Text(Names[i], 17); label.Width = 84; label.TextAlignment = TextAlignment.Left; times[i] = Time(now[i], i < 4 ? Names[i] : "Ngày lương", i < 4 ? 5 : 2); TextBox note = null; Button hear = null;
            if (i < 4)
            {
                note = Words(office.Notes[i], "mèo tự nói", "Câu mèo nói lúc " + Names[i]); note.TextChanged += delegate { office.Notes[k] = note.Text.Trim(); Program.SaveNotes(); };
                hear = Ui.Pic("play", 34, "Thử " + Names[i], () =>
                {
                    if (k == 1 || k == 3) Scenes.Rehearse(k == 1 ? Scene.Lunch : Scene.Home); // these say the note themselves
                    else if (note.Text.Trim() != "") Scenes.Remind(note.Text.Trim());
                    else Scenes.Rehearse(k == 0 ? Scene.Monday : Scene.Yawns);
                });
            }
            hours.Children.Add(Row(note, Ui.Row(10, new Icon(Icons[i], 36), label, times[i]), hear));
        }
        foreach (var b in times) b.TextChanged += delegate { SaveHours(); };
        all.Children.Add(hours); var line = Ui.Dotted(); line.Margin = new Thickness(0, 5, 0, 5); all.Children.Add(line);

        foreach (var r in office.Reminders) list.Children.Add(MakeRow(r));
        scroll = new ScrollViewer { Content = list, MaxHeight = 138, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; all.Children.Add(scroll);
        var fresh = Words("", "Nhắc gì nè?", "Lời nhắc mới"); Action add = () =>
        {
            string what = fresh.Text.Trim(); if (what == "") { fresh.Focus(); return; }
            var t = DateTime.Now.AddMinutes(30); var r = new Reminder { At = new TimeSpan(t.Hour, t.Minute / 5 * 5, 0), Text = what }; office.Reminders.Add(r); Program.SaveNotes(); fresh.Text = "";
            var row = MakeRow(r); list.Children.Add(row); scroll.UpdateLayout(); scroll.ScrollToEnd(); var time = ((Panel)row.Children[0]).Children.OfType<TextBox>().First(); time.Focus(); time.SelectAll(); // when is what is still open
        };
        fresh.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; add(); } }; all.Children.Add(Row(fresh, Ui.Pic("plus", 38, "Thêm lời nhắc", add), null));
        var panel = Ui.Panel(all); panel.Width = 590; panel.Height = 510; Ui.Put(body, panel, 430, 88);
        View = new View { Body = body, Scene = "home plain", Paint = (dc, a) => Backdrop.Room(dc, a), Sync = Sync, Tick = dt => { cast.Tick(dt); if (minute != DateTime.Now.Minute) { minute = DateTime.Now.Minute; dial.InvalidateVisual(); } } };
    }

    void Sync()
    {
        if (!body.IsVisible || stood == Guests.MyCoat.Look) return; stood = Guests.MyCoat.Look;
        var me = Guests.MyCoat.Copy(); me.Clothes = Outfit.Office; me.Changed(); cast.Clear(); cat.Children.Clear(); Ui.Stand(cat, cast.Add(me, 1.45, Mood.Sit, Prop.None), 1.45, 212, 594).IsHitTestVisible = false;
    }

    // red until the hours make sense, the old ones stay
    void SaveHours()
    {
        bool good = Scenes.Office.SetHours(times[0].Text, times[1].Text, times[2].Text, times[3].Text, times[4].Text); TimeSpan t; int day;
        var bad = times.Select((b, i) => i < 4 ? !Office.Time(b.Text, out t) : !int.TryParse(b.Text, out day) || day < 1 || day > 31).ToArray(); bool order = !good && !bad.Any(b => b); // each by itself is right, but one comes before the other
        for (int i = 0; i < 5; i++) times[i].Background = bad[i] || order && i < 4 ? Ui.Wrong : Sand;
        if (good) Program.SaveOffice();
    }

    DockPanel MakeRow(Reminder r)
    {
        var time = Time(Office.Show(r.At), "Giờ nhắc", 5); var text = Words(r.Text, "nhắc gì nè?", "Nội dung nhắc"); DockPanel row = null;
        time.TextChanged += delegate { TimeSpan t; bool good = Office.Time(time.Text, out t); time.Background = good ? Sand : Ui.Wrong; if (!good) return; r.Move(t, DateTime.Now); Program.SaveNotes(); };
        text.TextChanged += delegate { r.Text = text.Text.Trim(); Program.SaveNotes(); };
        Button days = null; Action show = () => { days.Background = r.Everyday ? Ui.Lit : Brushes.White; days.BorderBrush = r.Everyday ? Ui.Line : Ui.Faint; ((TextBlock)days.Content).Foreground = r.Everyday ? Ui.Ink : Ui.Quiet; AutomationProperties.SetItemStatus(days, r.Everyday ? "đang bật" : "đang tắt"); days.ToolTip = r.Everyday ? "Nhắc cả thứ Bảy, Chủ nhật" : "Chỉ nhắc ngày thường, bấm để nhắc cả thứ Bảy, Chủ nhật"; };
        days = Ui.Tile(Ui.Text("T7 CN", 14), false, "Nhắc cả cuối tuần", () => { r.Everyday = !r.Everyday; Program.SaveNotes(); show(); }, true); days.Width = 58; days.Height = 36; show();
        return row = Row(text, Ui.Row(10, new Icon("bell", 36), time), Ui.Row(10, days, Ui.Pic("play", 34, "Thử xem mèo nói", () => { string s = text.Text.Trim(); if (s != "") Scenes.Remind(s); }), Ui.Pic("bin", 32, "Xoá lời nhắc", () => { Scenes.Office.Reminders.Remove(r); list.Children.Remove(row); Program.SaveNotes(); })));
    }

    static readonly Brush Sand = Palette.Brush("#FFF6DC");
    // wide gets all the room that is left
    static DockPanel Row(FrameworkElement wide, FrameworkElement left, FrameworkElement right)
    {
        var row = new DockPanel { Height = 46, LastChildFill = wide != null }; DockPanel.SetDock(left, Dock.Left); row.Children.Add(left); if (right != null) { right.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(right, Dock.Right); row.Children.Add(right); }
        if (wide != null) { wide.Margin = new Thickness(10, 0, right == null ? 0 : 10, 0); row.Children.Add(wide); } return row;
    }
    static TextBox Time(string value, string name, int most) { var b = Ui.Field("", most, name); b.Text = value; b.Width = 80; b.Height = 38; b.FontSize = 20; b.Padding = new Thickness(2, 0, 2, 2); b.TextAlignment = TextAlignment.Center; b.Background = Sand; return b; }
    static TextBox Words(string value, string hint, string name) { var b = Ui.Field(hint, 120, name); b.Text = value; b.Height = 38; return b; }
}
