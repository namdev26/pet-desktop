using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

public enum Fur { Plain, Patches, OneEar, Calico, Tabby, Dog }
public enum Extra { None, Collar, Bow, Glasses, Crown }

// How one cat looks. The user can change all of it.
public class Coat
{
    public string Name;
    public Fur Fur;
    public Color Base, A, B; // the fur, and up to two colours on it
    public Color? Iris; // null: small dark eyes
    public Extra Extra;
    public Color ExtraColor = Art.C("#E9504A");
    public Outfit Clothes; // bought with fish
    public bool Modern; // read from a version that knows about clothes and fish as presents
    public bool Dresses; // and from one that takes clothes as presents
    public Outfit Newest; // the last ones it knows
    public bool Talks; // from one that knows what others think of a post
    string look;

    public Coat(string name, Fur fur, string baseColor, string a = "#F7B267", string b = "#8E93A8", string iris = null)
    {
        Name = name; Fur = fur; Base = Art.C(baseColor); A = Art.C(a); B = Art.C(b);
        if (iris != null) Iris = Art.C(iris);
    }

    // a small shaggy dog: Base is the body, A the hair of head, ears and tail
    public bool IsDog { get { return Fur == Fur.Dog; } }
    public int Most { get { return IsDog ? 1 : Herd.Max; } } // limited edition: there is only one dog

    // what is painted where
    public Color PatchA { get { return Fur == Fur.Plain || Fur == Fur.Tabby ? Base : A; } }
    public Color PatchB { get { return Fur == Fur.Calico ? B : PatchA; } }
    public Color EarB { get { return Fur == Fur.OneEar ? Base : PatchB; } }
    // on dark fur the lines and the eyes have to be light
    public bool Dark { get { return Base.R * .3 + Base.G * .59 + Base.B * .11 < 95; } }
    public Color? Eyes { get { return Iris ?? (Dark ? Art.C("#F2CF4A") : (Color?)null); } }

    // Two cats with the same look can share their pictures. Call Changed after a change.
    public string Look { get { return look ?? (look = string.Join(" ", Fur, Base, A, B, Iris, Extra, ExtraColor, Clothes)); } }
    public void Changed() { look = null; }
    public void Become(Coat o) { Name = o.Name; Fur = o.Fur; Base = o.Base; A = o.A; B = o.B; Iris = o.Iris; Extra = o.Extra; ExtraColor = o.ExtraColor; Clothes = o.Clothes; Changed(); }
    public Coat Copy() { var c = (Coat)MemberwiseClone(); c.look = null; return c; }

    static string Hex(Color c) { return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }

    // One line of the saved herd: how many, the look, the name.
    // Versions from before there were clothes take exactly these nine parts. So the clothes hide where a colour can say how
    // transparent it is: 254 for none, 253 for the first... The older ones just paint the bow a little paler.
    // In the same way the fur says with 254 that clothes can be given to this one, up to the witch, and with one less for each that came after her.
    // And the second patch says with 254 that likes and comments on posts are understood.
    public string Save(int count)
    {
        return string.Join("\t", count, Fur, string.Format(CultureInfo.InvariantCulture, "#{0:X2}", 254 - (Wardrobe.All.Max(w => (int)w.Kind) - (int)Outfit.Witch)) + Hex(Base).Substring(1), Hex(A), "#FE" + Hex(B).Substring(1), Iris == null ? "-" : Hex(Iris.Value), Extra, string.Format(CultureInfo.InvariantCulture, "#{0:X2}", 254 - (int)Clothes) + Hex(ExtraColor).Substring(1), Name.Replace("\t", " ").Replace("\r", " ").Replace("\n", " "));
    }

    // null when the line makes no sense
    public static Coat Load(string line, out int count)
    {
        count = 0;
        var p = line.TrimEnd('\r').Split('\t');
        Fur fur; Extra extra;
        if (p.Length != 9 || !int.TryParse(p[0], out count) || !Enum.TryParse(p[1], out fur) || !Enum.IsDefined(typeof(Fur), fur) || !Enum.TryParse(p[6], out extra) || !Enum.IsDefined(typeof(Extra), extra) || p[8].Trim() == "") return null;
        try
        {
            var c = new Coat(p[8].Trim(), fur, p[2], p[3], p[4], p[5] == "-" ? null : p[5]) { Extra = extra };
            var x = Art.C(p[7]);
            c.ExtraColor = Color.FromRgb(x.R, x.G, x.B); c.Modern = x.A < 255;
            c.Dresses = c.Base.A < 255; if (c.Dresses) c.Newest = Outfit.Witch + (254 - c.Base.A); c.Base = Color.FromRgb(c.Base.R, c.Base.G, c.Base.B);
            c.Talks = c.B.A < 255; c.B = Color.FromRgb(c.B.R, c.B.G, c.B.B);
            if (Enum.IsDefined(typeof(Outfit), 254 - x.A)) c.Clothes = (Outfit)(254 - x.A);
            count = Math.Max(0, Math.Min(c.Most, count));
            return c;
        }
        catch (FormatException) { return null; } // not a colour
    }

    public static readonly string[] FurColors = { "#FFFFFF", "#FFF1DC", "#F3D3A4", "#F7B267", "#E58A3C", "#C49E8C", "#8A5A44", "#B7B9CB", "#8E93A8", "#4A4858", "#2B2831", "#FFC9D6", "#D6C8F2", "#BCDDF6", "#BFE8CF" };
    public static readonly string[] EyeColors = { "#F2CF4A", "#E8963C", "#8CCB5E", "#4FB8A8", "#6CB8F0", "#B08CE8", "#F39AB5" };
    public static readonly string[] ExtraColors = { "#E9504A", "#F0709A", "#F2C230", "#7DBB62", "#3E9BC4", "#8A6BD1", "#3A3745", "#FFFFFF" };
    static readonly string[] Names = { "Bơ", "Đậu", "Mít", "Khoai", "Tôm", "Pate", "Sushi", "Bông", "Bánh Bao", "Cà Phê", "Bắp", "Mè", "Xoài", "Kẹo", "Nếp", "Muối", "Tiêu", "Gạo", "Mận", "Bí" };

    public void Shuffle(Random rnd)
    {
        Func<string[], Color> pick = from => Art.C(from[rnd.Next(from.Length)]);
        Fur = (Fur)rnd.Next(5); // never the dog
        Base = pick(FurColors);
        do A = pick(FurColors); while (A == Base);
        do B = pick(FurColors); while (B == Base || B == A);
        Iris = rnd.Next(2) == 0 ? (Color?)null : pick(EyeColors);
        Extra = rnd.Next(5) < 2 ? (Extra)rnd.Next(1, 5) : Extra.None;
        ExtraColor = pick(ExtraColors);
        Changed();
    }

    public static Coat New(Random rnd, IEnumerable<Coat> others)
    {
        var free = Names.Where(n => others.All(o => o.Name != n)).ToArray();
        var c = new Coat(free.Length > 0 ? free[rnd.Next(free.Length)] : "Mèo " + (others.Count() + 1), Fur.Plain, "#FFFFFF");
        c.Shuffle(rnd);
        return c;
    }
}
