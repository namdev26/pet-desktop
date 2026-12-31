using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The first thing to see: the cats pull a giant carp out of the pond, and next to it is the way in.
// Everything is drawn in units of a window of 880 x 633; what is wider or higher shows more of the same place.
class Welcome : Grid
{
    public Action SignIn = delegate { }, Offline = delegate { }, Cancel = delegate { }, Update = delegate { };
    bool waiting; string problem;
    public bool Waiting { get { return waiting; } set { waiting = value; Show(); } }
    public string Problem { get { return problem; } set { problem = value; Show(); } } // for the user, or null

    public bool Fresh { set { update.Visibility = value ? Visibility.Visible : Visibility.Collapsed; } } // there is a new version

    readonly Scene scene = new Scene();
    readonly StackPanel column = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    readonly Button enter, offline, stop, update; readonly Border wait, small; readonly TextBlock note; readonly TranslateTransform bob = new TranslateTransform(); readonly RotateTransform tilt = new RotateTransform(0, 13, 20); double afloat;

    public Welcome()
    {
        ClipToBounds = true;
        var label = new StackPanel { Orientation = Orientation.Horizontal };
        label.Children.Add(new Image { Source = G(), Width = 23, Height = 23, Margin = new Thickness(0, 0, 12, 0) });
        label.Children.Add(Words("Đăng nhập bằng Google", 18, "#3A2A24"));
        enter = Press("Big", label, "Đăng nhập bằng Google", () => SignIn());
        // not a button: two lines, and a float that waits for a bite as well
        var sea = new Grid { Width = 44, Height = 44, ClipToBounds = true, Margin = new Thickness(0, 0, 10, 0) };
        sea.Children.Add(new Image { Source = Float(false), Width = 26, Height = 40, RenderTransform = new TransformGroup { Children = { tilt, bob } } }); sea.Children.Add(new Image { Source = Float(true), Width = 44, Height = 12, VerticalAlignment = VerticalAlignment.Bottom });
        var said = Words("Đang chờ bạn đăng nhập\ntrên trình duyệt...", 14.5, "#5A3A30"); said.TextAlignment = TextAlignment.Center;
        var still = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; still.Children.Add(sea); still.Children.Add(said);
        wait = new Border { CornerRadius = new CornerRadius(20), Background = Palette.Brush("#FFFDF6"), BorderBrush = Palette.Brush("#C9A27A"), BorderThickness = new Thickness(1.5), Margin = new Thickness(18, 0, 18, 0), Child = still };
        offline = Press("Quiet", Words("Chơi offline", 15.5, "#5A3A30"), "Chơi offline", () => Offline());
        stop = Press("Quiet", Words("Huỷ", 15.5, "#5A3A30"), "Huỷ đăng nhập", () => Cancel());
        note = Words("", 13.5, "#5A3A30"); note.TextWrapping = TextWrapping.Wrap; note.TextAlignment = TextAlignment.Center; note.MaxWidth = 288; AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite);
        small = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 2, 12, 4), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), Child = note };

        var first = new Grid { Height = 60, Width = 312 }; first.Children.Add(enter); first.Children.Add(wait); // one takes the place of the other
        var second = new Grid { Height = 38, Margin = new Thickness(0, 7, 0, 0), HorizontalAlignment = HorizontalAlignment.Center }; second.Children.Add(offline); second.Children.Add(stop);
        column.Children.Add(first); column.Children.Add(small); column.Children.Add(second);
        update = Press("Quiet", Words("Cập nhật", 14, "#5A3A30"), "Cập nhật app", () => Update()); update.HorizontalAlignment = HorizontalAlignment.Right; update.VerticalAlignment = VerticalAlignment.Top; update.Height = 34; update.Margin = new Thickness(0, 14, 16, 0); Fresh = false;
        Children.Add(scene); Children.Add(column); Children.Add(update);
        KeyDown += (s, e) => { if (e.Key == Key.Escape && waiting) { e.Handled = true; Cancel(); } };
        Show();
    }

    void Show()
    {
        bool here = enter.IsFocused || stop.IsFocused; // one takes the place of the other, also for the keyboard
        enter.Visibility = offline.Visibility = waiting ? Visibility.Hidden : Visibility.Visible;
        wait.Visibility = stop.Visibility = waiting ? Visibility.Visible : Visibility.Hidden;
        bool wrong = !waiting && !string.IsNullOrEmpty(problem);
        note.Text = wrong ? problem : "Không lấy email hay ảnh của bạn";
        note.Foreground = Palette.Brush(wrong ? "#A8322B" : "#5A3A30"); small.Background = Palette.Brush(wrong ? "#FFF1EC" : "#00FFFFFF"); small.Visibility = waiting ? Visibility.Hidden : Visibility.Visible;
        AutomationProperties.SetHelpText(enter, note.Text); // read out with the button when it gets the focus back
        if (here) (waiting ? stop : enter).Focus();
    }

    public void Tick(double dt)
    {
        scene.Tick(dt); if (!waiting) return;
        afloat += dt; double nibble = Math.Pow(Math.Max(0, Math.Sin(afloat * 1.3)), 12);
        bob.Y = 1.8 * Math.Sin(afloat * 2.6) + 7 * nibble; tilt.Angle = 7 * Math.Sin(afloat * 1.9) + 8 * nibble * Math.Sin(afloat * 21);
    }

    Size fitted;
    protected override Size MeasureOverride(Size size)
    {
        if (size != fitted && !double.IsInfinity(size.Width + size.Height))
        {
            fitted = size;
            double c = Math.Max(.76, Math.Min(1.6, Scene.Fit(size))); // the writing stays readable in a small window
            column.LayoutTransform = new ScaleTransform(c, c);
            column.Margin = new Thickness(Math.Max(14, Scene.Left(size) + Scene.LogoWide(size) / 2 - 156 * c), Scene.Under(size), 0, 0);
        }
        return base.MeasureOverride(size);
    }

    // ---- parts ----

    static TextBlock Words(string s, double size, string color) { var t = Manager.Text(s, size, true); t.Foreground = Palette.Brush(color); return t; }
    static Button Press(string style, object content, string name, Action act)
    {
        var b = new Button { Style = (Style)Look[style], Content = content };
        AutomationProperties.SetName(b, name); b.Click += delegate { act(); };
        return b;
    }

    static readonly ResourceDictionary Look = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='Big' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid Background='Transparent'>
        <Border x:Name='ring' CornerRadius='28' Margin='-5,-5,-5,-5' BorderThickness='4' BorderBrush='Transparent'/>
        <Border CornerRadius='24' Margin='0,7,0,0' Background='#E2B77E' BorderBrush='#5A3A30' BorderThickness='2.4'/>
        <Border x:Name='face' CornerRadius='24' Margin='0,0,0,7' Background='White' BorderBrush='#5A3A30' BorderThickness='2.4'>
          <Border.RenderTransform><TranslateTransform/></Border.RenderTransform>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='0,0,0,2'/></Border>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='face' Property='RenderTransform'><Setter.Value><TranslateTransform Y='-2'/></Setter.Value></Setter></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='face' Property='RenderTransform'><Setter.Value><TranslateTransform Y='5'/></Setter.Value></Setter></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='ring' Property='BorderBrush' Value='#FFD766'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Quiet' TargetType='Button'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' CornerRadius='17' Background='#FFFDF6' BorderThickness='2' BorderBrush='#8A6E62' Padding='26,3,26,5'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#FFF3D2'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#FFE9A8'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A3A30'/><Setter TargetName='b' Property='Background' Value='#FFE9A8'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>");

    static ImageSource Float(bool water)
    {
        var all = new DrawingGroup(); Pen ink = Palette.Pen(Palette.Brush("#5A3A30"), 1.8);
        using (var dc = all.Open())
            if (water) { dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 44, 12)); dc.DrawGeometry(Palette.Brush("#8FD6EA"), null, Palette.Shape("M2,6 C6,2 11,2 15,5 C19,2 25,2 29,5 C33,2 38,2 42,6 C38,11 6,11 2,6Z")); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#FFFFFF"), 1.6), Palette.Shape("M10,7.5 C16,9.3 27,9.3 33,7.5")); }
            else { dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 26, 40)); dc.DrawLine(ink, new Point(13, 2), new Point(13, 9)); dc.DrawGeometry(Palette.Brush("#FFFFFF"), ink, Palette.Shape("M13,8 C21,8 24,16 23,23 C22,31 18,36 13,36 C8,36 4,31 3,23 C2,16 5,8 13,8Z")); dc.DrawGeometry(Palette.Brush("#EE5F4D"), ink, Palette.Shape("M13,8 C21,8 24,15 23,22 C17,25 9,25 3,22 C2,15 5,8 13,8Z")); dc.DrawLine(Palette.Pen(Palette.Brush("#FFC2B4"), 2.4), new Point(8, 13.5), new Point(7, 17)); }
        all.Freeze(); return new DrawingImage(all);
    }

    static ImageSource G()
    {
        var all = new DrawingGroup();
        foreach (var p in new[] {
            new[] { "#4285F4", "M22.56,12.25 C22.56,11.47 22.49,10.72 22.36,10 L12,10 L12,14.26 L17.92,14.26 C17.66,15.63 16.88,16.79 15.71,17.57 L15.71,20.34 L19.28,20.34 C21.36,18.42 22.56,15.6 22.56,12.25Z" },
            new[] { "#34A853", "M12,23 C14.97,23 17.46,22.02 19.28,20.34 L15.71,17.57 C14.73,18.23 13.48,18.63 12,18.63 C9.14,18.63 6.71,16.7 5.84,14.1 L2.18,14.1 L2.18,16.94 C3.99,20.53 7.7,23 12,23Z" },
            new[] { "#FBBC05", "M5.84,14.09 C5.62,13.43 5.49,12.73 5.49,12 C5.49,11.27 5.62,10.57 5.84,9.91 L5.84,7.07 L2.18,7.07 C1.43,8.55 1,10.22 1,12 C1,13.78 1.43,15.45 2.18,16.93Z" },
            new[] { "#EA4335", "M12,5.38 C13.62,5.38 15.06,5.94 16.21,7.02 L19.36,3.87 C17.45,2.09 14.97,1 12,1 C7.7,1 3.99,3.47 2.18,7.07 L5.84,9.91 C6.71,7.31 9.14,5.38 12,5.38Z" } })
            all.Children.Add(new GeometryDrawing(Palette.Brush(p[0]), null, Palette.Shape(p[1])));
        all.Freeze(); return new DrawingImage(all);
    }

    // ---- the picture ----

    public class Scene : FrameworkElement
    {
        public const double W = 880, H = 633;
        public static double Fit(Size s) { return Math.Max(.1, Math.Min(s.Width / W, s.Height / H)); }
        static double LogoZoom(Size s) { return Fit(s) * (Fit(s) < .75 ? .63 : .72); } // in a small window the writing needs the room
        static double High(Size s) { return Math.Max(0, s.Height - H * Fit(s)); } // what is left over in a tall window
        public static double Left(Size s) { return Fit(s) * (38 + Math.Min(60, (s.Width / Fit(s) - W) * .12)); }
        public static double LogoWide(Size s) { return LogoZoom(s) * Logo.Wide; }
        static double Top(Size s) { return High(s) * .5 + 14 * Fit(s); }
        public static double Under(Size s) { return Top(s) + LogoZoom(s) * (Logo.High + 26) + 6 * Fit(s); }

        class Hand { public Rig Rig; public Coat Coat; public double X, Y, Heave; public Brush Paw; }
        readonly List<Hand> team = new List<Hand>();
        double t = 1; int shown = 4;
        static readonly double[] Stand = { 411, 308, 207, 88, -20, -132 }; // the hoods need more room than the hats
        BitmapSource back; Size drawn; // shortcut: on a screen with another scaling it is only sharp again after the next change of size

        static Coat Dressed(Coat c, Outfit o) { c = c.Copy(); c.Clothes = o; return c; }
        public Scene()
        {
            IsHitTestVisible = false; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); // the picture fits the pixels; smoothing it takes six times as long
            // the first one stands at the water; the last ones only come where there is room for them
            var who = new[] { Dressed(Art.Coats[0], Outfit.Pirate), Dressed(Art.Coats[4], Outfit.King), Dressed(Art.Coats[1], Outfit.Dino), Dressed(Art.Coats[2], Outfit.Banana), Dressed(Art.Coats[3], Outfit.Noodle), Dressed(Art.Dog, Outfit.Bee) };
            for (int i = 0; i < who.Length; i++) team.Add(new Hand { Coat = who[i], Rig = new Rig(2.2 + i * 1.7) { Alert = true, Cutout = true }, X = Stand[i], Y = 566 + 34 * (1 - Math.Exp(-i / 2.4)), Paw = Palette.Solid(who[i].Dark ? Art.C("#5D5566") : who[i].Base) });
            for (int i = 0; i < 40; i++) Move(.03);
        }

        double owed;
        // The app paints without the graphics card: twenty pictures a second are enough, and fewer when they are large.
        public void Tick(double dt)
        {
            owed += Math.Min(.1, dt); if (owed < .048 * Math.Max(1, Fit(RenderSize))) return;
            Move(owed); owed = 0; InvalidateVisual();
        }
        void Move(double dt)
        {
            t += dt;
            for (int i = 0; i < team.Count; i++)
            {
                var h = team[i]; h.Heave = Math.Pow(Math.Max(0, Math.Sin((t - .12 * i) * 2.1)), 1.5); // the pull runs down the line
                // the pirate is sure of himself, the king cannot believe what he sees, the next one gives all it has, the others take turns
                h.Rig.Effort = i == 0 ? .25 + .45 * h.Heave : i == 1 ? .1 + .5 * h.Heave : i == 2 ? .8 + .15 * h.Heave : i == 4 ? .45 + .3 * h.Heave : .3 + .6 * h.Heave;
                h.Rig.Update(dt, Mood.Pull, 0, 0, 0, false, new Vector(200, -140));
                h.Rig.Stare(i == 1 ? 1 : .3, i == 1 ? -5 : -3); if (i == shown - 1) h.Rig.TailUp();
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            var size = RenderSize; if (size.Width < 1 || size.Height < 1) return;
            double k = Fit(size), w = size.Width / k, h = size.Height / k, side = (w - W) * .74, down = h - H;
            if (back == null || drawn != size)
            {
                var from = PresentationSource.FromVisual(this); double px = from == null ? 1 : from.CompositionTarget.TransformToDevice.M11;
                var v = new DrawingVisual();
                using (var on = v.RenderOpen())
                {
                    on.PushTransform(new ScaleTransform(k, k)); Place.Draw(on, w, h, side, down); on.Pop();
                    on.PushTransform(new MatrixTransform(LogoZoom(size), 0, 0, LogoZoom(size), Left(size), Top(size) + 26 * LogoZoom(size))); Logo.Draw(on); on.Pop();
                }
                var b = new RenderTargetBitmap((int)Math.Ceiling(size.Width * px), (int)Math.Ceiling(size.Height * px), 96 * px, 96 * px, PixelFormats.Pbgra32);
                b.Render(v); b.Freeze(); back = b; drawn = size;
            }
            dc.DrawImage(back, new Rect(0, 0, back.Width, back.Height));
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, side * k, down * k));
            shown = side < 105 ? 4 : side < 212 ? 5 : 6; Play(dc, shown);
            dc.Pop();
        }

        static readonly Brush Ink = Palette.Brush("#7B4030");
        static readonly Pen Edge = Palette.Pen(Ink, 2.4), RopeOut = Palette.Pen(Ink, 8), RopeIn = Palette.Pen(Palette.Brush("#EBC78C"), 4.8), Twist = Twisted();
        // where they stand, and what their heels do to the meadow
        static readonly Geometry Shade = Palette.Shape("M-50,1 C-52,-6 -28,-9 0,-9 C28,-9 46,-7 47,-1 C48,6 22,9 -4,9 C-30,9 -49,8 -50,1Z"),
            Scrape = Palette.Shape("M6,3 C12,-3 30,-5 44,-4 C54,-6 66,-3 65,1 C68,5 58,8 48,7 C38,11 10,10 6,3Z"), Grooves = Palette.Shape("M16,1 C28,-1 40,-1 52,0 M22,6 C32,4.500 40,4.500 48,4.500"), Clods = Palette.Shape("M58,-3 C57,-8 62,-10 65,-7 C69,-8 72,-3 68,-1 C65,1 59,1 58,-3Z M69,3 C69,0 73,-1 74.500,2 C75,4.500 70,5.500 69,3Z M54,-8 C54,-10 57,-10.500 57.500,-8.500 C57,-7 54.500,-6.500 54,-8Z");
        static Pen Twisted() { var p = new Pen(Palette.Brush("#C8965A"), 4.8) { DashStyle = new DashStyle(new[] { .3, 1.1 }, 0), DashCap = PenLineCap.Flat }; p.Freeze(); return p; }

        public static void Strand(DrawingContext dc, Geometry g) { dc.DrawGeometry(null, RopeOut, g); dc.DrawGeometry(null, RopeIn, g); dc.DrawGeometry(null, Twist, g); }
        static Geometry Curve(Point from, params Point[] by)
        {
            var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(from, false, false); x.PolyBezierTo(by, true, true); }
            g.Freeze(); return g;
        }

        void Play(DrawingContext dc, int count)
        {
            Point mouth = Carp.Draw(dc, t, team[0].Heave);
            var hold = new Point[count]; for (int i = 0; i < count; i++) { var h = team[i]; var p = h.Rig.Hold; hold[i] = new Point(h.X - 5 * h.Heave + p.X, h.Y + p.Y); }

            for (int i = 0; i < count; i++)
            {
                dc.PushTransform(new TranslateTransform(team[i].X, team[i].Y));
                dc.DrawGeometry(Dark, null, Shade); dc.DrawGeometry(Earth, null, Scrape); dc.DrawGeometry(null, Groove, Grooves); dc.DrawGeometry(Groove.Brush, null, Clods); dc.Pop();
            }
            // Taut from paw to paw. It runs behind the bodies: at the height of the paws it would cut through every chin.
            var rope = new StreamGeometry();
            using (var x = rope.Open())
            {
                x.BeginFigure(mouth, false, false);
                var at = mouth; double sag = 14 - 12 * team[0].Heave;
                foreach (var p in hold) { x.QuadraticBezierTo(new Point((at.X + p.X) / 2, (at.Y + p.Y) / 2 + sag), p, true, true); at = p; sag = 9; }
            }
            rope.Freeze();
            var last = team[count - 1]; double lx = last.X - 5 * last.Heave, ly = last.Y;
            // what is left over lies in the grass behind the last one
            Strand(dc, Curve(hold[count - 1], new Point(lx - 10, ly - 30), new Point(lx - 40, ly - 34), new Point(lx - 48, ly - 8), new Point(lx - 52, ly + 6), new Point(last.X - 74, ly + 8), new Point(last.X - 74, ly + 15)));
            dc.PushTransform(new TranslateTransform(last.X - 50, ly + 17)); Strand(dc, CoilLow); Strand(dc, CoilTop); dc.DrawGeometry(RopeIn.Brush, Fine, Stopper); dc.Pop();
            Strand(dc, rope); Carp.Knot(dc);

            // the first one lies furthest back, so that every tail goes behind the next in line
            for (int i = 0; i < count; i++)
            {
                var h = team[i];
                dc.PushTransform(new TranslateTransform(h.X - 5 * h.Heave - Art.W / 2, h.Y - Art.Floor)); h.Rig.Draw(dc, h.Coat, false); dc.Pop();
            }
            Place.Tuft(dc, new[] { team[1].X - 49 - 5 * team[1].Heave, team[1].Y + 12, .62, 1 }, "#7FB54B"); // the king's cape ends in there
            for (int i = 0; i < count; i++) { dc.DrawEllipse(team[i].Paw, Edge, hold[i] + new Vector(5, .5), 6.8, 6.4); dc.DrawEllipse(team[i].Paw, Edge, hold[i] + new Vector(-5.5, .5), 6.8, 6.4); }
        }
        static readonly Brush Dark = Palette.Brush("#7FB04A"), Earth = Palette.Brush("#C6AC68");
        static readonly Pen Groove = Palette.Pen(Palette.Brush("#A58A4E"), 2);
        static readonly Pen Fine = Palette.Pen(Ink, 1.7);
        static readonly Geometry CoilLow = Palette.Shape("M-24,-2 C-26,8 20,9 24,0 C25,-7 -16,-8 -22,-2"), CoilTop = Palette.Shape("M-18,-6 C-18,2 16,2 18,-5 C18,-12 -8,-12 -12,-7 C-12,-3 6,-3 16,4 C24,8 32,6 38,3"), Stopper = Palette.Shape("M36,-2 C41,-4 46,-1 45,4 C44,9 38,10 35,7 C32,4 33,-1 36,-2Z");
    }

    // ---- the giant ----

    // The carp of the pond, grown as large as the giants. Drawn anew: those of Species are made for 60 units, their lines would be as thick as a rope.
    static class Carp
    {
        static readonly Brush Ink = Palette.Brush("#7B4030"), Skin = Palette.Brush("#FF914D"), Top = Palette.Brush("#F36F3B"), Belly = Palette.Brush("#FFF3DC"), Fin = Palette.Brush("#F67A42"), Pale = Palette.Brush("#FFC08F"), Eye = Palette.Brush("#43201A"), White = Palette.Brush("#FFFFFF"), Pink = Palette.Brush("#B0FF8080"), Red = Palette.Brush("#A8413F"), Tongue = Palette.Brush("#EE8583");
        static readonly Pen Edge = Palette.Pen(Ink, 3), Under = Palette.Pen(Ink, 6), Fine = Palette.Pen(Ink, 2.2), Ray = Palette.Pen(Palette.Brush("#D95C30"), 2.4), Scale = Palette.Pen(Palette.Brush("#E8703A"), 2.6), Lid = Palette.Pen(Eye, 4.6), Shine = Palette.Pen(Palette.Brush("#FFD9B5"), 5);
        // it looks to the left, and bends down into the water
        static readonly Geometry
            Body = Palette.Shape("M-148,-18 C-144,-72 -92,-108 -26,-108 C66,-108 156,-46 220,56 L120,176 C98,122 48,100 -14,96 C-92,92 -152,46 -148,-18Z"),
            // the upper lip runs into the forehead, the lower one into the chin
            Snout = Palette.Shape("M-92,-92 C-112,-82 -126,-64 -146,-55 C-160,-52 -170,-40 -171,-24 C-172,-6 -164,8 -150,8 C-144,12 -140,20 -134,34 L-80,20Z"),
            Back = Palette.Shape("M-160,-130 L240,-130 L240,60 C190,20 160,-20 112,-44 C98,-40 92,-46 84,-56 C70,-52 62,-58 54,-68 C40,-62 30,-68 22,-76 C6,-70 -8,-76 -18,-85 C-40,-80 -66,-87 -93,-96Z"),
            Tummy = Palette.Shape("M-160,18 C-124,44 -70,36 -30,44 C40,58 110,92 170,150 L120,200 L-160,130Z"),
            Gill = Palette.Shape("M-46,-60 C-18,-34 -14,18 -42,52"),
            Scales = Palette.Shape("M4,-46 q12,11 0,21 M2,-18 q12,11 -2,20 M30,-34 q12,11 -1,21 M27,-6 q12,11 -3,20 M57,-20 q11,12 -3,21 M53,8 q11,12 -4,20 M83,-3 q10,13 -5,21 M77,25 q10,13 -6,19 M107,17 q9,14 -7,20 M99,44 q9,14 -7,19 M128,41 q8,15 -8,19"),
            Sail = Palette.Shape("M-52,-98 C-52,-128 -38,-152 -14,-162 C-12,-153 -8,-148 0,-145 C12,-156 28,-160 42,-157 C41,-148 45,-141 53,-136 C65,-141 80,-140 92,-133 C87,-124 91,-115 100,-108 C110,-108 120,-102 127,-93 C120,-84 118,-72 112,-60Z"),
            SailRays = Palette.Shape("M-24,-110 C-26,-126 -24,-140 -16,-152 M8,-112 C10,-126 18,-138 32,-149 M42,-104 C48,-116 60,-126 78,-130 M76,-88 C84,-94 96,-98 112,-94"),
            Side = Palette.Shape("M-14,22 C16,8 52,24 70,54 C62,57 56,61 54,69 C45,66 37,70 32,79 C8,74 -14,52 -14,22Z"), SideRays = Palette.Shape("M4,33 C22,36 38,44 52,56 M0,44 C10,53 22,62 32,67"),
            Lips = Palette.Shape("M-138,-46 C-148,-55 -164,-54 -169,-42 C-172,-34 -173,-22 -171,-10 C-169,2 -160,10 -148,7 C-138,4 -132,-6 -130,-19 C-129,-30 -131,-40 -138,-46Z"), Throat = Palette.Shape("M-156,-42 C-162,-39 -165,-30 -164,-20 C-163,-10 -160,-3 -154,-2 C-146,-1 -142,-12 -142,-23 C-142,-33 -148,-44 -156,-42Z"), Lick = Palette.Shape("M-162,-13 C-159,-18 -150,-18 -144,-13 C-147,-5 -150,-2 -154,-2 C-158,-3 -161,-7 -162,-13Z"),
            Crease = Palette.Shape("M-134,1 C-129,5 -127,10 -128,16"),
            // rooted in the corner of the mouth, thin at the end
            Whisk = Palette.Shape("M-128,13 C-133,26 -125,42 -107,49 C-105.500,49.500 -104.500,48 -106,47 C-119,40 -127,28 -126.500,14Z"), WhiskFar = Palette.Shape("M-148,14 C-157,22 -160,34 -153,46 C-152,47.500 -150.500,46.500 -151,45 C-154,34 -150,26 -142,20Z"), Brow = Palette.Shape("M-112,-54 C-104,-62 -92,-63 -83,-58");
        static readonly Geometry[] Loop = { Palette.Shape("M-148,-7 C-149,1 -152,8 -160,15"), Palette.Shape("M-158,-9 C-160,-1 -162,6 -164,14") }; // through the mouth and round the lower lip
        static readonly Geometry Tie = Palette.Shape("M-171,10 C-168,5 -158,6 -155,12 C-152,18 -156,26 -163,26 C-171,26 -175,17 -171,10Z"), TieLines = Palette.Shape("M-168,22 C-168,16 -164,11 -158,10 M-162,25 C-162,21 -160,17 -155,16");

        static readonly Species Little = Species.Find("Cá hồng");
        // Up out of the water and down again, once every round: the nose first, drops behind it, and a ring where it breaks the water.
        static void Leap(DrawingContext dc, double from, double to, double y, double high, double round)
        {
            double q = round % 1 * 1.9;
            Func<double, Point> at = u => new Point(from + (to - from) * u, y + 14 - (high + 14) * 4 * u * (1 - u));
            if (q <= 1)
            {
                dc.PushClip(new RectangleGeometry(new Rect(from - 300, y - 600, 600, 600)));
                for (int i = 1; i < 4; i++) { double u = q - .05 - .07 * i; if (u > .04) { var d = at(u) - at(u - .02); Spray.Fleck(dc, at(u) + new Vector(0, 5 - 4 * (i % 2)), .72 - .15 * i, Math.Atan2(d.Y, d.X) * 57.3 - 90); } }
                var go = at(q + .01) - at(q - .01); var p = at(q);
                dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(Math.Atan2(-go.Y, -go.X) * 57.3)); dc.PushTransform(new ScaleTransform(.86, .86)); Little.Draw(dc); dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            }
            foreach (int end in new[] { 0, 1 }) // the nose is back in the water a little before the round is over
            {
                double k = (q - end * .86) / .55; if (k < 0 || k > 1) continue;
                var m = new Point(end == 0 ? from : to, y);
                for (int i = 0; i < 3; i++) { double side = (i - 1) * 13 * k + (i - 1) * 4; Spray.Fleck(dc, m + new Vector(side, -(i == 1 ? 78 : 56) * k * (1 - k) - 2), .62 * (1 - .5 * k), Math.Atan2(-(1 - 2 * k), (i - 1) * .4) * 57.3 - 90); }
                dc.DrawEllipse(Light.Fade(0xE9F9FC, 2 - 2 * k), null, m, 10 + 6 * k, 3.2);
                dc.DrawEllipse(null, Light.Line(0xFFFFFF, .95 * (1 - k), 2.2), m, 8 + 17 * k, 2.4 + 4 * k);
            }
        }
        static Matrix at; // where it is right now
        const double Line = 514;
        // Gives back where the rope is tied.
        public static Point Draw(DrawingContext dc, double t, double heave)
        {
            double shake = 1 - .6 * heave, angle = 38 + 2.6 * shake * Math.Sin(t * 7.3) - 4 * heave, lift = 5 * Math.Sin(t * 2.3) - 7 * heave;
            Spray.Back(dc, t);
            dc.PushClip(new RectangleGeometry(new Rect(-3000, -3000, 6000, 3000 + Line + 8)));
            var m = new Matrix(); m.Rotate(angle); m.Scale(1.06, 1.06); m.Translate(684, 344 + lift); at = m;
            dc.PushTransform(new MatrixTransform(m));
            dc.PushTransform(new RotateTransform(2.5 * Math.Sin(t * 8), 40, -90)); dc.DrawGeometry(Fin, Edge, Sail); dc.DrawGeometry(null, Ray, SailRays); dc.Pop();
            dc.DrawGeometry(Ink, null, WhiskFar); dc.DrawGeometry(null, Under, Body); dc.DrawGeometry(null, Under, Snout); dc.DrawGeometry(Skin, null, Body); dc.DrawGeometry(Skin, null, Snout);
            dc.PushClip(Body); dc.DrawGeometry(Top, null, Back); dc.DrawGeometry(Belly, null, Tummy); dc.DrawGeometry(null, Scale, Scales); dc.Pop();
            dc.DrawGeometry(null, Scale, Gill);
            dc.PushClip(Snout); dc.DrawGeometry(Pale, null, Lips); dc.Pop(); dc.DrawGeometry(null, Fine, Crease); dc.DrawGeometry(Red, null, Throat); dc.DrawGeometry(Tongue, null, Lick); dc.DrawGeometry(null, Fine, Throat);
            dc.DrawGeometry(Ink, null, Whisk); foreach (var g in Loop) Scene.Strand(dc, g);
            dc.PushTransform(new RotateTransform(14 * Math.Sin(t * 9), 0, 34)); dc.DrawGeometry(Fin, Edge, Side); dc.DrawGeometry(null, Ray, SideRays); dc.Pop();
            Point eye = new Point(-92, -26); bool shut = heave > .85 || t % 3.7 < .16;
            if (shut) { dc.DrawLine(Lid, eye + new Vector(-13, -12), eye + new Vector(9, 0)); dc.DrawLine(Lid, eye + new Vector(9, 0), eye + new Vector(-13, 11)); }
            else { dc.DrawEllipse(Eye, null, eye, 15, 17); dc.DrawEllipse(White, null, eye + new Vector(-5, -6), 5.4, 5.8); dc.DrawEllipse(White, null, eye + new Vector(5, 6.5), 2.6, 2.6); dc.DrawGeometry(null, Lid, Brow); }
            dc.DrawEllipse(Pink, null, new Point(-76, 12), 14, 8.5);
            dc.DrawLine(Shine, new Point(-80, -86), new Point(-54, -94)); dc.DrawLine(Shine, new Point(-40, -97), new Point(-37, -97.5));
            dc.Pop(); dc.Pop();
            Spray.Front(dc, t);
            Leap(dc, 558, 494, 496, 70, t * .3 + .37);
            return m.Transform(new Point(-164, 18));
        }
        public static void Knot(DrawingContext dc) { dc.PushTransform(new MatrixTransform(at)); dc.DrawGeometry(Palette.Brush("#EBC78C"), Fine, Tie); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#C8965A"), 1.8), TieLines); dc.Pop(); }
    }

    // The water it throws up: tongues that bend outward and curl over, one body of water with the mound they come from.
    static class Spray
    {
        static readonly Brush Far = Palette.Brush("#B4E6F3"), Deep = Palette.Brush("#93D4EA"), Mid = Palette.Brush("#C4ECF5"), White = Palette.Brush("#FFFFFF");
        static readonly Pen Rim = Palette.Pen(Palette.Brush("#7FC4DE"), 4), Thin = Palette.Pen(Palette.Brush("#7FC4DE"), 1.8);
        const double Y = 520;
        // All of them turn the same way round, so that together they fill as one.
        const string Curl = "M34,0 C32,-46 10,-100 -40,-116 C-66,-123 -86,-110 -84,-93 C-82.5,-81 -67,-78 -62,-88 C-57,-93 -49,-92 -44,-85 C-30,-64 -30,-30 -34,0Z M-108,-100 c-8,-1 -13,4 -11,9 c2,5 13,6 16,2 c4,-4 2,-10 -5,-11Z",
            Right = "M34,0 C30,-30 30,-64 46,-88 C51,-95 60,-94 64,-88 C70,-79 85,-83 85,-96 C86,-113 66,-124 40,-114 C-6,-98 -30,-46 -34,0Z M106,-116 c-9,-1 -14,3 -13,8 c1,5 14,6 18,2 c4,-4 3,-9 -5,-10Z",
            Lick = "M30,0 C28,-34 16,-62 -8,-74 C-22,-80 -35,-71 -32,-60 C-30,-52 -20,-52 -18,-58 C-12,-42 -22,-18 -30,0Z";
        static readonly double[] Wide = { 600, .8, .86, 640, .6, .62, 742, .62, .5, 806, .62, 1.0, 836, .5, .5 }, Behind = { 616, .7, 1.4, 822, .5, 1.62 };
        static readonly string[] Front5 = { Curl, Lick, Lick, Right, Right }, Back2 = { Curl.Substring(0, Curl.IndexOf(" M")), Right.Substring(0, Right.IndexOf(" M")) };
        static readonly Geometry
            Mound = Palette.Shape("M862,523 C870,511 858,499 844,503 C838,487 818,484 806,496 C796,486 778,488 772,501 C762,492 744,492 734,505 C724,496 708,496 700,505 C692,484 676,474 660,484 C650,466 624,462 610,478 C594,470 576,480 575,498 C560,494 546,508 552,523 C562,534 582,535 594,529 C612,539 640,539 654,531 C676,540 708,539 722,531 C742,540 772,539 786,531 C806,540 846,538 862,523Z"),
            Low = Palette.Shape("M549,523 C580,531 610,521 640,527 C676,533 720,521 756,527 C796,532 832,522 865,523 C850,542 806,543.500 786,534 C772,542.500 742,543.500 722,534 C708,542 676,543.500 654,534 C640,542.500 612,542.500 594,532 C582,538.500 560,537 549,523Z"),
            // what has come loose lies flat on the water
            Patch = Palette.Shape("M540,541 C548,535 566,538 574,535 C584,532 596,537 590,542 C582,548 546,548 540,541Z M628,547 C640,542 652,546 664,543 C678,540 692,546 684,550 C672,556 630,555 628,547Z M764,545 C776,539 790,544 802,541 C814,539 824,544 816,549 C804,554 768,553 764,545Z"),
            Thinner = Palette.Shape("M600,553 C606,549 616,550 620,553 C616,557 604,557 600,553Z M708,556 C722,551 738,552 748,556 C736,561 718,561 708,556Z M838,537 C848,532 864,533 872,537 C864,543 846,543 838,537Z M524,532 C528,529 536,529 539,532 C536,535 528,535 524,532Z"),
            Drop = Palette.Shape("M0,-8 C3,-3 5.5,0 5.5,3.5 C5.5,7 3,9 0,9 C-3,9 -5.5,7 -5.5,3.5 C-5.5,0 -3,-3 0,-8Z");

        static GeometryGroup Water(string[] what, double[] how, double t, Geometry with)
        {
            var g = new GeometryGroup { FillRule = FillRule.Nonzero }; if (with != null) g.Children.Add(with);
            for (int i = 0; i < what.Length; i++)
            {
                double k = 1 + .09 * Math.Sin(t * 4.4 + i * 2.1);
                var one = Palette.Shape(what[i]).Clone(); one.Transform = new MatrixTransform(how[3 * i + 1], 0, .05 * Math.Sin(t * 2.7 + i * 1.3), how[3 * i + 2] * k, how[3 * i], Y - 4); g.Children.Add(one);
            }
            g.Freeze(); return g;
        }
        // in the shade on the right
        static void Solid(DrawingContext dc, Geometry g, Brush light, Brush shade)
        {
            dc.DrawGeometry(null, Rim, g); dc.DrawGeometry(shade, null, g);
            dc.PushClip(g); dc.PushTransform(new TranslateTransform(-5, 3)); dc.DrawGeometry(light, null, g); dc.Pop(); dc.Pop();
        }
        public static void Back(DrawingContext dc, double t) { Solid(dc, Water(Back2, Behind, t + 2, null), Far, Deep); Burst(dc, 846, 440, 58, t * .5 + .45, 1.1); }
        public static void Front(DrawingContext dc, double t)
        {
            dc.PushTransform(new TranslateTransform(2.5 * Math.Sin(t * 1.3), 0)); dc.DrawGeometry(Palette.Brush("#E9F9FC"), null, Patch); dc.DrawGeometry(Palette.Brush("#BDEAF4"), null, Thinner); dc.Pop();
            Burst(dc, 572, 430, 136, t * .5, 1.25);
            Solid(dc, Water(Front5, Wide, t, Mound), White, Mid);
            // it has no edge where it meets the pond
            dc.DrawGeometry(Palette.Brush("#E9F9FC"), null, Low);
        }
        public static void Fleck(DrawingContext dc, Point p, double size, double turn)
        {
            dc.PushTransform(new TranslateTransform(p.X, p.Y)); dc.PushTransform(new RotateTransform(turn)); dc.PushTransform(new ScaleTransform(size, size)); dc.DrawGeometry(White, Thin, Drop); dc.Pop(); dc.Pop(); dc.Pop();
        }
        // A handful that flies up together and fans out: large ones stay near, tiny ones go far.
        static void Burst(DrawingContext dc, double x, double y, double degrees, double round, double k)
        {
            double q = round % 1;
            for (int i = 0; i < 6; i++)
            {
                double a = (degrees + (i - 2.5) * 13 + 5 * Light.Any(i + 7)) * Math.PI / 180, far = .35 + .65 * Light.Any(i * 3 + 11), v = 330 * far;
                double vx = v * Math.Cos(a) * .55, vy = -v * Math.Sin(a), dy = vy + 420 * q; var p = new Point(x + vx * q, y + vy * q + 210 * q * q);
                if (p.Y < Y - 14) Fleck(dc, p, k * (1.35 - .95 * far) * Math.Min(1, q * 9) * (1 - .35 * q), Math.Atan2(dy, vx) * 57.3 - 90);
            }
        }
    }

    // ---- what does not move ----

    public static class Place
    {
        static Brush Fade(params object[] stops)
        {
            var g = new GradientStopCollection(); for (int i = 0; i < stops.Length; i += 2) g.Add(new GradientStop(Art.C((string)stops[i]), Convert.ToDouble(stops[i + 1])));
            var b = new LinearGradientBrush(g, 90); b.Freeze(); return b;
        }
        const double Far = 428; // where the water ends
        public static void Draw(DrawingContext dc, double w, double h, double side, double down)
        {
            dc.DrawRectangle(Fade("#4DB3EA", 0, "#86D2F3", .45, "#CBEFF8", .85, "#EFFAF6", 1), null, new Rect(0, 0, w, down + Far + 2));
            var sun = new Point(side + 700, down + 250);
            Light.Beams(dc, sun, 1000, 16, 7, 0xFFFFFF, .26); Light.Glow(dc, sun, 380, 330, 0xFFFDF0, 1);
            dc.PushTransform(new TranslateTransform(0, down));
            // clouds: the large one carries the way in
            dc.PushTransform(new TranslateTransform(side, 0)); dc.DrawGeometry(Palette.Brush("#D8F1F8"), null, Puff); dc.Pop();
            double wide = Math.Max(1, w / Scene.W); dc.PushTransform(new ScaleTransform(wide, 1));
            dc.PushTransform(new TranslateTransform(0, 14)); dc.DrawGeometry(Palette.Brush("#D5EFF6"), null, BankFar); dc.DrawGeometry(Palette.Brush("#F7FCFA"), null, Bank); dc.Pop();
            dc.DrawGeometry(Palette.Brush("#B5DEDC"), null, Hills); dc.DrawGeometry(Palette.Brush("#93CDB4"), null, Near); dc.DrawGeometry(Palette.Brush("#86C3A8"), null, Trees);
            dc.Pop();
            // water
            dc.DrawRectangle(Fade("#A5E0EA", 0, "#6CC7DF", .2, "#4BB2D3", 1), null, new Rect(0, Far, w, h));
            dc.PushTransform(new TranslateTransform(side, 0));
            dc.DrawGeometry(Palette.Brush("#8FDCEB"), null, Waves); dc.DrawGeometry(Palette.Brush("#3EA3C8"), null, Troughs); dc.DrawGeometry(Palette.Brush("#A5E6F2"), null, Glow);
            dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#A9E4F0"), 3), Rings);
            Light.Glow(dc, new Point(716, 486), 230, 150, 0xFFFFFF, .8);
            // the shore
            dc.PushTransform(new TranslateTransform(48, 0));
            dc.DrawGeometry(Palette.Brush("#E4F7FA"), null, Surf); dc.DrawGeometry(Palette.Brush("#F3DCA6"), null, Sand); dc.DrawGeometry(Palette.Brush("#9CCB62"), null, Grass);
            dc.PushClip(Grass); dc.DrawGeometry(Palette.Brush("#B6DB78"), null, GrassLit); dc.DrawGeometry(Palette.Brush("#AAD56D"), null, Sunny); dc.DrawGeometry(Palette.Brush("#8DBF56"), null, Shady); dc.DrawGeometry(Palette.Brush("#74AC47"), null, Close); dc.Pop(); dc.Pop();
            // x, y, size (below zero: the other way round), which one
            foreach (var q in new[] { new double[] { 8, 508, .62, 1 }, new double[] { 66, 511, -.55, 0 }, new double[] { 470, 561, .7, 2 }, new double[] { 512, 603, .8, 0 }, new double[] { -70, 510, -.7, 1 }, new double[] { -168, 506, .6, 0 }, new double[] { -260, 516, .8, 2 }, new double[] { -345, 506, -.7, 1 } }) Tuft(dc, q, "#7FB54B");
            foreach (var q in new[] { new double[] { 486, 580, .62 }, new double[] { 499, 590, .48 }, new double[] { 34, 520, .42 }, new double[] { -110, 528, .6 }, new double[] { -124, 538, .45 }, new double[] { -300, 548, .7 } }) Light.Blossom(dc, new Point(q[0], q[1]), q[2], q[0] * 7, true);
            // the edge of the meadow nearest to us
            foreach (var q in new[] { new double[] { 498, 640, 1.35, 1 }, new double[] { 440, 644, -1.2, 2 }, new double[] { 352, 645, 1.25, 0 }, new double[] { 268, 646, -1.1, 1 }, new double[] { 196, 647, 1.1, 2 }, new double[] { 118, 648, 1.15, 0 }, new double[] { -8, 640, -1.3, 1 }, new double[] { -92, 640, 1.4, 0 }, new double[] { -170, 644, -1.3, 2 }, new double[] { -262, 640, 1.4, 1 }, new double[] { -350, 642, -1.3, 0 }, new double[] { -440, 642, 1.3, 2 } }) Tuft(dc, q, "#659B3F");
            foreach (var q in new[] { new double[] { 468, 622, .8 }, new double[] { 398, 625, .62 }, new double[] { 312, 624, .7 }, new double[] { 232, 627, .55 }, new double[] { -44, 616, .8 }, new double[] { -104, 621, .8 }, new double[] { -396, 620, .8 } }) Light.Blossom(dc, new Point(q[0], q[1]), q[2], q[0] * 5, Light.Any((int)q[0] + 500) > .35);
            // what is close to the eye
            foreach (var q in new[] { new double[] { 636, 602, 1.0 }, new double[] { 704, 619, .8 }, new double[] { 800, 600, .72 } }) { dc.PushTransform(new MatrixTransform(q[2], 0, 0, q[2], q[0], q[1])); dc.DrawGeometry(Palette.Brush("#3FA2C6"), null, PadShade); dc.DrawGeometry(Palette.Brush("#6DB85C"), Palette.Pen(Palette.Brush("#4C8F48"), 2), Pad); dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#8FD078"), 1.8), Veins); dc.Pop(); }
            dc.PushTransform(new TranslateTransform(636, 596)); dc.DrawGeometry(Palette.Brush("#FF9FB4"), Lotus, PetalsBack); dc.DrawGeometry(Palette.Brush("#FFC4D0"), Lotus, Petals); dc.Pop();
            dc.DrawGeometry(null, Palette.Pen(Palette.Brush("#4C8F48"), 4), Stems); dc.DrawGeometry(Palette.Brush("#5FA653"), null, Leaves); dc.DrawGeometry(Palette.Brush("#9A6240"), Palette.Pen(Palette.Brush("#7B4030"), 2), Tails);
            dc.Pop(); dc.Pop();
        }
        public static void Tuft(DrawingContext dc, double[] q, string color) { dc.PushTransform(new MatrixTransform(q[2], 0, 0, Math.Abs(q[2]), q[0], q[1])); dc.DrawGeometry(Palette.Brush(color), null, Blades[(int)q[3]]); dc.Pop(); }
        static readonly Pen Lotus = Palette.Pen(Palette.Brush("#C9607C"), 1.8);
        static readonly Geometry
            Puff = Palette.Shape("M482,121 C464,121 464,99 484,99 C484,78 514,70 528,84 C540,68 568,74 570,93 C590,88 606,104 594,115 C590,120 584,121 578,121Z"),
            BankFar = Palette.Shape("M-10,404 L-10,250 C10,232 40,236 52,252 C66,214 120,206 146,232 C172,206 226,212 240,246 C262,228 300,236 310,262 C340,254 368,270 372,296 C400,290 424,304 428,326 C452,322 476,336 480,356 C500,356 520,372 524,404Z"),
            Bank = Palette.Shape("M-10,404 L-10,292 C8,272 38,272 54,288 C72,256 118,250 142,272 C166,250 214,254 230,284 C254,268 290,276 300,302 C328,294 352,308 356,330 C382,326 402,340 406,358 C428,356 446,370 450,404Z"),
            Hills = Palette.Shape("M-10,430 L-10,419 C60,415 160,415 270,418 C340,417 400,408 456,398 C510,382 570,372 625,384 C680,364 760,360 820,378 C850,370 880,374 900,380 L900,430Z"),
            Near = Palette.Shape("M500,430 C560,412 620,412 670,418 C720,400 790,398 840,410 C860,406 880,406 900,410 L900,430Z"),
            Waves = Palette.Shape("M500,446 C520,442 550,442 566,446 C550,449 520,449 500,446Z M606,440 C626,437 650,437 670,440 C650,443 620,443 606,440Z M800,444 C830,440 850,440 880,444 C850,447 830,447 800,444Z M476,474 C500,470 520,470 540,474 C520,477 500,477 476,474Z M640,590 C680,585 720,585 756,590 C720,595 680,595 640,590Z M720,616 C760,611 800,611 840,616 C800,620 760,620 720,616Z"),
            Troughs = Palette.Shape("M610,604 C650,599 690,599 720,604 C690,608 650,608 610,604Z M770,586 C800,581 840,581 868,586 C840,590 800,590 770,586Z"),
            Rings = Palette.Shape("M520,534 C560,566 640,574 712,574 C790,574 850,566 884,540 M548,556 C600,580 660,588 720,588"),
            Surf = Palette.Shape("M-2000,470 C-900,450 -100,456 120,470 C260,480 380,496 440,524 C500,552 536,592 548,640 L-2000,640Z"),
            Sand = Palette.Shape("M-2000,476 C-900,456 -100,462 118,477 C254,487 370,502 428,530 C484,556 518,596 530,640 L-2000,640Z"),
            Grass = Palette.Shape("M-2000,490 C-900,468 -100,474 112,490 C240,500 346,514 398,540 C444,562 474,600 484,640 L-2000,640Z"),
            GrassLit = Palette.Shape("M-2000,490 C-900,468 -100,474 112,490 C240,500 346,514 398,540 C410,546 422,554 430,562 C380,540 320,524 240,516 C100,502 -100,490 -2000,512Z"),
            Trees = Palette.Shape("F1 M-10,430 L-10,424 C60,420 200,421 300,424 C360,420 440,420 480,422 C520,420 550,424 580,430Z M900,430 L900,422 C880,418 860,420 840,423 C780,416 700,416 640,422 L600,430Z M456,424 C452,410 462,402 471,404 C475,394 490,395 493,405 C503,403 509,413 504,424Z M500,426 C498,418 505,413 511,415 C515,408 526,410 528,417 C535,417 538,422 536,426Z"),
            Glow = Palette.Shape("M612,556 C650,550 760,550 806,556 C770,562 650,562 612,556Z M640,572 C690,566 750,566 790,572 C740,578 690,578 640,572Z M668,588 C700,583 730,583 756,588 C730,592 700,592 668,588Z"),
            Sunny = Palette.Shape("M-420,560 C-330,545 -230,548 -170,556 C-120,562 -60,556 20,566 C60,572 40,582 -30,580 C-120,578 -200,592 -300,582 C-370,578 -430,572 -420,560Z M120,600 C170,590 250,594 330,602 C390,606 410,616 340,616 C260,616 100,614 120,600Z M260,532 C310,532 350,540 380,552 C340,552 290,546 260,532Z"),
            Shady = Palette.Shape("M-520,604 C-420,592 -300,604 -210,600 C-120,596 -60,606 10,604 C40,608 0,618 -80,616 C-200,614 -380,626 -480,616 C-520,614 -530,608 -520,604Z M-90,530 C-40,524 20,526 60,532 C40,538 -60,540 -90,530Z M396,566 C420,572 440,588 446,604 C420,600 400,584 396,566Z"),
            Close = Palette.Shape("M-2000,622 C-600,612 -480,626 -380,620 C-280,614 -200,626 -100,621 C-20,617 40,630 110,627 C190,623 260,631 330,626 C390,622 440,628 500,612 L500,700 L-2000,700Z"),
            Blade = Palette.Shape("M-10,9 C-16,2 -20,-12 -30,-20 C-18,-18 -12,-10 -9,-2 C-10,-16 -12,-26 -17,-34 C-6,-28 -2,-16 0,-4 C2,-18 6,-28 15,-36 C12,-24 10,-14 10,-3 C14,-12 20,-18 30,-20 C22,-13 18,-8 12,7 C6,12 -4,12 -10,9Z"),
            Wide = Palette.Shape("M-16,8 C-26,0 -34,-6 -44,-6 C-34,-14 -20,-10 -12,-2 C-16,-14 -16,-26 -26,-38 C-10,-32 -2,-18 -1,-5 C0,-20 8,-32 22,-40 C18,-28 14,-16 12,-4 C18,-10 28,-14 36,-12 C28,-6 22,0 17,8 C8,12 -8,12 -16,8Z"),
            Reeds = Palette.Shape("M-8,8 C-12,-6 -10,-22 -16,-40 C-6,-32 -3,-16 -2,-4 C0,-20 6,-38 14,-52 C14,-34 8,-18 7,-4 C10,-12 16,-20 26,-26 C22,-14 16,-4 12,8 C6,12 -4,12 -8,8Z"),
            Pad = Palette.Shape("M4,-4 L34,-13 C50,-8 58,0 54,8 C46,22 -44,24 -54,8 C-62,-8 -20,-20 16,-17Z"), PadShade = Palette.Shape("M-56,10 C-46,30 50,28 58,10 C50,20 -40,22 -56,10Z"), Veins = Palette.Shape("M0,0 L-34,-4 M0,2 L-28,11 M4,3 L10,14 M8,1 L38,6"),
            PetalsBack = Palette.Shape("M-26,2 C-30,-10 -28,-18 -24,-24 C-14,-20 -8,-14 -5,-6 C-8,-20 -6,-30 0,-38 C7,-30 9,-20 6,-6 C10,-14 16,-20 25,-24 C29,-16 30,-8 26,2 C16,10 -16,10 -26,2Z"), Petals = Palette.Shape("M-34,0 C-24,-8 -12,-6 -5,2 C-10,-10 -7,-20 0,-26 C8,-20 10,-10 6,2 C12,-6 24,-8 34,0 C24,12 -22,12 -34,0Z"),
            Stems = Palette.Shape("M846,640 C846,618 850,598 846,572 M864,640 C866,622 862,604 868,588 M828,640 C828,630 825,618 826,606"), Leaves = Palette.Shape("M852,640 C852,616 860,600 876,584 C873,604 870,622 868,640Z M840,640 C840,620 832,604 816,592 C820,612 823,626 823,640Z"), Tails = Palette.Shape("M839,576 C838,551 853,551 853,576 C853,582 839,582 839,576Z M861,592 C860,572 873,572 873,592 C873,597 861,597 861,592Z M820,609 C819,592 831,592 832,609 C832,613 820,613 820,609Z");
        static readonly Geometry[] Blades = { Blade, Wide, Reeds };
    }

    // ---- the name ----

    // Written by hand: every letter is one fat round stroke, so that they are all as soft as the cats.
    public static class Logo
    {
        public const double Wide = 440, High = 306;
        class Letter { public string Path, Shine, Horn; public double X, Y, Turn, Thick = 25; public bool Low; public Point? Hole; }
        static readonly Letter[] Letters =
        {
            new Letter { Path = "M2,-13 L10,-98 L45,-46 L80,-98 L88,-13", Shine = "M7,-82 L4,-52 M3.4,-43 L3.2,-41", X = 24, Y = 132, Turn = -5 },
            new Letter { Path = "M4,-47 L67,-48 C66,-69 53,-81 35,-81 C14,-81 0,-65 0,-46 C0,-26 15,-12 36,-12 C46,-12 54,-14 62,-20 M14,-126 L42,-114", Shine = "M1,-56 C4,-66 10,-73 18,-77 M12,-129 L19,-126", X = 152, Y = 126, Turn = 3, Thick = 22 },
            new Letter { Path = "M36,-81 C15,-81 0,-66 0,-46 C0,-27 15,-12 36,-12 C57,-12 72,-27 72,-46 C72,-66 57,-81 36,-81Z", Shine = "M-3,-54 C0,-68 9,-77 20,-81 M27,-83.5 L29,-84", X = 262, Y = 133, Turn = -4, Hole = new Point(36, -44) },
            new Letter { Path = "M78,-88 C70,-101 58,-106 45,-106 C17,-106 1,-86 1,-59 C1,-32 18,-13 46,-13 C61,-13 73,-19 81,-31", Shine = "M-2,-70 C0,-88 11,-103 28,-108 M36,-110 L38,-110.4", X = 18, Y = 258, Turn = -4, Low = true },
            new Letter { Path = "M3,-76 L3,-42 C3,-24 13,-13 29,-13 C45,-13 57,-24 58,-42 L58,-76", Horn = "M62,-70 C76,-66 90,-76 86,-95", Shine = "M0,-76 L0,-56 M0,-47 L0,-45", X = 131, Y = 253, Turn = 2, Low = true },
            new Letter { Path = "M3,-13 L3,-76 M3,-46 C5,-66 16,-77 32,-77 C50,-77 60,-65 60,-47 L60,-13", Shine = "M0,-76 L0,-56 M0,-47 L0,-45", X = 252, Y = 257, Turn = -2, Low = true },
            new Letter { Path = "M62,-45 C62,-65 50,-79 31,-79 C12,-79 -1,-65 -1,-46 C-1,-27 12,-13 31,-13 C50,-13 62,-26 62,-45 M63,-77 L63,-4 C63,15 51,24 34,24 C23,24 14,20 8,13", Shine = "M-4,-54 C-1,-67 7,-76 17,-80 M24,-82 L26,-82.4", X = 347, Y = 248, Turn = 4, Low = true, Hole = new Point(31, -44) },
        };
        const string EarA = "M1,-84 L6,-138 L38,-70Z", EarB = "M52,-70 L84,-138 L89,-84Z", InA = "M8,-103 L9.5,-118 L19,-103Z", InB = "M71,-103 L80.5,-118 L82,-103Z";

        static Geometry Fat(string path, double width) { return Palette.Shape(path).GetWidenedPathGeometry(Palette.Pen(Brushes.Black, width), .05, ToleranceType.Absolute); }
        static Geometry Moved(Geometry g, Letter l) { var m = new Matrix(); m.Rotate(l.Turn); m.Translate(l.X, l.Y); g = g.Clone(); g.Transform = new MatrixTransform(m); return g; }

        public static void Draw(DrawingContext dc)
        {
            var faces = Letters.Select((l, i) =>
            {
                var g = Fat(l.Path, l.Thick);
                if (l.Horn != null) g = Geometry.Combine(g, Fat(l.Horn, 15), GeometryCombineMode.Union, null);
                if (i == 0) foreach (var ear in new[] { EarA, EarB }) g = Geometry.Combine(g, Geometry.Combine(Palette.Shape(ear), Fat(ear, 9), GeometryCombineMode.Union, null), GeometryCombineMode.Union, null);
                return Moved(Geometry.Combine(g, g, GeometryCombineMode.Union, null, .05, ToleranceType.Absolute), l);
            }).ToArray();
            Brush ink = Palette.Brush("#5E3427"); const double Deep = 9;
            Action<Brush, double, double> all = (b, width, y) => { dc.PushTransform(new TranslateTransform(0, y)); foreach (var f in faces) dc.DrawGeometry(b, Palette.Pen(b, width), f); dc.Pop(); };
            all(Palette.Brush("#3D2F7FA8"), 26, Deep + 8);
            all(Palette.Brush("#FFFFFF"), 25, Deep * .5); all(Palette.Brush("#FFFFFF"), 25, 0); all(Palette.Brush("#FFFFFF"), 25, Deep);
            foreach (var l in Letters) if (l.Hole != null) dc.DrawGeometry(Palette.Brush("#FFFFFF"), null, Moved(new EllipseGeometry(l.Hole.Value, 15, 15), l)); // no speck of sky in there
            for (double y = Deep; y >= 0; y -= 3) all(ink, 13, y);
            for (int i = 0; i < faces.Length; i++)
            {
                bool low = Letters[i].Low; Brush dark = Palette.Brush(low ? "#D9534F" : "#EE9A2C");
                Action<Brush, Pen, double> one = (b, p, y) => { dc.PushTransform(new TranslateTransform(0, y)); dc.DrawGeometry(b, p, faces[i]); dc.Pop(); };
                for (double y = Deep; y >= 0; y -= 3) one(ink, Palette.Pen(ink, 11), y); // again, over the one before it
                for (double y = Deep; y > 0; y -= 3) one(dark, null, y);
                one(Palette.Brush(low ? "#FF8B7E" : "#FFD04F"), null, 0);
                // lighter where the light falls
                dc.PushClip(faces[i]); dc.PushTransform(new TranslateTransform(-3, -5)); dc.DrawGeometry(Palette.Brush(low ? "#FFA99C" : "#FFE48A"), null, faces[i]); dc.Pop(); dc.Pop();
                dc.DrawGeometry(null, Palette.Pen(Palette.Brush(low ? "#FFE3DC" : "#FFFAE0"), 4.6), Moved(Palette.Shape(Letters[i].Shine), Letters[i]));
            }
            foreach (var ear in new[] { InA, InB }) dc.DrawGeometry(Palette.Brush("#FF9C8F"), Palette.Pen(Palette.Brush("#FF9C8F"), 5), Moved(Palette.Shape(ear), Letters[0]));
        }
    }
}

// what the pull of the app does not ask of a face
public partial class Rig { public void Stare(double wide, double up) { p[Wide] = wide; v[Wide] = 0; p[LookY] = up; v[LookY] = 0; } public void TailUp() { p[Tail] = 206; v[Tail] = 0; } }
