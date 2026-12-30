using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

// What everybody sees of a guild: its name, and a colour and a picture on the flag. Both are saved and sent by number, new ones go to the end.
public class Flag
{
    public string Id, Name; public int Color, Mark;
    public string Look { get { return Id + "|" + Color + "|" + Mark + "|" + Name; } }

    public static readonly string[] Strong = { "#4E8FD0", "#E4607A", "#5FA85A", "#8A6BD1", "#EE8A3A", "#E2B12A", "#3FA39A", "#4A4858" },
        Pale = { "#BFE0F7", "#FFD0D6", "#CDEBC4", "#DED2F7", "#FFDDBB", "#FFF0B0", "#C3EBE6", "#D5D3DE" },
        ColorNames = { "xanh dương", "hồng", "xanh lá", "tím", "cam", "vàng", "xanh ngọc", "xám" },
        Marks = { "Cá ngủ nướng", "Ly trà sữa rỗng", "Cá deadline", "Cá nóc cục súc", "Cá wifi", "Chiếc dép", "Cá thứ Sáu", "Cá cà phê sữa", "Phím Esc", "Cá trăng rằm", "Đơn xin nghỉ phép", "Cá thưởng Tết" };
    // a newer version may have more of them
    public string Ink { get { return Strong[Within(Color, Strong.Length)]; } }
    public string Paper { get { return Pale[Within(Color, Pale.Length)]; } }
    static int Within(int i, int n) { return i < 0 || i >= n ? 0 : i; }

    static readonly Brush Line = Palette.Brush("#7B4030");
    static readonly Pen Edge = Palette.Pen(Line, 2.2), Pole = Palette.Pen(Line, 4), Fine = Palette.Pen(Line, 1.3), Stick = Palette.Pen(Line, 1.7);
    static readonly Geometry Cloth = Palette.Shape("M0,-52 C12,-60 24,-44 40,-52 L40,-24 C24,-16 12,-32 0,-24Z"), Small = Palette.Shape("M0,0 L11,3.5 L0,8Z");

    // 44 wide and 58 high, the foot of the pole at (0, 0)
    public void Draw(DrawingContext dc)
    {
        dc.DrawLine(Pole, new Point(0, 0), new Point(0, -52));
        dc.DrawGeometry(Palette.Brush(Ink), Edge, Cloth);
        dc.PushTransform(new MatrixTransform(.42, 0, 0, .42, 20, -38)); Species.Find(Marks[Within(Mark, Marks.Length)]).Draw(dc); dc.Pop();
    }
    // on a name: 12 wide, 16 high, (0, 0) at the top of the pole
    public void DrawSmall(DrawingContext dc) { dc.DrawLine(Stick, new Point(0, 0), new Point(0, 15)); dc.DrawGeometry(Palette.Brush(Ink), Fine, Small); }
}

public class Mate { public string Id, Name; public long Since; }

// A few friends under one flag. It lives on the server (see Cloud.Guild and docs/firebase-rules.json), here is what follows from it.
public class Guild : Flag
{
    public const int Most = 10, Cries = 3, NameLength = 12, CryLength = 40;
    public const long Lost = 14 * 24 * 3600000L; // the leader was not seen for this long: somebody else may take over
    public static readonly KeyValuePair<string, int>[] Price = { new KeyValuePair<string, int>("Cá rô", 30), new KeyValuePair<string, int>("Cá hồng", 10), new KeyValuePair<string, int>("Cá deadline", 1) };

    public string Leader; public long Seen; // when the leader was there last
    public List<Mate> Mates = new List<Mate>(); // the one who came first is first
    public string Cry; public long CriedAt; public int CryDay, Cried; // what the leader called out last, and how many times on that day

    public bool Has(string id) { return Mates.Any(m => m.Id == id); }
    public bool Full { get { return Mates.Count >= Most; } }
    // Who leads when this one goes: the one who has been here longest. Null when nobody is left.
    public string After(string leaving) { var next = Mates.FirstOrDefault(m => m.Id != leaving); return next == null ? null : next.Id; }
    public bool Leaderless(long now) { return now - Seen > Lost; }
    public static int Day(DateTime d) { return (int)(d.Date - new DateTime(2020, 1, 1)).TotalDays; }
    public int CriesLeft(int today) { return CryDay == today ? Math.Max(0, Cries - Cried) : Cries; }

    // One line without anything odd in it. Empty when nothing is left of it.
    public static string Clean(string s, int most)
    {
        s = string.Join(" ", new string((s ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        if (s.Length <= most) return s;
        return s.Substring(0, char.IsHighSurrogate(s[most - 1]) ? most - 1 : most).TrimEnd();
    }
}

public class Invitation : Flag { public string From; }
