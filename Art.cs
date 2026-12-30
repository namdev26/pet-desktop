using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

public enum Mood { Sit, Walk, Run, Crouch, Jump, Sleep, Happy, Held, Fall, Swat, Groom, Stretch, Roll, Spin, Slip, Tumble, Dizzy, Eat, Nuzzle, Box, Yawn }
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

// One jointed cat. Every joint is a spring that chases the current pose, so poses flow into each other,
// and head, ears and tail trail behind the body. Units: a sitting cat is about 130 tall, y points down, 0 is the ground.
public class Rig
{
    // joints
    const int BX = 0, BY = 1, BW = 2, BH = 3, BRot = 4, Pear = 5, HX = 6, HY = 7, HRot = 8,
        FN = 9, FF = 11, BN = 13, BF = 15, // feet: front/back, near/far, each x then y
        Eye = 17, Smile = 18, Wide = 19, LookX = 20, LookY = 21, Tail = 22, Curl = 23, Gallop = 24, Stride = 25,
        Rot = 26, Squash = 27, Turn = 28, Ears = 29, Yawn = 30, Pivot = 31, Tuck = 32, Count = 33;
    const int Links = 6;

    readonly double[] p = new double[Count], v = new double[Count], to = new double[Count];
    readonly double[] tail = new double[Links], tailV = new double[Links];
    double t, since, step, lastVy;
    public bool Alert; // too much going on to yawn
    Mood mood;

    public Rig(double age)
    {
        t = age;
        Pose(Mood.Sit, 0, 0, false, new Vector());
        Array.Copy(to, p, Count);
        for (int i = 0; i < Links; i++) tail[i] = to[Tail] + to[Curl] * i;
    }

    // 0 to 1: how far the paws reach at this speed
    public static double StepSize(bool run, double vx) { return Math.Min(1, Math.Abs(vx) / (run ? 110 : 30)); }

    // Walking, running and sleeping repeat themselves. The name of the moment in such a round, or null when
    // the picture is one of a kind: just changed pose, still turning, blinking or twitching an ear.
    public string Loop
    {
        get
        {
            bool still = t % 6 < .3 || Math.Abs(Math.Abs(p[Turn]) - 1) > .02;
            string side = p[Turn] < 0 ? "<" : ">";
            if (still || since < .9) return null;
            if ((mood == Mood.Walk || mood == Mood.Run) && p[Stride] > .97 && t % 4.1 > .22)
                return mood + side + (int)(Wrap(step / (4 * Math.PI)) * 40);
            return mood == Mood.Sleep && since > 3 ? mood + side + (int)(Wrap(t / 4) * 40) : null;
        }
    }
    static double Wrap(double x) { return x - Math.Floor(x); }

    void Set(int at, params double[] values) { values.CopyTo(to, at); }

    // vx, vy in units per second. look: from the cat's face to what it watches.
    void Pose(Mood m, double vx, double vy, bool left, Vector look)
    {
        double side = left ? -1 : 1;
        to[Pear] = 0; to[Eye] = 1; to[Smile] = 0; to[Wide] = 0; to[Gallop] = 0; to[Stride] = 0;
        to[Rot] = 0; to[Squash] = 0; to[Turn] = side; to[Ears] = 0; to[Yawn] = 0; to[LookX] = 3; to[LookY] = 0; to[Pivot] = -45; to[Tuck] = m == Mood.Sit || m == Mood.Yawn || m == Mood.Happy || m == Mood.Dizzy ? 1 : 0;
        switch (m)
        {
            case Mood.Sit:
            case Mood.Yawn:
            case Mood.Happy:
                Set(BX, 0, -30, 34, 30, 0, .16, 3, -80, 0);
                Set(FN, 7, -8, 20, -8, -16, -8, -6, -8);
                Set(Tail, 174, 21);
                double far = Math.Max(1, look.Length);
                to[LookX] = 2 + 6 * look.X * side / far; to[LookY] = 4 * look.Y / far;
                to[HRot] = 5 * Math.Sin(t * .8) + 4 * look.Y / far;
                if (m == Mood.Sit && Alert) { to[Wide] = .55; to[Ears] = 6; to[HRot] *= .4; }
                else if (m == Mood.Yawn ? since > .15 && since < 2.1 : m == Mood.Sit && t % 13 < 1.8) { to[Yawn] = 1; to[Eye] = 0; to[HRot] = -13; to[LookX] = 3; to[LookY] = -8; to[Ears] = -9; }
                if (m == Mood.Happy) { to[Smile] = 1; to[HRot] = 8 * Math.Sin(t * 7); to[HY] += 2 * Math.Sin(t * 14); to[LookX] = 2; }
                break;
            case Mood.Walk:
                Set(BX, -8, -36, 36, 25, -2, 0, 20, -70, 0);
                Set(FN, 9, -8, 20, -8, -29, -8, -18, -8);
                Set(Tail, 208, 13);
                to[Stride] = StepSize(false, vx);
                break;
            case Mood.Run:
                Set(BX, -8, -36, 40, 23, 0, 0, 29, -64, 0);
                Set(FN, 20, -8, 27, -8, -35, -8, -28, -8);
                Set(Tail, 186, 5);
                to[Gallop] = 1; to[Stride] = StepSize(true, vx); to[Ears] = -14;
                break;
            case Mood.Crouch:
                Set(BX, -10 + 2.5 * Math.Sin(t * 24), -30, 38, 21, 9, 0, 25, -47, 4);
                Set(FN, 26, -8, 34, -8, -31, -8, -21, -8);
                Set(Tail, 200, 13);
                to[Wide] = .5; to[LookX] = 6; to[LookY] = -3; to[Ears] = -8;
                break;
            case Mood.Jump:
                Set(BX, -6, -45, 40, 21, 0, 0, 28, -64, 0);
                Set(FN, 45, -36, 37, -27, -47, -27, -39, -20);
                Set(Tail, 182, 5);
                to[Rot] = Math.Max(-32, Math.Min(32, Math.Atan2(vy, Math.Max(400, Math.Abs(vx))) * 28));
                to[Squash] = Math.Min(.12, Math.Abs(vy) / 12000); to[Ears] = -10; to[LookX] = 6;
                break;
            case Mood.Fall:
                Set(BX, 0, -40, 36, 25, 0, 0, 8, -78, 0);
                Set(FN, 30, -32, 37, -46, -34, -28, -39, -42);
                Set(Tail, 225, 9);
                to[Wide] = 1; to[Squash] = Math.Min(.14, Math.Abs(vy) / 9000); to[Ears] = 10;
                break;
            case Mood.Held:
                Set(BX, 0, -36, 27, 34, 0, .12, 2, -84, 0);
                Set(FN, 15, -46, 24, -48, -13, -3, 11, -3);
                Set(Tail, 118, 9);
                to[Pivot] = -95; to[Wide] = 1; to[Rot] = Math.Max(-38, Math.Min(38, vx * side * .035)); to[Squash] = .05; to[LookX] = 0;
                break;
            case Mood.Sleep:
                Set(BX, -6, -23, 42, 23, 0, .06, 19, -36, 7);
                Set(FN, 25, -8, 36, -8, -22, -8, -10, -8);
                Set(Tail, 178, 4);
                to[Eye] = 0; to[LookY] = 3;
                break;
            case Mood.Swat: // quick pats with the near front paw
                double pat = Math.Sin(t * 17);
                Set(BX, -2, -31, 35, 28, 5, .1, 12, -70, 6);
                Set(FN, 38 + 9 * pat, -30 + 20 * pat, 20, -8, -18, -8, -7, -8);
                Set(Tail, 190, 15);
                to[Wide] = .4; to[LookX] = 6; to[LookY] = 3; to[Ears] = 5;
                break;
            case Mood.Groom: // licks a paw and wipes the cheek with it
                double lick = Math.Sin(t * 7);
                Set(BX, 0, -30, 34, 30, 0, .16, 4, -78, 9 + 5 * lick);
                Set(FN, 24 + 3 * lick, -58 - 7 * lick, 20, -8, -16, -8, -6, -8);
                Set(Tail, 174, 21);
                to[Eye] = 0; to[LookX] = 5; to[LookY] = 4;
                break;
            case Mood.Stretch:
                Set(BX, -10, -34, 40, 20, 15, 0, 30, -42, -8);
                Set(FN, 42, -8, 50, -8, -27, -8, -18, -8);
                Set(Tail, 228, 13);
                to[Eye] = 0; to[LookY] = -5; to[Ears] = -10; to[Yawn] = since > .7 && since < 1.7 ? .9 : 0;
                break;
            case Mood.Roll: // flopped over, head on the ground, paws kneading the air
                double sway = Math.Sin(t * 3.2), paddle = Math.Sin(t * 8);
                Set(BX, -7, -22, 44, 22, 2 * sway, 0, 48, -46, 56 + 6 * sway);
                Set(FN, -2 + 4 * paddle, -54 - 3 * sway, 8 - 4 * paddle, -55 + 3 * sway, -35 - 4 * paddle, -49, -24 + 4 * paddle, -52);
                Set(Tail, 178, 5);
                to[Smile] = 1; to[LookX] = 0;
                break;
            case Mood.Spin: // after its own tail
                Set(BX, -6, -37, 33, 22, 4, 0, 18, -56, 14);
                Set(FN, 13, -8, 23, -8, -26, -8, -16, -8);
                Set(Tail, 200, 24);
                to[Turn] = Math.Cos(t * 11) > 0 ? 1 : -1; to[Stride] = .8; to[Wide] = .3; to[LookX] = -4;
                break;
            case Mood.Slip: // all four paws scrabbling
                Set(BX, -4, -34, 38, 22, -10, 0, 16, -72, -8);
                Set(FN, 24, -8, 34, -8, -26, -8, -14, -8);
                Set(Tail, 235, 10);
                to[Rot] = -10 + 7 * Math.Sin(t * 16); to[Stride] = 1; to[Gallop] = .3; to[Wide] = 1; to[Ears] = 12;
                break;
            case Mood.Tumble:
                Set(BX, 0, -45, 31, 26, 0, 0, 20, -60, 10);
                Set(FN, 20, -20, 28, -26, -20, -18, -10, -14);
                Set(Tail, 200, 16);
                to[Rot] = 620 * since; to[Wide] = 1;
                break;
            case Mood.Eat:
                Set(BX, -6, -33, 36, 24, 7, 0, 27, -43 + 3.5 * Math.Sin(t * 13), 13);
                Set(FN, 12, -8, 22, -8, -28, -8, -18, -8);
                Set(Tail, 205, 14);
                to[Smile] = 1; to[LookX] = 6; to[LookY] = 5; to[Ears] = -4;
                break;
            case Mood.Nuzzle: // rubs its cheek on the other cat
                Set(BX, 3, -30, 34, 30, 5, .16, 15, -76 + 2 * Math.Sin(t * 5), 10 + 8 * Math.Sin(t * 5));
                Set(FN, 9, -8, 21, -8, -15, -8, -5, -8);
                Set(Tail, 178, 22);
                to[Smile] = 1; to[LookX] = 6;
                break;
            case Mood.Box: // ducks down in the box and pops up again
                bool down = since > 1.5 && (since - 1.5) % 5.5 < 1.9;
                Set(BX, 0, down ? -16 : -34, 32, down ? 14 : 28, 0, .1, 2, down ? -33 : -79, down ? 0 : 5 * Math.Sin(t * 1.1));
                Set(FN, 10, -10, 18, -10, -14, -10, -6, -10);
                Set(Tail, 262, 9);
                to[LookX] = 6 * Math.Sin(t * 1.4); to[Wide] = .4;
                break;
            case Mood.Dizzy:
                Set(BX, 0, -27, 37, 27, 0, .1, 2 + 5 * Math.Sin(t * 4.5), -72 + 2 * Math.Cos(t * 4.5), 11 * Math.Sin(t * 4.5 - .6));
                Set(FN, 24, -8, 33, -8, -22, -8, -12, -8);
                Set(Tail, 178, 6);
                to[Ears] = 12; to[LookX] = 0;
                break;
        }
    }

    public void Update(double dt, Mood m, double newStep, double vx, double vy, bool left, Vector look)
    {
        if (m != mood)
        {
            bool wasUp = mood == Mood.Jump || mood == Mood.Fall || mood == Mood.Tumble;
            if (mood == Mood.Tumble) p[Rot] -= 360 * Math.Round(p[Rot] / 360); // unwind the short way
            if (wasUp && m != Mood.Jump && m != Mood.Fall && m != Mood.Held) v[Squash] -= Math.Min(5.5, Math.Abs(lastVy) / 260); // thump
            if (m == Mood.Jump) v[Squash] += 3;
            if (m == Mood.Happy) v[Squash] += 1.6;
            mood = m; since = 0;
        }
        lastVy = vy;
        double ease = Math.Min(1, dt * 16);
        flat += ((mood == Mood.Roll ? 1 : 0) - flat) * ease; spun += ((mood == Mood.Tumble ? 1 : 0) - spun) * ease;
        double dStep = newStep - step;
        for (double left0 = dt; left0 > 0; left0 -= .008)
        {
            double h = Math.Min(.008, left0);
            t += h; since += h; step += dStep * h / dt;
            Pose(m, vx, vy, left, look);
            for (int i = 0; i < Count; i++)
            {
                double w = 15, z = .72;
                if (i >= FN && i < Eye) { w = 24; z = .9; }
                else if (i == HX || i == HY || i == HRot) { w = 12; z = .55; }
                else if (i == Stride || i == Gallop) w = 32;
                else if (i == Squash) { w = 19; z = .3; }
                else if (i == Rot) { w = 10; z = .5; }
                else if (i == Ears) { w = 13; z = .3; }
                else if (i == LookX || i == LookY) { w = 9; z = .9; }
                else if (i == Turn) { w = 17; z = .85; }
                Spring(ref p[i], ref v[i], to[i], w, z, h);
            }
            double wag = m == Mood.Crouch || m == Mood.Happy ? 17 : m == Mood.Sleep ? 2 : 7, speed = m == Mood.Crouch || m == Mood.Happy ? 11 : 2.4;
            // in step with the paws while it moves, so that the picture repeats
            double beat = m == Mood.Walk || m == Mood.Run ? step / 2 : m == Mood.Sleep ? t * Math.PI / 2 : t * speed;
            double lift = Math.Max(-40, Math.Min(50, vy * .035));
            for (int i = 0; i < Links; i++)
            {
                double want = p[Tail] + p[Curl] * i + wag * (i + 1) / 3 * Math.Sin(beat - i * .75) + lift * (i + 1) / Links;
                Spring(ref tail[i], ref tailV[i], want, 15 - i * 1.3, .5, h);
            }
        }
        step = newStep;
    }

    static void Spring(ref double x, ref double vel, double target, double w, double z, double h)
    {
        vel += (w * w * (target - x) - 2 * z * w * vel) * h;
        x += vel * h;
    }

    // ---- drawing ----

    const double Edge = 2.3;
    static readonly Color InkC = Art.C("#7B4030");
    static readonly Brush Ink = Solid(InkC), Pink = Solid(Art.C("#F6A6A8")), White = Solid(Colors.White), EyeB = Solid(Art.C("#43201A"));
    static readonly Brush Blush = Solid(Color.FromArgb(170, 255, 150, 150)), Soft = Solid(Color.FromArgb(26, 140, 80, 70));
    static readonly Brush Shadow = Round(Color.FromArgb(75, 90, 60, 50));
    static readonly Brush BagRed = Solid(Art.C("#F0705F")), BagDark = Solid(Art.C("#C94F45")), TieBlue = Solid(Art.C("#3F6FB5"));
    static readonly Pen Outline = P(Ink, Edge * 2), Line = P(Ink, 2), Fine = P(Ink, 1.7), Lid = P(EyeB, 2.7), BlushLine = P(Solid(Art.C("#EF7F85")), 1.4);
    static readonly Geometry
        Head = G("M0,-33 C25,-33 43,-20 47,0 C50,19 30,33 0,33 C-30,33 -50,19 -47,0 C-43,-20 -25,-33 0,-33Z"),
        EarL = G("M-44,-4 C-47,-26 -45,-46 -39,-50 C-32,-54 -19,-43 -9,-30Z"),
        EarR = G("M44,-4 C47,-26 45,-46 39,-50 C32,-54 19,-43 9,-30Z"),
        InL = G("M-38,-25 C-39,-36 -38,-41 -35,-42 C-31,-42 -25,-36 -21,-31 C-28,-30 -34,-28 -38,-25Z"),
        InR = G("M38,-25 C39,-36 38,-41 35,-42 C31,-42 25,-36 21,-31 C28,-30 34,-28 38,-25Z"),
        PatchL = G("M-60,-60 L-3,-60 C-6,-36 -20,-24 -25,-8 C-27,2 -24,12 -29,19 C-34,25 -46,24 -60,20Z"),
        PatchR = G("M60,-50 L22,-50 C22,-30 30,-18 38,-10 C44,-5 50,-6 60,-6Z"),
        Bag = G("M-15,-14 C-15,-24 15,-24 15,-14 L16,14 C16,20 -16,20 -16,14Z M-5,-21 C-5,-28 5,-28 5,-21"),
        Pocket = G("M-11,2 L11,2 L11,11 C11,14 -11,14 -11,11Z"),
        Strap = G("M-.75,-.7 C-.2,-.75 .25,-.35 .2,.35"),
        TieShape = G("M-5,0 L5,0 L3,7 L7,26 L0,33 L-7,26 L-3,7Z M-3,7 L3,7"),
        // outside the head, with a hair of overlap so no seam shows at the ears
        NotHead = Geometry.Combine(new RectangleGeometry(new Rect(-90, -90, 180, 180)), G("M0,-31.5 C24,-31.5 41.5,-19 45.5,0 C48.5,18 29,31.5 0,31.5 C-29,31.5 -48.5,18 -45.5,0 C-41.5,-19 -24,-31.5 0,-31.5Z"), GeometryCombineMode.Exclude, null),
        // colour patch, in units of the body's half width and half height
        Saddle = G("M-.2,-1.2 C-.02,-.75 -.3,-.5 -.2,-.12 C-.12,.2 -.3,.36 -.4,.62 C-.52,.92 -.95,.86 -1.3,.7 L-1.4,-1.2Z"),
        Whiskers = G("M-54,2 L-42,5 M-53,10 L-41,10 M54,2 L42,5 M53,10 L41,10"),
        PawHints = G("M13.5,-13 C12.2,-9 12.4,-5 13.5,-2 M-1,-10 C-2,-7 -1.6,-4 -.4,-1.8"),
        HeadSheen = G("M-34,-14 C-30,-24 -18,-30 -4,-30 C-14,-26 -24,-20 -28,-11 C-30,-7 -36,-9 -34,-14Z"),
        Mouth = G("M-5.5,8.5 C-4.5,11.5 -1,11.5 0,8.8 C1,11.5 4.5,11.5 5.5,8.5"),
        Nose = G("M-2,4.6 C-1,3.8 1,3.8 2,4.6 C1.4,6 -1.4,6 -2,4.6Z"),
        Heart = G("M0,4 C-7,-1 -4,-7 0,-3.4 C4,-7 7,-1 0,4Z");

    // the dog: a mop of soft locks, ears that hang, and a pale muzzle that runs up between the eyes
    static readonly Geometry
        Mop = G("M0,-38 C4,-43 10,-43 13,-40 C26,-41 38,-33 44,-21 C50,-10 52,2 51,11 C54,16 54,23 50,28 C47,27 45,26 43,24 C43,31 39,36 33,39 C31,37 30,35 29,32 C26,39 20,43 13,44 C12,42 12,40 12,38 C9,42 4,45 0,46 C-4,45 -9,42 -12,38 C-12,40 -12,42 -13,44 C-20,43 -26,39 -29,32 C-30,35 -31,37 -33,39 C-39,36 -43,31 -43,24 C-45,26 -47,27 -50,28 C-54,23 -54,16 -51,11 C-52,2 -50,-10 -44,-21 C-38,-33 -26,-41 -13,-40 C-10,-43 -4,-43 0,-38Z"),
        FlopR = G("M20,-35 C35,-43 50,-33 55,-18 C59,-8 64,0 62,12 C61.5,17 59,20 56,21 C56.5,26 52,31 45,32 C44.5,29 44.5,27 45,25 C41,26 37.5,24 36,20 C41,10 41,-10 20,-27Z"), FlopL = G("M-20,-35 C-35,-43 -50,-33 -55,-18 C-59,-8 -64,0 -62,12 C-61.5,17 -59,20 -56,21 C-56.5,26 -52,31 -45,32 C-44.5,29 -44.5,27 -45,25 C-41,26 -37.5,24 -36,20 C-41,10 -41,-10 -20,-27Z"),
        FoldR = G("M34,-14 C40,-4 41,8 36,20 C37.5,24 41,26 45,25 C49,22 51,17 51,11 M45,25 C44.5,27 44.5,29 45,32 M56,21 C57,19 57.5,16 57,13"), FoldL = G("M-34,-14 C-40,-4 -41,8 -36,20 C-37.5,24 -41,26 -45,25 C-49,22 -51,17 -51,11 M-45,25 C-44.5,27 -44.5,29 -45,32 M-56,21 C-57,19 -57.5,16 -57,13"),
        Muzzle = G("M0,-14 C3,-10 5,-7 8,-4 C19,-5 29,3 29,13 C30,18 29,22 26,25 C24,24 22,23 21,21 C20,27 16,31 11,32 C10,30 9.5,29 9,27 C7,31 3,33 0,34 C-3,33 -7,31 -9,27 C-9.5,29 -10,30 -11,32 C-16,31 -20,27 -21,21 C-22,23 -24,24 -26,25 C-29,22 -30,18 -29,13 C-29,3 -19,-5 -8,-4 C-5,-7 -3,-10 0,-14Z"),
        Fringe = G("M2,-38 C13,-37 26,-29 32,-14 C27,-15 23,-17 20.5,-20 C19.5,-17 19.5,-14.5 20,-12 C12,-16 5,-25 2,-38Z M2,-38 C-9,-37 -23,-30 -31,-15 C-26,-16 -22,-18 -19.5,-21 C-18.5,-17 -18.5,-14.5 -19,-12 C-11,-16 -3,-26 2,-38Z"),
        Locks = G("M5,-34 C12,-31 18,-27 22,-22 M-2,-34 C-10,-31 -17,-27 -21,-22 M31,17 C31.5,23 30,28 27,32 M-31,17 C-31.5,23 -30,28 -27,32"),
        Chin = G("M33,39 C31,37 30,35 29,32 C26,39 20,43 13,44 C12,42 12,40 12,38 C9,42 4,45 0,46 C-4,45 -9,42 -12,38 C-12,40 -12,42 -13,44 C-20,43 -26,39 -29,32 C-30,35 -31,37 -33,39"),
        BigNose = G("M-7.5,5.5 C-7.5,1.5 7.5,1.5 7.5,5.5 C7.5,9.5 3,12.6 0,12.6 C-3,12.6 -7.5,9.5 -7.5,5.5Z"),
        Lips = G("M0,12.5 L0,15 M-7,14.5 C-6,18.5 -1.5,18.5 0,15 C1.5,18.5 6,18.5 7,14.5"),
        Grin = G("M-8,15 C-5,17 5,17 8,15 C7,24 3,26 0,26 C-3,26 -7,24 -8,15Z"), Tongue = G("M-4.5,20 C-4,17.5 4,17.5 4.5,20 L4.5,27 C4.5,33 -4.5,33 -4.5,27Z M0,20.5 L0,26");
    static readonly Brush NoseBrown = Solid(Art.C("#6E4A43")), NoseShine = Solid(Color.FromArgb(120, 255, 235, 230)), Toes = Round(Color.FromArgb(130, 243, 190, 184)), Tan = Round(Color.FromArgb(125, 226, 172, 122)), MouthRed = Solid(Art.C("#B8484F")), TongueC = Solid(Art.C("#F58B93"));
    bool dog;

    static Geometry G(string path) { return Geometry.Parse(path); }
    static Brush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static Brush Round(Color c) { var b = new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B)); b.GradientStops.Add(new GradientStop(c, .45)); b.Freeze(); return b; }
    static Pen P(Brush b, double w)
    {
        var x = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        x.Freeze(); return x;
    }
    static Color Mix(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }

    Prop wear;
    Outfit Clothes;
    double flat, spun;
    public void Draw(DrawingContext dc, Coat c, bool showName, Prop prop = Prop.None, bool guest = false)
    {
        wear = prop; Clothes = c.Clothes;
        dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor));
        bool air = mood == Mood.Jump || mood == Mood.Fall || mood == Mood.Held || mood == Mood.Tumble;
        if (mood == Mood.Box) Toys.DrawBoxBack(dc);
        else if (!air) dc.DrawEllipse(Shadow, null, new Point(p[BX] * p[Turn], 0), p[BW] + 20, 8);

        double turn = Math.Abs(p[Turn]) < .12 ? (p[Turn] < 0 ? -.12 : .12) : p[Turn], q = Math.Max(-.35, Math.Min(.3, p[Squash]));
        // rolling needs more room than the window has: a bit smaller and off the edge, eased so that nothing jumps
        double k0 = Clothes == Outfit.None ? 0 : 1;
        dc.PushTransform(new MatrixTransform(1 - .08 * k0 * Math.Max(flat, spun), 0, 0, 1 - .08 * k0 * Math.Max(flat, spun), -7 * k0 * flat * turn, -28 * spun));
        dc.PushTransform(new ScaleTransform(turn * (1 - q * .8), 1 + q));
        dc.PushTransform(new RotateTransform(p[Rot], 0, p[Pivot]));
        Cat(dc, c);
        dc.Pop(); dc.Pop(); dc.Pop();

        if (mood == Mood.Box) Toys.DrawBoxFront(dc, Math.Max(0, Math.Min(1, (-60 - p[HY]) / 10)), Solid(c.Base));

        if (mood == Mood.Sleep)
            for (int i = 0; i < 3; i++)
            {
                double k = (t / 4 + i / 3.0) % 1;
                dc.PushOpacity(Math.Sin(k * Math.PI));
                var z = Words("z", 11 + 9 * k);
                dc.DrawText(z, new Point((p[HX] + 26 + 18 * k + 4 * Math.Sin(k * 7)) * Math.Sign(turn) - z.Width / 2, -92 - 50 * k));
                dc.Pop();
            }
        if (mood == Mood.Happy || mood == Mood.Nuzzle)
            for (int i = 0; i < 3; i++)
            {
                double k = (since / 1.4 + i / 3.0) % 1, s = 1.1 + .8 * k;
                dc.PushOpacity(Math.Sin(k * Math.PI));
                dc.PushTransform(new MatrixTransform(s, 0, 0, s, -50 + 50 * i + 4 * Math.Sin(k * 6 + i), -118 - 36 * k));
                dc.DrawGeometry(Solid(Art.C("#FF8E9B")), P(Ink, 1.1), Heart);
                dc.Pop(); dc.Pop();
            }
        if (mood == Mood.Dizzy) Stars(dc);
        if (showName) Tag(dc, c.Name, guest);
        dc.Pop();
    }

    // the name, under the feet at (0, 0)
    public static void Tag(DrawingContext dc, string name, bool guest)
    {
        // readable on small cats too, as far as the picture has room
        double size = Math.Max(15, Math.Min(26, 11 / Brain.Size));
        var f = Words(name, size);
        if (f.Width > Art.W - 50) f = Words(name, size * (Art.W - 50) / f.Width);
        double dot = guest ? size * .75 : 0; // a green light: this one comes from somebody online
        double w = f.Width + 22 + dot, high = Math.Max(25, f.Height + 4);
        dc.DrawRoundedRectangle(Solid(Art.C(guest ? "#D6ECFF" : "#FFF3D6")), Line, new Rect(-w / 2, 21 - high, w, high), high / 2, high / 2);
        if (guest) dc.DrawEllipse(Online, null, new Point(-w / 2 + 11 + size * .25, 21.5 - high / 2), size * .27, size * .27);
        dc.DrawText(f, new Point(-f.Width / 2 + dot / 2, 21 - high / 2 - f.Height / 2));
    }

    // where the speech bubble points
    public double HeadX { get { return p[HX] * p[Turn]; } }
    public double HeadTop { get { return p[HY] - 52; } }

    static readonly Brush Online = Solid(Art.C("#3FAE5A"));
    static readonly Geometry Star = G("M0,-6 L1.7,-2 L6,-1.8 L2.7,1 L3.8,5.2 L0,2.8 L-3.8,5.2 L-2.7,1 L-6,-1.8 L-1.7,-2Z");
    static readonly Brush Gold = Solid(Art.C("#FFD766"));
    void Stars(DrawingContext dc)
    {
        for (int i = 0; i < 3; i++)
        {
            double a = t * 5 + i * 2.1, near = .85 + .3 * Math.Sin(a);
            dc.PushOpacity(Math.Min(1, since * 4));
            dc.PushTransform(new MatrixTransform(near, 0, 0, near, 44 * Math.Cos(a), -122 + 9 * Math.Sin(a)));
            dc.DrawGeometry(Gold, Fine, Star);
            dc.Pop(); dc.Pop();
        }
    }

    static readonly Pen PaleFine = P(Solid(Art.C("#8B7F93")), 1.7), PaleWhisk = P(Solid(Art.C("#D9D2DC")), 1.5), DarkEdge = P(Solid(Art.C("#15131A")), 1.6);
    static readonly Brush DarkEar = Solid(Art.C("#7A5F68")), DarkNose = Solid(Art.C("#6E5C66")), Sheen = Solid(Color.FromArgb(34, 190, 180, 215)), DimBlush = Solid(Color.FromArgb(75, 240, 120, 130));
    bool dark; Brush iris; Pen lid; Extra extra; Color extraColor;
    static readonly Geometry
        HeadBand = G("M-46,-6 C-48,-50 48,-50 46,-6"), Cups = G("M-54,-10 C-54,-16 -40,-16 -40,-10 L-40,8 C-40,14 -54,14 -54,8Z M54,-10 C54,-16 40,-16 40,-10 L40,8 C40,14 54,14 54,8Z"),
        HeadStripes = G("M-10,-35 L-9,-22 M0,-35 L0,-20 M10,-35 L9,-22 M-52,-7 L-39,-4 M-52,-16 L-41,-12 M52,-7 L39,-4 M52,-16 L41,-12"),
        BodyStripes = G("M-.72,-1 C-.64,-.65 -.7,-.4 -.58,-.12 M-.36,-1.1 C-.27,-.75 -.33,-.5 -.23,-.28 M.02,-1.1 C.1,-.8 .05,-.6 .12,-.42"),
        Band = G("M-27,-6 C-16,7 16,7 27,-6 L25,2 C15,14 -15,14 -25,2Z"),
        BowShape = G("M0,0 C-6,-11 -19,-12 -19,-3 C-20,7 -8,8 0,0Z M0,0 C6,-11 19,-12 19,-3 C20,7 8,8 0,0Z"), BowKnot = G("M-4,-4 C-4,-6 4,-6 4,-4 L4,4 C4,6 -4,6 -4,4Z"),
        CrownShape = G("M-19,0 L-22,-19 L-11,-10 L0,-24 L11,-10 L22,-19 L19,0 C10,4 -10,4 -19,0Z"),
        Frames = G("M-27.5,-1 a11.5,11.5 0 1 1 23,0 a11.5,11.5 0 1 1 -23,0Z M4.5,-1 a11.5,11.5 0 1 1 23,0 a11.5,11.5 0 1 1 -23,0Z M-4.5,-2.5 C-3,-5.5 3,-5.5 4.5,-2.5 M-27.5,-3 L-40,-7 M27.5,-3 L40,-7");
    static readonly Brush Glass = Solid(Color.FromArgb(38, 160, 210, 240)), BellGold = Solid(Art.C("#FFD35C"));

    void Cat(DrawingContext dc, Coat c)
    {
        dark = c.Dark; dog = c.IsDog;
        iris = c.Eyes == null ? null : new LinearGradientBrush(Mix(c.Eyes.Value, Art.C("#5A3A10"), .28), c.Eyes.Value, 90);
        lid = dark ? P(iris, 2.7) : Lid;
        extra = c.Extra; Brush extraBrush = Solid(c.ExtraColor);
        extraColor = c.ExtraColor;
        bool tabby = c.Fur == Fur.Tabby, plain = dog || c.PatchA == c.Base; // skip what cannot be seen anyway
        Brush fur = Solid(c.Base), shade = Solid(Mix(c.Base, dark ? Colors.Black : InkC, dark ? .3 : .13)), a = Solid(c.PatchA), b = Solid(c.PatchB);
        double amp = p[Stride], g = p[Gallop];
        double bob = amp * (g * 5 * Math.Sin(step) - (1 - g) * 1.5 * Math.Cos(2 * step));
        double rock = amp * (g * 8 * Math.Cos(step) + (1 - g) * 1.6 * Math.Sin(2 * step + .8));
        double breath = mood == Mood.Walk || mood == Mood.Run ? 0 : mood == Mood.Sleep ? 1.3 * Math.Sin(t * Math.PI / 2) : .7 * Math.Sin(t * 2.3);

        var body = new Matrix();
        body.Rotate(p[BRot] + rock);
        body.Translate(p[BX], p[BY] + bob);
        double flex = 1 + amp * g * .09 * Math.Sin(step + .6); // the spine folds and stretches in a gallop
        double w = p[BW] * flex, h = (p[BH] + breath) / flex;
        Geometry blob = Blob(w, h, p[Pear]);

        Point fh = body.Transform(new Point(w * .52, h * .2)), bh = body.Transform(new Point(-w * .52, h * .22));
        // a cat walks hind, front, other hind, other front; in a gallop the pairs land together
        Geometry fn = MakeLeg(FN, fh, .75, .5, true), ff = MakeLeg(FF, fh + new Vector(7, -1), .25, .58, true);
        Geometry bn = MakeLeg(BN, bh, 0, 0, false), bf = MakeLeg(BF, bh + new Vector(8, -1), .5, .08, false);

        // behind the body
        DrawTail(dc, c, dog ? Solid(c.A) : a, tabby ? Solid(c.A) : dog ? Solid(Mix(c.A, Colors.White, .45)) : fur, body.Transform(new Point(-w * .78, h * .3)));
        if (wear == Prop.Backpack)
        {
            dc.PushTransform(new MatrixTransform(body));
            dc.PushTransform(new MatrixTransform(1, 0, 0, 1, -w * .82, -h * .42));
            dc.DrawGeometry(BagRed, Line, Bag);
            dc.DrawGeometry(BagDark, Fine, Pocket);
            dc.Pop(); dc.Pop();
        }
        double wind = Math.Max(0, Math.Min(1, amp * (.25 + .75 * g) + (mood == Mood.Jump ? .55 : 0)));
        double beat = mood == Mood.Walk || mood == Mood.Run ? step : t * Math.PI / 2;
        double neckY = Math.Min(-20, p[HY] + (dog ? 39 : 30) + bob * .6);
        var back = body; back.Invert(); var neck = back.Transform(new Point(p[HX] * .8 + 2, neckY));
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Back(dc, Clothes, w, h, wind, beat); Wardrobe.Cape(dc, Clothes, neck, w, h, wind, beat, false); dc.Pop();
        foreach (var leg in new[] { ff, bf })
        {
            dc.DrawGeometry(null, Outline, leg);
            dc.DrawGeometry(shade, null, leg);
        }
        Wardrobe.Sleeve(dc, Clothes, ff, MakePaw(FF, .25, .58), shade, true);
        if (dog) { Paw(dc, ff, FF, .25, .58, true); Paw(dc, bf, BF, .5, .08, true); }

        // outline of everything in front first, then the fills: the parts merge into one soft shape
        var head = new Matrix();
        head.Rotate(p[HRot] - rock * .5);
        head.Translate(p[HX], p[HY] + bob * .6 - breath * .8);
        double twitch = t % 6 < .3 ? 9 * Math.Sin(t % 6 / .3 * Math.PI * 2) : 0;
        // hanging ears can only fly outwards
        double flop = 1.7 * Math.Abs(p[Ears]) + Math.Max(0, Math.Min(26, p[Rot] * .5)) + (mood == Mood.Fall ? 22 : 0);
        var earL = new RotateTransform(dog ? flop + Math.Abs(twitch) : p[Ears] + twitch, -28, -24);
        var earR = new RotateTransform(dog ? -flop : -p[Ears], 28, -24);
        Geometry skull = dog ? Mop : Head, left = dog ? FlopL : EarL, right = dog ? FlopR : EarR;
        dc.PushTransform(new MatrixTransform(body)); dc.DrawGeometry(null, Outline, blob); dc.Pop();
        dc.DrawGeometry(null, Outline, fn); dc.DrawGeometry(null, Outline, bn);
        dc.PushTransform(new MatrixTransform(head));
        dc.DrawGeometry(null, Outline, skull);
        bool hood = Wardrobe.Hooded(Clothes);
        if (!hood)
        {
            dc.PushTransform(earL); dc.DrawGeometry(null, Outline, left); dc.Pop();
            dc.PushTransform(earR); dc.DrawGeometry(null, Outline, right); dc.Pop();
        }
        dc.Pop();

        dc.PushTransform(new MatrixTransform(body)); dc.DrawGeometry(fur, null, blob); dc.Pop();
        dc.DrawGeometry(fur, null, bn);
        foreach (var part in plain ? new Geometry[] { null } : new[] { bn, null }) // the patch runs from the back down the thigh
        {
            if (part != null) dc.PushClip(part);
            dc.PushTransform(new MatrixTransform(body));
            if (part == null) dc.PushClip(blob);
            dc.PushTransform(new ScaleTransform(w, h));
            if (!plain) dc.DrawGeometry(a, null, Saddle);
            if (tabby) dc.DrawGeometry(null, P(Solid(c.A), .15), BodyStripes);
            dc.Pop();
            if (part == null) { if (dark) dc.DrawEllipse(Sheen, null, new Point(-w * .1, -h * .75), w * .7, h * .5);
            else dc.DrawEllipse(Soft, null, new Point(0, h * 1.05), w * 1.1, h * .42); dc.Pop(); }
            dc.Pop();
            if (part != null) dc.Pop();
        }
        bool pawUp = p[FN + 1] < -48 && p[HRot] < 30; // a paw at the face is drawn over the face
        if (dog) Paw(dc, bn, BN, 0, 0, false);
        // the sleeve goes under the shirt, the paw comes out on top
        if (!pawUp) { dc.DrawGeometry(fur, null, fn); Wardrobe.Sleeve(dc, Clothes, fn, MakePaw(FN, .75, .5), fur, false); }
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Body(dc, Clothes, w, h, blob); dc.Pop();
        if (!pawUp) { Wardrobe.Paw(dc, Clothes, fn, MakePaw(FN, .75, .5), fur); if (dog) Paw(dc, fn, FN, .75, .5, false); }
        dc.PushTransform(new MatrixTransform(body)); Wardrobe.Cape(dc, Clothes, neck, w, h, wind, beat, true); dc.Pop();
        if (wear == Prop.Backpack)
        {
            dc.PushTransform(new MatrixTransform(body));
            dc.PushClip(blob);
            dc.PushTransform(new ScaleTransform(w, h));
            dc.DrawGeometry(null, new Pen(BagDark, .17), Strap);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
        if (Clothes != Outfit.None) { dc.PushTransform(new TranslateTransform(p[HX] * .8 + 2, neckY)); Wardrobe.Neck(dc, Clothes, 3 * Math.Sin(beat) + 24 * wind, -neckY); dc.Pop(); }
        if (extra == Extra.Collar && Clothes == Outfit.None)
        {
            dc.PushTransform(new TranslateTransform(p[HX] * .8 + 2, p[HY] + (dog ? 41 : 29) + bob * .6)); // below the beard
            dc.DrawGeometry(extraBrush, Fine, Band);
            dc.DrawEllipse(BellGold, Fine, new Point(0, 10), 5.4, 5.4);
            dc.DrawLine(Fine, new Point(0, 11), new Point(0, 14));
            dc.Pop();
        }
        if (wear == Prop.Tie)
        {
            dc.PushTransform(new TranslateTransform(p[HX] * .75 + 4, p[HY] + 30 + bob * .6));
            dc.PushTransform(new RotateTransform(3 * Math.Sin(t * 3)));
            dc.DrawGeometry(TieBlue, Fine, TieShape);
            dc.Pop(); dc.Pop();
        }
        // sitting: two short strokes hint at the paws
        if (p[Tuck] > .6)
        {
            dc.PushOpacity(Math.Min(1, p[Tuck] * 2.5 - 1.5));
            dc.PushTransform(new TranslateTransform(p[BX], 0));
            dc.DrawGeometry(null, dark ? PaleFine : Fine, PawHints);
            dc.Pop(); dc.Pop();
        }

        dc.PushTransform(new MatrixTransform(head));
        if (dog) DogHead(dc, c, earL, earR);
        else
        {
        dc.DrawGeometry(fur, null, Head);
        if (!plain)
        {
            dc.PushClip(Head);
            dc.DrawGeometry(a, null, PatchL);
            dc.DrawGeometry(b, null, PatchR);
            dc.Pop();
        }
        if (tabby) { dc.PushClip(Head); dc.DrawGeometry(null, P(Solid(c.A), 4.4), HeadStripes); dc.Pop(); }
        if (!hood)
        {
        dc.PushClip(NotHead);
        dc.PushTransform(earL); dc.DrawGeometry(a, null, EarL); dc.Pop();
        dc.PushTransform(earR); dc.DrawGeometry(Solid(c.EarB), null, EarR); dc.Pop();
        dc.Pop();
        dc.PushTransform(earL); dc.DrawGeometry(dark ? DarkEar : Pink, null, InL); dc.Pop();
        dc.PushTransform(earR); dc.DrawGeometry(dark ? DarkEar : Pink, null, InR); dc.Pop();
        }
        if (dark) dc.DrawGeometry(Sheen, null, HeadSheen);
        dc.DrawGeometry(null, dark ? PaleWhisk : Line, Whiskers);
        }
        Face(dc);
        Wardrobe.Head(dc, Clothes, beat, new Vector(p[LookX], p[LookY]), dog);
        if (wear == Prop.Headset)
        {
            dc.DrawGeometry(null, P(Solid(Art.C("#4A4F6B")), 5), HeadBand);
            dc.DrawGeometry(Solid(Art.C("#6C8FE0")), Line, Cups);
        }
        if (extra == Extra.Bow && Clothes == Outfit.None) // one thing on the head is enough
        {
            dc.PushTransform(new MatrixTransform(.94, -.34, .34, .94, -27, -33));
            dc.DrawGeometry(extraBrush, Fine, BowShape); dc.DrawGeometry(extraBrush, Fine, BowKnot);
            dc.Pop();
        }
        if (extra == Extra.Crown && Clothes == Outfit.None)
        {
            dc.PushTransform(new TranslateTransform(0, -29));
            dc.DrawGeometry(extraBrush, Line, CrownShape);
            foreach (double x in new[] { -10.0, 0, 10 }) dc.DrawEllipse(White, null, new Point(x, -3.5), 2, 2);
            dc.Pop();
        }
        dc.Pop();
        if (wear == Prop.Rod) Fish(dc, fur);
        if (pawUp)
        {
            // the line fades towards the shoulder, so the raised leg grows out of the chest
            var fade = new LinearGradientBrush(Color.FromArgb(0, InkC.R, InkC.G, InkC.B), InkC, fh, new Point(p[FN], p[FN + 1])) { MappingMode = BrushMappingMode.Absolute };
            dc.DrawGeometry(null, P(fade, 3.6), fn);
            dc.DrawGeometry(fur, null, fn);
            Wardrobe.Sleeve(dc, Clothes, fn, MakePaw(FN, .75, .5), fur, false);
            if (dog) Paw(dc, fn, FN, .75, .5, false);
        }
    }

    // pink toes
    void Paw(DrawingContext dc, Geometry leg, int at, double walk, double gallop, bool far)
    {
        Point foot = MakePaw(at, walk, gallop);
        dc.PushClip(leg);
        dc.DrawEllipse(Toes, null, foot + new Vector(1, 6), 13, 10);
        if (far) dc.DrawEllipse(Soft, null, foot + new Vector(1, 6), 13, 10);
        dc.Pop();
    }

    void DogHead(DrawingContext dc, Coat c, Transform earL, Transform earR)
    {
        Brush hair = Solid(c.A);
        // the ears grow out of the hair without a seam
        Color far = Mix(c.A, Art.C("#C98F4A"), .08);
        var hairL = new LinearGradientBrush(new GradientStopCollection { new GradientStop(far, .45), new GradientStop(c.A, .97) }, 0); var hairR = new LinearGradientBrush(new GradientStopCollection { new GradientStop(c.A, .03), new GradientStop(far, .55) }, 0);
        Color white = Mix(c.A, Colors.White, .9);
        var pale = new LinearGradientBrush(Color.FromArgb(0, white.R, white.G, white.B), white, 90); pale.GradientStops[0].Offset = .02; pale.GradientStops[1].Offset = .4;
        Pen strand = P(Solid(Mix(c.A, Art.C("#B98A5A"), .36)), 1.6), fold = P(Solid(Mix(c.A, InkC, .5)), 1.7);
        dc.DrawGeometry(hair, null, Mop);
        dc.PushClip(Mop);
        dc.PushTransform(new TranslateTransform(p[LookX] * .8, p[LookY] * .8)); foreach (double x in new[] { -13.0, 13 }) dc.DrawEllipse(Tan, null, new Point(x * 1.25, -3), 16, 14);
        dc.DrawGeometry(pale, null, Muzzle); dc.Pop();
        dc.Pop();
        dc.DrawGeometry(Solid(Mix(c.A, Colors.White, .5)), null, Fringe); dc.DrawGeometry(null, strand, Locks); dc.DrawGeometry(null, strand, Chin);
        if (Wardrobe.Hooded(Clothes)) return;
        dc.PushTransform(earL); dc.DrawGeometry(hairL, null, FlopL); dc.DrawGeometry(null, fold, FoldL); dc.Pop();
        dc.PushTransform(earR); dc.DrawGeometry(hairR, null, FlopR); dc.DrawGeometry(null, fold, FoldR); dc.Pop();
    }

    static readonly Pen RodOut = P(Ink, 5), RodIn = P(Solid(Art.C("#D9A05B")), 2.4);
    // the rod of a friend's cat while it is carried about; at the pond the picture is that of Pond
    void Fish(DrawingContext dc, Brush paw)
    {
        double sway = 1.8 * Math.Sin(t * 1.1) + .7 * Math.Sin(t * 2.7);
        var rod = new PathGeometry(new[] { new PathFigure(new Point(24, -30), new[] { new QuadraticBezierSegment(new Point(52, -84 + sway * .3), new Point(92 + sway * .5, -98 + sway), true) }, false) });
        dc.DrawGeometry(null, RodOut, rod); dc.DrawGeometry(null, RodIn, rod);
        dc.DrawEllipse(paw, Line, new Point(24, -30), 6.2, 5.8);
    }

    // for the test: where the four paws are, in units from the middle of the cat
    public Point[] PawsOnGround()
    {
        return new[] { MakePaw(FN, .75, .5), MakePaw(FF, .25, .58), MakePaw(BN, 0, 0), MakePaw(BF, .5, .08) }.Select(f => new Point(f.X * p[Turn], f.Y)).ToArray();
    }

    // One leg: a short soft stub that widens into the belly. No joints or toes, at this size they only look messy.
    Point MakePaw(int at, double walk, double gallop) { double pitch; return MakePaw(at, walk, gallop, out pitch); }

    Point MakePaw(int at, double walk, double gallop, out double pitch)
    {
        double g = Math.Max(0, Math.Min(1, p[Gallop])), amp = p[Stride];
        double phase = step / (2 * Math.PI) + walk + (gallop - walk) * g;
        phase -= Math.Floor(phase);
        // on the ground the paw goes back evenly, in the air it swings forward in an arc
        double ground = .6 - .2 * g, reach = 8 + 7 * g, x, up = 0;
        pitch = 0;
        if (phase < ground) x = 1 - 2 * phase / ground;
        else
        {
            double u = (phase - ground) / (1 - ground);
            x = -1 + 2 * u * u * (3 - 2 * u);
            up = Math.Sin(u * Math.PI);
            pitch = 16 * Math.Cos(u * Math.PI); // trails, then reaches
        }
        return new Point(p[at] + amp * reach * x, p[at + 1] - amp * (6 + 4 * g) * up);
    }

    // The front paws of a cat behind something, over its edge: (0, 0) is the middle of the edge.
    public const double Peek = 61, Grip = 15; // the edge is this high above the ground the cat sits on; the paws hang down this far
    static readonly Geometry Mitten = G("M-9.5,-3 C-9.5,-11 9.5,-11 9.5,-3 C10.5,4 10,13.5 0,13.5 C-10,13.5 -10.5,4 -9.5,-3Z"), Toe = G("M-3.2,7.5 C-3.4,9.5 -3.2,11 -2.8,12.4 M3.2,7.5 C3.4,9.5 3.2,11 2.8,12.4");
    public static void Paws(DrawingContext dc, Coat c)
    {
        foreach (int side in new[] { -1, 1 })
        {
            dc.PushTransform(new TranslateTransform(side * 33, 0)); dc.PushTransform(new RotateTransform(side * -7));
            dc.DrawGeometry(null, Outline, Mitten); dc.DrawGeometry(Solid(c.Base), null, Mitten); dc.DrawGeometry(null, c.Dark ? PaleFine : Fine, Toe);
            dc.Pop(); dc.Pop();
        }
    }

    Geometry MakeLeg(int at, Point hip, double walk, double gallop, bool front)
    {
        double pitch, amp = p[Stride];
        Point foot = MakePaw(at, walk, gallop, out pitch);
        Vector d = foot - hip;
        double air = Math.Max(0, Math.Min(1, (-10 - p[at + 1]) / 18));
        pitch = pitch * amp + air * (Math.Atan2(d.Y, d.X) * 180 / Math.PI - 90 + (d.X < 0 && d.Y < 0 ? 360 : 0));
        d.Normalize();
        var side = new Vector(-d.Y, d.X); // towards the tail on a straight leg
        Point half = hip + (foot - hip) * .5;
        double top = front ? 11 : 13;

        var paw = new Matrix(); paw.Rotate(pitch); paw.Translate(foot.X, foot.Y);
        var q = new[]
        {
            hip + side * top, half + side * (top * .5 + 4),
            paw.Transform(new Point(-7.4, -1)), paw.Transform(new Point(-6.2, 5.2)), paw.Transform(new Point(0, 7.4)),
            paw.Transform(new Point(7, 5.4)), paw.Transform(new Point(8.4, -.6)),
            half - side * (top * .5 + 3.6), hip - side * top
        };
        return Smooth(q, 0, q.Length - 1, true);
    }

    void DrawTail(DrawingContext dc, Coat c, Brush patch, Brush tip, Point from)
    {
        var at = new Point[Links + 1];
        at[0] = from;
        for (int i = 0; i < Links; i++)
            at[i + 1] = at[i] + new Vector(Math.Cos(tail[i] * Math.PI / 180), Math.Sin(tail[i] * Math.PI / 180)) * (dog ? 6.6 : 10.5);
        for (int i = 1; i <= Links; i++) at[i].Y = Math.Min(at[i].Y, Math.Abs(p[Rot]) > 60 || mood == Mood.Held || mood == Mood.Jump ? 99 : -7); // lies on the ground, not in it
        // thick at the root, full in the middle, soft point at the end
        var width = dog ? new[] { 6.5, 8, 9.4, 10.4, 10.2, 8.4, 5 } : new[] { 8.5, 7.4, 7, 7.2, 7.4, 6.6, 4.4 }; // a dog has a plume
        var q = new Point[2 * Links + 3];
        for (int i = 0; i <= Links; i++)
        {
            Vector d = at[Math.Min(Links, i + 1)] - at[Math.Max(0, i - 1)];
            d.Normalize();
            var n = new Vector(-d.Y, d.X) * width[i];
            q[i] = at[i] + n; q[2 * Links + 2 - i] = at[i] - n;
            if (i == Links) q[Links + 1] = at[i] + d * 4.5;
        }
        var shape = Smooth(q, 0, q.Length - 1, true);
        dc.DrawGeometry(null, Outline, shape);
        dc.DrawGeometry(patch, null, shape);
        dc.PushClip(shape);
        dc.DrawGeometry(null, P(tip, 22), Smooth(at, Links - 1, Links, false));
        dc.Pop();
    }

    // a curve through the points first..last; its ends follow the points beyond them
    static Geometry Smooth(Point[] at, int first, int last, bool closed)
    {
        int n = at.Length;
        var g = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (var x = g.Open())
        {
            x.BeginFigure(at[first], closed, closed);
            for (int i = first; i < last + (closed ? 1 : 0); i++)
            {
                Point a = at[i % n], b = at[(i + 1) % n];
                Point before = closed ? at[(i + n - 1) % n] : at[Math.Max(0, i - 1)], after = closed ? at[(i + 2) % n] : at[Math.Min(n - 1, i + 2)];
                x.BezierTo(a + (b - before) / 6, b - (after - a) / 6, b, true, true);
            }
        }
        g.Freeze();
        return g;
    }

    // an egg: pear > 0 is narrower at the top
    static Geometry Blob(double w, double h, double pear)
    {
        const double k = .58;
        double top = w * (1 - pear);
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new Point(0, -h), true, true);
            x.BezierTo(new Point(top * k, -h), new Point(w, -h * k), new Point(w, h * .1), true, true);
            x.BezierTo(new Point(w, h * .75), new Point(w * .68, h), new Point(0, h), true, true);
            x.BezierTo(new Point(-w * .68, h), new Point(-w, h * .75), new Point(-w, h * .1), true, true);
            x.BezierTo(new Point(-w, -h * k), new Point(-top * k, -h), new Point(0, -h), true, true);
        }
        g.Freeze();
        return g;
    }

    void Face(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(p[LookX], p[LookY]));
        double blink = t % 4.1 < .22 ? Math.Abs(Math.Cos(t % 4.1 / .22 * Math.PI)) : 1, open = Math.Max(0, p[Eye]) * blink * (1 - Math.Min(1, Math.Max(0, p[Smile])));
        double big = (dog ? .9 : 1) * (1 + .22 * p[Wide]), apart = dog ? 18 : 16;
        foreach (double x in new[] { -apart, apart })
        {
            dc.DrawEllipse(dark || dog ? DimBlush : Blush, null, new Point(x * (dog ? 1.27 : 1.62), dog ? 9.5 : 8.5), dog ? 6 : 7.5, dog ? 4.2 : 5);
            if (Brain.Size >= .5 && !dark && !dog) foreach (double d in new[] { -2.5, 1.5 }) dc.DrawLine(BlushLine, new Point(x * 1.62 + d + 1, 6.8), new Point(x * 1.62 + d - .6, 10));
            if (mood == Mood.Dizzy) // > <
            {
                double s = x < 0 ? 1 : -1;
                dc.DrawLine(lid, new Point(x - 4.5 * s, -5.5), new Point(x + 4 * s, -1));
                dc.DrawLine(lid, new Point(x + 4 * s, -1), new Point(x - 4.5 * s, 3.5));
            }
            else if (open > .25)
            {
                double ry = 6.8 * big * open;
                if (iris != null)
                {
                    // round coloured eyes with a big soft pupil, like the cat on the photo
                    dc.DrawEllipse(iris, DarkEdge, new Point(x, -1), 8.6 * big, 8.8 * big * open);
                    dc.DrawEllipse(EyeB, null, new Point(x + p[LookX] * .14, -1), 5.6 * big, Math.Min(ry, 6.4 * big * open));
                }
                else dc.DrawEllipse(EyeB, null, new Point(x, -1), 6 * big, ry);
                dc.DrawEllipse(White, null, new Point(x - 1.6 * big, -1 - ry * .42), 2.2 * big, 2.2 * big * open);
                dc.DrawEllipse(White, null, new Point(x + 2.2 * big, -1 + ry * .4), 1.1, 1.1 * open);
            }
            else
            {
                double up = p[Smile] > .5 ? -6 : 5;
                var arc = new PathFigure(new Point(x - 6.5, -1 - up * .3), new[] { new BezierSegment(new Point(x - 4, -1 + up), new Point(x + 4, -1 + up), new Point(x + 6.5, -1 - up * .3), true) }, false);
                dc.DrawGeometry(null, lid, new PathGeometry(new[] { arc }));
            }
        }
        double yawn = Math.Min(1.1, p[Yawn]);
        if (dog)
        {
            if (yawn > .15) dc.DrawEllipse(MouthRed, Fine, new Point(0, 14 + 7 * yawn), 8 * yawn, 8.5 * yawn);
            else if (mood == Mood.Happy || mood == Mood.Nuzzle || mood == Mood.Run || mood == Mood.Roll) { dc.DrawGeometry(MouthRed, Fine, Grin); dc.DrawGeometry(TongueC, Fine, Tongue); }
            else if (p[Wide] > .75) dc.DrawEllipse(MouthRed, Fine, new Point(0, 17), 3.4, 4);
            else dc.DrawGeometry(null, Fine, Lips);
            dc.DrawGeometry(NoseBrown, null, BigNose);
            dc.DrawEllipse(NoseShine, null, new Point(-2.4, 5), 2.2, 1.1);
            if (extra == Extra.Glasses) dc.DrawGeometry(Glass, P(Solid(extraColor), 2.6), Frames);
            dc.Pop(); return;
        }
        dc.DrawGeometry(dark ? DarkNose : Ink, null, Nose);
        if (yawn > .15) dc.DrawEllipse(Solid(Art.C("#C8505A")), Fine, new Point(0, 9 + 8 * yawn), 8 * yawn, 9 * yawn);
        else if (p[Wide] > .75) dc.DrawEllipse(Solid(Art.C("#E9777F")), Fine, new Point(0, 12), 3.2, 4);
        else dc.DrawGeometry(null, dark ? PaleFine : Fine, Mouth);
        if (extra == Extra.Glasses) { dc.DrawGeometry(Glass, P(Solid(extraColor), 2.6), Frames); }
        dc.Pop();
    }

    public static FormattedText Words(string s, double size)
    {
        return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, Ink); // the newer form that also takes the pixel density is missing before .NET 4.6.2
    }
}

// Things the cats play with.
public static class Toys
{
    public const double BallRadius = 20;
    static readonly Brush Ink = new SolidColorBrush(Art.C("#7B4030")), Wool = new RadialGradientBrush(Art.C("#FFB3C4"), Art.C("#F07F9C")) { GradientOrigin = new Point(.35, .3) };
    static readonly Pen Edge = new Pen(Ink, 2.2), Strand = new Pen(new SolidColorBrush(Art.C("#D9607F")), 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    static readonly Geometry Ball = new EllipseGeometry(new Point(), BallRadius, BallRadius),
        Winds = Geometry.Parse("M-20,-6 C-10,-14 6,-14 16,-13 M-20,1 C-8,-9 10,-9 20,-5 M-18,8 C-6,-3 10,-4 20,2 M-7,-19 C-1,-9 -2,6 -9,18 M1,-20 C8,-8 7,8 0,20 M9,-18 C16,-6 14,8 9,18 M-14,14 C-4,5 8,5 17,10");

    // (0, 0) is where the ball touches the ground
    public static void DrawBall(DrawingContext dc, double angle, double vx, double t)
    {
        double side = vx < 0 ? 1 : -1, wave = 2.5 * Math.Sin(t * 5) * Math.Min(1, Math.Abs(vx) / 100);
        var tail = new PathGeometry(new[] { new PathFigure(new Point(side * 8, -3), new[] { new PolyBezierSegment(new[] {
            new Point(side * 24, 2), new Point(side * 26, -9 - wave), new Point(side * 36, -5), new Point(side * 43, -2 + wave), new Point(side * 46, -9), new Point(side * 54, -3) }, true) }, false) });
        dc.DrawGeometry(null, new Pen(Ink, 4.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, tail);
        dc.DrawGeometry(null, new Pen(new SolidColorBrush(Art.C("#F58FA8")), 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, tail);
        dc.PushTransform(new TranslateTransform(0, -BallRadius));
        dc.DrawGeometry(Wool, null, Ball);
        dc.PushClip(Ball);
        dc.PushTransform(new RotateTransform(angle)); dc.DrawGeometry(null, Strand, Winds); dc.Pop();
        dc.Pop();
        dc.DrawGeometry(null, Edge, Ball);
        dc.Pop();
    }

    static readonly Brush Card = new SolidColorBrush(Art.C("#E9BE8B")), CardDark = new SolidColorBrush(Art.C("#B98A58")), CardLight = new SolidColorBrush(Art.C("#F4D3A8")), Tape = new SolidColorBrush(Art.C("#F8E6C4"));
    static readonly Pen Soft = new Pen(Ink, 2.2) { LineJoin = PenLineJoin.Round };
    static readonly Geometry Inside = Geometry.Parse("M-51,-46 L-44,-57 L44,-57 L51,-46 L48,-20 L-48,-20Z"),
        FrontSide = Geometry.Parse("M-51,-46 L51,-46 L48.5,-3 C48.4,-1 47,0 45,0 L-45,0 C-47,0 -48.4,-1 -48.5,-3Z"),
        FlapL = Geometry.Parse("M-51,-46 L-69,-36 C-70,-35 -70,-33 -69,-32 L-65,-26 L-50,-34Z"), FlapR = Geometry.Parse("M51,-46 L69,-36 C70,-35 70,-33 69,-32 L65,-26 L50,-34Z"),
        PawPrint = Geometry.Parse("M0,-1 C5,-1 8,4 6,7.5 C4,10 2,8.4 0,8.4 C-2,8.4 -4,10 -6,7.5 C-8,4 -5,-1 0,-1Z M-9,-3 a2.4,3.2 -20 1 0 .1,0Z M-3.4,-8 a2.5,3.4 0 1 0 .1,0Z M3.4,-8 a2.5,3.4 0 1 0 .1,0Z M9,-3 a2.4,3.2 20 1 0 .1,0Z"),
        OnRim = Geometry.Parse("M-7.5,-3 C-7.5,-9.5 7.5,-9.5 7.5,-3 L7.5,4 C7.5,10 -7.5,10 -7.5,4Z");

    public static void DrawBoxBack(DrawingContext dc)
    {
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(45, 90, 60, 50)), null, new Point(0, 0), 62, 6);
        dc.DrawGeometry(CardDark, Soft, Inside);
    }

    // paws: how much the front paws of a cat inside show on the rim, 0 to 1
    public static void DrawBoxFront(DrawingContext dc, double paws, Brush fur)
    {
        dc.DrawGeometry(Card, Soft, FrontSide);
        dc.DrawRectangle(Tape, null, new Rect(-7, -44.8, 14, 15));
        dc.PushTransform(new TranslateTransform(28, -17)); dc.DrawGeometry(CardDark, null, PawPrint); dc.Pop();
        dc.DrawGeometry(CardLight, Soft, FlapL); dc.DrawGeometry(CardLight, Soft, FlapR);
        dc.PushOpacity(paws);
        foreach (double x in new[] { -20.0, 22 })
        {
            dc.PushTransform(new TranslateTransform(x, -45 + 5 * (1 - paws)));
            dc.DrawGeometry(fur, Soft, OnRim);
            dc.Pop();
        }
        dc.Pop();
    }

    static readonly Geometry FishBody = Geometry.Parse("M-24,-11 C-18,-22 0,-23 13,-12 C5,-1 -16,0 -24,-11Z"), FishTail = Geometry.Parse("M12,-12 C17,-14 20,-19 26,-20 C23,-14 23,-9 26,-3 C20,-4 17,-9 12,-12Z"),
        FishHead = Geometry.Parse("M-24,-11 C-21,-17 -16,-19.5 -10,-20 C-7,-14 -7,-8 -10,-3 C-16,-4 -21,-6 -24,-11Z"), Bones = Geometry.Parse("M-9,-11.5 L13,-12 M-4,-17 L-3,-6 M2,-17 L3,-7 M7.5,-15.5 L8.5,-8.5"),
        Fin = Geometry.Parse("M-4,-20 C0,-27 6,-25 8,-17Z");
    static readonly Brush Scales = new LinearGradientBrush(Art.C("#7FC4E8"), Art.C("#E4F5FC"), 90), Dark = new SolidColorBrush(Art.C("#43201A"));
    static readonly Pen Bone = new Pen(new SolidColorBrush(Art.C("#FFF8EC")), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
        BoneEdge = new Pen(Ink, 5.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    // eaten: 0 is a whole fish, 1 is only head, bones and tail
    public static void DrawFish(DrawingContext dc, double eaten)
    {
        dc.DrawGeometry(null, BoneEdge, Bones);
        dc.DrawGeometry(null, Bone, Bones);
        dc.PushClip(new RectangleGeometry(new Rect(-30, -30, Math.Max(0, 46 - 28 * eaten), 32)));
        if (eaten < 1) { dc.DrawGeometry(Scales, Soft, Fin); dc.DrawGeometry(Scales, Soft, FishBody); }
        dc.Pop();
        dc.DrawGeometry(Scales, Soft, FishTail);
        dc.DrawGeometry(Scales, Soft, FishHead);
        dc.DrawEllipse(Dark, null, new Point(-16, -13), 1.9, 2.3);
    }

    public static void Draw(DrawingContext dc, Thing t)
    {
        if (t.Kind == Kind.Ball) DrawBall(dc, t.Angle, t.VX, t.Age);
        else if (t.Kind == Kind.Fish)
        {
            dc.PushOpacity(Math.Max(0, Math.Min(1, 5 - t.Fade)));
            dc.PushTransform(new ScaleTransform(1.3, 1.3));
            DrawFish(dc, t.Eaten);
            dc.Pop(); dc.Pop();
        }
        else if (t.User == null || t.User.Mood != Mood.Box) { DrawBoxBack(dc); DrawBoxFront(dc, 0, Card); } // a cat inside draws the box around itself
    }

    static readonly Pen BubbleEdge = new Pen(Ink, 1.6) { LineJoin = PenLineJoin.Round };
    public const double Tail = 8;

    // (0, 0) is the tip of the tail, which points down at the cat. shift moves the bubble sideways over it.
    public static void DrawBubble(DrawingContext dc, FormattedText f, double shift)
    {
        double w = f.Width + 20, h = f.Height + 8;
        var tail = new PathGeometry(new[] { new PathFigure(new Point(-5, -Tail - 2), new[] { new PolyLineSegment(new[] { new Point(6, -Tail - 2), new Point(0, 0) }, true) }, true) });
        dc.DrawGeometry(Brushes.White, BubbleEdge, Geometry.Combine(new RectangleGeometry(new Rect(shift - w / 2, -Tail - h, w, h), 10, 10), tail, GeometryCombineMode.Union, null));
        dc.DrawText(f, new Point(shift - f.Width / 2, -Tail - h + 4));
    }

    static readonly Brush NoteYellow = new SolidColorBrush(Art.C("#FFE37D")), NoteBright = new SolidColorBrush(Art.C("#FFEFAE")), NoteRed = new SolidColorBrush(Art.C("#D6453D")), NoteShade = new SolidColorBrush(Color.FromArgb(70, 40, 20, 10));
    static readonly Pen NoteEdge = new Pen(Ink, 3) { LineJoin = PenLineJoin.Round };

    public static void NoteText(Note note, out FormattedText title, out FormattedText text, out FormattedText hint)
    {
        title = Rig.Words((note.Who == null ? "NHẮC NÈ!" : note.Who.ToUpper() + " NHẮN") + "  " + note.Time, 14); title.SetForegroundBrush(NoteRed);
        text = Rig.Words(note.Text, 21); text.MaxTextWidth = 330; text.LineHeight = 28;
        text.MaxTextWidth = Math.Ceiling(text.Width) + 1; text.TextAlignment = TextAlignment.Center;
        hint = Rig.Words("bấm để tắt", 12); hint.SetFontWeight(FontWeights.Normal);
    }
    public static Size NoteSize(FormattedText title, FormattedText text, FormattedText hint)
    {
        return new Size(Math.Max(text.Width, Math.Max(title.Width, hint.Width)) + 40, title.Height + text.Height + hint.Height + 28);
    }

    // like DrawBubble: (0, 0) is the tip of the tail
    public static void DrawNote(DrawingContext dc, FormattedText title, FormattedText text, FormattedText hint, double shift, bool over)
    {
        var size = NoteSize(title, text, hint);
        double left = shift - size.Width / 2, top = -Tail - 4 - size.Height;
        var tail = new PathGeometry(new[] { new PathFigure(new Point(-9, -Tail - 7), new[] { new PolyLineSegment(new[] { new Point(11, -Tail - 7), new Point(0, 0) }, true) }, true) });
        var shape = Geometry.Combine(new RectangleGeometry(new Rect(left, top, size.Width, size.Height), 16, 16), tail, GeometryCombineMode.Union, null);
        dc.PushTransform(new TranslateTransform(3, 4)); dc.DrawGeometry(NoteShade, null, shape); dc.Pop();
        dc.DrawGeometry(over ? NoteBright : NoteYellow, NoteEdge, shape);
        double y = top + 10;
        dc.DrawText(title, new Point(shift - title.Width / 2, y)); y += title.Height + 4;
        dc.DrawText(text, new Point(shift - text.MaxTextWidth / 2, y)); y += text.Height + 4;
        dc.PushOpacity(.75); dc.DrawText(hint, new Point(shift - hint.Width / 2, y)); dc.Pop();
    }

    // A photo from a friend. It stands on (0, 0), its cat looks over the top edge.
    const double Rim = 10;
    static readonly Brush Paper = new SolidColorBrush(Art.C("#FFFDF8")), PaperBright = new SolidColorBrush(Art.C("#FFF3D6")), Hidden = new SolidColorBrush(Art.C("#F3DFC4"));
    public static void PhotoText(Note note, out FormattedText title, out FormattedText text)
    {
        title = Rig.Words((note.Who + "  " + note.Time).ToUpper(), 12); title.SetForegroundBrush(NoteRed);
        text = Rig.Words(note.Text, 14); text.MaxTextWidth = Math.Max(170, note.Picture.Width); text.MaxLineCount = 2; text.Trimming = TextTrimming.CharacterEllipsis;
        text.MaxTextWidth = Math.Ceiling(text.Width) + 1; text.TextAlignment = TextAlignment.Center;
    }
    // paws: how far they reach down from the top edge
    public static Size PhotoSize(Note note, FormattedText title, FormattedText text, double paws)
    {
        return new Size(Math.Max(110, Math.Max(note.Picture.Width, Math.Max(title.Width, text.MaxTextWidth))) + 2 * Rim, paws + note.Picture.Height + title.Height + text.Height + 16);
    }
    // covered: only its back, somebody else may be watching the screen
    public static void DrawPhoto(DrawingContext dc, Note note, FormattedText title, FormattedText text, double shift, bool over, bool covered, double paws)
    {
        var size = PhotoSize(note, title, text, paws);
        var all = new Rect(shift - size.Width / 2, -size.Height, size.Width, size.Height);
        dc.PushTransform(new TranslateTransform(3, 4)); dc.DrawRoundedRectangle(NoteShade, null, all, 7, 7); dc.Pop();
        dc.DrawRoundedRectangle(over ? PaperBright : Paper, NoteEdge, all, 7, 7);
        double y = all.Top + paws;
        var spot = new Rect(shift - note.Picture.Width / 2, y, note.Picture.Width, note.Picture.Height); y += spot.Height + 4;
        if (covered) { spot = new Rect(all.Left + Rim, spot.Y, all.Width - 2 * Rim, spot.Height); dc.DrawRectangle(Hidden, null, spot); var camera = Rig.Words("📷", Math.Min(44, spot.Height * .6)); dc.DrawText(camera, new Point(shift - camera.Width / 2, spot.Y + (spot.Height - camera.Height) / 2)); }
        else dc.DrawImage(note.Picture, spot);
        dc.DrawText(text, new Point(shift - text.MaxTextWidth / 2, y)); y += text.Height + 2;
        dc.DrawText(title, new Point(shift - title.Width / 2, y));
    }

    public static FormattedText BubbleText(string words)
    {
        var f = Rig.Words(words, 13);
        f.MaxTextWidth = 210; f.MaxLineCount = 3; f.Trimming = TextTrimming.CharacterEllipsis;
        return f;
    }

    // Three claw marks, and a bit of the screen that comes loose and falls. age in seconds, done after 1.6.
    public static void DrawMess(DrawingContext dc, ImageSource bit, double width, double height, double age, double spin)
    {
        dc.PushOpacity(Math.Max(0, 1 - age / 1.6));
        for (int i = -1; i <= 1; i++)
        {
            double x = i * 9, end = Math.Min(1, age * 9 - (i + 1) * .3);
            if (end > 0) dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(x + 4, 2), new Point(x + 4 - 8 * end, 2 + 24 * end));
        }
        dc.Pop();
        double fall = Math.Max(0, age - .12);
        dc.PushOpacity(Math.Max(0, Math.Min(1, 2.6 - age * 1.7)));
        dc.PushTransform(new TranslateTransform(spin * 18 * fall, 5 + height / 2 + 190 * fall * fall));
        dc.PushTransform(new RotateTransform(spin * 95 * fall));
        dc.PushClip(new RectangleGeometry(new Rect(-width / 2, -height / 2, width, height), 5, 5));
        dc.DrawImage(bit, new Rect(-width / 2, -height / 2, width, height));
        dc.Pop();
        dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), 1.2), new Rect(-width / 2, -height / 2, width, height), 5, 5);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}
