using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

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
    public bool HasJob { get { return Volatile.Read(ref next) != null; } }
    public bool InHand; // being drawn right now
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

    // Right behind another one.
    public void Under(Overlay other) { SetWindowPos(Window, other.Window, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }

    // The name of the picture for right now, with its size: one that was still being drawn in the old size must not be taken for the new one.
    string Named { get { string key = Key; return key == null ? null : key + size.X; } }
    string drawn; // the picture on the screen, or on its way there

    // Shows this moment if that costs nothing, because the picture is there from an earlier round.
    protected bool ShowKept()
    {
        string name = Named;
        if (name == null || !Painter.Has(name)) return false;
        if (name != drawn) Ask(new Painter.Job { Key = drawn = name, Size = size });
        return true;
    }

    protected void Redraw()
    {
        var job = new Painter.Job { Key = drawn = Named, Size = size };
        if (job.Key == null || !Painter.Has(job.Key))
        {
            var picture = new DrawingGroup();
            using (var dc = picture.Open()) Render(dc);
            picture.Freeze(); // or the painter may not touch it
            job.Picture = picture;
        }
        Ask(job);
    }

    void Ask(Painter.Job job)
    {
        Interlocked.Exchange(ref next, job);
        Interlocked.CompareExchange(ref asked, Stopwatch.GetTimestamp(), 0);
        Painter.Add(this);
    }

    public D.Rectangle Spot
    {
        get { return new D.Rectangle(shown.X, shown.Y, size.X, size.Y); }
    }
}
