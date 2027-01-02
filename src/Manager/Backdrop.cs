using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// What lies behind a page and never moves: each painted once for the size of the window, and kept as a picture.
class Backdrop : FrameworkElement
{
    Action<DrawingContext, Rect> paint = delegate { }; string scene; Size cut; readonly Dictionary<string, BitmapSource> all = new Dictionary<string, BitmapSource>();
    public Backdrop() { IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); } // it fits the pixels

    // scene: the same name for the same picture
    public void Show(string scene, Action<DrawingContext, Rect> paint) { if (this.scene == scene) return; this.scene = scene; this.paint = paint; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; if (w < 1 || h < 1) return;
        if (cut != RenderSize) { all.Clear(); cut = RenderSize; } BitmapSource kept;
        if (!all.TryGetValue(scene ?? "", out kept))
        {
            var from = PresentationSource.FromVisual(this); double px = from == null ? 1 : from.CompositionTarget.TransformToDevice.M11, k = Manager.Fit(RenderSize), x = (w - Manager.W * k) / 2, y = h - Manager.H * k;
            var v = new DrawingVisual(); using (var on = v.RenderOpen()) { on.PushTransform(new MatrixTransform(k, 0, 0, k, x, y)); paint(on, new Rect(-x / k, -y / k, w / k, h / k)); on.Pop(); }
            var b = new RenderTargetBitmap((int)Math.Ceiling(w * px), (int)Math.Ceiling(h * px), 96 * px, 96 * px, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); kept = b;
            if ((all.Count + 1.0) * b.PixelWidth * b.PixelHeight > 12e6) all.Clear(); all[scene ?? ""] = b; // 48 MB at most
        }
        dc.DrawImage(kept, new Rect(0, 0, kept.Width, kept.Height));
    }

    static readonly Pen Edge = Palette.Pen(Ui.Line, Ui.Thick);

    // The lake of the way in, 1700 units wide. wide: how wide that is on the stage, x and below: where its left and its lower edge are
    public static void Shore(DrawingContext dc, Rect all, double wide, double x, double below)
    {
        double z = wide / 1700, top = Manager.H + below - 633 * z, more = Math.Max(0, (top - all.Y) / z + 1);
        dc.PushTransform(new MatrixTransform(z, 0, 0, z, x, top - more * z)); Welcome.Place.Draw(dc, 1700, 633 + more, 700, more); dc.Pop();
    }

    public static void Room(DrawingContext dc, Rect all, string wall = "#FBEFD9", string stripe = "#F8E8CC")
    {
        double left = Math.Floor(all.X / 60) * 60, right = all.Right;
        dc.DrawRectangle(Palette.Brush(wall), null, all); for (double x = left + 15; x < right; x += 60) dc.DrawRectangle(Palette.Brush(stripe), null, new Rect(x, all.Y, 30, 420 - all.Y));
        dc.DrawRectangle(Palette.Brush("#E3BC93"), null, new Rect(all.X, 420, all.Width, 300)); var gap = Palette.Pen(Palette.Brush("#CFA57B"), 3);
        foreach (double y in new[] { 478.0, 546 }) dc.DrawLine(gap, new Point(all.X, y), new Point(right, y));
        for (double at = Math.Floor(all.X / 340) * 340; at < right + 340; at += 340) { dc.DrawLine(gap, new Point(at - 160, 436), new Point(at - 160, 478)); dc.DrawLine(gap, new Point(at - 10, 478), new Point(at - 10, 546)); dc.DrawLine(gap, new Point(at - 200, 546), new Point(at - 200, 620)); }
        dc.DrawRectangle(Brushes.White, Edge, new Rect(all.X - 9, 404, all.Width + 18, 30));
    }
    public static void Rug(DrawingContext dc, double x, double y, double rx, double ry, string colour, bool stitched = false)
    {
        dc.DrawEllipse(Palette.Brush(colour), Edge, new Point(x, y), rx, ry); if (!stitched) return;
        var p = new Pen(Palette.Brush("#E6F5F2"), 4) { DashStyle = new DashStyle(new[] { 3.5, 2.5 }, 0) }; p.Freeze(); dc.DrawEllipse(null, p, new Point(x, y - 2), rx - 44, ry - 15);
    }
}
