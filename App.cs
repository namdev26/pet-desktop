using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using D = System.Drawing;
using F = System.Windows.Forms;

// Draws the pictures on a thread of its own, so a slow computer shows fewer poses but the mouse and the movement
// never wait for them. Pictures that come back again and again, like the steps of a walk, are drawn once and kept.
static class Painter
{
    [StructLayout(LayoutKind.Sequential)] public struct XY { public int X, Y; public XY(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, XPels, YPels, Used, Important, Colors; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, IntPtr sameplace, ref XY size, IntPtr source, ref XY from, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, int usage, out IntPtr bits, IntPtr section, int offset);

    public class Job { public Drawing Picture; public string Key; public XY Size; }

    const long Room = 40 << 20; // bytes for kept pictures
    static readonly Queue<Overlay> waiting = new Queue<Overlay>();
    static readonly Dictionary<string, IntPtr> kept = new Dictionary<string, IntPtr>(); // also the lock for itself
    static readonly IntPtr memory = CreateCompatibleDC(IntPtr.Zero);
    static long used;
    static double busy;
    static readonly double Tick = 1.0 / Stopwatch.Frequency;

    public static double Busy { get { lock (waiting) return busy; } } // seconds of work so far

    public static bool Has(string key) { lock (kept) return kept.ContainsKey(key); }

    public static void Add(Overlay o)
    {
        lock (waiting) { if (!waiting.Contains(o)) waiting.Enqueue(o); Monitor.Pulse(waiting); }
    }

    // The pictures of the old size are of no more use.
    static volatile bool forget;
    public static void Forget() { forget = true; }

    public static void Run()
    {
        var visual = new DrawingVisual();
        RenderTargetBitmap canvas = null;
        IntPtr sheet = IntPtr.Zero, bits = IntPtr.Zero;
        XY size = new XY();
        for (; ; )
        {
            Overlay o;
            lock (waiting) { while (waiting.Count == 0) Monitor.Wait(waiting); o = waiting.Dequeue(); }
            long begin = Stopwatch.GetTimestamp();
            if (forget)
            {
                forget = false;
                lock (kept) { foreach (var old in kept.Values) DeleteObject(old); kept.Clear(); used = 0; }
            }
            Job job = o.TakeJob();
            if (job == null) continue;
            o.Done();
            IntPtr picture = IntPtr.Zero;
            if (job.Key != null) lock (kept) kept.TryGetValue(job.Key, out picture);
            if (picture == IntPtr.Zero)
            {
                if (job.Picture == null) continue; // was kept when it was asked for, and thrown out since
                bool keep = job.Key != null && used < Room;
                if (canvas == null || size.X != job.Size.X || size.Y != job.Size.Y)
                {
                    size = job.Size;
                    canvas = new RenderTargetBitmap(size.X, size.Y, 96 * Program.Scale, 96 * Program.Scale, PixelFormats.Pbgra32);
                    if (sheet != IntPtr.Zero) DeleteObject(sheet);
                    sheet = Sheet(size, out bits);
                }
                using (var dc = visual.RenderOpen()) dc.DrawDrawing(job.Picture);
                canvas.Clear();
                canvas.Render(visual);
                IntPtr to = bits;
                picture = keep ? Sheet(size, out to) : sheet;
                canvas.CopyPixels(Int32Rect.Empty, to, size.X * size.Y * 4, size.X * 4);
                if (keep) { used += size.X * size.Y * 4; lock (kept) kept[job.Key] = picture; }
            }
            IntPtr before = SelectObject(memory, picture);
            var from = new XY();
            var blend = new Blend { Alpha = 255, Format = 1 };
            UpdateLayeredWindow(o.Window, IntPtr.Zero, IntPtr.Zero, ref job.Size, memory, ref from, 0, ref blend, 2); // fails harmlessly when the window is gone
            SelectObject(memory, before);
            double took = (Stopwatch.GetTimestamp() - begin) * Tick;
            lock (waiting) busy += took;
        }
    }

    static IntPtr Sheet(XY size, out IntPtr bits)
    {
        var info = new BitmapInfo { Size = 40, Width = size.X, Height = -size.Y, Planes = 1, Bits = 32 };
        return CreateDIBSection(memory, ref info, 0, out bits, IntPtr.Zero, 0);
    }
}

// A see-through window on top of everything that never takes the focus.
// Not a WPF window: moving one of those makes the whole app wait for the screen refresh, every time.
abstract class Overlay : F.Form
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

    readonly bool clickThrough;
    Painter.XY size, shown = new Painter.XY(int.MinValue, 0);
    double left, top;
    protected bool Over; // the mouse is on it
    Painter.Job next; // the next picture
    public Painter.Job TakeJob() { return Interlocked.Exchange(ref next, null); }
    long asked; // when the oldest picture still to be shown was asked for, 0 for none
    public void Done() { Interlocked.Exchange(ref asked, 0); }

    // The computer is so busy that the picture does not follow.
    protected bool Behind { get { long a = Interlocked.Read(ref asked); return a != 0 && Stopwatch.GetTimestamp() - a > Stopwatch.Frequency / 8; } }
    public IntPtr Window { get; private set; }

    protected Overlay(bool clickThrough)
    {
        this.clickThrough = clickThrough;
        FormBorderStyle = F.FormBorderStyle.None;
        StartPosition = F.FormStartPosition.Manual;
        AutoScaleMode = F.AutoScaleMode.None;
        Cursor = F.Cursors.Hand;
        MouseEnter += delegate { Over = true; };
        MouseLeave += delegate { Over = false; };
        MouseUp += (s, e) => { if (e.Button == F.MouseButtons.Right) RightClick(); };
    }
    protected virtual void RightClick() { Program.ShowMenu(); }

    // Only the app itself closes these windows. Alt+F4 or another program would leave a cat that talks but cannot be seen.
    bool done;
    public new void Close() { done = true; base.Close(); }
    protected override void OnFormClosing(F.FormClosingEventArgs e)
    {
        if (!done && e.CloseReason != F.CloseReason.WindowsShutDown && e.CloseReason != F.CloseReason.ApplicationExitCall) e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override F.CreateParams CreateParams
    {
        get
        {
            const int Topmost = 8, Transparent = 0x20, ToolWindow = 0x80, AppWindow = 0x40000, Layered = 0x80000, NoActivate = 0x08000000;
            var p = base.CreateParams;
            p.ExStyle |= Topmost | ToolWindow | Layered | NoActivate | (clickThrough ? Transparent : 0);
            p.ExStyle &= ~AppWindow; // Windows Forms adds it, and then every cat and every bubble has a button in the taskbar
            return p;
        }
    }
    protected override bool ShowWithoutActivation { get { return true; } }

    protected abstract void Render(DrawingContext dc);

    // Names a picture that looks the same every time, or null.
    protected virtual string Key { get { return null; } }

    // width and height in WPF units, like every other length in the app
    protected void SetSize(double width, double height)
    {
        size = new Painter.XY((int)Math.Ceiling(width * Program.Scale) + 1, (int)Math.Ceiling(height * Program.Scale) + 1);
        Window = Handle;
    }

    protected void MoveTo(double newLeft, double newTop)
    {
        left = newLeft; top = newTop;
        var at = new Painter.XY((int)Math.Round(left * Program.Scale), (int)Math.Round(top * Program.Scale));
        if (at.X == shown.X && at.Y == shown.Y) return;
        shown = at;
        SetWindowPos(Window, IntPtr.Zero, at.X, at.Y, 0, 0, 0x1 | 0x4 | 0x10 | 0x8 | 0x400); // only the place: no size, z-order, activation, repaint or questions
    }

    // Above other windows that stay on top, without taking the focus from the one being typed in.
    public void Raise() { SetWindowPos(Window, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }

    protected void Redraw()
    {
        var job = new Painter.Job { Key = Key, Size = size };
        if (job.Key == null || !Painter.Has(job.Key))
        {
            var picture = new DrawingGroup();
            using (var dc = picture.Open()) Render(dc);
            picture.Freeze(); // or the painter may not touch it
            job.Picture = picture;
        }
        Interlocked.Exchange(ref next, job);
        Interlocked.CompareExchange(ref asked, Stopwatch.GetTimestamp(), 0);
        Painter.Add(this);
    }

    public D.Rectangle Spot
    {
        get { return new D.Rectangle(shown.X, shown.Y, size.X, size.Y); }
    }
}

class CatWindow : Overlay
{
    public readonly Brain Mind;
    public readonly Coat Coat;
    public string Friend; // whose cat this is, null for our own
    readonly Rig rig;
    // a friend at the pond: the same picture as in the corner, with what that friend really catches
    Rig pondRig; Tackle tackle; readonly Angler angler = new Angler(new Random());
    double pondTime;
    public void Follow(Species caught, int today) { angler.Follow(caught, today); }
    bool AtPond { get { return Friend != null && Mind.Wear == Prop.Rod && Mind.Mood != Mood.Held && Mind.Mood != Mood.Fall && Mind.Mood != Mood.Jump && Mind.Mood != Mood.Tumble && Mind.Mood != Mood.Slip && Mind.Mood != Mood.Walk && Mind.Mood != Mood.Run; } }
    BubbleWindow bubble;
    NoteWindow note;
    bool pressed;
    Point pressedAt;
    Vector grip;

    public CatWindow(Coat coat, Brain brain) : base(false)
    {
        Coat = coat; Mind = brain; rig = new Rig(brain.Age);
        ResizeCat();
        brain.Knock = Program.Knock;
        MouseDown += (s, e) =>
        {
            if (e.Button != F.MouseButtons.Left) return;
            pressed = true; pressedAt = Program.Mouse;
            grip = new Point(Mind.X, Mind.Y) - pressedAt;
        };
        MouseCaptureChanged += delegate { LetGo(); };
        MouseUp += (s, e) => { if (e.Button == F.MouseButtons.Left) LetGo(); };
    }

    protected override void RightClick() { if (Friend != null) Guests.Menu(Friend); else base.RightClick(); }

    void LetGo()
    {
        if (!pressed) return;
        pressed = false;
        if (Scenes.Petted()) return;
        if (Mind.Note != null && Mind.Mood != Mood.Held) { Scenes.Read(Mind); return; }
        if (Mind.Mood == Mood.Held) Mind.Drop();
        else if (Mind.Mood != Mood.Jump && Mind.Mood != Mood.Fall && Mind.Mood != Mood.Tumble) { Mind.Set(Mood.Happy, 3); Mind.Say(Mind.InRole(When.Petted, "Rừ rừ~"), Coat.Clothes == Outfit.None ? .6 : .9); if (!Coat.IsDog) Voice.Purr(); if (Friend != null) Guests.Send(Friend, "pet"); }
    }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Brain.Size, Brain.Size));
        if (tackle != null)
        {
            Pond.Draw(dc, pondRig, Coat, angler, tackle, pondTime, Mind.Left);
            dc.PushTransform(new TranslateTransform(Mind.Left ? Pond.W - Pond.CatX : Pond.CatX, Pond.Floor));
            Rig.Tag(dc, Coat.Name, true);
            dc.Pop(); dc.Pop();
            return;
        }
        rig.Draw(dc, Coat, false, Mind.Wear);
        if (Over || Guests.Online || Friend != null || Mind.Mood == Mood.Held) // online every cat shows whose it is
        {
            dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor));
            Rig.Tag(dc, Friend != null ? Coat.Name : Guests.Label(Coat), Friend != null);
            dc.Pop();
        }
        dc.Pop();
    }

    protected override string Key
    {
        get
        {
            string pose = Over || Mind.Wear != Prop.None ? null : rig.Loop;
            return pose == null ? null : Coat.Look + pose + (Friend != null ? "|" + Coat.Name : Guests.Online ? "/" + Guests.Label(Coat) : "");
        }
    }

    public void ResizeCat()
    {
        if (tackle != null) SetSize(Pond.W * Brain.Size, Pond.H * Brain.Size); else SetSize(Art.W * Brain.Size, Art.H * Brain.Size);
        Place();
        Redraw();
    }

    void Place()
    {
        if (tackle != null) MoveTo(Mind.X - (Mind.Left ? Pond.W - Pond.CatX : Pond.CatX) * Brain.Size, Mind.Y - Pond.Floor * Brain.Size);
        else MoveTo(Mind.X - Art.W * Brain.Size / 2, Mind.Y - Art.Floor * Brain.Size - lift);
    }
    double lift; // on its toes behind a photo

    double sinceDrawn;

    public void Tick(double dt)
    {
        Mind.Dog = Coat.IsDog; Mind.Clothes = Coat.Clothes;
        if (Mind.Out) { if (Visible) { Quiet(); Hide(); } return; }
        if (!Visible && !IsDisposed) Show(); // nothing ticks while the cats are hidden on purpose, so this one was left behind
        var mouse = Program.Mouse;
        if (pressed)
        {
            if (Mind.Mood != Mood.Held && (mouse - pressedAt).Length > 4) { Mind.Set(Mood.Held, 0); Mind.Say(Mind.InRole(When.Held, "Thả tui raaa"), Coat.Clothes == Outfit.None ? .5 : .8); }
            if (Mind.Mood == Mood.Held)
            {
                double x = mouse.X + grip.X;
                if (dt > 0) Mind.VX += ((x - Mind.X) / dt - Mind.VX) * .2; // how fast it is carried: it swings
                Mind.X = x; Mind.Y = mouse.Y + grip.Y;
            }
        }
        if (Behind && Mind.Mood != Mood.Held) return; // better to stop for a moment than to glide along in a frozen pose
        Mind.Update(dt, Program.World, mouse);

        var face = new Point(Mind.X, Mind.Y - 80 * Brain.Size);
        var toy = Brain.Things.LastOrDefault(t => t.Kind != Kind.Box && t.Eaten < 1);
        var watch = toy != null ? new Point(toy.X, toy.Y) : mouse;
        rig.Update(dt, Mind.Mood, Mind.Step, Mind.VX / Brain.Size, Mind.VY / Brain.Size, Mind.Left, watch - face);
        if (AtPond != (tackle != null))
        {
            if (tackle == null) { tackle = new Tackle(); pondRig = new Rig(Mind.Age); } else { tackle = null; pondRig = null; }
            ResizeCat();
        }
        if (tackle != null)
        {
            pondTime += dt;
            bool pulling = angler.Now == Angler.Doing.Bite;
            angler.StepAlong(dt);
            if (pulling && angler.Now == Angler.Doing.Landed) Crowd.See(Mind, Coat.Name, angler.Catch);
            tackle.Step(dt, angler);
            pondRig.Alert = angler.Now == Angler.Doing.Bite;
            pondRig.Update(dt, Mind.Mood == Mood.Happy || angler.Now == Angler.Doing.Landed && angler.Since > .5 && angler.Since < 3.4 ? Mood.Happy : Mood.Sit, 0, 0, 0, false, tackle.Look);
        }
        Place();
        // It moves with every tick. A new pose costs a hundred times more, so there are fewer of those,
        // fewer still for a cat that hardly moves, and fewer again on a slow computer.
        sinceDrawn += dt;
        double every = (Mind.Fast ? .032 : Mind.Mood == Mood.Sleep ? .1 : Mind.Mood == Mood.Sit || Mind.Mood == Mood.Box ? .06 : .04) * (Key != null ? 1 : Program.Strain);
        if (tackle != null) every = (angler.Now != Angler.Doing.Waiting || angler.Since < 3 ? .036 : .06) * Program.Strain;
        if (sinceDrawn >= every - .004) { sinceDrawn = 0; Redraw(); }

        if (Mind.Note != null)
        {
            if (note == null || note.Note != Mind.Note) { Quiet(); note = new NoteWindow(Mind.Note, () => Scenes.Read(Mind), this); }
            if (note.Coming(dt, Mind.Mood)) return; // a photo is held up when the cat has sat down
            if (note.Photo) { note.Stand(Mind.X, Mind.Y); lift = note.Lift; } else note.Follow(Mind.X + HeadX * Brain.Size, Mind.Y + rig.HeadTop * Brain.Size);
            note.Tick(dt);
            return;
        }
        if (note != null) Quiet();
        lift = lift < .5 ? 0 : lift * Math.Exp(-14 * dt);
        if (Mind.WordsLeft <= 0) { Quiet(); return; }
        if (bubble == null) bubble = new BubbleWindow(Mind.Words);
        else if (bubble.Words != Mind.Words) bubble.Change(Mind.Words);
        bubble.Follow(Mind.X + HeadX * Brain.Size, Mind.Y + rig.HeadTop * Brain.Size);
    }
    double HeadX { get { return pondRig == null ? rig.HeadX : (Mind.Left ? -1 : 1) * pondRig.HeadX; } }

    public void Quiet()
    {
        if (bubble != null) { bubble.Close(); bubble = null; }
        if (note != null) { note.Close(); note = null; }
    }
    public IEnumerable<Overlay> Windows { get { yield return this; if (bubble != null) yield return bubble; if (note != null) yield return note; } }
}

// Something a cat says, in a window of its own: the text stays readable however small the cat is.
abstract class Speech : Overlay
{
    protected double lean = 10; // stands a bit to the side
    protected double width, height, shift = double.NaN; // shift: how far the middle is from the tip

    protected Speech(bool clickThrough) : base(clickThrough) { }

    // points at (x, y), but stays on the screen
    public void Follow(double x, double y)
    {
        var screen = F.Screen.FromPoint(new D.Point((int)(x * Program.Scale), (int)(y * Program.Scale))).WorkingArea;
        double low = screen.Left / Program.Scale + width / 2, high = screen.Right / Program.Scale - width / 2;
        double middle = Math.Max(low, Math.Min(high, x + lean));
        y = Math.Max(screen.Top / Program.Scale + height, y);
        double most = width / 2 - 26, newShift = Math.Round(Math.Max(-most, Math.Min(most, middle - x)));
        MoveTo(x + newShift - width / 2, y - height + 2);
        if (newShift != shift) { shift = newShift; Redraw(); }
        if (!Visible) Show();
    }
}

class BubbleWindow : Speech
{
    public string Words { get; private set; }
    System.Windows.Media.FormattedText text;

    public BubbleWindow(string words) : base(true) { Change(words); }

    // New words in the same window: a countdown must not blink.
    public void Change(string words)
    {
        Words = words;
        shift = double.NaN; // draw it anew with the next step
        text = Toys.BubbleText(words);
        width = text.Width + 26; height = text.Height + 12 + Toys.Tail;
        SetSize(width, height);
    }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(width / 2 - shift, height - 2));
        Toys.DrawBubble(dc, text, shift);
        dc.Pop();
    }
}

// A message from the user to themselves: big, yellow, and it stays until it is clicked.
class NoteWindow : Speech
{
    public readonly Note Note;
    readonly System.Windows.Media.FormattedText text, title, hint;
    double age, drawn = 1, coming;
    readonly CatWindow cat;
    public bool Photo { get { return Note.Picture != null; } }
    static double Paws { get { return Rig.Grip * Brain.Size + 5; } }
    const double Below = 16; // room to swing
    double tall, down;
    // How far the cat behind the photo goes up to look over it.
    public double Lift { get { return Math.Max(0, Pop * tall - Rig.Peek * Brain.Size) - down; } }
    double Pop { get { return age < .4 ? 1 - Math.Pow(1 - age / .4, 2) * Math.Cos(age * (Photo ? 9 : 14)) : 1; } }
    // A photo stands where its cat is, and not higher than the screen.
    public void Stand(double x, double y)
    {
        var screen = F.Screen.FromPoint(new D.Point((int)(x * Program.Scale), (int)(y * Program.Scale))).WorkingArea;
        down = Math.Max(0, screen.Top / Program.Scale + tall + 90 * Brain.Size - y);
        Follow(x, y + down + Below - 2);
    }
    bool covered; // in a call: others may see this screen

    public NoteWindow(Note note, Action read, CatWindow cat) : base(false)
    {
        Note = note; this.cat = cat;
        Size size;
        if (Photo) { lean = 0; Toys.PhotoText(note, out title, out text); size = Toys.PhotoSize(note, title, text, Paws); tall = size.Height; }
        else { Toys.NoteText(note, out title, out text, out hint); size = Toys.NoteSize(title, text, hint); }
        width = size.Width + 34; height = size.Height + Toys.Tail + 30; // room to wiggle
        if (Photo) { width += tall * .1; height += tall * .1; } // and to swing and jump up
        SetSize(width, height);
        MouseDown += (s, e) => { if (e.Button == F.MouseButtons.Left) read(); };
    }

    public bool Coming(double dt, Mood mood)
    {
        if (!Photo || Visible || mood == Mood.Sit || mood == Mood.Happy) return false;
        coming += dt;
        return coming < 10; // it does not get there
    }

    // pops up, and wiggles every few seconds
    public void Tick(double dt)
    {
        age += dt; drawn += dt;
        double beat = age % 5;
        bool moving = age < .5 || beat < .8;
        if (beat < dt) Raise(); // above whatever came on top in the meantime
        if (Photo && covered != Scenes.Meeting) { covered = Scenes.Meeting; drawn = 9; }
        if (moving ? drawn > .03 : Over != wasOver || drawn > 2) { drawn = 0; wasOver = Over; Redraw(); }
    }
    bool wasOver;

    protected override void Render(DrawingContext dc)
    {
        double beat = age % 5, swing = age > 1 && beat < .8 ? 2.6 * Math.Sin(beat * 24) * (1 - beat / .8) : 0;
        double pop = Pop;
        dc.PushTransform(new TranslateTransform(width / 2 - (double.IsNaN(shift) ? 0 : shift), height - (Photo ? Below : 2)));
        dc.PushTransform(new RotateTransform(swing, 0, Photo ? -tall : 0)); // a photo hangs from the paws
        dc.PushTransform(new ScaleTransform(pop, pop));
        if (Photo)
        {
            Toys.DrawPhoto(dc, Note, title, text, double.IsNaN(shift) ? 0 : shift, Over, covered, Paws);
            dc.PushTransform(new MatrixTransform(Brain.Size, 0, 0, Brain.Size, 0, -tall)); Rig.Paws(dc, cat.Coat); dc.Pop();
        }
        else Toys.DrawNote(dc, title, text, hint, double.IsNaN(shift) ? 0 : shift, Over);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}

class ThingWindow : Overlay
{
    const double Below = 10; // room under the ground line
    public readonly Thing Thing;
    double width, height, drawnX, drawnY, drawnEaten;
    Brain drawnUser;
    int still;
    Vector grip;

    public ThingWindow(Thing thing) : base(false)
    {
        Thing = thing;
        ResizeThing();
        MouseDown += (s, e) => { if (e.Button == F.MouseButtons.Left) { thing.Held = true; grip = new Point(thing.X, thing.Y) - Program.Mouse; } };
        MouseCaptureChanged += delegate { thing.Held = false; };
        MouseUp += delegate { thing.Held = false; };
    }

    public void ResizeThing()
    {
        width = (Thing.Kind == Kind.Ball ? 130 : Thing.Kind == Kind.Fish ? 80 : 150) * Brain.Size;
        height = (Thing.Kind == Kind.Ball ? 60 : Thing.Kind == Kind.Fish ? 52 : 74) * Brain.Size;
        SetSize(width, height);
        Place();
        Redraw();
    }

    void Place() { MoveTo(Thing.X - width / 2, Thing.Y - height + Below * Brain.Size); }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new MatrixTransform(Brain.Size, 0, 0, Brain.Size, width / 2, height - Below * Brain.Size));
        Toys.Draw(dc, Thing);
        dc.Pop();
    }

    public void Tick(double dt)
    {
        if (Thing.Held && dt > 0)
        {
            var to = Program.Mouse + grip;
            // let go while moving and it flies
            Thing.VX += (Math.Max(-1600, Math.Min(1600, (to.X - Thing.X) / dt)) - Thing.VX) * .35;
            Thing.VY += (Math.Max(-1600, Math.Min(1600, (to.Y - Thing.Y) / dt)) - Thing.VY) * .35;
            Thing.X = to.X; Thing.Y = to.Y;
        }
        Thing.Update(dt, Program.World);
        // most of the time things just lie there: draw them only when something changed, and a moment longer for the wool to settle
        bool same = Thing.X == drawnX && Thing.Y == drawnY && Thing.Eaten == drawnEaten && Thing.Fade == 0 && Thing.User == drawnUser && (Thing.User == null || Thing.User.Mood == Mood.Box && still > 0);
        still = same ? still + 1 : 0;
        if (still > 2) return;
        drawnX = Thing.X; drawnY = Thing.Y; drawnEaten = Thing.Eaten; drawnUser = Thing.User;
        Place();
        Redraw();
    }
}

// Claw marks and a loose bit of the screen. Only a picture: what is under it stays as it was.
class MessWindow : Overlay
{
    readonly ImageSource bit;
    readonly double spin;
    double age;

    public MessWindow(Point at, ImageSource bit, double spin) : base(true)
    {
        this.bit = bit; this.spin = spin;
        SetSize(180, 260);
        MoveTo(at.X - 90, at.Y - 2);
        Redraw();
    }

    protected override void Render(DrawingContext dc)
    {
        dc.PushTransform(new TranslateTransform(90, 2));
        Toys.DrawMess(dc, bit, bit.Width, bit.Height, age, spin);
        dc.Pop();
    }

    public bool Tick(double dt) { age += dt; Redraw(); return age < 1.6; }
}

// When something goes wrong the user hears about it, instead of an app that just is not there.
static class Trouble
{
    static readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoCung", "loi.txt");
    static readonly Queue<DateTime> recent = new Queue<DateTime>();
    static int told;

    public static void Note(string where, Exception e)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file);
            File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] Windows " + Environment.OSVersion.Version + ", .NET " + Environment.Version + ", " + (IntPtr.Size * 8) + "-bit\r\n" + e + "\r\n\r\n");
        }
        catch (Exception) { } // nowhere to write, the message box has to do
    }

    // One hiccup is no reason to close. Many in a row are.
    public static bool Bearable()
    {
        recent.Enqueue(DateTime.Now);
        while (recent.Count > 0 && DateTime.Now - recent.Peek() > TimeSpan.FromSeconds(20)) recent.Dequeue();
        return recent.Count < 8;
    }

    public static void Fatal(Exception e)
    {
        if (Interlocked.Exchange(ref told, 1) == 1) return;
        if (e == null) e = new Exception("?");
        Note("fatal", e);
        F.MessageBox.Show("Mèo cưng không chạy được trên máy này.\n\n" + e.GetType().Name + ": " + e.Message + "\n\nChi tiết nằm trong file:\n" + file, "Mèo cưng", F.MessageBoxButtons.OK, F.MessageBoxIcon.Error);
        Environment.Exit(1);
    }

    // The helpers on other threads: when one stumbles it is started again, and given up after a few times. The cats live on without it.
    public static void Guard(string name, Action work)
    {
        for (int i = 0; i < 4; i++)
        {
            try { work(); return; }
            catch (Exception e) { Note(name, e); }
            Thread.Sleep(name == "painter" ? 200 : 10000);
        }
    }
}

static class Program
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Bounds r);
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);

    public static volatile World World = new World();
    public static readonly List<Coat> Coats = new List<Coat>();
    public static int[] Counts; // of each coat
    public static bool Hidden { get { return hidden; } }
    static volatile D.Rectangle[] spots = new D.Rectangle[0];
    static volatile bool hidden, away; // by the user, because of a full screen app
    static double scale = 1;
    public static double Scale { get { return scale; } }
    public static double Strain = 1; // 1 on a computer that keeps up, up to 4 on one that does not
    static readonly Random rnd = new Random();
    public static readonly List<CatWindow> cats = new List<CatWindow>();
    static readonly string savedCats = SavePath("cats.txt") /* before cats could be changed */, savedHerd = SavePath("herd.txt"), savedSize = SavePath("size.txt"), savedChat = SavePath("chat.txt"), savedOffice = SavePath("office.txt"), savedNotes = SavePath("notes.txt"), savedFriends = SavePath("friends.txt"), savedSecret = SavePath("friends.key"), savedFish = SavePath("fish.txt");
    public static void SaveFish(string s) { Save(savedFish, s); }
    public static void OpenPage(int page) { ShowManager(); manager.Open(page); }
    public static void SaveFriendSettings(string s) { Save(savedFriends, s); }
    public static void SaveFriendSecret(string s) { Save(savedSecret, s); }
    public static readonly ChatWatch Chat = new ChatWatch();
    public static double Now { get { return clock.Elapsed.TotalSeconds; } }
    static double nextTease, nextRepeat; // seconds on the clock below
    static readonly Stopwatch clock = Stopwatch.StartNew();
    static F.ContextMenuStrip menu;
    static F.ToolStripItem toggle, ballItem, boxItem;
    static readonly List<ThingWindow> things = new List<ThingWindow>();
    static readonly List<MessWindow> messes = new List<MessWindow>();
    static Manager manager;

    public static IEnumerable<CatWindow> Everyone { get { return cats.Concat(Guests.Windows); } }

    public static Point Mouse { get { var p = F.Cursor.Position; return new Point(p.X / scale, p.Y / scale); } }

    public static void ShowMenu()
    {
        Popup(menu);
    }
    public static void Popup(F.ContextMenuStrip menu)
    {
        SetForegroundWindow(menu.Handle); // without this the menu stays open when you click elsewhere
        menu.Show(F.Cursor.Position);
    }

    static void ShowManager()
    {
        manager.Show();
        manager.WindowState = WindowState.Normal;
        manager.Activate();
    }

    public static void ShowCloset() { ShowManager(); manager.Open(6); }
    public static void Edit(Coat c) { manager.Edit(c); }
    public static Coat EditNew()
    {
        var c = Coat.New(new Random(), Coats);
        AddCoat(c);
        Edit(c);
        return c;
    }
    public static void ShowState() { if (manager != null) manager.Sync(); }
    public static void Quit() { Application.Current.Shutdown(); }

    public static void ToggleHidden()
    {
        hidden = !hidden;
        toggle.Text = hidden ? "Hiện mèo" : "Giấu mèo";
        ShowOrHide();
        manager.Sync();
    }

    static void ShowOrHide()
    {
        foreach (var c in Everyone.Concat<Overlay>(messes).Concat(things).Where(c => !c.IsDisposed).ToList()) c.Visible = !hidden && !away && !(c is CatWindow && ((CatWindow)c).Mind.Out);
        foreach (var c in Everyone) c.Quiet();
    }

    public static void SaveHerd() { Save(savedHerd, string.Join("\n", Coats.Select((c, i) => c.Save(Counts[i])))); }

    static void LoadHerd()
    {
        var counts = new List<int>();
        foreach (var line in Load(savedHerd).Split('\n'))
        {
            int n;
            var c = Coat.Load(line, out n);
            if (c != null && !(c.IsDog && Coats.Any(o => o.IsDog))) { Coats.Add(c); counts.Add(n); }
        }
        if (Coats.Count == 0) { Coats.AddRange(Art.Coats); counts.AddRange(Herd.Parse(Load(savedCats), Coats.Count)); }
        if (!Coats.Any(c => c.IsDog)) { Coats.Add(Art.Dog); counts.Add(1); } // herds from before there was a dog
        Counts = counts.ToArray();
    }

    public static void AddCoat(Coat c)
    {
        Coats.Add(c);
        Counts = Counts.Concat(new[] { 0 }).ToArray();
        SetCount(Coats.Count - 1, 1);
    }

    public static void RemoveCoat(Coat c)
    {
        int i = Coats.IndexOf(c);
        Counts[i] = 0;
        Fill(i);
        Coats.RemoveAt(i);
        Counts = Counts.Where((n, k) => k != i).ToArray();
        SaveHerd();
    }

    // The cats on the screen draw themselves from the same coat, only the kept pictures are out of date.
    public static void CoatChanged() { Painter.Forget(); SaveHerd(); }

    public static void SetCount(int coat, int n)
    {
        Counts[coat] = n;
        Fill(coat);
        SaveHerd();
        if (hidden) ToggleHidden(); else manager.Sync();
    }

    public static bool IsOut(Kind kind) { return things.Any(t => t.Thing.Kind == kind); }

    // The ball and the box: out, or put away again.
    public static void Toggle(Kind kind)
    {
        var out_ = things.FirstOrDefault(t => t.Thing.Kind == kind);
        if (out_ != null) PutAway(out_);
        else Drop(kind);
        ballItem.Text = BallText; boxItem.Text = BoxText;
        manager.Sync();
    }
    public static string BallText { get { return IsOut(Kind.Ball) ? "Cất cuộn len" : "Thả cuộn len"; } }
    public static string BoxText { get { return IsOut(Kind.Box) ? "Cất thùng giấy" : "Đặt thùng giấy"; } }

    public static void DropFish() { if (things.Count(t => t.Thing.Kind == Kind.Fish) < 8) Drop(Kind.Fish); }

    public static bool Away { get { return hidden || away; } }

    static void Drop(Kind kind)
    {
        if (hidden) ToggleHidden();
        var area = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        var t = new Thing(kind) { X = (area.X + area.Width * (.2 + .6 * rnd.NextDouble())) / scale, Y = (area.Y + 60) / scale, VX = kind == Kind.Box ? 0 : rnd.Next(2) * 600 - 300 };
        var window = new ThingWindow(t);
        things.Add(window);
        Brain.Things.Add(t);
        window.Show();
        foreach (var c in Brain.Cats) c.Notice(kind == Kind.Fish ? "Cá kìa!" : kind == Kind.Ball ? "Len kìa!" : "Thùng!!!");
    }

    static void PutAway(ThingWindow t)
    {
        things.Remove(t);
        Brain.Things.Remove(t.Thing);
        if (t.Thing.User != null) { t.Thing.User.Drop(); }
        t.Close();
    }

    public static void SaveNotes() { Save(savedNotes, Scenes.Office.SaveNotes()); }
    public static void SaveOffice() { Save(savedOffice, Scenes.Office.ToString()); }

    public static void SetChat(bool teasing, bool reading)
    {
        Chat.Teasing = teasing; Chat.Reading = reading;
        Save(savedChat, (teasing ? "1" : "0") + " " + (reading ? "1" : "0"));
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

    // A cat clawed at (x, y): copy the bit of screen under its paw and let the copy fall.
    public static void Knock(Point at)
    {
        if (hidden) return;
        int w = (int)(64 * scale), h = (int)(24 * scale);
        using (var b = new D.Bitmap(w, h, D.Imaging.PixelFormat.Format32bppRgb))
        {
            try { using (var g = D.Graphics.FromImage(b)) g.CopyFromScreen((int)(at.X * scale) - w / 2, (int)(at.Y * scale) + 6, 0, 0, b.Size); }
            catch (Win32Exception) { return; } // the screen is locked
            IntPtr copy = b.GetHbitmap();
            var bit = Imaging.CreateBitmapSourceFromHBitmap(copy, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            DeleteObject(copy);
            var mess = new MessWindow(at, bit, rnd.Next(2) * 2 - 1);
            messes.Add(mess);
            mess.Show();
        }
    }

    public static void SetSize(int percent)
    {
        Brain.Size = percent / 100.0;
        Painter.Forget();
        foreach (var c in Everyone) c.ResizeCat();
        foreach (var t in things) t.ResizeThing();
        Fishing.Resize();
        Save(savedSize, percent.ToString());
    }

    static string SavePath(string file) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoCung", file); }
    static string Load(string path) { return File.Exists(path) ? File.ReadAllText(path) : ""; }
    static void Save(string path, string text)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }
        catch (IOException e) { Trouble.Note("save", e); } // full or locked: the cats play on, the change is forgotten next time
        catch (UnauthorizedAccessException e) { Trouble.Note("save", e); }
    }

    // Opens or closes cat windows until this breed has the wanted number. New cats drop in from the top.
    static void Fill(int coat)
    {
        var mine = cats.Where(c => c.Coat == Coats[coat]).ToList();
        foreach (var c in mine.Skip(Counts[coat])) { Scenes.HandOver(c.Mind); c.Mind.Drop(); cats.Remove(c); Brain.Cats.Remove(c.Mind); c.Quiet(); c.Close(); }
        var home = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        for (int i = mine.Count; i < Counts[coat]; i++)
        {
            double x = home.X + home.Width * (.1 + .8 * rnd.NextDouble());
            var c = new CatWindow(Coats[coat], new Brain(x / scale, home.Y / scale - 100 * rnd.NextDouble(), new Random(rnd.Next())));
            cats.Add(c);
            Brain.Cats.Add(c.Mind);
            c.Show();
        }
    }

    [STAThread]
    static void Main()
    {
        AppDomain.CurrentDomain.UnhandledException += (o, e) => Trouble.Fatal(e.ExceptionObject as Exception);
        try { Updater.WaitForOld(Environment.GetCommandLineArgs()); Start(); }
        catch (Exception e) { Trouble.Fatal(e); }
    }

    // Not inlined into Main: when something this needs is missing, Main must still be able to say so.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Start()
    {
        bool first, fresh;
        using (var again = new EventWaitHandle(false, EventResetMode.AutoReset, "MeoCung.DesktopPets", out first))
        using (var heard = new EventWaitHandle(false, EventResetMode.AutoReset, "MeoCung.DesktopPets.Heard", out fresh))
        {
            if (first) { Run(again, heard); return; }
            // already running: ask that copy to come forward with its window
            AllowSetForegroundWindow(-1);
            again.Set();
            if (heard.WaitOne(4000)) return;
        }
        // It does not answer: it hangs, or it is an older version.
        if (MessageBox.Show("Đang có một bản Mèo cưng khác chạy. Tắt nó và mở bản này?", "Mèo cưng", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName)) if (p.Id != me) { p.Kill(); p.WaitForExit(3000); }
        Process.Start(typeof(Program).Assembly.Location);
    }

    static void Run(EventWaitHandle again, EventWaitHandle heard)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // only the small manager window is left to WPF, not worth the memory of a graphics device
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (o, e) => { Trouble.Note("window", e.Exception); e.Handled = Trouble.Bearable(); };
        // creating any window makes the process DPI aware, only then is the scale right
        using (var probe = new HwndSource(new HwndSourceParameters("probe", 1, 1) { WindowStyle = 0 }))
            scale = probe.CompositionTarget.TransformToDevice.M11;
        World = new World { Floors = Floors() };
        LoadHerd();
        Brain.Size = Herd.ParseSize(Load(savedSize));
        string chat = Load(savedChat); // teasing, reading. Reading is off until the user asks for it.
        Chat.Teasing = !chat.StartsWith("0");
        Chat.Reading = chat.EndsWith("1") && chat.Length > 1;

        Scenes.Office = Office.Parse(Load(savedOffice));
        Scenes.Office.LoadNotes(Load(savedNotes));
        Scenes.Start();
        Guests.Load(Load(savedFriends), Load(savedSecret));
        Updater.Start();
        // looks for a new version by itself only for those who are online anyway
        bool told = false;
        Updater.Blocked = why => app.Dispatcher.BeginInvoke(new Action(() => MessageBox.Show("Windows không cho ghi vào thư mục đang để app:\n" + Path.GetDirectoryName(typeof(Program).Assembly.Location) + "\n\nBấm Tắt hẳn, chuyển MeoCung.exe sang thư mục khác (ví dụ Downloads), mở lại rồi bấm Cập nhật. Mèo và bạn bè vẫn còn nguyên.\n\n" + why, "Mèo cưng")));
        Updater.Changed = () => app.Dispatcher.BeginInvoke(new Action(() =>
        {
            manager.Sync();
            if (Updater.Ready && !told && !manager.IsActive) { told = true; Scenes.Remind("Có bản mới nè! Mở app, bấm nút Cập nhật nha"); }
        }));
        var news = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        news.Tick += delegate { if (!Guests.Online || Updater.Ready) return; news.Interval = TimeSpan.FromHours(4); Updater.Check(); };
        news.Start();
        Fishing.Load(Load(savedFish));
        app.Exit += delegate { Guests.Cloud.Stop(); };

        D.Icon icon;
        using (var file = typeof(Program).Assembly.GetManifestResourceStream("cat.ico")) icon = new D.Icon(file, 32, 32);
        menu = new F.ContextMenuStrip();
        menu.Items.Add("Quản lý mèo").Click += delegate { ShowManager(); };
        menu.Items.Add("Thả cá").Click += delegate { DropFish(); };
        menu.Items.Add("Giờ giấc và lời nhắc").Click += delegate { ShowManager(); manager.Open(4); };
        ballItem = menu.Items.Add(BallText);
        ballItem.Click += delegate { Toggle(Kind.Ball); };
        boxItem = menu.Items.Add(BoxText);
        boxItem.Click += delegate { Toggle(Kind.Box); };
        toggle = menu.Items.Add("Giấu mèo");
        toggle.Click += delegate { ToggleHidden(); };
        menu.Items.Add("Thoát").Click += delegate { Quit(); };
        var tray = new F.NotifyIcon { Icon = icon, Text = "Mèo cưng", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += delegate { ShowManager(); };
        app.Exit += delegate { tray.Dispose(); };

        new Thread(() => Trouble.Guard("painter", Painter.Run)) { IsBackground = true }.Start();
        Thread.CurrentThread.Priority = ThreadPriority.AboveNormal; // answers the mouse and moves the cats, a millisecond of work at a time
        manager = new Manager { Icon = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()) };
        for (int i = 0; i < Counts.Length; i++) Fill(i);
        ShowManager();
        ThreadPool.RegisterWaitForSingleObject(again, delegate { heard.Set(); app.Dispatcher.BeginInvoke(new Action(ShowManager)); }, null, -1, false);
        Chat.Noticed = (moment, message, place) => app.Dispatcher.BeginInvoke(new Action(() => Tease(moment, message, place)));
        var claude = new ClaudeLog { Noticed = Chat.Noticed };
        new Thread(() => Trouble.Guard("claude log", () => claude.Run(Chat, ClaudeLog.Home))) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        new Thread(() => Trouble.Guard("chat", Chat.Run)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        new Thread(() => Trouble.Guard("eyes", Watch)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();

        double last = 0, drawn = 0, work = 0, judged = 0; int frame = 0;
        Action tick = delegate
        {
            double now = clock.Elapsed.TotalSeconds;
            // 60 to 75 a second when something moves fast, otherwise half of that
            bool fast = Brain.Cats.Any(c => c.Fast) || Brain.Things.Any(t => t.Held || Math.Abs(t.VX) > 60 || t.VY != 0);
            if (now - last < (fast ? .0085 : .025)) return;
            double dt = Math.Min(.05, now - last);
            last = now;
            if (++frame % 2 == 0) { manager.Tick(Math.Min(.05, now - drawn)); drawn = now; }
            Fishing.Tick(dt);
            if (hidden || away) return;
            global::World.Expire(now);
            foreach (var c in Everyone.ToArray()) c.Tick(dt);
            foreach (var t in things.ToArray()) { t.Tick(dt); if (t.Thing.Gone) { things.Remove(t); Brain.Things.Remove(t.Thing); t.Close(); } }
            foreach (var m in messes.ToArray()) if (!m.Tick(dt)) { messes.Remove(m); m.Close(); }
            // Is this computer keeping up? The strain goes up when drawing takes a third of the time, and slowly down again.
            if (now - judged > 1)
            {
                double load = (Painter.Busy - work) / (now - judged);
                work = Painter.Busy; judged = now;
                if (load > .35) Strain = Math.Min(4, Strain * 1.3); else if (load < .2) Strain = Math.Max(1, Strain * .9);
            }
            spots = Everyone.SelectMany(c => c.Windows).Concat(things).Concat(Fishing.Windows).Select(c => c.Spot).ToArray();
        };
        // Another thread waits for the screen refresh and asks for one frame at a time, so clicks always get their turn.
        new Thread(() =>
        {
            for (; ; )
            {
                if (DwmFlush() != 0) Thread.Sleep(15);
                if ((hidden || away) && !manager.Showing) Thread.Sleep(100);
                try { app.Dispatcher.Invoke(tick, DispatcherPriority.Input); }
                catch (OperationCanceledException) { return; } // the app is closing
            }
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
        app.Run();
    }

    static Ledge[] Floors()
    {
        return F.Screen.AllScreens.Select(s => new Ledge(s.WorkingArea.Left / scale, s.WorkingArea.Right / scale, s.WorkingArea.Bottom / scale)).ToArray();
    }

    static void Watch()
    {
        var eyes = new Eyes();
        var input = new LastInput { Size = 8 };
        int began = Environment.TickCount - 60000;
        for (; ; )
        {
            // Looking costs everyone a little smoothness. Windows hardly change by themselves,
            // so look after the user did something, and otherwise only now and then.
            int now = Environment.TickCount;
            GetLastInputInfo(ref input);
            bool busy = input.Time - (began - 1500) > 0;
            int state;
            bool full = SHQueryUserNotificationState(out state) == 0 && (state == 2 || state == 3 || state == 4) || Scenes.Meeting; // a full screen app, game or presentation, or a call
            if (full != away) { away = full; Application.Current.Dispatcher.BeginInvoke(new Action(ShowOrHide)); }
            if (hidden || away || spots.Length == 0 || !busy && now - began < 8000) { Thread.Sleep(200); continue; }
            began = now;
            var next = new World { Floors = Floors(), Old = World.Ledges };
            try
            {
                eyes.Pause = Strain;
                next.Ledges = eyes.Look(F.SystemInformation.VirtualScreen, () => spots).Where(Usable)
                    .Select(l => new Ledge(l.X1 / scale, l.X2 / scale, l.Y / scale)).ToArray();
            }
            catch (Win32Exception) { Thread.Sleep(900); } // lock screen or a UAC prompt: nothing to see, the cats drop to the floor
            World = next;
        }
    }

    // Not where a cat's head would leave the screen, and not in or right above the taskbar.
    static bool Usable(Ledge l)
    {
        var a = F.Screen.FromPoint(new D.Point((int)(l.X1 + l.X2) / 2, (int)l.Y)).WorkingArea;
        return l.Y > a.Top + 135 * Brain.Size * scale && l.Y < a.Bottom - 30 * scale;
    }
}
