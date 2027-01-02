using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Portrait : FrameworkElement
{
    readonly double zoom;
    public Coat Coat; public bool On, King; public Rig Rig; public Prop Prop; // King: with the crown of the pond
    public Portrait(double zoom) { this.zoom = zoom; Width = Art.W * zoom; Height = (Art.H - 22) * zoom; }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // the empty parts can be clicked too
        if (On) { Paint(dc); return; }
        if (grey == null) grey = Grey(); dc.DrawImage(grey, new Rect(RenderSize));
    }
    void Paint(DrawingContext dc)
    {
        dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 0, -22 * zoom));
        Rig.Draw(dc, Coat, false, Prop);
        if (King) { dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor)); ThroneArt.Crown(dc, new Point(Rig.HeadX, Rig.HeadTop), .6); dc.Pop(); }
        dc.Pop();
    }

    // Who is not there has no colour, and holds still.
    BitmapSource grey;
    BitmapSource Grey()
    {
        var v = new DrawingVisual(); using (var on = v.RenderOpen()) Paint(on); int w = (int)Math.Ceiling(2 * Width), h = (int)Math.Ceiling(2 * Height); var b = new RenderTargetBitmap(w, h, 192, 192, PixelFormats.Pbgra32); b.Render(v);
        var px = new byte[4 * w * h]; b.CopyPixels(px, 4 * w, 0);
        for (int i = 0; i < px.Length; i += 4) { double a = px[i + 3], l = (.11 * px[i] + .59 * px[i + 1] + .3 * px[i + 2]) * .62 + a * .31; px[i] = px[i + 1] = px[i + 2] = (byte)Math.Min(a, l); }
        var g = BitmapSource.Create(w, h, 192, 192, PixelFormats.Pbgra32, null, px, 4 * w); g.Freeze(); return g;
    }
}
