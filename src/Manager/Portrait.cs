using System.Windows;
using System.Windows.Media;

class Portrait : FrameworkElement
{
    readonly double zoom;
    public Coat Coat; public bool On, King; public Rig Rig; public Prop Prop; // King: with the crown of the pond
    public Portrait(double zoom) { this.zoom = zoom; Width = Art.W * zoom; Height = (Art.H - 22) * zoom; }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // the empty parts can be clicked too
        dc.PushOpacity(On ? 1 : .4);
        dc.PushTransform(new MatrixTransform(zoom, 0, 0, zoom, 0, -22 * zoom));
        Rig.Draw(dc, Coat, false, Prop);
        if (King) { dc.PushTransform(new TranslateTransform(Art.W / 2, Art.Floor)); ThroneArt.Crown(dc, new Point(Rig.HeadX, Rig.HeadTop), .6); dc.Pop(); }
        dc.Pop(); dc.Pop();
    }
}
