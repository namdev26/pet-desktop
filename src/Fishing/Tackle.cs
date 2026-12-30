using System;
using System.Collections.Generic;
using System.Windows;

// Rod, line and float, moved by forces: the rod bends under what pulls at it and springs back, the line has weight
// and swings, the float rides on the water. Units and places like in Pond.
public class Tackle
{
    const int N = 15; // points of the line
    const double Length = 112, G = 900, Surface = 197, Home = 250;
    readonly Point[] at = new Point[N], was = new Point[N];
    double angle = -50, turning; // of the grip, in degrees, and its speed
    double bend = 8, bendV, whip, whipV; // the rod sways as a whole, and trembles near the tip
    double line = 100; // how much is out
    public Point Float; Vector floatV;
    public bool Wet { get; private set; }
    double dip, dipV, t, crank, noise, noiseTo, pump, fishTurn;
    Angler.Doing last; bool begun, thrown;
    public class Drop { public Point At; public Vector V; public double Age; }
    public class Ripple { public double X, Age, Size; }
    public readonly List<Drop> Drops = new List<Drop>();
    public readonly List<Ripple> Ripples = new List<Ripple>();
    readonly Random rnd = new Random(7);

    public double Lean { get; private set; } // of the cat, in degrees, backwards is negative
    public Point Hand { get { return new Point(140 + Lean * .9 + 2.2 * Math.Cos(angle * Math.PI / 180), 171 + (angle + 50) * .09); } }
    public double Crank { get { return crank; } }
    public Point[] Line { get { return at; } }
    public double FishTurn { get { return fishTurn; } }
    // what the cat keeps its eyes on, seen from its face
    public Vector Look { get { return (last == Angler.Doing.Landed || !Wet ? at[N - 1] : Float) - new Point(120, 122); } }

    static double Cos(double a) { return Math.Cos(a * Math.PI / 180); }
    static double Sin(double a) { return Math.Sin(a * Math.PI / 180); }

    // A point on the rod, 0 the grip, 1 the tip.
    public Point Rod(double s)
    {
        var along = new Vector(Cos(angle), Sin(angle)); var across = new Vector(-along.Y, along.X);
        double off = bend * s * s * (1.35 - .35 * s) + whip * s * s * (1 - 1.3 * s) * 2;
        return Hand + along * (Length * s - bend * bend / Length * .55 * s * s * s) + across * off;
    }

    public void Step(double dt, Angler a)
    {
        for (double left = Math.Min(dt, .1); left > 1e-6; left -= .004) Move(Math.Min(.004, left), a);
    }

    void Move(double h, Angler a)
    {
        t += h;
        if (!begun)
        {
            begun = true; last = a.Now; thrown = true; Wet = true; Float = new Point(Home, Surface);
            var tip0 = Rod(1);
            for (int i = 0; i < N; i++) at[i] = was[i] = tip0 + (Float - tip0) * (i / (N - 1.0));
        }
        if (a.Now != last)
        {
            if (a.Now == Angler.Doing.Bite) { Splash(Float.X, 5); dipV += 260; bendV += 260; }
            if (a.Now == Angler.Doing.Landed) { Splash(Float.X, 12); Wet = false; for (int i = 0; i < N; i++) was[i] = at[i] + new Vector(-.1, 1.1) * (i / (N - 1.0)); }
            if (a.Now == Angler.Doing.Waiting) { thrown = false; Wet = false; }
            last = a.Now;
        }
        if (rnd.NextDouble() < h * 3.2) noiseTo = rnd.NextDouble();
        noise += (noiseTo - noise) * (1 - Math.Exp(-h * 5));

        bool casting = a.Now == Angler.Doing.Waiting && !Wet;
        double want = -50 + 1.3 * Math.Sin(t * .8), lean = 0, pull = .05, stiff = 9, damp = .75; // breathing
        if (casting)
        {
            // back, a breath, and a flick from the wrist
            double c = a.Since;
            if (c < .62) { want = -104; lean = -7; stiff = 8; } else if (c < .98) { want = -33; lean = 4; stiff = 19; damp = .95; } else { want = -45; stiff = 7; damp = 1; }
            if (!thrown && c >= .76)
            {
                thrown = true;
                Float = at[N - 1];
                const double fly = .92;
                floatV = new Vector((Home - Float.X) / fly, (Surface - Float.Y - .5 * G * fly * fly) / fly);
            }
        }
        else if (a.Now == Angler.Doing.Bite)
        {
            // Pulls up slowly, gives in quickly while it reels. The fish has a say in it.
            double cycle = t * .85 % 1, up = cycle < .68 ? Smooth(cycle / .68) : 1 - Smooth((cycle - .68) / .32);
            pump += (up - pump) * (1 - Math.Exp(-h * 14));
            want = -58 - 15 * pump + 7 * noise; lean = -3 - 6 * pump + 3 * noise; stiff = 11;
            pull = Math.Min(1, a.Since * 2.4) * (.62 + .5 * noise + .22 * pump);
            crank += h * (cycle > .68 ? 900 : 220);
        }
        else if (a.Now == Angler.Doing.Landed) { want = a.Since < .45 ? -66 : -56 + 1.5 * Math.Sin(t * 1.3); lean = a.Since < .5 ? -6 : 0; pull = .3; stiff = 7; damp = 1; if (a.Since < .7) crank += h * 1300; }
        Lean += (lean - Lean) * (1 - Math.Exp(-h * 7));

        double torque = stiff * stiff * (want - angle) - 2 * damp * stiff * turning;
        turning += torque * h; angle += turning * h;

        // the rod: loaded by the line at its tip, left behind when the hand moves
        var tip = Rod(1);
        var across = new Vector(-Sin(angle), Cos(angle));
        Vector d = at[1] - tip; if (d.Length > .01) d.Normalize();
        double load = pull * Math.Max(-.2, d * across), rest = 12 + 60 * load, jerk = torque * Math.PI / 180 * Length;
        bendV += (14.5 * 14.5 * (rest - bend) - 2 * .13 * 14.5 * bendV - jerk * .3) * h; bend += bendV * h;
        whipV += (41 * 41 * (-whip) - 2 * .09 * 41 * whipV - jerk * .22 + (a.Now == Angler.Doing.Bite ? 5200 * (rnd.NextDouble() - .5) : 0)) * h; whip += whipV * h;
        bend = Math.Max(-46, Math.Min(64, bend)); whip = Math.Max(-16, Math.Min(16, whip));
        tip = Rod(1);

        // the far end of the line
        if (Wet)
        {
            double wave = 1.5 * Math.Sin(t * 1.7) + .8 * Math.Sin(t * 2.9 + 1);
            if (a.Now == Angler.Doing.Bite)
            {
                double to = Home - 26 * a.Pulled + 30 * (noise - .5) + 9 * Math.Sin(t * 2.3);
                Float.X += (to - Float.X) * (1 - Math.Exp(-h * 4.5));
                dip += (15 - dip) * (1 - Math.Exp(-h * 9));
                if (rnd.NextDouble() < h * 5) Splash(Float.X, 1);
                line = (Float - tip).Length * 1.002;
            }
            else
            {
                if (a.Nibble > 0 && rnd.NextDouble() < h * (.8 + 1.8 * a.Nibble)) { dipV += 45 + 75 * rnd.NextDouble(); Ripples.Add(new Ripple { X = Float.X, Size = .7 }); }
                Float.X += (Home + 5 * Math.Sin(t * .37) + 2 * Math.Sin(t * .91) - Float.X) * (1 - Math.Exp(-h * 1.5));
                dipV += (12.0 * 12 * (0 - dip) - 2 * .2 * 12 * dipV) * h; dip += dipV * h;
                line += ((Float - tip).Length * 1.07 - line) * (1 - Math.Exp(-h * 1.6)); // some slack
                if (rnd.NextDouble() < h * .5) Ripples.Add(new Ripple { X = Float.X, Size = .55 });
            }
            Float.Y = Surface + wave * .8 + dip;
        }
        else if (casting && thrown)
        {
            floatV.Y += G * h; Float += floatV * h;
            line = Math.Max(60, (Float - tip).Length * 1.04);
            if (Float.Y >= Surface && floatV.Y > 0) { Float.Y = Surface; Wet = true; dipV = 210; dip = 0; Splash(Float.X, 8); }
        }
        else if (casting) line += (34 - line) * (1 - Math.Exp(-h * 9));
        else line += (30 - line) * (1 - Math.Exp(-h * 3.2)); // up with it

        // the line: every point falls and is held by its neighbours
        bool free = !Wet && !(casting && thrown);
        double part = line / (N - 1);
        for (int i = 1; i < N; i++)
        {
            Vector v = (at[i] - was[i]) * (free && i == N - 1 ? (a.Now == Angler.Doing.Landed && a.Since < .8 ? .995 : .9988) : .994);
            was[i] = at[i];
            double wind = 14 * Math.Sin(t * .9 + i * .35) + 9 * Math.Sin(t * 2.1 - i * .2);
            at[i] += v + new Vector(wind, G * (free ? .8 : .3)) * (h * h);
        }
        for (int pass = 0; pass < 14; pass++)
        {
            at[0] = tip; if (!free) at[N - 1] = Float - new Vector(0, a.Now == Angler.Doing.Bite ? 0 : 8);
            for (int i = 1; i < N; i++)
            {
                Vector x = at[i] - at[i - 1]; double len = Math.Max(.01, x.Length), off = (len - part) / len;
                double first = i == 1 ? 0 : free && i == N - 1 ? .93 : .5, second = i == N - 1 ? (free ? .07 : 0) : i == 1 ? 1 : .5; // the catch is heavy
                at[i - 1] += x * off * first; at[i] -= x * off * second;
            }
        }
        at[0] = tip; if (!free) at[N - 1] = Float - new Vector(0, a.Now == Angler.Doing.Bite ? 0 : 8);
        if (a.Now == Angler.Doing.Landed)
        {
            // hangs from its mouth and does not like it
            Vector x = at[N - 1] - at[N - 4];
            double strength = Math.Exp(-a.Since * .32), fits = Math.Max(0, Math.Sin(t * 1.9)) * strength;
            fishTurn = Math.Atan2(-x.X, x.Y) * 57.3 * .8 + 17 * fits * Math.Sin(t * 26) + 4 * Math.Sin(t * 2.2);
            if (a.Since < 3 && rnd.NextDouble() < h * 9 * Math.Exp(-a.Since)) Drops.Add(new Drop { At = at[N - 1] + new Vector(rnd.Next(-8, 9), 52), V = new Vector(rnd.Next(-15, 16), 10) });
        }

        for (int i = Drops.Count - 1; i >= 0; i--) { var o = Drops[i]; o.Age += h; o.V.Y += G * h; o.At += o.V * h; if (o.At.Y > Surface + 3 && o.V.Y > 0) { if (o.At.X > 195 && o.At.X < 302) Ripples.Add(new Ripple { X = o.At.X, Size = .35 }); Drops.RemoveAt(i); } }
        for (int i = Ripples.Count - 1; i >= 0; i--) { Ripples[i].Age += h; if (Ripples[i].Age > 1.5) Ripples.RemoveAt(i); }
        if (Ripples.Count > 14) Ripples.RemoveRange(0, Ripples.Count - 14);
    }
    static double Smooth(double k) { k = Math.Max(0, Math.Min(1, k)); return k * k * (3 - 2 * k); }

    void Splash(double x, int drops)
    {
        Ripples.Add(new Ripple { X = x, Size = drops > 3 ? 1.35 : .8 });
        for (int i = 0; i < drops; i++) Drops.Add(new Drop { At = new Point(x + rnd.Next(-5, 6), Surface - 2), V = new Vector(rnd.Next(-70, 71), -rnd.Next(90, 90 + 14 * Math.Min(12, drops + 2))) });
    }
}
