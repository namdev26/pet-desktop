using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

// A small rain cloud with a mind of its own: it rains on one cat, runs after it or pops up over it when it is far off, and gets white and tired when it is empty.
// A cat in a raincoat likes that, and wears what is left of the cloud as a hat. One at its pond stays where it is and fishes on. Nothing in here draws.
public enum Face { Asleep, Glad, Hunting, Tired, Calm }

public class Storm
{
    public class Drop { public double X, Y, V, Long, Strong; public bool Fat; }
    public class Bit { public double X, Y, VX, VY, R, Age, Life; }
    public class Ring { public double X, R, Age; }
    enum Act { Come, Chase, Blink, Bathe, Show, Leap, Dry, Hat, Leave }

    public const double Reach = 390; // nothing flies further than this to the sides, in the units of the cats, so nothing is cut off
    const double High = 337, Full = .83, Small = .52;

    public readonly List<Drop> Drops = new List<Drop>(); public readonly List<Bit> Bits = new List<Bit>(); public readonly List<Ring> Rings = new List<Ring>();
    public double Popped = 9; // seconds since it popped up somewhere else
    public double X, Y, VX, Ground, Size, Wet = 1, Pool, Rainbow, T; // Size: of the cloud, 1 is as big as it is drawn
    public double Anchor; // the middle of the picture: goes along with the cloud, but a puddle has to stay where it is
    public Face Face = Face.Asleep;
    public Func<Brain, Point> Head = c => new Point(0, -132); // the top of a head, seen from the feet
    public bool Hatted { get; private set; } // it got as far as that

    readonly Random rnd;
    Brain cat, star; // whom it rains on, and the one that likes it
    Act act; double since, over, lost, patience, big, bigV, due, vy; int rounds; bool raining, leapt, said, still;

    public Storm(Brain first, World w, Random rnd)
    {
        cat = first; this.rnd = rnd; Ground = first.Y; rounds = rnd.Next(4, 7); patience = Rand(.35, .8);
        var on = w.FloorBelow(first.X, first.Y);
        double side = first.X - on.X1 < 400 * S ? 1 : on.X2 - first.X < 400 * S ? -1 : rnd.Next(2) * 2 - 1;
        X = Anchor = first.X + side * 260 * S; Y = Ground - (High - 20) * S;
    }

    static double S { get { return Brain.Size; } }
    double Rand(double a, double b) { return a + rnd.NextDouble() * (b - a); }
    string One(params string[] of) { return of[rnd.Next(of.Length)]; }
    void To(Act a) { act = a; since = over = 0; said = false; }

    // Can be rained on: has nothing else to do, or sits at its pond.
    public static bool Fits(Brain c) { return c.Free && !c.Leaving && (Fishes(c) ? c.Mood == Mood.Sit || c.Mood == Mood.Happy : c.Wear == Prop.None && c.Hold == null && c.Mood != Mood.Box && c.Mood != Mood.Eat); }
    static bool Fishes(Brain c) { return c.Wear == Prop.Rod; }
    static void Say(Brain c, string words) { if (Fishes(c)) c.Tell(words, 3.5); else c.Notice(words); } // who fishes does not get up for it
    public Func<IList<Brain>, Brain> Choose; // who is next. Null: any of them
    static bool Dressed(Brain c) { return c.Clothes == Outfit.Rain; }

    public Func<Point, double> Top = p => double.MinValue; // the upper edge of the screen this point is on
    // And the cloud has room above it: they like to sit on the tabs of a browser, right under the edge.
    bool Suits(Brain c) { return Fits(c) && HasRoom(c, Top); }
    public static bool HasRoom(Brain c, Func<Point, double> top) { return c.Y - (High + 75) * S > top(new Point(c.X, c.Y)); }

    // False when it is all over.
    public bool Step(double dt, World w, IList<Brain> cats)
    {
        T += dt; since += dt; Popped += dt;
        if (act < Act.Show && !Suits(cat) && !(act == Act.Bathe && cat.Mood == Mood.Happy)) { cat = Next(cats, false); if (cat == null) Leave(); else if (act == Act.Bathe) To(Act.Chase); }
        if (act >= Act.Show && act < Act.Leave && star != null && (star.Out || star.Mood == Mood.Held || star.Note != null || star.Leaving)) Leave();
        double goX = X, pace = 330 * S, goY = double.NaN, along = 0; // along: as fast as the cat below
        switch (act)
        {
            case Act.Come:
                big = Full; goX = cat.X; pace = 190 * S;
                if (!said && since > 1.2 && Above(cat)) { said = true; since = 1.2; Drops.Add(new Drop { X = cat.X, Y = Y + 24 * Size * S, V = 200 * S, Fat = true, Strong = 1 }); }
                if (said && since > 1.75) { if (!Dressed(cat)) Say(cat, "Ủa?"); To(Act.Chase); }
                else if (since > 2.5 && !said) To(Act.Chase); // that one does not wait for it
                break;
            case Act.Chase:
                goX = cat.X; pace = 560 * S; Face = lost < 0 ? Face.Calm : since < .8 && Popped > 1 ? Face.Glad : Face.Hunting;
                if (T > 35) rounds = 0;
                if (rounds <= 0)
                {
                    star = cats.FirstOrDefault(c => Dressed(c) && Suits(c) && !c.Dog && !Fishes(c));
                    if (star == null || T > 60) { star = null; To(Act.Dry); break; }
                    cat = star; Face = Face.Tired;
                }
                // near it runs after the cat, far away or on another level it pops up there, and also when it does not catch up
                double away = Math.Abs(X - cat.X); bool level = Math.Abs(Ground - cat.Y) < 12, far = away > 700 * S || !level;
                lost = lost < 0 || !level || away > 90 * S ? lost + dt : 0;
                if (lost < 0) goX = X; else if (level && away <= 90 * S) along = cat.VX; // looks after it for a moment, or stays right above it while it runs
                raining = !far;
                if (lost > (far ? .15 : 2.2) && Popped > .8) { To(Act.Blink); break; }
                if (!Above(cat)) { over = 0; break; }
                over += dt;
                if (over < patience) break;
                over = 0; patience = Rand(.35, .8);
                if (Fishes(cat)) { cat.Tell(Dressed(cat) ? "Mặc sẵn áo mưa, câu tiếp!" : One("Mưa rồi, cá càng cắn!", "Ướt cũng ngồi, sắp dính rồi", "Mây ơi, né cái phao ra", "Câu dưới mưa mới chill", "Cảm ơn nha, hồ đang cạn"), 3.8); To(Act.Bathe); }
                else if (Dressed(cat) && !cat.Dog) { star = cat; star.Stay(Mood.Happy, 4.2, One("Mặc sẵn từ sáng nha!", "Ướt hông mấy bạn?", "La la la~", "Áo này đầu tư đúng lúc ghê")); To(Act.Show); }
                else if (cat.Dog) { cat.Stay(Mood.Happy, 3.4, One("Mát quá trời!", "Tắm mưa nè!", "Nữa đi mây ơi!")); To(Act.Bathe); }
                else
                {
                    if (!cat.Dodge(w, One("Mưa! Mưa!!", "Ướt lông tui rồi!", "Ê ê ê!", "Nó đuổi theo kìa!!", "Sao trúng tui hoài vậy?", "Mới tắm hôm qua mà!"))) break;
                    rounds--; lost = -Rand(.25, .55);
                    var lucky = Next(cats.Where(c => c != cat && Math.Abs(c.X - X) < 1500 * S).ToList(), true);
                    if (lucky != null && rnd.NextDouble() < .6) { Say(lucky, One("Hên ghê, né tui ra", "Haha ướt nhẹp", "Ai biểu ra đường hông coi thời tiết")); cat = lucky; } // laughed too soon
                    else if (lucky != null && rnd.NextDouble() < .4) cat = lucky;
                }
                break;
            case Act.Blink: // gone, and there it is again
                raining = false; Size = big = Full * Math.Max(0, 1 - since / .13); bigV = 0;
                if (since > .13 && !said) { said = true; Drops.Clear(); Bits.Clear(); Rings.Clear(); } // the picture has to be empty before it moves
                if (since < .23 || !cat.Grounded) break;
                X = Anchor = w.Keep(cat.X + cat.VX * .12, cat.X, cat.Y, 70 * S); Ground = cat.Y; Y = Ground - High * S; VX = cat.VX;
                Size = .3; bigV = 9; big = Full; Popped = lost = 0; To(Act.Chase);
                break;
            case Act.Bathe:
                goX = cat.X; Face = Face.Glad;
                if (since < 3.4) break;
                if (!said) { said = true; raining = false; if (Fits(cat) && !Fishes(cat)) { cat.Stay(Mood.Sit, 1.2, null); cat.Shaking = .9; } } // it waits, and gets the water back
                if (since > 4.5) { rounds--; cat = Next(cats.Where(c => c != cat).ToList(), true) ?? cat; To(Act.Chase); }
                break;
            case Act.Show:
                goX = star.X; still = true; Face = Face.Glad; Pool = Math.Min(1, Pool + dt / 3);
                if (since > 3.6) { leapt = star.Bounce("Tõmmm!", Mood.Happy, 3); To(leapt ? Act.Leap : Act.Dry); }
                break;
            case Act.Leap:
                goX = star.X;
                if (star.Mood == Mood.Jump || star.Mood == Mood.Fall) break;
                if (!said) { said = true; Splash(cats); }
                if (since > 2) To(Act.Dry);
                break;
            case Act.Dry:
                raining = false; Face = Face.Calm; big = Small; Wet = Math.Max(0, Wet - dt / 1.6);
                if (star == null) { if (since > 2.6) Leave(); break; }
                goX = star.X;
                if (!said && since > 1) { said = true; star.Stay(Mood.Sit, 20, One("Ủa... hết nước rồi hả?", "Ủa, tạnh rồi hả?")); star.WordsLeft = 2.4; }
                if (since > 3.4) To(Act.Hat);
                break;
            case Act.Hat:
                var top = Head(star); goX = star.X + top.X * S; goY = star.Y + (top.Y - 8) * S; pace = 900 * S;
                if (!Hatted) { if (Math.Abs(goY - Y) < 5 * S && Math.Abs(goX - X) < 8 * S) { Hatted = true; Face = Face.Asleep; since = 0; star.Stay(Mood.Happy, 7, null); /* no words: a bubble would hide the hat */ } else if (since > 6) Leave(); }
                else { Rainbow = Math.Min(1, Rainbow + dt / 1.3); if (since > 6.5) Leave(); }
                break;
            case Act.Leave:
                raining = false; big = 0; goY = Y - 60 * S; Pool = Math.Max(0, Pool - dt / 1.6); Rainbow = Math.Max(0, Rainbow - dt / 1.2);
                if (since > 1.8 && Size < .03 && Drops.Count == 0 && Bits.Count == 0) return false;
                break;
        }
        Move(dt, w, goX, goY, pace, along);
        Rain(dt, cats);
        return true;
    }

    // It is wanted no more: a cat was picked up, a meeting begins.
    void Leave() { if (act == Act.Leave) return; if (Face == Face.Hunting) Face = Face.Calm; To(Act.Leave); }
    // The one that stands still for it may go.
    public void Free() { if (star != null) star.Dismiss(); }

    bool Above(Brain c) { return Math.Abs(X - c.X) < 45 * S && Math.Abs(Ground - c.Y) < 12; }
    Brain Next(IList<Brain> cats, bool near)
    {
        var fit = cats.Where(c => Suits(c) && !(near && Math.Abs(c.Y - Ground) > 400)).ToList();
        return fit.Count == 0 ? null : Choose != null ? Choose(fit) : fit[rnd.Next(fit.Count)];
    }

    void Move(double dt, World w, double goX, double goY, double pace, double along)
    {
        if (act < Act.Show) { goX = w.Keep(goX, X, Ground, 70 * S); if (cat != null && act == Act.Come) Ground += (cat.Y - Ground) * Math.Min(1, dt * 4); }
        VX += (along + Math.Max(-pace, Math.Min(pace, (goX - X) * (act == Act.Hat ? 12 : along != 0 ? 6 : 3))) - VX) * Math.Min(1, dt * (act == Act.Hat || along != 0 ? 14 : 5));
        X += VX * dt;
        if (!still) Anchor = X;
        if (double.IsNaN(goY)) { Y += (Ground - High * S - Y) * Math.Min(1, dt * 4); vy = 0; }
        else { vy += (Math.Max(-170 * S, Math.Min(170 * S, (goY - Y) * (Hatted ? 14 : 4))) - vy) * Math.Min(1, dt * 14); Y += vy * dt; }
        bigV += (90 * (big - Size) - 11 * bigV) * dt; Size = Math.Max(0, Size + bigV * dt);
        if (raining) Wet = Math.Max(.7, Wet - dt / 150);
    }

    void Rain(double dt, IList<Brain> cats)
    {
        double s = S;
        if (raining && Size > .5) for (due += dt * 46; due > 1; due--) { double near = rnd.NextDouble(); Drops.Add(new Drop { X = X + Rand(-70, 66) * Size * s, Y = Y + 27 * Size * s, V = (630 + 300 * near) * s, Long = 12 + 8 * near, Strong = .5 + .4 * near }); }
        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            var d = Drops[i]; double before = d.Y; if (d.Fat) d.V += 1650 * s * dt; d.Y += d.V * dt;
            double land = Ground + 2 * s; bool head = false;
            foreach (var c in cats)
            {
                if (c.Out || Math.Abs(c.X - d.X) > 80 * s) continue;
                var top = Head(c); double y = c.Y + (top.Y + 8) * s;
                if (Math.Abs(d.X - c.X - top.X * s) < 37 * s && before < y && y < land) { land = y; head = true; }
            }
            if (d.Y < land) continue;
            Drops.RemoveAt(i);
            if (!head && Pool > .3 && Math.Abs(d.X - Anchor) < 55 * Pool * s) { Rings.Add(new Ring { X = d.X, R = 17 }); continue; }
            for (int k = 0; k < (d.Fat ? 6 : 2); k++) Bits.Add(new Bit { X = d.X, Y = land - 2 * s, VX = Rand(23, d.Fat ? 130 : 80) * (k % 2 == 0 ? -s : s), VY = -Rand(73, d.Fat ? 250 : 165) * s, R = d.Fat ? Rand(2.7, 4.3) : Rand(1.5, 2.5), Life = d.Fat ? .7 : .3 });
        }
        foreach (var c in cats) // shakes itself dry
            if (c.Shaking > 0 && Math.Abs(c.X - Anchor) < 200 * s) for (int k = 0; k < 2; k++) { double a = Rand(-Math.PI, 0), v = Rand(215, 430) * s; Bits.Add(new Bit { X = c.X + 33 * s * Math.Cos(a), Y = c.Y + (33 * Math.Sin(a) - 63) * s, VX = v * Math.Cos(a), VY = v * Math.Sin(a) * .8 - 80 * s, R = Rand(2, 4), Life = 1 }); }
        foreach (var b in Bits) { b.Age += dt; b.VY += 1430 * s * dt; b.X += b.VX * dt; b.Y += b.VY * dt; }
        Bits.RemoveAll(b => b.Age > b.Life || b.Y > Ground + 3 * s || Math.Abs(b.X - Anchor) > Reach * s);
        foreach (var r in Rings) r.Age += dt; Rings.RemoveAll(r => r.Age > .7);
        Drops.RemoveAll(d => Math.Abs(d.X - Anchor) > Reach * s || d.Y > Ground + 200 * s);
    }

    // Both feet into the puddle, and the neighbours get it.
    void Splash(IList<Brain> cats)
    {
        double s = S;
        for (int i = 0; i < 70; i++)
        {
            bool wide = i % 2 == 0; double side = i % 4 < 2 ? 1 : -1, a = wide ? Rand(.45, 1.15) : Rand(.2, 1.5), v = (wide ? Rand(370, 720) : Rand(200, 500)) * s;
            Bits.Add(new Bit { X = Anchor + side * Rand(0, 48) * s, Y = Ground - 3 * s, VX = side * v * Math.Cos(a), VY = -v * Math.Sin(a), R = Rand(2.6, 6), Life = 1.5 });
        }
        Rings.Add(new Ring { X = Anchor, R = 60 }); Rings.Add(new Ring { X = Anchor, R = 35 });
        foreach (var c in cats.Where(c => c != star && Fits(c) && Math.Abs(c.Y - Ground) < 5 && Math.Abs(c.X - Anchor) < 330 * s).ToList())
        {
            if (Fishes(c)) c.Tell(One("ÁÁÁ!", "Ê, cá chạy hết!", "Ai chơi vậy!!"), 2.6);
            else if (Dressed(c)) c.Stay(Mood.Happy, 2.5, null);
            else if (c.Dog) { c.Stay(Mood.Sit, 1.4, "Thêm phát nữa!"); c.Shaking = .9; }
            else c.Stay(Mood.Groom, 2.6, One("ÁÁÁ!", "Xí.", "Ai chơi vậy!!"));
        }
    }
}
