using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using F = System.Windows.Forms;

class CatWindow : Overlay
{
    public readonly Brain Mind;
    public readonly Coat Coat;
    public string Friend; // whose cat this is, null for our own
    public Flag Flag; // of the guild it belongs to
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
            Rig.Tag(dc, Coat.Name, true, Flag);
            dc.Pop(); dc.Pop();
            return;
        }
        rig.Draw(dc, Coat, false, Mind.Wear);
        if (Over || Guests.Online || Friend != null || Mind.Mood == Mood.Held) // online every cat shows whose it is
        {
            dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor));
            Rig.Tag(dc, Friend != null ? Coat.Name : Guests.Label(Coat), Friend != null, Flag);
            dc.Pop();
        }
        dc.Pop();
    }

    protected override string Key
    {
        get
        {
            string pose = Over || Mind.Wear != Prop.None ? null : rig.Loop;
            return pose == null ? null : Coat.Look + pose + (Friend != null ? "|" + Coat.Name : Guests.Online ? "/" + Guests.Label(Coat) : "") + (Flag == null ? "" : "|" + Flag.Color);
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

    static int seats; readonly int seat = seats++; // whose turn it is to be drawn

    public void Tick(double dt)
    {
        Mind.Dog = Coat.IsDog; Mind.Clothes = Coat.Clothes;
        if (Mind.Out || Haul.Has(this)) { if (Visible) { Quiet(); Hide(); } return; }
        if (!Visible && !IsDisposed) Show(); // nothing ticks while the cats are hidden on purpose, so this one was left behind
        var mouse = Program.Mouse;
        if (pressed) Carry(mouse, dt);
        if (Behind && Mind.Mood != Mood.Held) return; // better to stop for a moment than to glide along in a frozen pose
        Mind.Update(dt, Program.World, mouse);

        var face = new Point(Mind.X, Mind.Y - 80 * Brain.Size);
        var toy = Brain.Things.LastOrDefault(t => t.Kind != Kind.Box && t.Eaten < 1);
        var watch = toy != null ? new Point(toy.X, toy.Y) : mouse;
        rig.Shake = Mind.Shaking;
        rig.Update(dt, Mind.Mood, Mind.Step, Mind.VX / Brain.Size, Mind.VY / Brain.Size, Mind.Left, watch - face);
        StepPond(dt);
        Place();
        // It moves with every tick, and so do the steps that are kept. Drawing a new pose costs a hundred times more, so there are
        // fewer of those, fewer still for a cat that hardly moves, and fewer again on a slow computer.
        bool calm = tackle != null ? angler.Now == Angler.Doing.Waiting && angler.Since >= 3 : Mind.Mood == Mood.Sit || Mind.Mood == Mood.Box || Mind.Mood == Mood.Sleep;
        if (!ShowKept() && Program.Due(calm, seat)) Redraw();

        Speak(dt);
    }

    // The user holds it.
    void Carry(Point mouse, double dt)
    {
        if (Mind.Mood != Mood.Held && (mouse - pressedAt).Length > 4) { Mind.Set(Mood.Held, 0); Mind.Say(Mind.InRole(When.Held, "Thả tui raaa"), Coat.Clothes == Outfit.None ? .5 : .8); }
        if (Mind.Mood == Mood.Held)
        {
            double x = mouse.X + grip.X;
            if (dt > 0) Mind.VX += ((x - Mind.X) / dt - Mind.VX) * .2; // how fast it is carried: it swings
            Mind.X = x; Mind.Y = mouse.Y + grip.Y;
        }
    }

    // A friend's cat comes to its pond, fishes there, or gets up.
    void StepPond(double dt)
    {
        if (AtPond != (tackle != null))
        {
            if (tackle == null) { tackle = new Tackle(); pondRig = new Rig(Mind.Age); } else { tackle = null; pondRig = null; }
            ResizeCat();
        }
        if (tackle == null) return;
        pondTime += dt;
        bool pulling = angler.Now == Angler.Doing.Bite;
        angler.StepAlong(dt);
        if (pulling && angler.Now == Angler.Doing.Landed) { if (angler.Catch.Rank == Rank.Legend) Party.Begin(new Point(Mind.X + (Mind.Left ? -1 : 1) * (Pond.W / 2 - Pond.CatX) * Brain.Size, Mind.Y), angler.Catch); Crowd.See(Mind, Coat.Name, angler.Catch); }
        tackle.Step(dt, angler);
        pondRig.Alert = angler.Now == Angler.Doing.Bite;
        pondRig.Update(dt, Mind.Mood == Mood.Happy || angler.Now == Angler.Doing.Landed && angler.Since > .5 && angler.Since < 3.4 ? Mood.Happy : Mood.Sit, 0, 0, 0, false, tackle.Look);
    }

    // Its bubble, or what it holds up.
    void Speak(double dt)
    {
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

    public Point Feet { get { return new Point(Mind.X, Mind.Y - lift); } }
    public Point Head { get { return new Point(HeadX, (pondRig ?? rig).HeadTop); } } // seen from the feet

    public void Quiet()
    {
        if (bubble != null) { bubble.Close(); bubble = null; }
        if (note != null) { note.Close(); note = null; }
    }
    public IEnumerable<Overlay> Windows { get { yield return this; if (bubble != null) yield return bubble; if (note != null) yield return note; } }
}
