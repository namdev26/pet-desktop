using System;
using System.Windows;
using System.Windows.Media;

// Things the cats play with.
public static class Toys
{
    public const double BallRadius = 20;
    static readonly Brush Ink = Palette.Brush("#7B4030"), Wool = new RadialGradientBrush(Art.C("#FFB3C4"), Art.C("#F07F9C")) { GradientOrigin = new Point(.35, .3) };
    static readonly Pen Edge = new Pen(Ink, 2.2), Strand = new Pen(Palette.Brush("#D9607F"), 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    static readonly Geometry Ball = new EllipseGeometry(new Point(), BallRadius, BallRadius),
        Winds = Palette.Shape("M-20,-6 C-10,-14 6,-14 16,-13 M-20,1 C-8,-9 10,-9 20,-5 M-18,8 C-6,-3 10,-4 20,2 M-7,-19 C-1,-9 -2,6 -9,18 M1,-20 C8,-8 7,8 0,20 M9,-18 C16,-6 14,8 9,18 M-14,14 C-4,5 8,5 17,10");

    // (0, 0) is where the ball touches the ground
    public static void DrawBall(DrawingContext dc, double angle, double vx, double t)
    {
        double side = vx < 0 ? 1 : -1, wave = 2.5 * Math.Sin(t * 5) * Math.Min(1, Math.Abs(vx) / 100);
        var tail = new PathGeometry(new[] { new PathFigure(new Point(side * 8, -3), new[] { new PolyBezierSegment(new[] {
            new Point(side * 24, 2), new Point(side * 26, -9 - wave), new Point(side * 36, -5), new Point(side * 43, -2 + wave), new Point(side * 46, -9), new Point(side * 54, -3) }, true) }, false) });
        dc.DrawGeometry(null, new Pen(Ink, 4.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, tail);
        dc.DrawGeometry(null, new Pen(Palette.Brush("#F58FA8"), 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, tail);
        dc.PushTransform(new TranslateTransform(0, -BallRadius));
        dc.DrawGeometry(Wool, null, Ball);
        dc.PushClip(Ball);
        dc.PushTransform(new RotateTransform(angle)); dc.DrawGeometry(null, Strand, Winds); dc.Pop();
        dc.Pop();
        dc.DrawGeometry(null, Edge, Ball);
        dc.Pop();
    }

    static readonly Brush Card = Palette.Brush("#E9BE8B"), CardDark = Palette.Brush("#B98A58"), CardLight = Palette.Brush("#F4D3A8"), Tape = Palette.Brush("#F8E6C4");
    static readonly Pen Soft = new Pen(Ink, 2.2) { LineJoin = PenLineJoin.Round };
    static readonly Geometry Inside = Palette.Shape("M-51,-46 L-44,-57 L44,-57 L51,-46 L48,-20 L-48,-20Z"),
        FrontSide = Palette.Shape("M-51,-46 L51,-46 L48.5,-3 C48.4,-1 47,0 45,0 L-45,0 C-47,0 -48.4,-1 -48.5,-3Z"),
        FlapL = Palette.Shape("M-51,-46 L-69,-36 C-70,-35 -70,-33 -69,-32 L-65,-26 L-50,-34Z"), FlapR = Palette.Shape("M51,-46 L69,-36 C70,-35 70,-33 69,-32 L65,-26 L50,-34Z"),
        PawPrint = Palette.Shape("M0,-1 C5,-1 8,4 6,7.5 C4,10 2,8.4 0,8.4 C-2,8.4 -4,10 -6,7.5 C-8,4 -5,-1 0,-1Z M-9,-3 a2.4,3.2 -20 1 0 .1,0Z M-3.4,-8 a2.5,3.4 0 1 0 .1,0Z M3.4,-8 a2.5,3.4 0 1 0 .1,0Z M9,-3 a2.4,3.2 20 1 0 .1,0Z"),
        OnRim = Palette.Shape("M-7.5,-3 C-7.5,-9.5 7.5,-9.5 7.5,-3 L7.5,4 C7.5,10 -7.5,10 -7.5,4Z");

    public static void DrawBoxBack(DrawingContext dc)
    {
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(45, 90, 60, 50)), null, new Point(0, 0), 62, 6);
        dc.DrawGeometry(CardDark, Soft, Inside);
    }

    // paws: how much the front paws of a cat inside show on the rim, 0 to 1
    public static void DrawBoxFront(DrawingContext dc, double paws, Brush fur)
    {
        dc.DrawGeometry(Card, Soft, FrontSide);
        dc.DrawRectangle(Tape, null, new Rect(-7, -44.8, 14, 15));
        dc.PushTransform(new TranslateTransform(28, -17)); dc.DrawGeometry(CardDark, null, PawPrint); dc.Pop();
        dc.DrawGeometry(CardLight, Soft, FlapL); dc.DrawGeometry(CardLight, Soft, FlapR);
        dc.PushOpacity(paws);
        foreach (double x in new[] { -20.0, 22 })
        {
            dc.PushTransform(new TranslateTransform(x, -45 + 5 * (1 - paws)));
            dc.DrawGeometry(fur, Soft, OnRim);
            dc.Pop();
        }
        dc.Pop();
    }

    static readonly Geometry FishBody = Palette.Shape("M-24,-11 C-18,-22 0,-23 13,-12 C5,-1 -16,0 -24,-11Z"), FishTail = Palette.Shape("M12,-12 C17,-14 20,-19 26,-20 C23,-14 23,-9 26,-3 C20,-4 17,-9 12,-12Z"),
        FishHead = Palette.Shape("M-24,-11 C-21,-17 -16,-19.5 -10,-20 C-7,-14 -7,-8 -10,-3 C-16,-4 -21,-6 -24,-11Z"), Bones = Palette.Shape("M-9,-11.5 L13,-12 M-4,-17 L-3,-6 M2,-17 L3,-7 M7.5,-15.5 L8.5,-8.5"),
        Fin = Palette.Shape("M-4,-20 C0,-27 6,-25 8,-17Z");
    static readonly Brush Scales = new LinearGradientBrush(Art.C("#7FC4E8"), Art.C("#E4F5FC"), 90), Dark = Palette.Brush("#43201A");
    static readonly Pen Bone = new Pen(Palette.Brush("#FFF8EC"), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
        BoneEdge = new Pen(Ink, 5.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    // eaten: 0 is a whole fish, 1 is only head, bones and tail
    public static void DrawFish(DrawingContext dc, double eaten)
    {
        dc.DrawGeometry(null, BoneEdge, Bones);
        dc.DrawGeometry(null, Bone, Bones);
        dc.PushClip(new RectangleGeometry(new Rect(-30, -30, Math.Max(0, 46 - 28 * eaten), 32)));
        if (eaten < 1) { dc.DrawGeometry(Scales, Soft, Fin); dc.DrawGeometry(Scales, Soft, FishBody); }
        dc.Pop();
        dc.DrawGeometry(Scales, Soft, FishTail);
        dc.DrawGeometry(Scales, Soft, FishHead);
        dc.DrawEllipse(Dark, null, new Point(-16, -13), 1.9, 2.3);
    }

    public static void Draw(DrawingContext dc, Thing t)
    {
        if (t.Kind == Kind.Ball) DrawBall(dc, t.Angle, t.VX, t.Age);
        else if (t.Kind == Kind.Fish)
        {
            dc.PushOpacity(Math.Max(0, Math.Min(1, 5 - t.Fade)));
            dc.PushTransform(new ScaleTransform(1.3, 1.3));
            DrawFish(dc, t.Eaten);
            dc.Pop(); dc.Pop();
        }
        else if (t.User == null || t.User.Mood != Mood.Box) { DrawBoxBack(dc); DrawBoxFront(dc, 0, Card); } // a cat inside draws the box around itself
    }

    static readonly Pen BubbleEdge = new Pen(Ink, 1.6) { LineJoin = PenLineJoin.Round };
    public const double Tail = 8;

    // (0, 0) is the tip of the tail, which points down at the cat. shift moves the bubble sideways over it.
    public static void DrawBubble(DrawingContext dc, FormattedText f, double shift)
    {
        double w = f.Width + 20, h = f.Height + 8;
        var tail = new PathGeometry(new[] { new PathFigure(new Point(-5, -Tail - 2), new[] { new PolyLineSegment(new[] { new Point(6, -Tail - 2), new Point(0, 0) }, true) }, true) });
        dc.DrawGeometry(Brushes.White, BubbleEdge, Geometry.Combine(new RectangleGeometry(new Rect(shift - w / 2, -Tail - h, w, h), 10, 10), tail, GeometryCombineMode.Union, null));
        dc.DrawText(f, new Point(shift - f.Width / 2, -Tail - h + 4));
    }

    static readonly Brush NoteYellow = Palette.Brush("#FFE37D"), NoteBright = Palette.Brush("#FFEFAE"), NoteRed = Palette.Brush("#D6453D"), NoteShade = new SolidColorBrush(Color.FromArgb(70, 40, 20, 10));
    static readonly Pen NoteEdge = new Pen(Ink, 3) { LineJoin = PenLineJoin.Round };

    public static void NoteText(Note note, out FormattedText title, out FormattedText text, out FormattedText hint)
    {
        title = Rig.Words((note.Who == null ? "NHẮC NÈ!" : note.Who.ToUpper() + " NHẮN") + "  " + note.Time, 14); title.SetForegroundBrush(NoteRed);
        text = Rig.Words(note.Text, 21); text.MaxTextWidth = 330; text.LineHeight = 28;
        text.MaxTextWidth = Math.Ceiling(text.Width) + 1; text.TextAlignment = TextAlignment.Center;
        hint = Rig.Words("bấm để tắt", 12); hint.SetFontWeight(FontWeights.Normal);
    }
    public static Size NoteSize(FormattedText title, FormattedText text, FormattedText hint)
    {
        return new Size(Math.Max(text.Width, Math.Max(title.Width, hint.Width)) + 40, title.Height + text.Height + hint.Height + 28);
    }

    // like DrawBubble: (0, 0) is the tip of the tail
    public static void DrawNote(DrawingContext dc, FormattedText title, FormattedText text, FormattedText hint, double shift, bool over)
    {
        var size = NoteSize(title, text, hint);
        double left = shift - size.Width / 2, top = -Tail - 4 - size.Height;
        var tail = new PathGeometry(new[] { new PathFigure(new Point(-9, -Tail - 7), new[] { new PolyLineSegment(new[] { new Point(11, -Tail - 7), new Point(0, 0) }, true) }, true) });
        var shape = Geometry.Combine(new RectangleGeometry(new Rect(left, top, size.Width, size.Height), 16, 16), tail, GeometryCombineMode.Union, null);
        dc.PushTransform(new TranslateTransform(3, 4)); dc.DrawGeometry(NoteShade, null, shape); dc.Pop();
        dc.DrawGeometry(over ? NoteBright : NoteYellow, NoteEdge, shape);
        double y = top + 10;
        dc.DrawText(title, new Point(shift - title.Width / 2, y)); y += title.Height + 4;
        dc.DrawText(text, new Point(shift - text.MaxTextWidth / 2, y)); y += text.Height + 4;
        dc.PushOpacity(.75); dc.DrawText(hint, new Point(shift - hint.Width / 2, y)); dc.Pop();
    }

    // A photo from a friend. It stands on (0, 0), its cat looks over the top edge.
    const double Rim = 10;
    static readonly Brush Paper = Palette.Brush("#FFFDF8"), PaperBright = Palette.Brush("#FFF3D6"), Hidden = Palette.Brush("#F3DFC4");
    public static void PhotoText(Note note, out FormattedText title, out FormattedText text)
    {
        title = Rig.Words((note.Who + "  " + note.Time).ToUpper(), 12); title.SetForegroundBrush(NoteRed);
        text = Rig.Words(note.Text, 14); text.MaxTextWidth = Math.Max(170, note.Picture.Width); text.MaxLineCount = 2; text.Trimming = TextTrimming.CharacterEllipsis;
        text.MaxTextWidth = Math.Ceiling(text.Width) + 1; text.TextAlignment = TextAlignment.Center;
    }
    // paws: how far they reach down from the top edge
    public static Size PhotoSize(Note note, FormattedText title, FormattedText text, double paws)
    {
        return new Size(Math.Max(110, Math.Max(note.Picture.Width, Math.Max(title.Width, text.MaxTextWidth))) + 2 * Rim, paws + note.Picture.Height + title.Height + text.Height + 16);
    }
    // covered: only its back, somebody else may be watching the screen
    public static void DrawPhoto(DrawingContext dc, Note note, FormattedText title, FormattedText text, double shift, bool over, bool covered, double paws)
    {
        var size = PhotoSize(note, title, text, paws);
        var all = new Rect(shift - size.Width / 2, -size.Height, size.Width, size.Height);
        dc.PushTransform(new TranslateTransform(3, 4)); dc.DrawRoundedRectangle(NoteShade, null, all, 7, 7); dc.Pop();
        dc.DrawRoundedRectangle(over ? PaperBright : Paper, NoteEdge, all, 7, 7);
        double y = all.Top + paws;
        var spot = new Rect(shift - note.Picture.Width / 2, y, note.Picture.Width, note.Picture.Height); y += spot.Height + 4;
        if (covered) { spot = new Rect(all.Left + Rim, spot.Y, all.Width - 2 * Rim, spot.Height); dc.DrawRectangle(Hidden, null, spot); var camera = Rig.Words("📷", Math.Min(44, spot.Height * .6)); dc.DrawText(camera, new Point(shift - camera.Width / 2, spot.Y + (spot.Height - camera.Height) / 2)); }
        else dc.DrawImage(note.Picture, spot);
        dc.DrawText(text, new Point(shift - text.MaxTextWidth / 2, y)); y += text.Height + 2;
        dc.DrawText(title, new Point(shift - title.Width / 2, y));
    }

    public static FormattedText BubbleText(string words)
    {
        var f = Rig.Words(words, 13);
        f.MaxTextWidth = 210; f.MaxLineCount = 3; f.Trimming = TextTrimming.CharacterEllipsis;
        return f;
    }

    // Three claw marks, and a bit of the screen that comes loose and falls. age in seconds, done after 1.6.
    public static void DrawMess(DrawingContext dc, ImageSource bit, double width, double height, double age, double spin)
    {
        dc.PushOpacity(Math.Max(0, 1 - age / 1.6));
        for (int i = -1; i <= 1; i++)
        {
            double x = i * 9, end = Math.Min(1, age * 9 - (i + 1) * .3);
            if (end > 0) dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(x + 4, 2), new Point(x + 4 - 8 * end, 2 + 24 * end));
        }
        dc.Pop();
        double fall = Math.Max(0, age - .12);
        dc.PushOpacity(Math.Max(0, Math.Min(1, 2.6 - age * 1.7)));
        dc.PushTransform(new TranslateTransform(spin * 18 * fall, 5 + height / 2 + 190 * fall * fall));
        dc.PushTransform(new RotateTransform(spin * 95 * fall));
        dc.PushClip(new RectangleGeometry(new Rect(-width / 2, -height / 2, width, height), 5, 5));
        dc.DrawImage(bit, new Rect(-width / 2, -height / 2, width, height));
        dc.Pop();
        dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), 1.2), new Rect(-width / 2, -height / 2, width, height), 5, 5);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}
