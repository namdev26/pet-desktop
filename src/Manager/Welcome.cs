using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The first thing to see: the cats at the lake, one of them fishing, and above them the way in.
class Welcome : Grid
{
    public Action SignIn = delegate { }, Offline = delegate { }, Cancel = delegate { }, Update = delegate { };
    bool waiting; string problem;
    public bool Waiting { get { return waiting; } set { waiting = value; Show(); } }
    public string Problem { get { return problem; } set { problem = value; Show(); } } // for the user, or null
    public bool Fresh { set { update.Visibility = Ui.See(value); } } // there is a new version

    readonly Canvas stage = new Canvas { Width = Manager.W, Height = Manager.H, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center }; readonly Cast cast = new Cast(); readonly TranslateTransform bob = new TranslateTransform(); double t;
    readonly Button enter, offline, stop, update; readonly Border wait, small; readonly TextBlock note = Ui.Wrapped("", 17);

    public Welcome()
    {
        ClipToBounds = true; var behind = new Backdrop(); behind.Show("way in", Paint); Children.Add(behind); Children.Add(stage); SizeChanged += (s, e) => { double k = Manager.Fit(e.NewSize); stage.LayoutTransform = new ScaleTransform(k, k); };

        Ui.Stand(stage, cast.Add(Art.Coats[1], 1.15, Mood.Sit, Prop.None), 1.15, 195, 568); Ui.Stand(stage, cast.Add(Art.Coats[4], 1.08, Mood.Groom, Prop.None), 1.08, 334, 622); Ui.Stand(stage, cast.Add(Guests.MyCoat, 1.47, Mood.Sit, Prop.Rod), 1.47, 533, 620);
        Action<string, Brush, Brush, double, bool> draw = (shape, fill, line, thick, moves) => stage.Children.Add(new System.Windows.Shapes.Path { Data = Palette.Shape(shape), Fill = fill, Stroke = line, StrokeThickness = thick, RenderTransform = moves ? bob : Transform.Identity });
        draw("M661,474 Q830,450 940,536", null, Brushes.White, 2, false); draw("M916,541 a24,6 0 1 0 48,0 a24,6 0 1 0 -48,0Z", null, Brushes.White, 2, false); draw("M932,535 a8,8 0 1 0 16,0 a8,8 0 1 0 -16,0Z", Palette.Brush("#E0463F"), Ui.Line, 2.6, true);
        foreach (UIElement e in stage.Children) e.IsHitTestVisible = false;

        Ui.Put(stage, new Ui.Num("Mèo cưng", 88), 520, 50, .5);
        var label = Ui.Text("Đăng nhập bằng Google", 24); enter = Ui.Go("", "Đăng nhập bằng Google", () => SignIn()); enter.Background = Brushes.White; enter.Content = Ui.Row(13, new Image { Source = G(), Width = 30, Height = 30 }, label); enter.Width = 352; enter.Height = 70; Ui.Put(stage, enter, 520, 190, .5);
        // not a button: there is nothing to do here but wait
        wait = Ui.Panel(Ui.Text("Đang chờ bạn đăng nhập trên trình duyệt...", 19)); wait.Padding = new Thickness(24, 15, 24, 18); Ui.Put(stage, wait, 520, 190, .5);
        note.TextAlignment = TextAlignment.Center; note.MaxWidth = 520; AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite); small = new Border { Child = note, CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 1, 12, 4) };
        offline = Ui.Go("Chơi offline", "Chơi offline", () => Offline(), 18); stop = Ui.Go("Huỷ", "Huỷ đăng nhập", () => Cancel(), 18); var low = new Grid { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Center }; low.Children.Add(offline); low.Children.Add(stop);
        small.HorizontalAlignment = HorizontalAlignment.Center; var under = new StackPanel(); under.Children.Add(small); under.Children.Add(low); Ui.Put(stage, under, 520, 268, .5);

        var all = new Grid(); all.Children.Add(new Icon("new", 50, true)); var red = Ui.Badge(); ((TextBlock)red.Child).Text = "!"; red.Visibility = Visibility.Visible; red.Margin = new Thickness(0, -8, -10, 0); all.Children.Add(red); update = Ui.Thing(all, "Cập nhật app", () => Update(), "Có bản mới, bấm để cập nhật"); Ui.Put(stage, update, 956, 24); Fresh = false;
        KeyDown += (s, e) => { if (e.Key == Key.Escape && waiting) { e.Handled = true; Cancel(); } };
        Show();
    }

    void Show()
    {
        bool here = enter.IsFocused || stop.IsFocused; // one takes the place of the other, also for the keyboard
        enter.Visibility = offline.Visibility = small.Visibility = Ui.See(!waiting); wait.Visibility = stop.Visibility = Ui.See(waiting);
        bool wrong = !waiting && !string.IsNullOrEmpty(problem);
        note.Text = wrong ? problem : "Không lấy email hay ảnh của bạn"; note.Foreground = wrong ? Ui.Bad : Palette.Brush("#2F5D73"); small.Background = wrong ? Brushes.White : Brushes.Transparent;
        AutomationProperties.SetHelpText(enter, note.Text); // read out with the button when it gets the focus back
        if (here) (waiting ? stop : enter).Focus();
    }

    // while it waits for the browser the float does what it does before a bite
    public void Tick(double dt) { cast.Tick(dt); t += dt; bob.Y = 1.6 * Math.Sin(t * 2.6) + (waiting ? 7 * Math.Pow(Math.Max(0, Math.Sin(t * 1.3)), 12) : 0); }

    static void Paint(DrawingContext dc, Rect all) { double wide = Math.Max(2210, all.Width * 1.15); Backdrop.Shore(dc, all, wide, 520 - .525 * wide, 0); }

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
            double wide = Math.Max(1, w / 880); dc.PushTransform(new ScaleTransform(wide, 1));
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
}
