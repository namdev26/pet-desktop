using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

public struct Ledge
{
    public double X1, X2, Y;
    public Ledge(double x1, double x2, double y) { X1 = x1; X2 = x2; Y = y; }
    public bool Spans(double x) { return x >= X1 && x <= X2; }
}

// What the cats can stand on. Old is the previous scan: one missed scan must not drop a cat.
public class World
{
    public Ledge[] Floors = new Ledge[0], Ledges = new Ledge[0], Old = new Ledge[0];

    // The floor of the screen this point is on, or of the nearest one.
    public Ledge FloorBelow(double x, double y)
    {
        return Floors.OrderBy(f => f.Spans(x) ? 0 : Math.Min(Math.Abs(x - f.X1), Math.Abs(x - f.X2)))
                     .ThenBy(f => f.Y >= y - 2 ? f.Y - y : 1e6).First();
    }

    // Moving from one x to another at height y. The outer edges of the screens are walls, and so is a neighbour screen
    // whose floor is higher than y. Between two screens side by side the way is open.
    public double Keep(double x, double from, double y, double margin)
    {
        var own = FloorBelow(from, y);
        if (!Floors.Any(f => f.Spans(x + margin) && f.Y >= y - 2)) x = Math.Min(x, own.X2 - margin);
        if (!Floors.Any(f => f.Spans(x - margin) && f.Y >= y - 2)) x = Math.Max(x, own.X1 + margin);
        return x;
    }

    // Places to stand for a while where there is no edge: the top of a chat box, the middle of the screen.
    static readonly Dictionary<string, Ledge> perches = new Dictionary<string, Ledge>();
    static readonly Dictionary<string, double> until = new Dictionary<string, double>();
    public static IEnumerable<Ledge> Perches { get { return perches.Values; } }
    public static void SetPerch(string name, Ledge l, double end) { perches[name] = l; until[name] = end; }
    public static void DropPerch(string name) { perches.Remove(name); until.Remove(name); }
    public static void Expire(double now) { if (until.Count > 0) foreach (var name in until.Where(u => now > u.Value).Select(u => u.Key).ToList()) DropPerch(name); }

    // Where a cat stands to be noticed by someone looking at eye in this window: on the nearest edge, a little to the side.
    public Point Beside(Point eye, Rect window)
    {
        const double aside = 130;
        double best = 350;
        Point? spot = null;
        foreach (var l in Ledges)
        {
            double low = Math.Max(l.X1, window.Left) + Brain.Margin, high = Math.Min(l.X2, window.Right) - Brain.Margin;
            if (l.Y < window.Top || l.Y > window.Bottom + 2 || high - low < 40) continue;
            double x = Math.Max(low, eye.X + aside <= high ? eye.X + aside : Math.Min(high, eye.X - aside));
            double far = Math.Abs(l.Y - (eye.Y - 15)) + Math.Max(0, Math.Abs(x - eye.X) - aside) / 2;
            if (far < best) { best = far; spot = new Point(x, l.Y); }
        }
        if (spot != null) return spot.Value;
        // no edge around: whatever is below the eye
        var floor = FloorBelow(eye.X, eye.Y);
        double beside = eye.X + aside < floor.X2 - Brain.Margin ? eye.X + aside : eye.X - aside;
        return new Point(beside, Landing(beside, eye.Y));
    }

    // The height something falling from (x, y) lands on.
    public double Landing(double x, double y)
    {
        double land = FloorBelow(x, y).Y;
        foreach (var l in Ledges.Concat(Old).Concat(Perches))
            if (l.Spans(x) && l.Y >= y && l.Y < land) land = l.Y;
        return land;
    }
}

public enum Kind { Ball, Fish, Box }

// Something the user puts out for the cats. X, Y is where it touches the ground.
public class Thing
{
    public readonly Kind Kind;
    public double X, Y, VX, VY, Angle, Age, Eaten, Fade;
    public bool Held;
    public Brain User; // the cat that is eating it or sits in it
    public Thing(Kind kind) { Kind = kind; }

    public bool Free { get { return !Held && User == null && Eaten < 1; } }
    public bool Gone { get { return Fade > 5; } }
    double HalfWidth { get { return (Kind == Kind.Ball ? Toys.BallRadius : Kind == Kind.Fish ? 24 : 52) * Brain.Size; } }

    public void Update(double dt, World w)
    {
        Age += dt;
        if (Eaten >= 1) Fade += dt;
        if (Held) return;
        double before = Y, r = HalfWidth, x = X + VX * dt;
        X = w.Keep(x, X, Y, r);
        if (X != x) VX *= -.7;
        Y += VY * dt + Brain.G * dt * dt / 2;
        VY += Brain.G * dt;
        double land = w.Landing(X, before);
        if (Y >= land)
        {
            Y = land;
            VY = VY > 140 ? -VY * (Kind == Kind.Ball ? .52 : Kind == Kind.Fish ? .3 : .15) : 0;
            VX *= Math.Exp(-(Kind == Kind.Ball ? .8 : 7) * dt); // wool rolls, the rest slides to a stop
            if (Math.Abs(VX) < 4) VX = 0;
        }
        if (Kind == Kind.Ball) Angle += VX * dt / r * 57.3;
    }
}

// Decides what one cat does. X, Y is the point between its feet.
public class Brain
{
    public const double Margin = 24;
    public static double Size = .55; // 1 is a sitting cat about 130 px tall
    public const double G = 1800;
    const double MaxUp = 700, MaxSide = 750;

    public double X, Y, VX, VY, Step, Age, Since;
    public bool Left, Pouncing;
    public Mood Mood = Mood.Fall;
    public static readonly List<Thing> Things = new List<Thing>(); // what is out to play with
    public static readonly List<Brain> Cats = new List<Brain>();
    public string Words = ""; // what the cat says, for WordsLeft seconds
    public double WordsLeft;
    public Action<Point> Knock = delegate { }; // the cat clawed something loose here
    enum Aim { Nothing, Ball, Mess, Friend, Chase }
    Aim aim;
    Thing goal; // running to this,
    Brain friend; // or to this cat
    Brain tagged;
    Thing busy; // eating this, or in it (or on the way into it)
    double wait, targetX, targetY, passUntil; // a hop ignores ledges above passUntil, or it could not get down from one
    int laps;
    readonly Random rnd;

    public Brain(double x, double y, Random rnd) { X = x; Y = y; this.rnd = rnd; Age = rnd.NextDouble() * 10; }

    double Rand(double a, double b) { return a + rnd.NextDouble() * (b - a); }

    public void Set(Mood m, double seconds)
    {
        Mood = m; Since = 0; wait = seconds; Pouncing = false; aim = Aim.Nothing; goal = null; friend = null; passUntil = double.MinValue; missed = scared = false;
        if (m != Mood.Walk && m != Mood.Run && m != Mood.Jump && m != Mood.Slip && m != Mood.Tumble) VX = 0;
        if (staying) WordsLeft = 0;
        if (m == Mood.Held) exit = null;
        staying = leaving = false;
        if (m != Mood.Jump) { message = null; then = null; }
        if (m != Mood.Crouch && m != Mood.Jump && m != Mood.Eat && m != Mood.Box) LetGo();
    }

    void LetGo() { if (busy != null) { busy.User = null; busy = null; } }

    public bool Dog;
    // the lines are written for cats
    string Mine(string words) { return !Dog ? words : words.Replace("Rừ rừ", "Hì hì").Replace("Meo", "Gâu").Replace("meo", "gâu").Replace("Mèo", "Chó").Replace("mèo", "chó"); }
    public Outfit Clothes;
    // In a costume mostly a line of that costume, otherwise the usual one.
    public string InRole(When w, string usual, double share = .7)
    {
        var mine = Voices.Of(Clothes, w);
        return mine.Length > 0 && rnd.NextDouble() < share ? Mimic.Pick(rnd, mine) : usual;
    }
    public void Say(string words, double chance) { if (rnd.NextDouble() < chance) { Words = Mine(words); WordsLeft = ReadingTime(words); } }

    // Long enough to notice it, look over and read it without hurry.
    public static double ReadingTime(string words) { return 4 + words.Length * .09; }

    string message; // to say on arrival
    Mood? then; // what to do there, and for how long
    double thenFor;
    bool? thenLeft; // which way to look there, null: at the user
    bool staying, leaving; // told to stay here, on the way out
    public Prop Wear;
    public bool Out; // went home, not on the screen
    public bool Fishing; // sits at the pond, which is a window of its own
    public Mood? Hold; // what it does whenever it has nothing else to do
    public void Stir() { if (Free && Grounded) Set(Mood.Sit, .1); }
    public Note Note; // holds this up until the user has clicked it
    public bool Free { get { return !Out && !staying && Note == null && Mood != Mood.Held; } }
    bool Grounded { get { return Mood != Mood.Held && Mood != Mood.Fall && Mood != Mood.Jump && Mood != Mood.Tumble; } }

    public void Tell(string words, double seconds) { Words = Mine(words); WordsLeft = seconds; }

    // Does this for a while and lets nothing distract it.
    public void Stay(Mood m, double seconds, string words)
    {
        if (Out || !Grounded) return;
        Set(m, seconds);
        staying = true;
        if (words != null) Tell(words, Math.Min(seconds, ReadingTime(words) + 1));
    }

    // Flies there and stays.
    public void Send(Point spot, Mood m, double seconds, string words, bool? left = null)
    {
        if (Out || Mood == Mood.Held) return;
        MockAt(spot, words ?? "");
        if (message == null) { Stay(m, seconds, words); if (left != null) Left = left.Value; return; } // was there already
        then = m; thenFor = seconds; thenLeft = left;
    }

    // No longer has to stay.
    public void Dismiss() { if (staying) Set(Mood.Sit, .5); Wear = Prop.None; }

    // Races up and down.
    public void Race(int times, string words)
    {
        if (Out || !Grounded) return;
        Set(Mood.Run, 0);
        laps = times; targetX = X;
        Tell(words, ReadingTime(words));
    }

    // Runs to x, over as many screens as it takes, and is gone until it comes back.
    // Whatever happens on the way, a step down, a hop up or a fall, it gets up and runs on.
    double? exit;
    double? tripAt; // trips over its own feet here
    double haste = 1;
    public void Leave(double x, string words, double haste = 1, double? tripAt = null)
    {
        if (Out || !Grounded) return;
        exit = x; this.haste = haste; this.tripAt = tripAt;
        RunOn();
        Tell(words, ReadingTime(words) + 1);
    }
    void RunOn() { Set(Mood.Run, 0); laps = 0; targetX = exit.Value; leaving = true; }
    public bool Leaving { get { return exit != null; } }
    public void StopLeaving() { exit = null; if (leaving) Set(Mood.Sit, 1); }
    public void Return(double x, double y) { Out = false; exit = null; Wear = Prop.None; X = x; Y = y; Drop(); }

    // Comes flying to where the user looks and says it there.
    public void MockAt(Point spot, string words)
    {
        if (Mood == Mood.Held || Math.Abs(spot.X - X) < 60 && Math.Abs(spot.Y - Y) < 30) { Mock(words); return; }
        LetGo();
        WordsLeft = 0;
        targetX = spot.X; targetY = spot.Y; Left = targetX < X;
        Pouncing = false;
        Leap(true);
        message = words;
    }

    // Makes fun of the user, sometimes rolling on the floor over it.
    public void Mock(string words)
    {
        if (Mood == Mood.Sleep || Friendly && rnd.NextDouble() < .5) Set(rnd.NextDouble() < .4 ? Mood.Roll : Mood.Happy, 3);
        Say(words, 1);
        WordsLeft += 1.5; // the user has to look up first
    }

    // Moving so fast that it needs every screen refresh. The rest looks the same at half of that.
    public bool Fast { get { return Mood == Mood.Run || Mood == Mood.Jump || Mood == Mood.Fall || Mood == Mood.Held || Mood == Mood.Tumble || Mood == Mood.Slip; } }

    // Something interesting appeared: a cat that is just lazing about looks up.
    public void Notice(string words)
    {
        if (!Free) return;
        if (Mood != Mood.Sit && Mood != Mood.Sleep && Mood != Mood.Groom && Mood != Mood.Roll && Mood != Mood.Stretch) return;
        Set(Mood.Sit, Rand(.1, .8));
        Say(words, .8);
    }
    public void Drop() { VX = VY = 0; Set(Mood.Fall, 0); }

    static Ledge? Under(World w, double x, double y)
    {
        foreach (var l in w.Floors.Concat(w.Ledges).Concat(w.Old).Concat(World.Perches))
            if (l.Spans(x) && Math.Abs(l.Y - y) <= 5) return l;
        return null;
    }

    public void Update(double dt, World w, Point cursor)
    {
        if (Out) return;
        Age += dt; Since += dt; WordsLeft -= dt;
        if (Mood == Mood.Held) return;
        if (Mood == Mood.Fall || Mood == Mood.Jump || Mood == Mood.Tumble) { Fly(dt, w); return; }

        var on = Under(w, X, Y);
        if (on == null) { if (Mood == Mood.Slip) Tumble(); else Drop(); return; }
        Y = on.Value.Y;

        if (Mood == Mood.Slip)
        {
            X += VX * dt; VX *= Math.Exp(-1.2 * dt); Step += 48 * dt;
            bool floor = w.Floors.Any(f => f.Y == Y);
            if (floor) X = w.Keep(X, X, Y, Margin); // the edge of the last screen is a wall
            if (Since < wait) return;
            if (floor) { Set(Mood.Dizzy, exit != null ? 1.5 : 2.2); if (exit != null) Tell(One("Ui da... Chờ tui với!!!", "Khoan! Chờ tui với!", "Té rồi!!! Đợi tui!"), 6); }
            else Tumble();
        }
        else if (Mood == Mood.Walk || Mood == Mood.Run)
        {
            if (goal != null || friend != null)
            {
                double gy = goal != null ? goal.Y : friend.Y;
                if (Since > 6 || Math.Abs(gy - Y) > 90 * Size || (goal != null ? !goal.Free : !friend.Friendly)) { Set(Mood.Sit, .2); return; }
                double low = on.Value.X1 + Margin, high = on.Value.X2 - Margin;
                if (friend != null)
                {
                    // sit down next to it, on the other side when there is no room on this one
                    double side = X < friend.X ? -1 : 1, gap = 112 * Size;
                    if (friend.X + side * gap < low || friend.X + side * gap > high) side = -side;
                    targetX = friend.X + side * gap;
                    if (targetX < low || targetX > high) { Set(Mood.Sit, .3); return; }
                    if (Math.Abs(targetX - X) < 5) { Meet(friend); return; }
                }
                else
                {
                    if (Math.Abs(goal.X - X) < Reach(goal) && Math.Abs(goal.Y - Y) < 40 * Size) { Arrive(goal); return; }
                    targetX = Math.Max(low, Math.Min(high, goal.X));
                }
            }
            if (prey != null && Mood == Mood.Run && !leaving && goal == null && friend == null && laps <= 0 && Hunt(on.Value, w)) return;
            if (leaving)
            {
                double way = Math.Sign(targetX - X);
                if (tripAt != null && (X - tripAt.Value) * way > 0)
                {
                    tripAt = null;
                    double speed = VX;
                    Set(Mood.Slip, .45); VX = speed * .6;
                    return;
                }
                // the floor of the next screen is higher: hop up
                foreach (var f in w.Floors)
                    if (f.Y < Y - 5 && f.Spans(X + way * 60) && !f.Spans(X)) { targetX = X + way * 130; targetY = f.Y; Left = way < 0; Leap(true); return; }
            }
            // speeds up, and brakes in time to stop at the target. Small cats take small steps, so the feet do not slide.
            bool run = Mood == Mood.Run;
            double far = targetX - X, push = (run ? 1100 : 220) * Size;
            double top = leaving ? Math.Max(620, 330 / Size) * haste : goal != null ? 520 : !run ? 78 : scared ? 470 : prey != null ? 430 : 380;
            double want = Since < .16 && Math.Abs(VX) < 1 ? 0 : /* gets on its feet first */ Math.Sign(far) * Math.Min(top * Size, Math.Sqrt(2 * push * Math.Abs(far)));
            VX += Math.Max(-push * 2 * dt, Math.Min(push * 2 * dt, want - VX));
            X += VX * dt;
            // the paws take exactly the ground the cat covers: smaller steps when slow, not a glide
            Step += Math.Abs(VX) * dt * (run ? .084 : .235) / Size / Math.Max(.2, Rig.StepSize(run, VX / Size));
            if (Math.Abs(VX) > 2) Left = VX < 0;
            if (Math.Abs(targetX - X) > 2) return;
            if (leaving) { Set(Mood.Sit, 1); exit = null; Out = true; WordsLeft = 0; return; }
            if (laps-- > 0) targetX = Spot(on.Value);
            else Set(Mood.Sit, prey != null ? .05 : Rand(.5, 3));
        }
        else if (Since >= wait)
        {
            if (Mood == Mood.Crouch && aim != Aim.Chase) Leap();
            else if (Mood == Mood.Swat && aim != Aim.Nothing) Hit(w);
            else if (Mood == Mood.Eat) { busy.Eaten = 1; Set(Mood.Happy, 1.8); Say(InRole(When.Eats, One("Ngon ghê~", "HDPE thì ngon luôn", "Peak!", "Nữa đi!")), .7); }
            else if (Mood == Mood.Box) HopOut(on.Value);
            else if (Mood == Mood.Spin && Dog && rnd.NextDouble() < .5) { Set(Mood.Dizzy, 1.6); Bark(.7, "Chóng mặt quá~", "Cái đuôi né hay ghê"); }
            else Decide(on.Value, w, cursor);
        }
        else if (Mood == Mood.Spin) Step += 20 * dt;
        else if (Mood == Mood.Eat)
        {
            if (busy.Held) { Set(Mood.Sit, 1); Say("Ơ, cá của tui!", 1); }
            else busy.Eaten = Math.Min(.99, Math.Max(busy.Eaten, Since / wait));
        }
        else if (Mood == Mood.Box) X = busy.X;
    }

    bool Friendly { get { return !staying && !Out && Note == null && (Mood == Mood.Sit || Mood == Mood.Sleep || Mood == Mood.Groom || Mood == Mood.Swat || Mood == Mood.Stretch || Mood == Mood.Roll || Mood == Mood.Dizzy || Mood == Mood.Happy); } }

    void Arrive(Thing t)
    {
        bool left = t.X < X;
        if (t.Kind == Kind.Ball) { Set(Mood.Swat, .3); aim = Aim.Ball; }
        else if (t.Kind == Kind.Fish) { Set(Mood.Eat, 2.8); busy = t; t.User = this; Say("Nhoàm nhoàm", .5); }
        else { targetX = t.X; targetY = t.Y; Ready(false); busy = t; t.User = this; }
        Left = left;
    }

    void HopOut(Ledge on)
    {
        LetGo();
        targetX = Math.Max(on.X1 + Margin, Math.Min(on.X2 - Margin, X + (rnd.Next(2) * 2 - 1) * Rand(120, 220) * Size));
        targetY = Y; Left = targetX < X;
        Leap();
    }

    void Meet(Brain other)
    {
        bool left = other.X < X;
        if (other.Mood == Mood.Sleep) Set(Mood.Sleep, Rand(8, 16)); // nap together
        else if (rnd.NextDouble() < .55)
        {
            Set(Mood.Nuzzle, 3); other.Set(Mood.Nuzzle, 3);
            other.Left = !left;
            Say("Thương thương~", .5);
        }
        else { Set(Mood.Swat, .35); aim = Aim.Friend; tagged = other; }
        Left = left;
    }

    void Flee(World w, double side)
    {
        var on = Under(w, X, Y);
        if (on == null || !Friendly) return;
        RunOff(on.Value, side);
        Say(One("Đố bắt được!", "Chan đê!"), .5);
    }
    void RunOff(Ledge on, double side)
    {
        Set(Mood.Run, 0);
        laps = 1;
        targetX = side > 0 ? on.X2 - Margin : on.X1 + Margin;
        targetX = X + Math.Max(-500, Math.Min(500, targetX - X));
    }

    static double Reach(Thing t) { return t.Kind == Kind.Fish ? 42 * Size : Math.Max(30, (t.Kind == Kind.Ball ? 58 : 105) * Size); }

    void Hit(World w)
    {
        double side = Left ? -1 : 1;
        var ball = Things.FirstOrDefault(t => t.Kind == Kind.Ball);
        if (aim == Aim.Mess) { Knock(new Point(X + side * 34 * Size, Y)); Say(One("Hihi", "Ủa rồi ai mượn?", "Tại nó tự rớt á", "Chưa có đủ wow"), .4); }
        else if (aim == Aim.Friend) tagged.Flee(w, side);
        else if (ball != null && !ball.Held && Math.Abs(ball.X - X) < Reach(ball) * 1.5 && Math.Abs(ball.Y - Y) < 60 * Size)
        {
            ball.VX = side * Rand(220, 620); ball.VY = -Rand(150, 620);
        }
        Set(Mood.Sit, Rand(.1, .45));
    }

    // Loses its footing: through the ledge and head over heels down.
    void Tumble() { double keep = VX * .5; Set(Mood.Tumble, 0); Y += 7; VX = keep; VY = 60; }

    void Fly(double dt, World w)
    {
        if (missed && VY > 0) { double vx = VX * .5; Set(Mood.Tumble, 0); VX = vx; if (prey != null) prey.Taunt(this); }
        double before = Y;
        X = w.Keep(X + VX * dt, X, Y, Margin);
        Y += VY * dt + G * dt * dt / 2;
        VY += G * dt;
        var floor = w.FloorBelow(X, before);
        double land = w.Landing(X, Math.Max(before, Math.Min(passUntil, floor.Y)));
        if (Y < land) return;
        Y = land; VY = 0;
        if (exit != null && Mood != Mood.Tumble) { RunOn(); return; }
        if (message != null)
        {
            string words = message;
            var order = then;
            Left = !Left; // turns to the user it ran past
            if (order != null)
            {
                if (thenLeft != null) Left = thenLeft.Value;
                if (Math.Abs(targetX - X) < 40) X = targetX; // exactly in its place
                Set(Mood.Sit, 0); Stay(order.Value, thenFor, words == "" ? null : words);
                return;
            }
            Set(Mood.Sit, 1);
            Mock(words);
            return;
        }
        if (Mood == Mood.Tumble) { Set(Mood.Dizzy, Rand(1.8, 2.8)); Say(InRole(When.Fell, One(Ouch)), .7); }
        else if (busy != null && !busy.Held && Math.Abs(busy.X - X) < 40 * Size && Math.Abs(busy.Y - Y) < 6)
        {
            X = busy.X;
            Set(Mood.Box, Rand(9, 20));
            Say("Của tui!", .7);
        }
        else if (Mood == Mood.Jump && busy == null && rnd.NextDouble() < .1)
        {
            double slide = (Left ? -1 : 1) * Rand(110, 190) * Math.Max(.6, Size);
            Set(Mood.Slip, Rand(.4, .65)); VX = slide;
        }
        else Set(Mood.Sit, prey != null ? .12 : Rand(.2, 1.2));
    }

    double Spot(Ledge l) { return Rand(l.X1 + Margin, l.X2 - Margin); }

    void Decide(Ledge on, World w, Point cursor)
    {
        if (Note != null) { Set(Mood.Sit, 3); return; } // on duty
        if (exit != null) { RunOn(); return; }
        if (Hold != null) { Set(Hold.Value, 15); return; }
        if (Dog && (prey != null ? Chase(on, w) : Age > nextChase && rnd.NextDouble() < .8 && Invite())) return;
        if (rnd.NextDouble() < (Clothes == Outfit.None ? .06 : .08)) 
        {
            var season = Mimic.Season(DateTime.Now);
            bool night = DateTime.Now.Hour >= 23 || DateTime.Now.Hour < 5;
            Say(InRole(When.Idle, night ? Idle[0] : season.Length > 0 && rnd.NextDouble() < .3 ? One(season) : Idle[rnd.Next(1, Idle.Length)]), 1);
        }
        var fish = Things.Where(t => t.Kind == Kind.Fish && t.Free).OrderBy(t => Math.Abs(t.X - X) + Math.Abs(t.Y - Y)).FirstOrDefault();
        if (fish != null && rnd.NextDouble() < .95 && GoFor(fish, on, w)) return;
        var box = Things.FirstOrDefault(t => t.Kind == Kind.Box && t.Free);
        if (box != null && rnd.NextDouble() < .25 && GoFor(box, on, w)) return;
        var ball = Things.FirstOrDefault(t => t.Kind == Kind.Ball && t.Free);
        if (ball != null && rnd.NextDouble() < .85 && GoFor(ball, on, w)) return;
        if (Cats.Count > 1 && rnd.NextDouble() < .3)
        {
            var near = Cats.Where(c => c != this && c.Friendly && Math.Abs(c.Y - Y) < 5 && on.Spans(c.X) && Math.Abs(c.X - X) < 1000).ToList();
            if (near.Count > 0) { var other = near[rnd.Next(near.Count)]; laps = 0; targetX = other.X; Set(Mood.Run, 0); friend = other; return; }
        }
        double dx = cursor.X - X, up = Y - cursor.Y;
        if (Math.Abs(dx) < 90 * Size + 15 && up > -10 && up < 130 * Size && rnd.NextDouble() < .6)
        {
            Set(Mood.Swat, Rand(.7, 1.6)); Left = dx < 0; return;
        }
        double r = rnd.NextDouble();
        if (r < .25 && PlanHop(w)) return;
        if (r < .33 && Math.Abs(dx) < 500 && up > 40 && up < MaxUp)
        {
            targetX = cursor.X; targetY = cursor.Y;
            Ready(true); return;
        }
        if (r < .43) { Set(Mood.Swat, Rand(.8, 1.4)); aim = Aim.Mess; return; }
        if (r < .51) { Set(Mood.Groom, Rand(2, 4.5)); return; }
        if (r < .57) { Set(Mood.Stretch, 2.2); return; }
        if (r < .64) { Set(Mood.Roll, Rand(2.5, 5)); return; }
        if (r < .69) { Set(Mood.Spin, Rand(1.2, 2.4)); return; }
        if (r < .74) { Set(Mood.Sleep, Rand(8, 18)); return; }
        if (r < .8) { Set(Mood.Sit, Rand(1, 4)); return; }
        laps = 0;
        targetX = Spot(on);
        Set(Mood.Walk, 0);
        if (r > .91) { Set(Mood.Run, 0); laps = rnd.Next(1, 5); }
    }

    static readonly string[] Idle = { "Khuya rồi, ngủ thôi~", "Meo~", "Chơi hông?", "Đói quá à...", "Nhìn gì đó?", "Hmm...", "Chán ghê", "Vuốt tui đi", "Ủa alo?", "Hey Siri, tua về Chủ nhật", "Khá niche", "Chan đê~", "Đang tích lũy tài sản",
        "Trùng sinh chắc luôn", "Tui nằm thôi cũng bá khí", "Peak của tui là lúc ngủ", "Lười nhưng mà có gu", "Một ngày làm mèo, cả đời khoẻ", "Ai trả lương cho tui dễ thương vậy?", "Tui đang họp với cái gối", "Ngồi thẳng lưng lên coi!", "Uống nước chưa đó?" };
    static readonly string[] Ouch = { "Ui da...", "Khê quá...", "Thua đời 1-0", "Hên lắm mới xui vậy", "Giỡn vậy có nên không trời", "Ai thấy gì chưa?",
        "Té mà vẫn điện ảnh", "Mời đoàn mình quay mặt đi giùm", "Trùng sinh lại được hông?", "Tui cố tình á", "Sàn nhà ôm tui trước nha" };
    string One(params string[] of) { return of[rnd.Next(of.Length)]; }

    bool GoFor(Thing t, Ledge on, World w)
    {
        if (Math.Abs(t.Y - Y) < 90 * Size && on.Spans(t.X)) { laps = 0; targetX = t.X; Set(Mood.Run, 0); goal = t; return true; }
        double land = w.Landing(t.X, t.Y), side = Math.Sign(t.X - X);
        if (Dog) { if (Climb(t.X, land, on, w)) return true; if (rnd.NextDouble() < .7) return false; }
        if (Y - land > MaxUp) return false; // too high for one hop, wandering about gets it closer
        if (Math.Abs(t.X - X) > MaxSide)
        {
            // too far: run to the end nearest to it, then hop on from there
            double near = Math.Max(on.X1 + Margin, Math.Min(on.X2 - Margin, t.X));
            if (Math.Abs(near - X) > 30) { laps = 0; targetX = near; Set(Mood.Run, 0); return true; }
            targetX = X + side * MaxSide * .8; targetY = w.FloorBelow(targetX, Y).Y;
        }
        else { targetX = t.X; targetY = land; }
        Ready(false);
        return true;
    }

    bool PlanHop(World w)
    {
        var spots = new List<Point>();
        foreach (var l in w.Ledges.Concat(w.Floors))
        {
            double x = Math.Max(l.X1 + Margin, Math.Min(l.X2 - Margin, X + Rand(-350, 350)));
            if (Math.Abs(l.Y - Y) > 20 && Y - l.Y < MaxUp && Math.Abs(x - X) < MaxSide) spots.Add(new Point(x, l.Y));
        }
        if (spots.Count == 0) return false;
        var to = spots[rnd.Next(spots.Count)];
        targetX = to.X; targetY = to.Y;
        Ready(false);
        return true;
    }

    void Ready(bool pounce) { Left = targetX < X; Set(Mood.Crouch, Rand(.4, .9)); Pouncing = pounce; }

    // ---- the dog: runs after the cats, hop by hop, and falls when it tries to jump like one ----

    const double Hop = 190; // as high as its short legs carry it
    Brain prey;
    double chaseEnd, nextChase, nerve; // nerve: how near it gets before the cat runs
    int tries;
    bool missed, scared; // this jump is too short, runs from the dog

    // Can get to this spot in one go.
    public bool Reaches(Point spot) { return !Dog || Y - spot.Y < Hop; }
    void Bark(double chance, params string[] of) { if (rnd.NextDouble() < chance) { Words = One(of); WordsLeft = ReadingTime(Words); } }
    // may be drawn into the game: not on duty, not eating, not in the box
    bool Playable { get { return Free && Hold == null && exit == null && busy == null && Cats.Contains(this); } }

    bool Invite()
    {
        var cats = Cats.Where(c => !c.Dog && c.Playable && Math.Abs(c.X - X) < 1500).OrderBy(c => Math.Abs(c.X - X) + 2 * Math.Abs(c.Y - Y)).Take(3).ToList();
        if (cats.Count == 0) return false;
        prey = cats[rnd.Next(cats.Count)];
        chaseEnd = Age + Rand(14, 30); nerve = Rand(70, 330) * Size; tries = 0;
        Left = prey.X < X;
        Set(Mood.Crouch, .8); aim = Aim.Chase; // bottom up and wiggling: play with me
        Bark(.7, "Chơi hông?", "Gâu gâu!", "Mèo kìa!!!", "Đuổi nè!");
        return true;
    }

    void GiveUp() { prey = null; nextChase = Age + Rand(5, 18); Set(Mood.Sit, Rand(1, 2.5)); }

    // What to do next to get to the cat.
    bool Chase(Ledge on, World w)
    {
        if (Age > chaseEnd || !prey.Playable) { GiveUp(); return true; }
        if (Under(w, prey.X, prey.Y) == null || !prey.Grounded) { Left = prey.X < X; Set(Mood.Sit, .15); return true; }
        laps = 0;
        if (Math.Abs(prey.Y - Y) < 5 && on.Spans(prey.X)) { targetX = prey.X; Set(Mood.Run, 0); return true; }
        if (Climb(prey.X, prey.Y, on, w)) return true;
        double under = Math.Max(on.X1 + Margin, Math.Min(on.X2 - Margin, prey.X));
        if (Math.Abs(under - X) > 80) { targetX = under; Set(Mood.Run, 0); return true; }
        // no way up
        if (++tries > 3) { GiveUp(); Bark(1, "Hứ, hông thèm chơi nữa", "Thôi, move on", "Tui ủ tê rồi nha", "Chơi gì kỳ, toàn trốn trên cao", "Mệt... nghỉ xíu"); return true; }
        Left = prey.X < X;
        if (prey.Y < Y && rnd.NextDouble() < .6) { targetX = prey.X; targetY = prey.Y; Set(Mood.Crouch, .6); Bark(.5, "Xem tui nhảy nè!", "Lên luôn!", "Tui làm được mà!"); return true; }
        if (rnd.NextDouble() < .5) { targetX = X; targetY = Y; Set(Mood.Crouch, .2); } else Set(Mood.Sit, Rand(1, 2)); // bounces, or sits and begs
        Bark(.8, "Xuống đây coi!", "Ư ử...", "Gâu! Gâu!", "Chơi vậy ai chơi");
        prey.Taunt(this);
        return true;
    }

    // While it runs. True when that is over.
    bool Hunt(Ledge on, World w)
    {
        if (Age > chaseEnd || !prey.Playable) { GiveUp(); return true; }
        if (Math.Abs(prey.Y - Y) > 5 || !on.Spans(prey.X)) return false; // on the way to a place to hop from
        double d = prey.X - X, side = d < 0 ? -1 : 1;
        if (Math.Abs(d) < 125 * Size && prey.Grounded) { Caught(on); return true; }
        if (Math.Abs(d) < nerve) prey.Scare(this, on, w);
        targetX = prey.X - side * 100 * Size;
        return false;
    }

    void Caught(Ledge on)
    {
        var cat = prey;
        double side = cat.X < X ? -1 : 1, r = rnd.NextDouble();
        GiveUp();
        Left = side < 0;
        if (r < .4) // a lick
        {
            Set(Mood.Nuzzle, 2.8); cat.Set(Mood.Nuzzle, 2.8);
            Bark(.9, "Bắt được rồi! Liếm nè~", "Thơm cái nè~", "Bạn thân của tui!");
        }
        else if (r < .7) // a slap
        {
            cat.Set(Mood.Swat, .7); cat.Say(One("Chát!", "Né ra coi!", "Hôi quá!"), 1);
            Set(Mood.Dizzy, 1.8); Bark(.6, "Ẳng!", "Ư ử... đau");
        }
        else // and now the other way round
        {
            RunOff(on, -side);
            cat.Set(Mood.Run, 0); cat.laps = 0; cat.targetX = targetX + side * 100 * Size;
            cat.Say(One("Tới lượt tui!", "Đứng lại đó!"), 1); Bark(.6, "Áaaa!", "Ê ê giỡn mà!");
        }
        cat.Left = side > 0;
    }

    // The dog is coming: up where it cannot follow, away, or over its head.
    void Scare(Brain dog, Ledge on, World w)
    {
        if (scared || !Grounded) return;
        double away = X < dog.X ? -1 : 1, room = away > 0 ? on.X2 - Margin - X : X - on.X1 - Margin;
        bool woken = Mood == Mood.Sleep;
        var up = new List<Point>();
        foreach (var l in w.Ledges)
        {
            double x = Math.Max(l.X1 + Margin, Math.Min(l.X2 - Margin, X + away * Rand(0, 200)));
            if (l.Spans(x) && Y - l.Y > 40 && Y - l.Y < MaxUp && Math.Abs(x - X) < 450) up.Add(new Point(x, l.Y));
        }
        if (up.Count > 0 && rnd.NextDouble() < .6) { var to = up[rnd.Next(up.Count)]; targetX = to.X; targetY = to.Y; Left = targetX < X; Leap(); }
        else if (room < 140)
        {
            targetX = Math.Max(on.X1 + Margin, Math.Min(on.X2 - Margin, dog.X - away * Rand(160, 280))); targetY = Y;
            Left = targetX < X; Leap();
        }
        else { Set(Mood.Run, 0); laps = 0; scared = true; targetX = X + away * Math.Min(room, Rand(350, 800)); }
        if (woken) Say("Hả?! Chó!!!", 1); else Say(One("Áaaa chó!", "Meo!!!", "Né né né!", "Đố bắt được!", "Cứu tui!", "Move on đi chó ơi!", "Tui có làm gì đâu?!"), .8);
    }

    void Taunt(Brain dog)
    {
        if (!Friendly || Mood == Mood.Sleep || Y > dog.Y) return;
        Set(Mood.Sit, Rand(2, 4)); Left = dog.X < X;
        Say(One("Lêu lêu~", "Lên đây coi!", "Chân ngắn quá hà", "Với tới hông?", "Haha, chó té kìa!", "Tuyệt đối điện ảnh!", "Quay lại chưa mọi người?", "Manifest cái chân dài đi"), .8);
    }

    // The next step on the way there over short hops only, like on stairs. False when there is no such way.
    bool Climb(double x, double y, Ledge on, World w)
    {
        var all = new[] { on }.Concat(w.Floors).Concat(w.Ledges).Concat(w.Old).Concat(World.Perches).Where(l => l.X2 - l.X1 > 2 * Margin + 10).ToArray();
        if (all.Length == 0 || all[0].X1 != on.X1 || all[0].Y != on.Y) return false;
        var from = Enumerable.Repeat(-1, all.Length).ToArray();
        var next = new Queue<int>(); next.Enqueue(0); from[0] = 0;
        while (next.Count > 0)
        {
            int i = next.Dequeue();
            var a = all[i];
            if (i > 0 && Math.Abs(a.Y - y) <= 5 && a.Spans(x))
            {
                while (from[i] != 0) i = from[i];
                var b = all[i];
                double low = Math.Max(on.X1, b.X1) + Margin, high = Math.Min(on.X2, b.X2) - Margin, start, end;
                if (low <= high) { start = Math.Max(low, Math.Min(high, X)); end = Math.Max(b.X1 + Margin, Math.Min(b.X2 - Margin, start + Math.Sign(x - start) * 60)); }
                else if (b.X1 > on.X1) { start = on.X2 - Margin; end = b.X1 + Margin + 5; }
                else { start = on.X1 + Margin; end = b.X2 - Margin - 5; }
                laps = 0;
                if (Math.Abs(start - X) > 20) { targetX = start; Set(Mood.Run, 0); return true; }
                targetX = end; targetY = b.Y; Left = targetX < X; Set(Mood.Crouch, Rand(.12, .3));
                return true;
            }
            for (int k = 1; k < all.Length; k++)
                if (from[k] < 0 && a.Y - all[k].Y <= Hop && Math.Max(all[k].X1 - a.X2, a.X1 - all[k].X2) < 160 && (Math.Abs(a.Y - all[k].Y) > 5 || !a.Spans((all[k].X1 + all[k].X2) / 2))) { from[k] = i; next.Enqueue(k); }
        }
        return false;
    }

    // sure: has to arrive, whoever it is
    void Leap(bool sure = false)
    {
        if (Dog && !sure && Pouncing) targetY = Math.Max(targetY, Y - Hop);
        double height = Y - targetY;
        if (Dog && !sure && !Pouncing && height > Hop && (height > 330 || rnd.NextDouble() < .7))
        {
            // too high: gets some of the way, and comes down head over heels
            double t = Math.Sqrt(2 * Math.Min(height * .8, 300) / G);
            Set(Mood.Jump, 0);
            missed = true;
            VY = -G * t; VX = Math.Max(-500, Math.Min(500, (targetX - X) / t / 2));
            return;
        }
        // a pounce peaks at the cursor, a hop peaks a bit above the higher end
        bool pounce = Pouncing;
        // the further the higher, a long flat jump looks like being dragged
        double top = pounce ? targetY : Math.Min(Y, targetY) - Math.Max(Rand(25, 70), Math.Min(280, Math.Abs(targetX - X) * .27));
        double up = Math.Sqrt(2 * (Y - top) / G);
        double air = up + (pounce ? 0 : Math.Sqrt(2 * (targetY - top) / G));
        Set(Mood.Jump, 0);
        Pouncing = pounce;
        if (!pounce) passUntil = targetY - 5;
        VY = -G * up;
        VX = (targetX - X) / air;
    }
}

// What the manager saves: how many cats of each breed as "1 0 2 1", and the size in percent.
public static class Herd
{
    public const int Max = 5; // every cat costs some CPU
    public const int Smallest = 25, Biggest = 120;
    public static double ParseSize(string text)
    {
        int n;
        return int.TryParse(text, out n) ? Math.Max(Smallest, Math.Min(Biggest, n)) / 100.0 : .55;
    }
    public static int[] Parse(string text, int breeds)
    {
        var parts = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var counts = new int[breeds];
        for (int i = 0; i < breeds; i++)
        {
            int n;
            counts[i] = i < parts.Length && int.TryParse(parts[i], out n) ? Math.Max(0, Math.Min(Max, n)) : 1;
        }
        return counts;
    }
}
