using System;
using System.Windows.Media;
using D = System.Drawing;
using F = System.Windows.Forms;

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
