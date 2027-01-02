using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

// The little drawings on the buttons, all with the same round line, in a square of 24.
class OldIcon : FrameworkElement
{
    // a fill and what is filled with it, "" for lines only
    static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>
    {
        { "feed", new[] { "#FFFFFF", "M4,5.5 h16 v13 h-16Z", "", "M7.5,9.5 h4 v4 h-4Z M14.5,9.5 h2.5 M14.5,13.5 h2.5 M7.5,16 h9.5" } },
        { "friends", new[] { "#FF9CA8", "M12,20 C5,15.3 3,12 3,8.9 C3,6.2 5,4.5 7.2,4.5 c2,0 3.7,1.1 4.8,3 c1.1,-1.9 2.8,-3 4.8,-3 C19,4.5 21,6.2 21,8.9 c0,3.1 -2,6.4 -9,11.1Z" } },
        { "fish", new[] { "#9AD0EE", "M3,12 c4,-6 10.5,-6 13.5,-1.8 L21,7 l-1,5 l1,5 l-4.5,-3.2 C13.5,18 7,18 3,12Z", "", "M8,11 v.1" } },
        { "closet", new[] { "#C9B2F0", "M8,4 c1.3,2.3 6.7,2.3 8,0 l5.5,3.3 L19.2,12 L17,11 v9 H7 v-9 l-2.2,1 l-2.3,-4.7Z" } },
        { "gear", new[] { "#FFFFFF", "M9,12 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0Z", "", "M12,3 v3 M12,18 v3 M3,12 h3 M18,12 h3 M5.6,5.6 l2.1,2.1 M16.3,16.3 l2.1,2.1 M18.4,5.6 l-2.1,2.1 M7.7,16.3 l-2.1,2.1" } },
        { "bell", new[] { "#FFD766", "M6,16.5 V11 a6,6 0 0 1 12,0 v5.5 l1.5,1.5 h-15Z", "", "M10,20.5 h4" } },
        { "talk", new[] { "#FFFFFF", "M4,5 h16 v11 h-8 l-4.5,4 V16 H4Z" } },
        { "gift", new[] { "#FFC2CC", "M4,10 h16 v10 h-16Z", "#FFFFFF", "M3,7 h18 v3 h-18Z", "", "M12,7 v13 M12,7 C9,2 5.5,5 8.5,7 M12,7 c3,-5 6.5,-2 3.5,0" } },
        { "poke", new[] { "#FFE3B8", "M9,20 c-3,-3 -4.5,-5 -4,-6 c.5,-1 2,-.5 3,.8 V6 a1.6,1.6 0 0 1 3.2,0 v5 l5,1.2 c2,.5 2.3,2 2,4 L17.5,20Z" } },
        { "house", new[] { "#BFE3B4", "M4,11 L12,4 l8,7 v9 H4Z", "", "M10,20 v-5 h4 v5" } },
        { "camera", new[] { "#BFE0F7", "M3,8 h4 l2,-3 h6 l2,3 h4 v11 H3Z", "#FFFFFF", "M8.6,13 a3.4,3.4 0 1 0 6.8,0 a3.4,3.4 0 1 0 -6.8,0Z" } },
        { "eye", new[] { "#FFFFFF", "M2.5,12 C6,6.5 18,6.5 21.5,12 C18,17.5 6,17.5 2.5,12Z", "#5A3A30", "M10,12 a2,2 0 1 0 4,0 a2,2 0 1 0 -4,0Z" } },
        { "hidden", new[] { "", "M2.5,10 c3.5,5 15.5,5 19,0 M6,13.5 L4.5,16 M12,14.5 V17 M18,13.5 l1.5,2.5" } },
        { "pencil", new[] { "#FFD766", "M4,20 l1,-5 L16,4 l4,4 L9,19Z" } },
        { "star", new[] { "#FFD766", "M12,3.5 l2.6,5.4 l5.9,.8 l-4.3,4.1 l1.1,5.9 L12,16.8 L6.700,19.7 l1.1,-5.9 L3.500,9.7 l5.9,-.8Z" } },
        { "star off", new[] { "#FFFFFF", "M12,3.5 l2.6,5.4 l5.9,.8 l-4.3,4.1 l1.1,5.9 L12,16.8 L6.700,19.7 l1.1,-5.9 L3.500,9.7 l5.9,-.8Z" } },
        { "cloud", new[] { "#C3CCDA", "M6.500,14 c-4.500,0 -4.500,-5.400 -.7,-5.700 C6,3.500 13,3 14.500,6.900 C19.300,5.300 22.300,9 20.500,12.200 C19.600,13.700 18,14 16.800,14Z", "", "M9.500,9.700 v.1 M15.500,9.700 v.1 M11.500,11.300 c.6,.5 1.400,.5 2,0", "~#5FA5D8", "M8,17 l-1,2.500 M12.500,17 l-1,2.500 M17,17 l-1,2.500" } },
        { "paw", new[] { "#FFC2CC", "M12,12.6 c3,0 6.2,2.9 5.3,5.6 c-.9,2.5 -3.5,1.4 -5.3,1.4 c-1.800,0 -4.4,1.1 -5.3,-1.4 c-.9,-2.7 2.3,-5.6 5.3,-5.6Z M9.400,4.600 a2,2.7 0 1 0 .1,0Z M14.600,4.600 a2,2.7 0 1 0 .1,0Z M4.300,9 a1.9,2.5 -20 1 0 .1,0Z M19.700,9 a1.9,2.5 20 1 0 .1,0Z" } },
    };
    static readonly Pen Line = Palette.Pen(Palette.Brush("#5A3A30"), 1.8);

    readonly string[] parts; readonly double size; readonly Brush fill;
    // fill: instead of the first colour, for a paw in the colour of a cat
    public OldIcon(string name, double size, Brush fill = null)
    {
        parts = All[name]; this.size = size; this.fill = fill;
        Width = Height = size; VerticalAlignment = VerticalAlignment.Center;
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(size / 24, size / 24));
        for (int i = 0; i < parts.Length; i += 2)
        {
            bool line = parts[i].StartsWith("~");
            dc.DrawGeometry(i == 0 && fill != null ? fill : parts[i] == "" || line ? null : Palette.Brush(parts[i]), line ? Palette.Pen(Palette.Brush(parts[i].Substring(1)), 1.8) : Line, Palette.Shape(parts[i + 1]));
        }
        dc.Pop();
    }
}
