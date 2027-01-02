using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public enum Scene { Arrive, BackToWork, Monday, LunchSoon, Lunch, Yawns, PackUp, Home, Overtime, Payday, Broke, Excel, FinalFile, Shopping, Boss, Stretch }

// Something the user wants to be told at a time of day.
public class Reminder
{
    public TimeSpan At;
    public bool Everyday;
    public string Text = "";
    public DateTime Done = DateTime.MinValue; // the day it was last read
    public bool Showing; // on the screen or on its way there

    // A new time that is already over today is meant for tomorrow.
    public void Move(TimeSpan at, DateTime now) { At = at; Done = at < now.TimeOfDay ? now.Date : DateTime.MinValue; }
}

// A message that stays until the user clicks it.
public class Note
{
    public string Text, Time;
    public string Who; // the friend it is from, null for the user's own
    public Brain Carrier; // the cat that should bring it, if it can
    public Reminder From; // null for the words that belong to the working hours
    public System.Windows.Media.Imaging.BitmapSource Picture; // small, for the cat to hold up. null: only words
    public Action Open; // what reading it opens, may be null
}

// The working day: decides when which scene is due. Knows the clock, the window in use and how long the user was away.
public class Office
{
    public bool On = true;
    public TimeSpan Start = new TimeSpan(8, 30, 0), Lunch = new TimeSpan(11, 45, 0), Afternoon = new TimeSpan(13, 30, 0), End = new TimeSpan(18, 0, 0);
    public int Payday = 5;

    public readonly string[] Notes = { "", "", "", "" }; // the user's own words for: start, lunch, afternoon, end
    public readonly List<Reminder> Reminders = new List<Reminder>();

    // What is still to come today, the next one first.
    public List<KeyValuePair<TimeSpan, string>> Coming(DateTime now)
    {
        bool weekend = now.DayOfWeek == DayOfWeek.Saturday || now.DayOfWeek == DayOfWeek.Sunday; var all = new List<KeyValuePair<TimeSpan, string>>();
        foreach (var r in Reminders.Where(r => r.Text != "" && (r.Everyday || !weekend))) all.Add(new KeyValuePair<TimeSpan, string>(r.At, r.Text));
        if (On && !weekend) { all.Add(new KeyValuePair<TimeSpan, string>(Lunch, "Ăn trưa")); all.Add(new KeyValuePair<TimeSpan, string>(End, "Đi về")); }
        return all.Where(p => p.Key >= now.TimeOfDay).OrderBy(p => p.Key).Take(4).ToList();
    }

    // One per line: "note 1 text", or "at 15:00 everyday-or-not last-day text"
    public string SaveNotes()
    {
        return string.Join("\n", Notes.Select((n, i) => "note " + i + " " + OneLine(n)).Concat(Reminders.Select(r => "at " + Show(r.At) + " " + (r.Everyday ? 1 : 0) + " " + r.Done.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + OneLine(r.Text))));
    }
    static string OneLine(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " "); }

    public void LoadNotes(string text)
    {
        Reminders.Clear();
        foreach (var line in text.Split('\n'))
        {
            var p = line.TrimEnd('\r').Split(new[] { ' ' }, line.StartsWith("note ") ? 3 : 5);
            int i; TimeSpan at; DateTime done;
            if (p[0] == "note" && p.Length == 3 && int.TryParse(p[1], out i) && i >= 0 && i < 4) Notes[i] = p[2].Trim();
            else if (p[0] == "at" && p.Length == 5 && Time(p[1], out at))
            {
                DateTime.TryParseExact(p[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out done);
                Reminders.Add(new Reminder { At = at, Everyday = p[2] == "1", Done = done, Text = p[4].Trim() });
            }
        }
    }

    // The reminder to say now, or null. When the user is away it waits for them, up to two hours.
    public Reminder Due(DateTime now, double idle)
    {
        if (idle > 60) return null;
        var r = Reminders.Where(x => x.Text != "" && !x.Showing && x.Done.Date != now.Date && (x.Everyday || Workday(now)) && now.TimeOfDay >= x.At && now.TimeOfDay < x.At + TimeSpan.FromHours(2)).OrderBy(x => x.At).FirstOrDefault();
        if (r != null) r.Showing = true;
        return r;
    }

    // saved as "1 8:30 11:45 13:30 18:00 5"; anything that makes no sense keeps the usual day
    public static Office Parse(string text)
    {
        var p = (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var o = new Office();
        if (p.Length > 0) o.On = p[0] != "0";
        if (p.Length == 6) o.SetHours(p[1], p[2], p[3], p[4], p[5]);
        return o;
    }

    public bool SetHours(string start, string lunch, string afternoon, string end, string payday)
    {
        TimeSpan a, b, c, d; int day;
        if (!Time(start, out a) || !Time(lunch, out b) || !Time(afternoon, out c) || !Time(end, out d) || !int.TryParse(payday, out day)) return false;
        if (a >= b || b > c || c >= d || day < 1 || day > 31) return false;
        Start = a; Lunch = b; Afternoon = c; End = d; Payday = day;
        return true;
    }

    // 11:45, 11h45 or 18h
    public static bool Time(string s, out TimeSpan t)
    {
        t = TimeSpan.Zero;
        var m = Regex.Match(s.Trim(), @"^(\d{1,2})\s*[:hH.]?\s*(\d{2})?$");
        if (!m.Success) return false;
        int h = int.Parse(m.Groups[1].Value), min = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
        t = new TimeSpan(h, min, 0);
        return h < 24 && min < 60;
    }
    public static string Show(TimeSpan t) { return t.Hours + ":" + t.Minutes.ToString("00"); }
    public override string ToString() { return string.Join(" ", On ? "1" : "0", Show(Start), Show(Lunch), Show(Afternoon), Show(End), Payday); }

    static readonly string[] Shops = { "shopee", "lazada", "tiki", "tiktok shop", "sendo", "taobao", "amazon" };
    static readonly string[] Fun = { "youtube", "facebook", "tiktok", "netflix", "instagram", "threads", "reddit" };
    static readonly string[] Browsers = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "browser", "coccoc" };
    static readonly string[] Editors = { "winword", "excel", "powerpnt", "acrobat", "acrord32", "photoshop", "illustrator", "wps", "et", "wpp", "soffice.bin", "figma", "notepad" };
    static readonly string[] Papers = { "google docs", "google sheets", "google slides", "google tài liệu", "google trang tính", "google trang trình bày" };

    readonly Dictionary<Scene, DateTime> played = new Dictionary<Scene, DateTime>();
    DateTime last = DateTime.MinValue, sitting, there; // sitting: at the computer since, there: in this window since
    string where = "";
    DateTime rest; // one scene at a time
    double fun; // seconds of videos and feeds
    DateTime funEnd;

    static bool Workday(DateTime d) { return d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday; }
    public bool Working(DateTime now)
    {
        var t = now.TimeOfDay;
        return Workday(now) && (t >= Start && t < Lunch || t >= Afternoon && t < End);
    }

    // When the money comes this month: the Friday before if that day is on a weekend.
    DateTime PaydayOf(DateTime month)
    {
        var d = new DateTime(month.Year, month.Month, Math.Min(Payday, DateTime.DaysInMonth(month.Year, month.Month)));
        while (!Workday(d)) d = d.AddDays(-1);
        return d;
    }

    bool Due(Scene s, DateTime now, double minutes)
    {
        DateTime when;
        if (played.TryGetValue(s, out when) && now - when < TimeSpan.FromMinutes(minutes)) return false;
        played[s] = now;
        return true;
    }

    // "bao_cao_final_v2_sua_lan_cuoi": one of these words is a name, two are a cry for help
    public static bool Endless(string title)
    {
        return Regex.Matches(title.ToLowerInvariant(), @"final|cuối|cuoi|sửa|sua(?![a-z])|chốt|chot(?![a-z])|mới nhất|moi nhat|(?<![a-z])v\d+|copy|\(\d+\)|bản sao").Count >= 2;
    }

    // Called about once a second. Returns the scene to play now, or null.
    public Scene? Step(DateTime now, string process, string title, double idle)
    {
        var s = Next(now, process, title, idle);
        if (s != null) rest = now.AddSeconds(40);
        return s;
    }

    Scene? Next(DateTime now, string process, string title, double idle)
    {
        process = (process ?? "").ToLowerInvariant();
        string lower = (title ?? "").ToLowerInvariant(), window = process + "|" + lower;
        double passed = (now - last).TotalSeconds;
        if (passed > 300 || passed < 0) { sitting = there = now; fun = 0; passed = 0; } // just started, or the computer slept
        last = now;
        if (idle > 300) sitting = now;
        if (window != where) { where = window; there = now; }
        if (!On || idle > 120) return null;

        var t = now.TimeOfDay;
        double minute = t.TotalMinutes, day = 60 * 20;
        bool working = Working(now), browser = Browsers.Contains(process);

        if (Workday(now))
        {
            if (Between(minute, End, -5, -.4) && Due(Scene.PackUp, now, day)) return Scene.PackUp;
            if (Between(minute, End, 0, 3) && Due(Scene.Home, now, day)) return Scene.Home;
            if (Between(minute, Lunch, 0, 5) && Due(Scene.Lunch, now, day)) return Scene.Lunch;
            if (Between(minute, Lunch, -10, -5) && Due(Scene.LunchSoon, now, day)) return Scene.LunchSoon;
            if (now < rest) return null;
            if (Notes[0] != "" && Between(minute, Start, 0, 60) && Due(Scene.Arrive, now, day)) return Scene.Arrive;
            if (Notes[2] != "" && Between(minute, Afternoon, 0, 60) && Due(Scene.BackToWork, now, day)) return Scene.BackToWork;
            if (now.Date == PaydayOf(now) && working && Due(Scene.Payday, now, day)) return Scene.Payday;
            if (now.DayOfWeek == DayOfWeek.Monday && Between(minute, Start, -30, 90) && Due(Scene.Monday, now, day)) return Scene.Monday;
            if (Between(minute, Afternoon, 5, 60) && Due(Scene.Yawns, now, day)) return Scene.Yawns;
            var pay = PaydayOf(now); if (pay < now.Date) pay = PaydayOf(new DateTime(now.Year, now.Month, 1).AddMonths(1));
            double left = (pay - now.Date).TotalDays;
            if (left > 0 && left <= 5 && Between(minute, Afternoon, 90, 180) && Due(Scene.Broke, now, day)) return Scene.Broke;
            if (Between(minute, End, 60, 24 * 60) && Due(Scene.Overtime, now, 35)) return Scene.Overtime;
        }

        if (now < rest) return null;
        // not right before a break, that is when everyone gets up anyway
        bool breakSoon = Workday(now) && (Between(minute, Lunch, -12, 5) || Between(minute, End, -12, 5));
        if ((now - sitting).TotalMinutes >= 60 && !breakSoon) { sitting = now; return Scene.Stretch; }

        double here = (now - there).TotalSeconds;
        if (working && browser)
        {
            if (Shops.Any(lower.Contains) && here > 12 && Due(Scene.Shopping, now, 25)) return Scene.Shopping;
            if (Fun.Any(lower.Contains)) { fun += passed; funEnd = now; }
            if (fun >= 600 && Due(Scene.Boss, now, 30)) { fun = 0; return Scene.Boss; }
        }
        if ((now - funEnd).TotalSeconds > 120) fun = 0; // back to work for two minutes: forgiven

        if (!working) return null;
        bool paper = Editors.Contains(process) || browser && Papers.Any(lower.Contains);
        if (paper && here > 6 && Endless(lower) && Due(Scene.FinalFile, now, 45)) return Scene.FinalFile;
        if ((process == "excel" || process == "et" || paper && (lower.Contains("google sheets") || lower.Contains("trang tính"))) && here > 25 && Due(Scene.Excel, now, 50)) return Scene.Excel;
        return null;
    }

    static bool Between(double minute, TimeSpan mark, double from, double to) { return minute >= mark.TotalMinutes + from && minute < mark.TotalMinutes + to; }

    static readonly string[] Callers = { "teams", "zoom", "webex", "skype", "slack", "zalo", "chrome.exe", "msedge.exe", "firefox.exe", "brave.exe", "browser.exe" };

    // Windows notes which program uses the microphone or the camera. Only that is read, nothing is heard or seen.
    public static bool InMeeting()
    {
        foreach (var device in new[] { "microphone", "webcam" })
            using (var root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + device))
            {
                if (root == null) continue;
                if (Calling(root)) return true;
                using (var desktop = root.OpenSubKey("NonPackaged")) if (desktop != null && Calling(desktop)) return true;
            }
        return false;
    }

    static bool Calling(RegistryKey apps)
    {
        foreach (var name in apps.GetSubKeyNames())
        {
            string app = name.ToLowerInvariant();
            if (!Callers.Any(app.Contains)) continue;
            using (var key = apps.OpenSubKey(name))
            {
                if (key == null) continue;
                object start = key.GetValue("LastUsedTimeStart"), stop = key.GetValue("LastUsedTimeStop");
                if (!(start is long) || !(stop is long) || (long)start == 0 || (long)stop != 0) continue;
            }
            // a program that crashed in a call leaves the note behind
            string exe = app.Contains("msteams") ? "ms-teams" : app.Substring(app.LastIndexOf('#') + 1).Replace(".exe", "");
            var running = Process.GetProcessesByName(exe);
            foreach (var p in running) p.Dispose();
            if (running.Length > 0) return true;
        }
        return false;
    }

    public static string Line(Scene s, Random rnd)
    {
        switch (s)
        {
            case Scene.Monday: return Mimic.Pick(rnd, "Thứ 2 rồi hả...", "Hey Siri, tua về Chủ nhật", "5 phút nữa thôi mà...", "Ai phát minh ra thứ 2 vậy?", "Mới thứ 2 mà tui mệt như thứ 6", "Còn 5 ngày nữa mới cuối tuần", "Xin nghỉ hôm nay được hông?");
            case Scene.LunchSoon: return Mimic.Pick(rnd, "10 phút nữa ăn trưa!", "Bụng tui kêu rồi nè", "Chọn món đi, sắp tới giờ rồi", "Ráng chút nữa là được ăn!", "Não đi ăn trước rồi, người theo sau", "Đặt đồ ăn lẹ, sắp cháy đơn đó!");
            case Scene.Lunch: return Mimic.Pick(rnd, "ĂN TRƯA!!!", "Ăn gì? Câu hỏi khó nhất ngày", "Cơm! Cơm! Cơm!", "Nay ai bao?", "Bỏ chuột xuống, cầm đũa lên!", "Trễ là hết sườn đó!", "Mang cá về cho tui nha", "Ăn gì cũng được = chưa biết ăn gì", "Diet thì để mai, mai thì để mốt");
            case Scene.Yawns: return Mimic.Pick(rnd, "Oáp~", "Buồn ngủ quá...", "Căng da bụng, chùng da mắt", "Cà phê đâu...", "Mắt mở mà não đóng rồi", "Oáp... lây luôn", "Người ở đây, hồn đang ngủ", "Loading... 2%");
            case Scene.Home: return Mimic.Pick(rnd, "VỀ THÔI!!!", "Mai tính!", "Tắt máy! Tắt máy!", "Chạy lẹ, sếp kêu lại bây giờ!", "Hết giờ là hết tình!", "Bái bai cả nhà~", "Tan làm: tuyệt đối điện ảnh!", "Ai gọi thì nói tui đi rồi!");
            case Scene.Overtime: return Mimic.Pick(rnd, "OT có lương hông mà ham?", "Ủa, công ty có phát mền hông?", "Đèn văn phòng tắt hết rồi kìa", "Về đi, việc nó hông chạy đâu", "Nhà m ở đây luôn hả?", "Mai cũng còn việc mà, về đi", "Cống hiến vậy sếp có biết hông?", "Cái ghế nó cũng muốn về á", "Tui là mèo mà tui còn xót");
            case Scene.Broke: return Mimic.Pick(rnd, "Đang trong quá trình tích lũy tài sản...", "Còn mấy ngày nữa có lương vậy?", "Nay ăn mì gói nha", "Ví m khê quá rồi", "Đừng mở Shopee, tui xin m đó", "Lương về như người yêu cũ: tới rồi đi", "Tài khoản đang giữ dáng", "Cá hộp cũng được, tui hông chê");
            case Scene.Payday: return Mimic.Pick(rnd, "LƯƠNG VỀ!!!", "Ting ting! Cá đâu?", "Giàu rồi! Giàu tới chiều nay!", "Trả nợ xong còn nhiêu?", "Bao tui đi!", "Hôm nay m là đại gia của tui", "Suộc! Chốt đơn cá đi!");
            case Scene.Excel: return Mimic.Pick(rnd, "VLOOKUP lỗi hả? Biết ngay", "#N/A là gì, ăn được hông?", "Ô này của tui rồi", "Merge cell là một tội ác", "Tui đè lên số liệu xấu cho rồi nè", "Lưu chưa? Lưu chưa? Lưu chưa?");
            case Scene.FinalFile: return Mimic.Pick(rnd, "Lần cuối thứ mấy rồi?", "Final mà còn sửa hả?", "Final của final của final", "Đặt tên file nghe tuyệt vọng ghê", "Khách lại đổi ý hả?", "Tới bản v10 nhớ kêu tui");
            case Scene.Shopping: return Mimic.Pick(rnd, "Chốt đơn hay chốt deadline?", "Mua cho tui cái ổ đi!", "Có pate mèo hông?", "Giỏ hàng đầy, ví thì hông", "Săn sale trong giờ làm, gan ghê", "Freeship hông? Hông thì thôi");
            default: return Mimic.Pick(rnd, "E hèm! Đang làm gì đó?", "Video này có KPI hông?", "Báo cáo tới đâu rồi em?", "Tôi đứng đây nãy giờ rồi đó", "Lên phòng tôi nói chuyện chút", "Mười phút rồi nha em", "Cái này là nghiên cứu thị trường hả?");
        }
    }
    public static string After(string what, Random rnd)
    {
        return what == "meeting" ? Mimic.Pick(rnd, "Cuộc họp này gửi mail được mà?", "Họp xong rồi hả? Chốt được gì hông?", "Tui trốn nãy giờ, mỏi chân ghê", "Họp để hẹn buổi họp sau hả?")
            : what == "home" ? Mimic.Pick(rnd, "Ủa, m chưa về hả?", "Quên đồ, quay lại lấy thôi nha", "Tui về rồi mà nhớ m quá", "Còn ngồi đó? Về đi!")
            : what == "run" ? Mimic.Pick(rnd, "Lẹ lẹ, kẹt xe bây giờ!", "Tui về nhất!", "Quên tắt đèn rồi!", "Né ra, né ra!", "Đứa nào về chót rửa chén!", "Cơm tối ơi, tui tới đây!")
            : what == "stretch" ? Mimic.Pick(rnd, "Ngồi 1 tiếng rồi! Đứng dậy uống nước đi. Vuốt tui thì tui mới tránh", "Cái lưng m kêu cứu nãy giờ kìa! Đứng dậy đi, rồi vuốt tui", "Tới giờ vươn vai! Hông vuốt là tui nằm đây luôn")
            : Mimic.Pick(rnd, "Giỏi! Uống miếng nước nha", "Ngoan, thưởng cho m nhìn tui", "Rồi đó, lưng cảm ơn m");
    }
}
