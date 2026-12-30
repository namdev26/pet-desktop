using System;
using System.Windows;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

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
