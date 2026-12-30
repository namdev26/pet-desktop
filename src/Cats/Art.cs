using System.Windows.Media;

public enum Mood { Sit, Walk, Run, Crouch, Jump, Sleep, Happy, Held, Fall, Swat, Groom, Stretch, Roll, Spin, Slip, Tumble, Dizzy, Eat, Nuzzle, Box, Yawn, Pull }
public enum Prop { None, Backpack, Tie, Headset, Rod }

public static class Art
{
    // canvas size, and where the feet stand on it
    public const double W = 230, H = 206, Floor = 182;

    // the herd of a new user
    public static readonly Coat[] Coats =
    {
        new Coat("Mochi", Fur.OneEar, "#FFFFFF", "#C49E8C"),
        new Coat("Cam", Fur.Patches, "#FFFDF8", "#F7B267"),
        new Coat("Mực", Fur.Plain, "#B7B9CB"),
        new Coat("Sữa", Fur.Plain, "#FFFFFF"),
        new Coat("Noct", Fur.Plain, "#2B2831", iris: "#F2CF4A"), // the user's own cat
    };
    // the user's own dog, one in every herd
    public static Coat Dog { get { return new Coat("Bún", Fur.Dog, "#FFFCF6", "#FBF3E4"); } }
    public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
}
