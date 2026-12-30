using System;
using System.Windows;
using System.Windows.Media;
using F = System.Windows.Forms;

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
