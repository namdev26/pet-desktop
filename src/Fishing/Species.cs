using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

public enum Rank { Junk, Common, Good, Rare, Legend }

// Something that can hang on the hook, and how it is drawn.
public class Species
{
    public string Name, Say; public Rank Rank; public double Least, Most; // kg
    public string A, B; public double Long = 1, High = 1; public string Mark = "", Extra = "", Shape; // Shape: a drawing of its own, for things that are no fish
    public int Worth { get { return Rank == Rank.Junk ? 1 : Rank == Rank.Common ? 3 : Rank == Rank.Good ? 8 : Rank == Rank.Rare ? 30 : 120; } }

    static Species F(string name, Rank r, double least, double most, string a, string b, double l, double h, string mark, string extra, string say) { return new Species { Name = name, Rank = r, Least = least, Most = most, A = a, B = b, Long = l, High = h, Mark = mark, Extra = extra, Say = say }; }
    static Species T(string name, string shape, string say) { return new Species { Name = name, Rank = Rank.Junk, Least = .05, Most = .6, Shape = shape, Say = say }; }

    // The order is the order in the book. Saved by name.
    public static readonly Species[] All =
    {
        F("Cá lòng tong", Rank.Common, .02, .1, "#A9D3E8", "#E9F6FB", .8, .62, "line", "", "Nhỏ mà có võ"),
        F("Cá rô", Rank.Common, .1, .6, "#8FA86B", "#DDE5B8", .9, 1.05, "bars", "spiky", "Rô chiên giòn~"),
        F("Cá diếc", Rank.Common, .1, .8, "#C9B27A", "#F3E9C6", .95, 1, "scales", "", "Nấu canh là hết bài"),
        F("Cá bống", Rank.Common, .05, .3, "#B98A62", "#EBD3B4", .9, .7, "spots", "", "Kho tiêu đi!"),
        F("Cá trê", Rank.Common, .3, 2.5, "#6E6A74", "#CFC8C6", 1.1, .72, "", "whiskers", "Râu dài hơn tui luôn"),
        F("Cá chép", Rank.Common, .5, 4, "#E39A4E", "#FBE3B8", 1.05, 1, "scales", "whiskers", "Chưa kịp hoá rồng"),
        F("Cá lóc", Rank.Good, .5, 5, "#5F7358", "#DCE3C8", 1.2, .72, "bars", "", "Nướng trui thôi!"),
        F("Cá hồng", Rank.Good, .5, 6, "#EE8296", "#FFE0E2", 1, 1.05, "", "spiky", "Hồng cả buổi chiều"),
        F("Cá thu lương", Rank.Good, 1, 9, "#4E7FB0", "#E4F0F8", 1.25, .7, "waves", "", "Thu thì có, lương thì chưa"),
        F("Cá ngủ nướng", Rank.Good, .8, 5, "#A694D6", "#EDE6FB", 1, .95, "", "sleepy", "Đừng gọi, 5 phút nữa thôi"),
        F("Cá nóc cục súc", Rank.Good, .2, 2, "#F2C94F", "#FFF6D8", .82, 1.45, "spots", "spikes", "Đụng vô là phồng"),
        F("Cá deadline", Rank.Rare, 2, 15, "#D9534A", "#FFD9CF", 1.15, .9, "bars", "angry", "Nó dí mình thì có!"),
        F("Cá trăng rằm", Rank.Rare, 1, 12, "#F6E3A0", "#FFFBEA", 1, 1.2, "", "glow", "Sáng cả góc bàn"),
        F("Cá cà phê sữa", Rank.Rare, 1, 8, "#8A5B3F", "#F3DFC3", 1, 1, "swirl", "", "Tỉnh ngủ liền"),
        F("Cá wifi", Rank.Rare, .5, 6, "#58B7B0", "#E0F7F4", 1, .95, "wifi", "", "Full vạch luôn!"),
        F("Cá thứ Sáu", Rank.Legend, 10, 60, "#FF9A62", "#FFE9B8", 1.2, 1.05, "waves", "crown", "CUỐI TUẦN RỒI!!!"),
        F("Cá thưởng Tết", Rank.Legend, 8, 88, "#D8322F", "#FFE07A", 1.15, 1.1, "coins", "crown", "Tháng 13 là có thật!"),
        T("Chiếc dép", "slipper", "Còn một chiếc nữa đâu?"),
        T("USB cũ", "usb", "Có 3 file tên final"),
        T("Deadline tuần trước", "paper", "Thả lại xuống nước đi..."),
        T("Đơn xin nghỉ phép", "letter", "Ký chưa sếp ơi?"),
        T("Ly trà sữa rỗng", "cup", "Còn 2 cục trân châu"),
        T("Phím Esc", "key", "Hèn gì thoát hông được"),
    };
    // Too big for one alone, see Giant. Not in All: they never bite here, are no present and pay for nothing.
    public static readonly Species[] Giants =
    {
        new Species { Name = "Cá voi KPI", Rank = Rank.Legend, Least = 300, Most = 900, Shape = "whale", Say = "Cuối quý mới thấy nó nổi lên" },
        new Species { Name = "Cá mập deadline", Rank = Rank.Legend, Least = 200, Most = 600, Shape = "shark", Say = "Nó tới, cả phòng nín thở" },
        new Species { Name = "Bạch tuộc đa nhiệm", Rank = Rank.Legend, Least = 120, Most = 400, Shape = "octopus", Say = "Tám tay mà việc vẫn chưa xong" },
    };
    public static Species Find(string name) { return All.Concat(Giants).FirstOrDefault(s => s.Name == name); }

    static readonly Brush Ink = Palette.Brush("#7B4030"), Eye = Palette.Brush("#43201A"), White = Palette.Brush("#FFFFFF"), Gold = Palette.Brush("#FFD35C"), Glow = Palette.Brush("#55FFF3B0"), Pink = Palette.Brush("#88FF9696");
    static readonly Pen Edge = Palette.Pen(Ink, 2.2), Fine = Palette.Pen(Ink, 1.5);
    static readonly Geometry Body = Palette.Shape("M-27,0 C-23,-12 -8,-15 5,-12 C14,-10 20,-5 24,-2 C20,6 12,11 3,12 C-9,14 -23,11 -27,0Z"), Belly = Palette.Shape("M-27,1 C-15,5 10,6 24,-1 C20,7 12,11 3,12 C-9,14 -23,11 -27,1Z"),
        TailFin = Palette.Shape("M20,-2 C26,-5 31,-13 38,-13 C35,-6 35,3 38,10 C31,9 26,3 20,0Z"), TopFin = Palette.Shape("M-8,-12 C-4,-21 8,-22 13,-14 L8,-10 L-8,-11Z"), Spiky = Palette.Shape("M-12,-12 L-9,-20 L-5,-14 L-1,-22 L3,-14 L8,-20 L12,-9Z"), SideFin = Palette.Shape("M-6,3 C-2,1 5,3 6,8 C1,10 -5,8 -6,3Z"),
        Bars = Palette.Shape("M-12,-15 L-10,13 M-1,-15 L0,13 M10,-13 L10,11"), Scales = Palette.Shape("M-8,-7 q4,4 0,8 M0,-8 q4,4 0,8 M8,-7 q4,4 0,8 M-4,0 q4,4 0,8 M4,0 q4,4 0,8 M12,-1 q3,3 0,6"), Waves = Palette.Shape("M-12,-7 q4,-4 8,0 t8,0 t8,0 M-10,0 q4,-4 8,0 t8,0 t8,0"),
        Swirl = Palette.Shape("M8,0 C8,-7 -5,-8 -6,0 C-7,7 4,7 4,1 C4,-3 -2,-3 -2,1"), Wifi = Palette.Shape("M-8,-3 C-4,-9 8,-9 12,-3 M-4,1 C-1,-3 5,-3 8,1"), Whisk = Palette.Shape("M-26,3 C-32,4 -34,8 -35,12 M-24,5 C-28,8 -29,12 -28,15"), Crown = Palette.Shape("M-7,0 L-9,-10 L-4,-5 L0,-12 L4,-5 L9,-10 L7,0Z"),
        Spikes = Palette.Shape("M-18,-9 L-22,-15 M-8,-14 L-9,-21 M4,-13 L6,-20 M13,-8 L18,-14 M-18,9 L-22,14 M-7,13 L-8,20 M5,12 L7,18"), Angry = Palette.Shape("M-22,-9 L-13,-6");
    static readonly Dictionary<string, Tuple<string, string>[]> Things = new Dictionary<string, Tuple<string, string>[]>
    {
        { "slipper", new[] { Tuple.Create("#6FA8DC", "M-26,8 C-29,1 -24,-5 -14,-6 L12,-8 C22,-9 28,-3 26,4 C25,9 18,11 8,11 L-18,12 C-23,12 -25,11 -26,8Z"), Tuple.Create("#F2E2B8", "M-6,-7 C-4,-17 10,-18 14,-8 L9,-6 C7,-11 1,-11 -1,-6Z") } },
        { "usb", new[] { Tuple.Create("#C9CED6", "M12,-6 L25,-6 L25,6 L12,6Z"), Tuple.Create("#5B6C8F", "M-24,-9 C-26,-9 -27,-8 -27,-6 L-27,6 C-27,8 -26,9 -24,9 L12,9 L12,-9Z"), Tuple.Create("#F2D16B", "M-20,-4 L-4,-4 L-4,4 L-20,4Z") } },
        { "paper", new[] { Tuple.Create("#FFFDF5", "M-17,-17 L10,-19 L18,-10 L16,16 L-15,18Z"), Tuple.Create("#E46A5E", "M-10,-9 L6,-10 L6,-6 L-10,-5Z M-10,-1 L11,-2 L11,1 L-10,2Z M-10,6 L8,5 L8,8 L-10,9Z") } },
        { "letter", new[] { Tuple.Create("#FFF3D6", "M-24,-14 L24,-14 L24,14 L-24,14Z"), Tuple.Create("#FFE3A3", "M-24,-14 L24,-14 L0,5Z"), Tuple.Create("#E9707A", "M-4,1 C-4,-4 4,-4 4,1 C4,6 -4,6 -4,1Z") } },
        { "cup", new[] { Tuple.Create("#FBEBD6", "M-13,-10 L13,-10 L9,18 L-9,18Z"), Tuple.Create("#C98F5A", "M-10.5,8 L10.5,8 L9,18 L-9,18Z"), Tuple.Create("#8CC7B5", "M-16,-15 L16,-15 L15,-9 L-15,-9Z"), Tuple.Create("#F28A9A", "M3,-15 L8,-29 L12,-28 L7,-15Z"), Tuple.Create("#5A3426", "M-6,14 a2.4,2.4 0 1 0 .1,0Z M4,13 a2.4,2.4 0 1 0 .1,0Z") } },
        { "key", new[] { Tuple.Create("#8C93A3", "M-18,-12 L18,-12 L21,15 L-21,15Z"), Tuple.Create("#E9EDF3", "M-14,-15 L14,-15 L16,8 L-16,8Z") } },
    };

    // About 60 wide, (0, 0) in the middle.
    // mirrored: the picture around it is, writing has to be turned back
    public void Draw(DrawingContext dc, bool mirrored = false)
    {
        if (Giants.Contains(this)) { dc.PushTransform(new ScaleTransform(.32, .32)); GiantArt.Draw(dc, Shape); dc.Pop(); return; }
        if (Shape != null)
        {
            foreach (var part in Things[Shape]) dc.DrawGeometry(Palette.Brush(part.Item1), Edge, Palette.Shape(part.Item2));
            if (Shape == "key") { var t = Rig.Words("Esc", 11); dc.PushTransform(new ScaleTransform(mirrored ? -1 : 1, 1)); dc.DrawText(t, new Point(-t.Width / 2, -11)); dc.Pop(); }
            return;
        }
        if (Extra == "glow") dc.DrawEllipse(Glow, null, new Point(2, 0), 36, 27);
        if (Extra == "crown") dc.DrawEllipse(Glow, null, new Point(2, 0), 40, 28);
        Brush a = Palette.Brush(A), b = Palette.Brush(B);
        Pen mark = Palette.Pen(Palette.Brush(Mark == "coins" ? "#FFE07A" : Mix(A)), 2.4);
        dc.PushTransform(new ScaleTransform(Long * .92, High * .92));
        dc.DrawGeometry(a, Edge, TailFin);
        dc.DrawGeometry(a, Edge, Extra == "spiky" ? Spiky : TopFin);
        if (Extra == "spikes") dc.DrawGeometry(null, Edge, Spikes);
        dc.DrawGeometry(a, Edge, Body);
        dc.PushClip(Body);
        dc.DrawGeometry(b, null, Belly);
        if (Mark == "bars") dc.DrawGeometry(null, Palette.Pen(Palette.Brush(Mix(A)), 4), Bars);
        if (Mark == "scales") dc.DrawGeometry(null, mark, Scales);
        if (Mark == "waves") dc.DrawGeometry(null, mark, Waves);
        if (Mark == "swirl") dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#F3DFC3"), 3), Swirl);
        if (Mark == "wifi") { dc.DrawGeometry(null, Palette.Pen(White, 2.6), Wifi); dc.DrawEllipse(White, null, new Point(2, 5), 2, 2); }
        if (Mark == "line") dc.DrawLine(Palette.Pen(Palette.Brush("#6FA9C9"), 2.4), new Point(-14, -1), new Point(22, -2));
        if (Mark == "spots") foreach (var p in new[] { new Point(-4, -7), new Point(5, -4), new Point(13, -5), new Point(0, 1), new Point(9, 3) }) dc.DrawEllipse(Palette.Brush(Mix(A)), null, p, 2.2, 2.2);
        if (Mark == "coins") foreach (var p in new[] { new Point(-3, -5), new Point(7, -2), new Point(0, 5) }) dc.DrawEllipse(Gold, Fine, p, 3.4, 3.4);
        dc.Pop();
        dc.DrawGeometry(null, Edge, Body);
        dc.DrawGeometry(a, Fine, SideFin);
        dc.Pop();
        double ex = -17 * Long * .92, ey = -3 * High * .92;
        if (Extra == "sleepy") dc.DrawGeometry(null, Palette.Pen(Eye, 2), Palette.Shape("M-20,-3 q3,3 6,0"));
        else { dc.DrawEllipse(Eye, null, new Point(ex, ey), 3.1, 3.5); dc.DrawEllipse(White, null, new Point(ex - 1, ey - 1.3), 1.2, 1.2); }
        dc.DrawEllipse(Pink, null, new Point(ex + 4, ey + 6), 3.2, 2);
        if (Extra == "whiskers") dc.DrawGeometry(null, Fine, Whisk);
        if (Extra == "angry") dc.DrawGeometry(null, Palette.Pen(Eye, 2.2), Angry);
        if (Extra == "crown") { dc.PushTransform(new MatrixTransform(.95, -.2, .2, .95, -11, -13 * High)); dc.DrawGeometry(Gold, Fine, Crown); dc.Pop(); }
    }
    static string Mix(string c) { var x = Art.C(c); return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", (int)(x.R * .74), (int)(x.G * .7), (int)(x.B * .7)); }

    public static string Kilos(double kg) { return kg < 1 ? Math.Round(kg * 1000) + " g" : kg.ToString(kg < 10 ? "0.0" : "0", CultureInfo.InvariantCulture).Replace('.', ',') + " kg"; }
}
