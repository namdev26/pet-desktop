using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

public enum Outfit { None, Winter, Straw, Rain, Sleep, Swim, Chef, Tet, King, Angler, Office, Bee, Dino, Pirate, Space, Hero, Witch, Sunproof, Auntie, Boss, Noodle, Toast, Banana, Mummy, Nugget } // saved and sent by number: new ones go to the end

// Clothes, bought with fish. Body parts are in units of the body (w, h), head parts in units of the head, like in Rig.
public class Wardrobe
{
    public Outfit Kind; public string Name, Say; public KeyValuePair<string, int>[] Price;
    public static Wardrobe Of(Outfit o) { return All.FirstOrDefault(w => w.Kind == o); }
    static Wardrobe W(Outfit k, string name, string say, params object[] price) { return new Wardrobe { Kind = k, Name = name, Say = say, Price = Enumerable.Range(0, price.Length / 2).Select(i => new KeyValuePair<string, int>((string)price[2 * i + 1], (int)price[2 * i])).ToArray() }; }
    public static readonly Wardrobe[] All =
    {
        W(Outfit.Winter, "Đồ mùa đông", "Máy lạnh công ty 18 độ", 30, "Cá rô", 20, "Cá bống", 5, "Cá hồng"),
        W(Outfit.Straw, "Nón lá", "Ra đồng một chuyến", 40, "Cá lòng tong", 15, "Cá lóc"),
        W(Outfit.Rain, "Áo mưa", "Kẹt xe trời mưa, quen rồi", 30, "Cá trê", 12, "Cá thu lương", 4, "Chiếc dép"),
        W(Outfit.Sleep, "Đồ ngủ", "Hôm nay làm ở nhà nha", 20, "Cá ngủ nướng", 6, "Ly trà sữa rỗng", 1, "Cá cà phê sữa"),
        W(Outfit.Swim, "Phao vịt", "Hè tới sớm trong tim tui", 60, "Cá lòng tong", 15, "Cá nóc cục súc", 6, "Chiếc dép"),
        W(Outfit.Chef, "Đầu bếp", "Cá này kho hay chiên?", 25, "Cá rô", 25, "Cá diếc", 25, "Cá trê", 1, "Cá deadline"),
        W(Outfit.Tet, "Đồ Tết", "Năm mới lì xì cá nha!", 40, "Cá chép", 9, "Cá hồng", 1, "Cá trăng rằm"),
        W(Outfit.Angler, "Cần thủ", "Nghề tay trái thành nghề chính", 25, "Cá rô", 25, "Cá chép", 10, "Cá lóc"),
        W(Outfit.Office, "Nhân viên gương mẫu", "Đi trễ nhưng áo thẳng", 12, "Cá thu lương", 6, "Deadline tuần trước", 3, "Đơn xin nghỉ phép"),
        W(Outfit.Bee, "Ong chăm chỉ", "Bận như ong, lương như kiến", 35, "Cá diếc", 14, "Cá nóc cục súc", 4, "USB cũ"),
        W(Outfit.Dino, "Khủng long", "Gầm! À nhầm, meo!", 45, "Cá trê", 20, "Cá lóc", 1, "Cá deadline"),
        W(Outfit.Pirate, "Cướp biển", "Giao cá ra đây!", 50, "Cá bống", 20, "Cá hồng", 2, "Cá deadline"),
        W(Outfit.Witch, "Phù thuỷ", "Úm ba la, sếp quên deadline", 25, "Cá ngủ nướng", 6, "Phím Esc", 2, "Cá trăng rằm"),
        W(Outfit.Hero, "Siêu mèo", "Giải cứu thế giới sau giờ làm", 30, "Cá thu lương", 2, "Cá wifi", 2, "Cá cà phê sữa"),
        W(Outfit.Space, "Phi hành gia", "Bay khỏi cuộc họp này", 60, "Cá rô", 30, "Cá nóc cục súc", 3, "Cá trăng rằm"),
        W(Outfit.King, "Vua hồ cá", "Quỳ xuống, dâng cá!", 99, "Cá chép", 3, "Cá wifi", 1, "Cá thứ Sáu"),
        W(Outfit.Toast, "Bánh mì kẹp mèo", "Pate mèo nguyên con", 40, "Cá bống", 10, "Cá hồng", 1, "Cá cà phê sữa"),
        W(Outfit.Noodle, "Mì tôm cuối tháng", "Lương về là có thêm trứng", 50, "Cá lòng tong", 15, "Cá thu lương", 6, "Ly trà sữa rỗng"),
        W(Outfit.Auntie, "Cô Ba hàng xóm", "Tui hông nhiều chuyện, tui kể thôi", 40, "Cá rô", 15, "Cá nóc cục súc", 8, "Chiếc dép"),
        W(Outfit.Sunproof, "Ninja chống nắng", "Xi nhan trái, quẹo phải", 35, "Cá diếc", 18, "Cá lóc", 1, "Cá wifi"),
        W(Outfit.Boss, "Đại ca xóm", "Có gì từ từ nói, anh nóng tính", 45, "Cá trê", 20, "Cá nóc cục súc", 1, "Cá deadline"),
        W(Outfit.Banana, "Chuối buồn", "Tui hông khóc, sương thôi", 40, "Cá chép", 18, "Cá ngủ nướng"),
        W(Outfit.Mummy, "Xác ướp toilet", "Ai lấy hết giấy? Tui.", 25, "Cá ngủ nướng", 8, "Deadline tuần trước", 4, "Đơn xin nghỉ phép"),
        W(Outfit.Nugget, "Cục vàng của mẹ", "Là vàng thiệt, đừng hiểu lầm", 60, "Cá chép", 3, "Cá trăng rằm", 1, "Cá thưởng Tết"),
    };

    static readonly Brush Ink = Palette.Brush("#7B4030"), White = Palette.Brush("#FFFFFF"), Gold = Palette.Brush("#FFD35C"), Red = Palette.Brush("#D8413C"), Teal = Palette.Brush("#3F9C96"), Cream = Palette.Brush("#FFF3D6"), Straw = Palette.Brush("#F0D59A"), Yellow = Palette.Brush("#FFCF4A"), Blue = Palette.Brush("#7FA9E0"), Snow = Palette.Brush("#F7FAFF"), Orange = Palette.Brush("#F2913D"), Violet = Palette.Brush("#7A5BB8"), Fur = Palette.Brush("#FFFDF6"), Spot = Palette.Brush("#43201A"), Pink = Palette.Brush("#F6A6A8");
    static readonly Pen Edge = Palette.Pen(Ink, 2.2), Fine = Palette.Pen(Ink, 1.6), Knit = Palette.Pen(Palette.Brush("#EFFAF8"), 3), StrawLine = Palette.Pen(Palette.Brush("#CDA864"), 1.4), GoldLine = Palette.Pen(Gold, 2), Shade = Palette.Pen(Palette.Brush("#E0A92E"), 1.6);

    static readonly Geometry
        Beanie = Palette.Shape("M-43,-13 C-47,-46 -22,-57 0,-57 C22,-57 47,-46 43,-13 C22,-24 -22,-24 -43,-13Z"), Brim = Palette.Shape("M-46,-10 C-48,-18 -44,-22 -38,-24 C-20,-32 20,-32 38,-24 C44,-22 48,-18 46,-10 C22,-21 -22,-21 -46,-10Z"), Rib = Palette.Shape("M-28,-29 L-29,-19 M-14,-31 L-14.5,-21 M0,-32 L0,-22 M14,-31 L14.5,-21 M28,-29 L29,-19"), Zig = Palette.Shape("M-39,-34 L-31,-41 L-22,-35 L-12,-43 L-1,-37 L10,-43 L21,-35 L30,-41 L39,-34"),
        Scarf = Palette.Shape("M-30,-7 C-16,6 16,6 30,-7 C34,-1 32,6 27,9 C12,17 -12,17 -27,9 C-32,6 -34,-1 -30,-7Z"), ScarfEnd = Palette.Shape("M10,10 L24,7 L29,33 L13,36Z"),
        Cone = Palette.Shape("M-56,-13 C-36,-32 -14,-52 0,-64 C14,-52 36,-32 56,-13 C30,-1 -30,-1 -56,-13Z"), ConeLines = Palette.Shape("M-42,-20 C-20,-10 20,-10 42,-20 M-29,-32 C-14,-25 14,-25 29,-32 M-16,-45 C-8,-41 8,-41 16,-45 M0,-64 L0,-5 M0,-64 L-30,-9 M0,-64 L30,-9"), Strap = Palette.Shape("M-34,-6 C-36,14 -22,33 0,36 C22,33 36,14 34,-6"),
        Hood = Palette.Shape("F0 M0,-40 C12,-40 20,-38 26,-34 C32,-44 38,-55 43,-53 C50,-50 50,-26 48,-8 C55,14 40,40 0,40 C-40,40 -55,14 -48,-8 C-50,-26 -50,-50 -43,-53 C-38,-55 -32,-44 -26,-34 C-20,-38 -12,-40 0,-40Z M1,-23 C24,-23 38,-11 38,6 C38,22 22,30 1,30 C-20,30 -36,22 -36,6 C-36,-11 -22,-23 1,-23Z"),
        NightCap = Palette.Shape("M-41,-16 C-40,-42 -14,-55 8,-53 C34,-51 56,-36 61,-6 C54,-14 46,-21 38,-25 C24,-32 -18,-31 -41,-16Z"), NightBrim = Palette.Shape("M-46,-10 C-47,-17 -42,-23 -34,-26 C-16,-33 18,-33 37,-26 C43,-23 47,-18 46,-11 C24,-22 -22,-22 -46,-10Z"),
        ChefTop = Palette.Shape("M-27,-24 C-30,-34 -31,-40 -29,-43 C-44,-46 -42,-66 -25,-65 C-20,-79 4,-81 9,-69 C24,-77 42,-62 32,-49 C31,-44 30,-34 28,-24Z"), ChefBand = Palette.Shape("M-29,-30 C-12,-36 12,-36 30,-30 L29,-19 C12,-25 -12,-25 -28,-19Z"), ChefFold = Palette.Shape("M-12,-38 C-14,-46 -13,-53 -10,-58 M7,-38 C8,-46 9,-52 12,-57"),
        Turban = Palette.Shape("M-43,-15 C-46,-34 -24,-45 0,-45 C24,-45 46,-34 43,-15 C22,-28 -22,-28 -43,-15Z"), Fold = Palette.Shape("M-41,-23 C-20,-36 20,-36 41,-23 M-36,-32 C-18,-42 18,-42 36,-32"),
        Crown = Palette.Shape("M-27,-24 L-33,-53 L-16,-40 L0,-62 L16,-40 L33,-53 L27,-24 C12,-31 -12,-31 -27,-24Z"),
        Bow = Palette.Shape("M0,0 C-5,-8 -14,-9 -14,-2 C-14,5 -6,6 0,0Z M0,0 C5,-8 14,-9 14,-2 C14,5 6,6 0,0Z");

    static readonly Brush Olive = Palette.Brush("#A9A36A"), Khaki = Palette.Brush("#D9C48F"), Sky = Palette.Brush("#D5E6F7"), Navy = Palette.Brush("#3F5F9A"), Dark = Palette.Brush("#4A3A36"), Green = Palette.Brush("#7DBB62"), Pale = Palette.Brush("#EAF3C6"), Leaf = Palette.Brush("#4F8F45"), Black = Palette.Brush("#3A3440"), Plum = Palette.Brush("#6B4FA0"), Suit = Palette.Brush("#F3F5F8"), Grey = Palette.Brush("#B9C3CF"), Glass = Palette.Brush("#3AB8DDF5"), Shine = Palette.Brush("#A8FFFFFF"), Wing = Palette.Brush("#C8E8F6FF"), Sun = Palette.Brush("#FFC23D");
    static readonly Geometry
        WingA = Palette.Shape("M-14,-20 C-34,-46 -64,-34 -54,-14 C-48,-2 -26,-4 -14,-12Z"), WingB = Palette.Shape("M-16,-12 C-34,-8 -50,6 -40,14 C-30,20 -18,6 -12,-4Z"),
        BucketTop = Palette.Shape("M-31,-26 C-34,-54 -14,-58 0,-58 C14,-58 34,-54 31,-26Z"), BucketBrim = Palette.Shape("M-31,-32 C-14,-39 14,-39 31,-32 C42,-28 52,-19 52,-13 C34,-21 -34,-21 -52,-13 C-52,-19 -42,-28 -31,-32Z"),
        DinoHood = Palette.Shape("F0 M0,-46 C24,-47 44,-36 49,-14 C56,10 42,41 0,41 C-42,41 -56,10 -49,-14 C-44,-36 -24,-47 0,-46Z M1,-21 C24,-21 38,-10 38,7 C38,23 22,30 1,30 C-20,30 -36,23 -36,7 C-36,-10 -22,-21 1,-21Z"), DinoSpikes = Palette.Shape("M-34,-35 L-35,-51 L-20,-43 L-15,-60 L-2,-46 L8,-62 L16,-45 L30,-54 L32,-36Z"), DinoTeeth = Palette.Shape("M-29,-13 L-25,-5 L-20,-16 L-15,-8 L-10,-19 L-4,-11 L1,-20 L7,-11 L12,-19 L17,-8 L22,-16 L27,-5 L31,-13"),
        Bandana = Palette.Shape("M-44,-12 C-46,-34 -22,-42 0,-42 C22,-42 46,-34 44,-12 C22,-24 -22,-24 -44,-12Z"), Knot = Palette.Shape("M42,-18 C52,-24 60,-20 58,-12 C52,-12 47,-13 43,-15Z M42,-16 C50,-10 53,-1 48,4 C44,-2 42,-8 41,-14Z"), Tricorn = Palette.Shape("M-52,-24 C-44,-46 -26,-40 -17,-44 C-10,-62 10,-62 17,-44 C26,-40 44,-46 52,-24 C32,-34 -32,-34 -52,-24Z"), Bones = Palette.Shape("M-9,-41 L8,-41 M-4,-45 L-4,-37 M0,-45.5 L0,-36.5 M4,-44.5 L4,-37.5"), Patch = Palette.Shape("M6,-9 C12,-13 24,-13 28,-8 C28,3 24,8 17,8 C10,8 6,2 6,-9Z"),
        WitchBrim = Palette.Shape("M-60,-17 C-40,-33 40,-33 60,-17 C40,-6 -40,-6 -60,-17Z"), WitchTop = Palette.Shape("M-31,-24 C-24,-42 -14,-62 -4,-72 C2,-78 14,-76 20,-68 C12,-68 10,-64 14,-56 C20,-44 26,-34 31,-24 C12,-16 -12,-16 -31,-24Z"), WitchBand = Palette.Shape("M-30,-27 C-12,-19 12,-19 29.5,-27 L27,-35 C10,-28 -12,-28 -26,-35Z"),
        Mask = Palette.Shape("F0 M-46,-8 C-30,-19 -8,-16 0,-10 C8,-16 30,-19 46,-8 C42,9 24,13 13,8 C6,5 -6,5 -13,8 C-24,13 -42,9 -46,-8Z M-27,-1 a10.5,9.5 0 1 0 21,0 a10.5,9.5 0 1 0 -21,0Z M6,-1 a10.5,9.5 0 1 0 21,0 a10.5,9.5 0 1 0 -21,0Z"), MiniFish = Palette.Shape("M-9,0 C-5,-7 5,-7 9,0 L14,-5 L14,5 L9,0 C5,7 -5,7 -9,0Z"), Star = Palette.Shape("M0,-6 L1.7,-2 L6,-1.8 L2.7,1 L3.8,5.2 L0,2.8 L-3.8,5.2 L-2.7,1 L-6,-1.8 L-1.7,-2Z");

    static readonly Brush Shirt = Palette.Brush("#FFF0C9"), Leather = Palette.Brush("#7A5140"), Seam = Palette.Brush("#684335"), Lace = Palette.Brush("#8A5A41"), Trousers = Palette.Brush("#38343F"), Crimson = Palette.Brush("#C5303B"), Wine = Palette.Brush("#96222F");
    static readonly Geometry[] Waistcoat = { Palette.Shape("M-60,-40 L-9,-40 C-6,-24 -1,-10 1,0 L1,8 C-1,11 -3,14 -5,17 C-20,18.5 -40,17 -60,13Z"), Palette.Shape("M60,-40 L23,-40 C20,-24 15,-10 13,0 L13,8 C15,11 17,14 19,17 C30,17.5 45,16 60,13Z") }, Collar = { Palette.Shape("M-8,-32 L5,-22 L-1,-11.5 C-6,-13 -11,-17 -14,-22Z"), Palette.Shape("M22,-32 L9,-22 L14,-11.5 C19,-13 23,-17 26,-22Z") };
    static readonly Geometry Vests = new GeometryGroup { FillRule = FillRule.Nonzero, Children = { Waistcoat[0], Waistcoat[1] } };
    static Wardrobe() { Vests.Freeze(); }
    static readonly Geometry Trim = Palette.Shape("M-9,-40 C-6,-24 -1,-10 1,0 M23,-40 C20,-24 15,-10 13,0"), Quilt = Palette.Shape("M-110,-40 L-40,30 M-40,-40 L-110,30 M-100,-40 L-30,30 M-30,-40 L-100,30 M-90,-40 L-20,30 M-20,-40 L-90,30 M-80,-40 L-10,30 M-10,-40 L-80,30 M-70,-40 L0,30 M0,-40 L-70,30 M-60,-40 L10,30 M10,-40 L-60,30 M-50,-40 L20,30 M20,-40 L-50,30 M-40,-40 L30,30 M30,-40 L-40,30 M-30,-40 L40,30 M40,-40 L-30,30 M-20,-40 L50,30 M50,-40 L-20,30 M-10,-40 L60,30 M60,-40 L-10,30 M0,-40 L70,30 M70,-40 L0,30 M10,-40 L80,30 M80,-40 L10,30 M20,-40 L90,30 M90,-40 L20,30 M30,-40 L100,30 M100,-40 L30,30 M40,-40 L110,30 M110,-40 L40,30 M50,-40 L120,30 M120,-40 L50,30"),
        Sash = Palette.Shape("M-50,-6 C-20,-.5 20,-.5 50,-6 L50,3 C20,9 -20,9 -50,3Z"), SashEnd = Palette.Shape("M16,4 L27,3 C27,8 28.5,13 30.5,18.5 L27,17.6 L25,20 L22,18.4 L19,20.6 L17,18 C17.5,13 16,8 16,4Z");

    // under a hood no ears stick out
    public static bool Hooded(Outfit o) { return o == Outfit.Rain || o == Outfit.Dino || o == Outfit.Sunproof || o == Outfit.Banana; }
    public static Brush Cloth(Outfit o)
    {
        switch (o)
        {
            case Outfit.Rain: return Yellow; case Outfit.Sleep: return Blue; case Outfit.Chef: return White; case Outfit.Tet: return Red; case Outfit.Angler: return Khaki; case Outfit.Office: return Sky;
            case Outfit.Bee: return Sun; case Outfit.Dino: return Green; case Outfit.Pirate: return Shirt; case Outfit.Space: return Suit; case Outfit.Hero: return Plum; default: return Jokes.Cloth(o);
        }
    }

    // Behind the body. All of the body is drawn as if it were 34 wide and 30 high to each side, and stretched to what it is.
    // wind: 0 at rest, 1 in a gallop. beat: goes with the steps, in whole turns, because the pictures of a walk are kept and used again.
    public static void Back(DrawingContext dc, Outfit o, double w, double h, double wind, double beat)
    {
        if (o == Outfit.Swim) Ring(dc, w, h);
        if (o == Outfit.Bee)
        {
            double flap = Math.Sin(beat) * (5 + 9 * wind);
            dc.PushTransform(new TranslateTransform(-w * .12, -h * .25)); dc.PushTransform(new RotateTransform(flap));
            dc.DrawGeometry(Wing, Fine, WingB); dc.DrawGeometry(Wing, Fine, WingA);
            dc.Pop(); dc.Pop();
        }
    }
    // From the neck: hangs down behind a cat that sits, lies over the back of one on four legs, and streams behind it in a run.
    // Two calls, before and after the body; only one of them draws.
    public static void Cape(DrawingContext dc, Outfit o, Point neck, double w, double h, double wind, double beat, bool over)
    {
        if (o != Outfit.King && o != Outfit.Hero && o != Outfit.Witch) return;
        double lie = Math.Max(0, Math.Min(1, (w / h - 1.02) / .3));
        if (over != lie > .5) return;
        double wave = Math.Sin(beat) * (1 + 4 * wind), wave2 = Math.Sin(beat - 1.6) * (1 + 4 * wind);
        Point a, b, c, d;
        if (!over) { a = new Point(neck.X - 22, neck.Y - 6); b = new Point(neck.X + 20, neck.Y - 6); c = new Point(w * 1.5 + wave, h * .98); d = new Point(-w * 1.6 + wave, h * .98); }
        else
        {
            a = new Point(neck.X - 6, Math.Min(neck.Y - 8, -h * .8)); b = new Point(neck.X + 2, neck.Y + 6);
            c = new Point(-w * (.62 + .5 * wind), h * (.42 - .75 * wind) + wave2); d = new Point(-w * (.86 + .62 * wind), -h * (.62 + .75 * wind) + wave);
        }
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(a, true, true);
            x.LineTo(b, true, true);
            if (over)
            {
                x.QuadraticBezierTo(new Point((b.X + c.X) / 2, Math.Max(b.Y, c.Y) + 3 - wave2), c, true, true);
                x.QuadraticBezierTo(new Point((c.X + d.X) / 2 - 5, (c.Y + d.Y) / 2 + wave), d, true, true);
                x.QuadraticBezierTo(new Point((a.X + d.X) / 2, Math.Min(a.Y, -h) - 3 - wave), a, true, true);
            }
            else
            {
                x.QuadraticBezierTo(new Point(b.X + 16, (b.Y + c.Y) / 2), c, true, true);
                x.QuadraticBezierTo(new Point((c.X + d.X) / 2, h * .98 + 5), d, true, true);
                x.QuadraticBezierTo(new Point(a.X - 17, (a.Y + d.Y) / 2), a, true, true);
            }
        }
        g.Freeze();
        dc.DrawGeometry(o == Outfit.King ? Red : o == Outfit.Hero ? Sun : Black, Edge, g);
    }
    static void Ring(DrawingContext dc, double w, double h) { dc.DrawEllipse(null, Palette.Pen(Ink, 19), new Point(0, h * .3), w * 1.1, 9); dc.DrawEllipse(null, Palette.Pen(Yellow, 14.6), new Point(0, h * .3), w * 1.1, 9); }

    // on the body; shape is its outline
    public static void Body(DrawingContext dc, Outfit o, double w, double h, Geometry shape)
    {
        if (o == Outfit.Swim)
        {
            // the front half of the ring, and the head of the duck
            dc.PushClip(new RectangleGeometry(new Rect(-w * 2, h * .3, w * 4, 60)));
            Ring(dc, w, h);
            dc.Pop();
            var d = new Point(w * 1.1, h * .3 - 16);
            dc.DrawEllipse(Yellow, Edge, d, 11, 10.5); dc.DrawGeometry(Orange, Fine, Palette.Shape("M9,-3 C15,-5 20,-2 19,1 C17,4 12,4 9,2Z").CloneAt(d)); dc.DrawEllipse(Spot, null, d + new Vector(4, -3), 1.8, 2.1);
            return;
        }
        var cloth = Cloth(o);
        if (cloth == null && o != Outfit.Boss) return;
        dc.PushClip(shape);
        dc.PushTransform(new ScaleTransform(w / 34, h / 30));
        const double hem = 23.5;
        dc.DrawRectangle(cloth, null, new Rect(-50, -40, 100, 40 + hem));
        if (o == Outfit.Rain) { dc.DrawLine(Shade, new Point(7, -30), new Point(7, hem)); foreach (double y in new[] { -1.5, 10 }) dc.DrawEllipse(White, Fine, new Point(12, y), 2.4, 2.4); }
        if (o == Outfit.Sleep) for (int i = 0; i < 9; i++) dc.DrawGeometry(Cream, null, Palette.Shape("M2,-4 A4.4,4.4 0 1 0 4,2 A3.6,3.6 0 0 1 2,-4Z").CloneAt(new Point(-27 + (i % 3) * 25 + (i / 3 % 2) * 10, -14 + (i / 3) * 13.5)));
        if (o == Outfit.Chef) { foreach (double x in new[] { 1.0, 14 }) foreach (double y in new[] { -6.0, 4, 14 }) dc.DrawEllipse(Teal, null, new Point(x, y), 2.1, 2.1); dc.DrawLine(Fine, new Point(7.5, -30), new Point(7.5, hem)); }
        if (o == Outfit.Tet)
        {
            dc.DrawLine(GoldLine, new Point(-50, hem - 4), new Point(50, hem - 4));
            dc.DrawGeometry(null, GoldLine, Palette.Shape("M-3,-30 C4,-22 10,-14 13,-2 C15,8 15,14 15,19"));
            foreach (var q in new[] { new Point(5, -14), new Point(11, -3), new Point(14, 8) }) dc.DrawEllipse(Gold, null, q, 2.1, 2.1);
            foreach (var q in new[] { new Point(-21, -4), new Point(-8, 10), new Point(27, 6) }) { for (int i = 0; i < 5; i++) dc.DrawEllipse(Gold, null, q + new Vector(3.4 * Math.Cos(i * 1.257), 3.4 * Math.Sin(i * 1.257)), 2, 2); dc.DrawEllipse(Red, null, q, 1.4, 1.4); }
        }
        if (o == Outfit.Angler) { dc.DrawLine(Fine, new Point(7, -30), new Point(7, hem)); foreach (var q in new[] { new Point(-20, 3), new Point(13, 3) }) { dc.DrawRoundedRectangle(Olive, Fine, new Rect(q.X, q.Y, 14, 11), 2, 2); dc.DrawLine(Fine, new Point(q.X, q.Y + 4), new Point(q.X + 14, q.Y + 4)); } dc.DrawGeometry(Orange, Fine, MiniFish.CloneAt(new Point(-14, -8))); }
        if (o == Outfit.Office) { dc.DrawGeometry(White, Fine, Palette.Shape("M-12,-32 L4,-17 L12,-32Z")); dc.DrawGeometry(Red, Fine, Palette.Shape("M1,-20 L8,-20 L7,-14 L10,8 L4.5,14 L-1,8 L2,-14Z")); dc.DrawLine(Palette.Pen(Navy, 1.6), new Point(-16, -32), new Point(-15, -2)); dc.DrawRoundedRectangle(White, Fine, new Rect(-22, -2, 14, 17), 2, 2); dc.DrawEllipse(Orange, null, new Point(-15, 4), 3.2, 3.2); dc.DrawLine(Palette.Pen(Navy, 1.6), new Point(-19, 10.5), new Point(-11, 10.5)); }
        if (o == Outfit.Bee) foreach (double y in new[] { -14.0, 2, 17 }) dc.DrawGeometry(null, Palette.Pen(Dark, 6.5), Palette.Shape("M-50,0 C-20,6 20,6 50,0").CloneAt(new Point(0, y)));
        if (o == Outfit.Dino) { dc.DrawEllipse(Pale, null, new Point(8, 8), 20, 24); foreach (double y in new[] { -5.0, 4, 13 }) dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#CFDDA0"), 1.8), Palette.Shape("M-9,0 C0,3 16,3 25,0").CloneAt(new Point(0, y))); }
        if (o == Outfit.Pirate)
        {
            dc.DrawRectangle(Trousers, null, new Rect(-50, 4, 100, hem - 4));
            // laces down the open collar
            foreach (double y in new[] { -16.0, -10.5 }) dc.DrawGeometry(null, Palette.Pen(Lace, 1.5), Palette.Shape("M2.5,-2 L11.5,2 M11.5,-2 L2.5,2").CloneAt(new Point(0, y)));
            // the waistcoat, its skirt opens over the trousers
            foreach (var side in Waistcoat) { dc.DrawGeometry(Leather, Fine, side); }
            dc.PushClip(Vests); dc.DrawGeometry(null, Palette.Pen(Seam, 1.2), Quilt); dc.Pop();
            dc.DrawGeometry(null, Palette.Pen(Ink, 4.6), Trim); dc.DrawGeometry(null, Palette.Pen(Black, 2.8), Trim);
            foreach (var q in new[] { new Point(-5.9, -11), new Point(19.6, -11) }) dc.DrawEllipse(Gold, null, q, 1, 1);
            foreach (var flap in Collar) dc.DrawGeometry(Shirt, Fine, flap);
            // sash, belt and buckle
            dc.DrawGeometry(Crimson, Fine, SashEnd); dc.DrawGeometry(null, Palette.Pen(Wine, 1.3), Palette.Shape("M20,8 C20.5,12 20,15 20.6,17.6 M24,8 C24.6,12 25,14 25.6,17"));
            dc.DrawGeometry(Crimson, Fine, Sash); dc.DrawGeometry(null, Palette.Pen(Wine, 1.3), Palette.Shape("M-50,-5 C-20,.5 20,.5 50,-5 M22,4 C28,3.4 36,2 44,0"));
            dc.DrawGeometry(null, Palette.Pen(Black, 4.2), Palette.Shape("M-50,-1 C-34,2.2 -14,3.6 2.5,3.6"));
            dc.DrawRoundedRectangle(null, Palette.Pen(Ink, 4.4), new Rect(-6.5, -1, 10, 9), 1.5, 1.5); dc.DrawRoundedRectangle(null, Palette.Pen(Gold, 2.3), new Rect(-6.5, -1, 10, 9), 1.5, 1.5); dc.DrawLine(Palette.Pen(Gold, 1.6), new Point(-6, 3.6), new Point(0, 3.8));
            dc.DrawGeometry(Crimson, Fine, Palette.Shape("M15,-2 C19,-4 25,-3 26,2 C25.5,7 19,8.5 15.5,6 C13.5,4 13.5,0 15,-2Z M18,-1.5 C17.4,1 17.4,3 18.4,5.4"));
        }
        if (o == Outfit.Space) { dc.DrawRoundedRectangle(Grey, Fine, new Rect(-7, -6, 25, 16), 4, 4); dc.DrawEllipse(Red, Fine, new Point(-1, 0), 2.4, 2.4); dc.DrawEllipse(Sun, Fine, new Point(5.5, 0), 2.4, 2.4); dc.DrawEllipse(Green, Fine, new Point(12, 0), 2.4, 2.4); dc.DrawLine(Palette.Pen(White, 2), new Point(-2, 6), new Point(13, 6)); dc.DrawGeometry(Orange, null, Palette.Shape("M-50,-13 L-27,-11 L-27,-6 L-50,-8Z")); }
        if (o == Outfit.Hero) { dc.DrawEllipse(Sun, Fine, new Point(5, -3), 14, 11); dc.DrawGeometry(Plum, null, MiniFish.CloneAt(new Point(3, -3))); dc.DrawRectangle(Sun, Fine, new Rect(-50, 14, 100, 5)); }
        Jokes.Body(dc, o);
        dc.DrawLine(Palette.Pen(Ink, 1.8), new Point(-50, hem), new Point(50, hem));
        dc.Pop(); dc.Pop();
    }

    // The sleeve goes with the leg, whichever way that points: all of it is cloth but the paw at its end.
    public static void Sleeve(DrawingContext dc, Outfit o, Geometry leg, Point paw, Brush fur, bool far)
    {
        var cloth = Cloth(o);
        if (cloth == null) { Jokes.Sleeve(dc, o, leg, paw); return; }
        dc.PushClip(leg);
        dc.DrawRectangle(cloth, null, leg.Bounds);
        if (far) dc.DrawRectangle(Dim, null, leg.Bounds);
        dc.Pop();
        Jokes.Sleeve(dc, o, leg, paw);
        Paw(dc, o, leg, paw, fur);
    }
    public static void Paw(DrawingContext dc, Outfit o, Geometry leg, Point paw, Brush fur)
    {
        if (Cloth(o) == null) return;
        dc.PushClip(leg);
        dc.DrawEllipse(fur, Palette.Pen(Ink, 1.8), paw + new Vector(.4, 2.2), 10.5, 8.6);
        dc.Pop();
    }
    static readonly Brush Dim = Palette.Brush("#22402018");

    // around the neck, (0, 0) under the chin
    public static void Neck(DrawingContext dc, Outfit o, double sway, double room)
    {
        Jokes.Neck(dc, o, sway, room);
        if (o == Outfit.Winter)
        {
            // close to the floor the end of it lies down
            double low = Math.Max(0, Math.Min(1, (46 - room) / 26));
            dc.PushTransform(new RotateTransform(sway * (1 - low) - 74 * low, 16, 8)); dc.DrawGeometry(Teal, Edge, ScarfEnd); dc.DrawGeometry(null, Knit, Palette.Shape("M12,17 L26,15 M13,25 L28,22")); dc.DrawGeometry(null, Fine, Palette.Shape("M14,36 L14.5,40 M19,35.5 L19.7,39.5 M24,34.5 L25,38.5")); dc.Pop();
            dc.DrawGeometry(Teal, Edge, Scarf); dc.DrawGeometry(null, Knit, Palette.Shape("M-22,2 L-19,11 M-9,5 L-8,14 M5,5 L5,14 M19,3 L17,12"));
        }
        if (o == Outfit.Chef) { dc.DrawGeometry(Orange, Fine, Palette.Shape("M-24,-5 C-10,6 12,6 26,-5 L23,4 C10,12 -8,12 -21,4Z")); dc.PushTransform(new TranslateTransform(5, 8)); dc.DrawGeometry(Orange, Fine, Bow); dc.DrawEllipse(Orange, Fine, new Point(0, 0), 3, 3); dc.Pop(); }
        if (o == Outfit.King) { dc.DrawGeometry(null, Palette.Pen(Ink, 17), Palette.Shape("M-30,-3 C-14,9 14,9 30,-3")); dc.DrawGeometry(null, Palette.Pen(Fur, 12.8), Palette.Shape("M-30,-3 C-14,9 14,9 30,-3")); foreach (var q in new[] { new Point(-22, 2), new Point(-9, 7), new Point(6, 5), new Point(19, 4) }) dc.DrawEllipse(Spot, null, q, 1.3, 2.4); }
        if (o == Outfit.Hero || o == Outfit.Witch) dc.DrawGeometry(o == Outfit.Hero ? Sun : Black, Fine, Palette.Shape("M-28,-6 C-12,5 14,5 29,-6 L26,3 C12,11 -10,11 -25,3Z"));
        if (o == Outfit.King || o == Outfit.Witch) { var q = new Point(1, o == Outfit.King ? 13 : 7); dc.DrawEllipse(Gold, Fine, q, 5, 5); dc.DrawEllipse(Violet, null, q, 2.4, 2.4); }
        if (o == Outfit.Space) { dc.DrawGeometry(null, Palette.Pen(Ink, 12), Palette.Shape("M-29,-4 C-14,8 14,8 29,-4")); dc.DrawGeometry(null, Palette.Pen(Grey, 8), Palette.Shape("M-29,-4 C-14,8 14,8 29,-4")); }
    }

    // on the head; look: how far the face has turned, what is worn on the face goes with it
    public static void Head(DrawingContext dc, Outfit o, double beat, Vector look, bool dog)
    {
        if (o == Outfit.None) return;
        double sway = Math.Sin(beat);
        dc.PushTransform(dog ? new ScaleTransform(Hooded(o) ? 1.17 : 1.08, Hooded(o) ? 1.14 : 1.04) : new ScaleTransform(1, 1)); // there is more hair on it
        if (o == Outfit.Winter) { dc.DrawGeometry(Teal, Edge, Beanie); dc.DrawGeometry(null, Knit, Zig); dc.DrawGeometry(Cream, Edge, Brim); dc.DrawGeometry(null, StrawLine, Rib); for (int i = 0; i < 7; i++) dc.DrawEllipse(Ink, null, new Point(8.2 * Math.Cos(i * .9), -61 + 8.2 * Math.Sin(i * .9)), 6, 6); for (int i = 0; i < 7; i++) dc.DrawEllipse(Cream, null, new Point(8.2 * Math.Cos(i * .9), -61 + 8.2 * Math.Sin(i * .9)), 4.2, 4.2); dc.DrawEllipse(Cream, null, new Point(0, -61), 8, 8); }
        if (o == Outfit.Straw) { dc.DrawGeometry(null, Palette.Pen(Red, 2.4), Strap); dc.PushTransform(new TranslateTransform(0, -9)); dc.DrawGeometry(Straw, Edge, Cone); dc.PushClip(Cone); dc.DrawGeometry(null, StrawLine, ConeLines); dc.Pop(); dc.DrawGeometry(null, Edge, Cone); dc.Pop(); }
        if (o == Outfit.Rain) { dc.DrawGeometry(Yellow, Edge, Hood); dc.DrawGeometry(null, Shade, Palette.Shape("M-42,-46 C-43,-38 -42,-30 -39,-24 M42,-46 C43,-38 42,-30 39,-24")); dc.DrawLine(Palette.Pen(White, 3), new Point(-16, -33), new Point(-5, -35)); }
        if (o == Outfit.Sleep) { dc.DrawGeometry(Blue, Edge, NightCap); foreach (var q in new[] { new Point(-14, -40), new Point(9, -44), new Point(33, -36), new Point(48, -22) }) dc.DrawEllipse(Cream, null, q, 2.4, 2.4); dc.DrawGeometry(Snow, Edge, NightBrim); dc.DrawEllipse(Snow, Edge, new Point(61 + sway, -1), 7.5, 7.5); }
        if (o == Outfit.Chef) { dc.DrawGeometry(White, Edge, ChefTop); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#D8DCE4"), 1.8), ChefFold); dc.DrawGeometry(White, Edge, ChefBand); }
        if (o == Outfit.Tet) { dc.DrawGeometry(Red, Edge, Turban); dc.DrawGeometry(null, GoldLine, Fold); dc.DrawEllipse(Gold, Fine, new Point(0, -34), 5.4, 5.4); dc.DrawEllipse(Red, null, new Point(0, -34), 2.2, 2.2); }
        if (o == Outfit.King) { dc.DrawGeometry(Gold, Edge, Crown); foreach (var q in new[] { new Point(-33, -54), new Point(0, -63), new Point(33, -54) }) dc.DrawEllipse(Red, Fine, q, 3.6, 3.6); dc.DrawEllipse(Teal, Fine, new Point(0, -37), 4, 4.6); dc.DrawEllipse(Violet, Fine, new Point(-15, -33), 2.6, 3); dc.DrawEllipse(Violet, Fine, new Point(15, -33), 2.6, 3); }
        if (o == Outfit.Angler) { dc.DrawGeometry(Olive, Edge, BucketTop); dc.DrawGeometry(Khaki, Edge, BucketBrim); dc.DrawGeometry(Orange, Fine, MiniFish.CloneAt(new Point(13, -45))); dc.DrawGeometry(null, Fine, Palette.Shape("M-20,-45 C-20,-38 -13,-38 -13,-43")); }
        if (o == Outfit.Bee) foreach (double x in new[] { -1.0, 1 }) { var tip = new Point(x * 21 + 1.5 * sway, -62 + sway); dc.DrawGeometry(null, Palette.Pen(Dark, 2.8), new PathGeometry(new[] { new PathFigure(new Point(x * 10, -32), new[] { new QuadraticBezierSegment(new Point(x * 9, -52), tip, true) }, false) })); dc.DrawEllipse(Sun, Edge, tip, 5.4, 5.4); }
        if (o == Outfit.Dino) { dc.DrawGeometry(Leaf, Edge, DinoSpikes); dc.DrawGeometry(Green, Edge, DinoHood); dc.DrawGeometry(White, Fine, DinoTeeth); foreach (double x in new[] { -20.0, 20 }) { dc.DrawEllipse(White, Fine, new Point(x, -32), 6, 6); dc.DrawEllipse(Spot, null, new Point(x + 1.5, -31), 2.6, 3); } }
        if (o == Outfit.Pirate)
        {
            dc.DrawGeometry(Red, Fine, Knot); dc.DrawGeometry(Red, Edge, Bandana);
            dc.DrawGeometry(Black, Edge, Tricorn); dc.DrawGeometry(null, Palette.Pen(Cream, 2), Bones); dc.DrawEllipse(Cream, null, new Point(-11, -41), 4, 3.6);
            dc.PushTransform(new TranslateTransform(look.X, look.Y)); dc.DrawGeometry(null, Palette.Pen(Black, 2), Palette.Shape("M7,-9 L-34,-22 M27,-8 L43,-14")); dc.DrawGeometry(Black, Fine, Patch); dc.Pop();
        }
        if (o == Outfit.Witch) { dc.DrawGeometry(Plum, Edge, WitchBrim); dc.DrawGeometry(Plum, Edge, WitchTop); dc.DrawGeometry(Sun, Fine, WitchBand); dc.DrawGeometry(Gold, Fine, Star.CloneAt(new Point(-3, -46))); }
        if (o == Outfit.Hero) { dc.PushTransform(new TranslateTransform(look.X, look.Y)); dc.DrawGeometry(Plum, Fine, Mask); dc.Pop(); }
        if (o == Outfit.Space) { dc.DrawEllipse(Glass, Edge, new Point(0, -9), 62, 55); dc.DrawGeometry(null, Palette.Pen(Shine, 5), Palette.Shape("M-49,-24 C-45,-40 -34,-50 -20,-55")); dc.DrawLine(Palette.Pen(Shine, 5), new Point(-10, -58), new Point(-8, -58.4)); }
        Jokes.Head(dc, o, sway, look);
        dc.Pop();
    }
}

static class Moved { public static Geometry CloneAt(this Geometry g, Point p) { var c = g.Clone(); c.Transform = new TranslateTransform(p.X, p.Y); return c; } }
