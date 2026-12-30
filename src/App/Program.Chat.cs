using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

// The cats that come to a chat box and make fun of it.
static partial class Program
{
    public static readonly ChatWatch Chat = new ChatWatch();

    static double nextTease, nextRepeat; // see Now

    public static void SetChat(bool teasing, bool reading)
    {
        Chat.Teasing = teasing; Chat.Reading = reading;
        Saves.Write(Saves.Chat, (teasing ? "1" : "0") + " " + (reading ? "1" : "0"));
    }

    // Next to the chat box, or when it is not known where that is, next to the mouse in the window in use.
    public static Point ChatSpot()
    {
        global::World.DropPerch("chat");
        var known = Chat.Box;
        if (known != null)
        {
            var b = new Rect(known.Item1.X / scale, known.Item1.Y / scale, known.Item1.Width / scale, known.Item1.Height / scale);
            double x = Math.Max(b.Left + 30, b.Right - 70); // people write from the left
            // the frame around the text, if it was seen, otherwise the top of the text itself
            foreach (var l in World.Ledges) if (l.Spans(x) && l.Y <= b.Top + 4 && l.Y > b.Top - 45) return new Point(x, l.Y);
            global::World.SetPerch("chat", new Ledge(b.Left - 40, b.Right + 40, b.Top - 4), Now + 10);
            return new Point(x, b.Top - 4);
        }
        Bounds w;
        GetWindowRect(GetForegroundWindow(), out w);
        return World.Beside(Mouse, new Rect(new Point(w.Left / scale, w.Top / scale), new Point(w.Right / scale, w.Bottom / scale)));
    }

    // The user did something in a chat. Not a word about it every time, or it is no longer funny.
    static void Tease(Moment moment, string message, Place place)
    {
        double now = clock.Elapsed.TotalSeconds;
        if (hidden || away || cats.Count == 0 || moment != Moment.Done && now < (moment == Moment.Typing ? nextTease : nextRepeat)) return;
        if (message != null && Mimic.Private(message)) { if (place == Place.Friends) return; message = ""; } // still a remark, but none that repeats it
        Point spot = ChatSpot();
        // one of the two nearest cats comes over
        var crowd = cats.Select(c => c.Mind).Where(c => c.Free).OrderBy(c => c.Reaches(spot) ? 0 : 1).ThenBy(c => Math.Abs(c.X - spot.X) + Math.Abs(c.Y - spot.Y)).ToList();
        if (crowd.Count == 0) return;
        if (crowd.Count > 1 && rnd.Next(2) == 0) crowd.Reverse(0, 2);
        foreach (var c in cats) if (c.Mind == crowd[0] || crowd.Count > 1 && c.Mind == crowd[1]) c.Raise();
        crowd[0].MockAt(spot, place == Place.AI ? Mimic.ReactToAI(moment, message, rnd) : moment == Moment.Typing ? crowd[0].InRole(When.Tease, Mimic.React(moment, message, rnd), .4) : Mimic.React(moment, message, rnd));
        nextRepeat = now + (moment == Moment.Typing ? 1.5 : 4 + 5 * rnd.NextDouble()); // what is sent next deserves an answer
        nextTease = now + 25 + 35 * rnd.NextDouble();
        if (crowd.Count < 2 || moment == Moment.Back || rnd.NextDouble() < .5) return;
        var later = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.3) };
        later.Tick += delegate { later.Stop(); if (!hidden && crowd[1].Free) crowd[1].MockAt(new Point(spot.X + (crowd[1].X < spot.X ? -1 : 1) * 120 * Math.Max(.6, Brain.Size), spot.Y), Mimic.Join(rnd)); };
        later.Start();
    }
}
