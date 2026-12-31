using System;
using System.Windows;

// One jointed cat. Every joint is a spring that chases the current pose, so poses flow into each other,
// and head, ears and tail trail behind the body. Units: a sitting cat is about 130 tall, y points down, 0 is the ground.
public partial class Rig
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
    public double Effort; // how hard it pulls, 0 to 1
    public double Shake; // seconds it still shakes itself dry
    public bool Cry; // in tears, whatever else it does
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
            return mood == Mood.Sleep && since > 3 ? mood + side + (int)(Wrap(t / 4) * 80) : null;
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
            case Mood.Pull: // both front paws on a rope, the weight on the heels
                double shake = Effort * Math.Sin(t * 33);
                Set(BX, -3 + shake, -33, 33, 29, -8, .12, 5 + shake, -80 + 2 * Effort, -4 - 7 * Effort);
                Set(FN, 34, -45, 42, -40, 2, -8, 15, -8);
                Set(Tail, 172, 14);
                to[Rot] = -7 - 17 * Effort; to[Pivot] = -8; to[Ears] = -9 * Effort; to[LookX] = 6; to[Wide] = .3;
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
        double off = ease * .3; // it gets up slower than it lies down, and needs the room until then
        flat += mood == Mood.Roll ? (1 - flat) * ease : -flat * off; spun += mood == Mood.Tumble ? (1 - spun) * ease : -spun * off; roped += ((mood == Mood.Pull ? 1 : 0) - roped) * ease;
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
}
