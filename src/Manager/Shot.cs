using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// One cat holding still for its picture: always square, drawn anew in the size that is asked for, so it is sharp in any.
class Shot
{
    public const int Pixels = 2048;
    public Coat Coat;
    public Mood Pose = Mood.Sit;
    public bool Left, Close; // which way it looks; only the head
    public Color? Back; // null: see-through
    public bool Glow = true; // lighter in the middle

    public Shot With(Mood pose, bool close) { var s = (Shot)MemberwiseClone(); s.Pose = pose; s.Close = close; return s; }

    public void Paint(DrawingContext dc, double side)
    {
        var rig = new Rig(2) { Cutout = Back == null };
        bool walk = Pose == Mood.Walk;
        for (int i = 0; i < 90; i++) rig.Update(.016, Pose, walk ? 1.3 : 0, walk ? 78 : 0, 0, Left, new Vector());
        var cat = new DrawingGroup();
        using (var on = cat.Open()) rig.Draw(on, Coat, false);

        // the square that is cut out, in the units of the cat
        var b = cat.Bounds;
        double size = Math.Max(b.Width, b.Height) / .84;
        var middle = new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
        if (Close)
        {
            double chin = Art.Floor + rig.HeadTop + 100, top = Math.Min(b.Y, chin - 105); // hats are part of the head
            size = (chin - top) / .8;
            middle = new Point(Art.W / 2 + rig.HeadX, top - size * .08 + size / 2);
        }

        var all = new Rect(0, 0, side, side);
        if (Back != null)
        {
            var c = Back.Value;
            dc.DrawRectangle(Glow ? (Brush)new RadialGradientBrush(Color.FromRgb(Lift(c.R), Lift(c.G), Lift(c.B)), c) { RadiusX = .7, RadiusY = .7 } : new SolidColorBrush(c), null, all);
        }
        dc.PushClip(new RectangleGeometry(all));
        double z = side / size;
        dc.PushTransform(new MatrixTransform(z, 0, 0, z, side / 2 - middle.X * z, side / 2 - middle.Y * z));
        dc.DrawDrawing(cat);
        dc.Pop(); dc.Pop();
    }
    static byte Lift(byte c) { return (byte)(c + (255 - c) * .45); }

    public BitmapSource Print(int pixels)
    {
        // twice as big first: where clothes meet the outline a hair of the fur would shine through
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) Paint(dc, pixels * 2);
        var twice = new RenderTargetBitmap(pixels * 2, pixels * 2, 96, 96, PixelFormats.Pbgra32); twice.Render(v);
        var b = new WriteableBitmap(new TransformedBitmap(twice, new ScaleTransform(.5, .5)));
        b.Freeze();
        return b;
    }
}
