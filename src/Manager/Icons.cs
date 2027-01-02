using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

// The pictures on the buttons, in a square of 64, all with the same brown line.
class Icon : FrameworkElement
{
    // fill | line | its width | path | matrix. Nothing for what is not there
    static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>
    {
        { "cam", new[] { "#F2938F|#7B4030|3.2|M7,22 q0,-5 5,-5 h8 l4,-7 h16 l4,7 h8 q5,0 5,5 v25 q0,5 -5,5 h-40 q-5,0 -5,-5Z", "#DB6F70|||M8.600,40 h46.800 v7 q0,3.400 -3.400,3.400 h-40 q-3.400,0 -3.400,-3.400Z", "#FFFFFF|#7B4030|3.2|M20,34 a12,12 0 1 0 24,0 a12,12 0 1 0 -24,0Z", "#5FAFD6|#7B4030|3.2|M25.5,34 a6.5,6.5 0 1 0 13,0 a6.5,6.5 0 1 0 -13,0Z", "#FFF3C4|||M46.3,24 a2.2,2.2 0 1 0 4.4,0 a2.2,2.2 0 1 0 -4.4,0Z" } },
        { "house", new[] { "#FFF0CF|#7B4030|3.2|M13,30 v22 q0,3 3,3 h32 q3,0 3,-3 v-22Z", "#F0925A|#7B4030|3.2|M5,32 L13,8 L23,17 h18 L51,8 L59,32 Z", "#8A5238|#7B4030|3.2|M24,55 v-9 a8,8 0 0 1 16,0 v9Z", "#7B4030|||M29.4,26 a2.6,2.6 0 1 0 5.2,0 a2.6,2.6 0 1 0 -5.2,0Z" } },
        { "shirt", new[] { "|#7B4030|3.2|M32,13 v-3 a4,4 0 1 1 4,-4", "#8D7BD0|#7B4030|3.2|M22,16 q10,8 20,0 l15,9 l-6,12 l-7,-3 v19 q0,3 -3,3 h-18 q-3,0 -3,-3 v-19 l-7,3 l-6,-12Z", "|#6A58AE|3|M21.500,42 h21 M21.500,48 h21", "#FFD766|||M32,26.500 l1.800,3.700 l4,.5 l-3,2.800 l.8,4 l-3.600,-2 l-3.600,2 l.8,-4 l-3,-2.800 l4,-.5Z" } },
        { "bell", new[] { "#FFCF4A|#7B4030|3.2|M14,45 q5,-5 5,-17 a13,13 0 0 1 26,0 q0,12 5,17Z", "#C98A2C|#7B4030|3.2|M26,46 a6,6 0 0 0 12,0", "|#FFF0B8|3.500|M25,27 q.5,-6 5,-7.500" } },
        { "gear", new[] { "#B9C4CC|#7B4030|3.2|M28,8 h8 l1.500,7 l5,2 l6,-4 l5.500,5.500 l-4,6 l2,5 l7,1.500 v8 l-7,1.500 l-2,5 l4,6 l-5.500,5.500 l-6,-4 l-5,2 l-1.500,7 h-8 l-1.500,-7 l-5,-2 l-6,4 l-5.500,-5.500 l4,-6 l-2,-5 l-7,-1.500 v-8 l7,-1.500 l2,-5 l-4,-6 l5.500,-5.500 l6,4 l5,-2Z|0.89,0,0,0.89,3.5,3", "#FFFFFF|#7B4030|3.2|M24,33 a8,8 0 1 0 16,0 a8,8 0 1 0 -16,0Z" } },
        { "eye", new[] { "#FFFFFF|#7B4030|3.2|M5,33 q27,-34 54,0 q-27,30 -54,0Z", "#6DB85C|#7B4030|3.2|M22.5,32 a9.5,9.5 0 1 0 19,0 a9.5,9.5 0 1 0 -19,0Z", "#43201A|||M29,32 a3,7 0 1 0 6,0 a3,7 0 1 0 -6,0Z" } },
        { "clock", new[] { "|#7B4030|3.2|M15,54 l5,-7 M49,54 l-5,-7", "#E8837F|#7B4030|3.2|M10,14 a7,7 0 1 0 14,0 a7,7 0 1 0 -14,0Z", "#E8837F|#7B4030|3.2|M40,14 a7,7 0 1 0 14,0 a7,7 0 1 0 -14,0Z", "#FFFFFF|#7B4030|3.2|M12,33 a20,20 0 1 0 40,0 a20,20 0 1 0 -40,0Z", "|#7B4030|3.2|M32,21 v12 l-8,4" } },
        { "paw", new[] { "#E8758A|||M12,12.6 c3,0 6.2,2.9 5.3,5.6 c-.9,2.5 -3.5,1.4 -5.3,1.4 c-1.8,0 -4.4,1.1 -5.3,-1.4 c-.9,-2.7 2.3,-5.6 5.3,-5.6Z M9.4,4.6 a2,2.7 0 1 0 .1,0Z M14.6,4.6 a2,2.7 0 1 0 .1,0Z M4.3,9 a1.9,2.5 -20 1 0 .1,0Z M19.7,9 a1.9,2.5 20 1 0 .1,0Z|2.67,0,0,2.67,0,0" } },
        { "talk", new[] { "#FFFFFF|#7B4030|3.2|M8,12 h48 v32 h-24 l-13,12 v-12 h-11Z", "#7B4030|||M18.4,28 a2.6,2.6 0 1 0 5.2,0 a2.6,2.6 0 1 0 -5.2,0Z", "#7B4030|||M29.4,28 a2.6,2.6 0 1 0 5.2,0 a2.6,2.6 0 1 0 -5.2,0Z", "#7B4030|||M40.4,28 a2.6,2.6 0 1 0 5.2,0 a2.6,2.6 0 1 0 -5.2,0Z" } },
        { "shop", new[] { "#FFF0CF|#7B4030|3.2|M10,28 h44 v25 q0,3 -3,3 h-38 q-3,0 -3,-3Z", "#8A5238|#7B4030|3.2|M17,36 h13 v20 h-13Z", "#BFE6F5|#7B4030|3.2|M36,36 h12 v10 h-12Z", "#FFFFFF|#7B4030|3.2|M12,9 h40 l7,16 a6.700,6.700 0 0 1 -13.500,0 a6.700,6.700 0 0 1 -13.500,0 a6.700,6.700 0 0 1 -13.500,0 a6.700,6.700 0 0 1 -13.500,0Z", "#E5534F|#7B4030|3.2|M12,9 h10 l-3.500,16 a6.700,6.700 0 0 1 -13.500,0Z M32,9 h10 l3.500,16 a6.700,6.700 0 0 1 -13.500,0Z" } },
        { "next", new[] { "#FFCF4A|#7B4030|3.2|M5,32 a27,27 0 1 0 54,0 a27,27 0 1 0 -54,0Z", "|#7B4030|7|M26,19 l14,13 l-14,13" } },
        { "glasses", new[] { "#BFE6F5|#7B4030|3.2|M7,35 a11,11 0 1 0 22,0 a11,11 0 1 0 -22,0Z", "#BFE6F5|#7B4030|3.2|M35,35 a11,11 0 1 0 22,0 a11,11 0 1 0 -22,0Z", "|#7B4030|3.2|M29,33 q3,-3 6,0 M7,33 l-3,-8 M57,33 l3,-8" } },
        { "hide", new[] { "|#7B4030|5|M8,22 q24,32 48,0", "|#7B4030|4.5|M15,33 l-6,8 M26,39 l-3,10 M38,39 l3,10 M49,33 l6,8" } },
        { "brush", new[] { "#E7B36B|#7B4030|3.2|M36,30 L54,8 q5,-3 5,3 L42,36Z", "#C9D3DA|#7B4030|3.2|M33,28 l11,10 l-5,6 l-11,-10Z", "#F7B267|#7B4030|3.2|M28,34 l11,10 q-4,14 -32,12 q9,-4 9,-11 q2,-10 12,-11Z" } },
        { "pause", new[] { "#FFCF4A|#7B4030|3.2|M5,32 a27,27 0 1 0 54,0 a27,27 0 1 0 -54,0Z", "|#7B4030|7|M24,21 v22 M40,21 v22" } },
        { "flip", new[] { "#FFFFFF|#7B4030|3.2|M5,32 a27,27 0 1 0 54,0 a27,27 0 1 0 -54,0Z", "|#7B4030|5|M17,26 h28 l-7,-7 M47,39 h-28 l7,7" } },
        { "check", new[] { "#6DB85C|#7B4030|3.2|M7,32 a25,25 0 1 0 50,0 a25,25 0 1 0 -50,0Z", "|#FFFFFF|7|M20,33 l8,9 l16,-19" } },
        { "hidecat", new[] { "#FFFFFF|#7B4030|3.2|M6,36 C6,24 7,14 10,6 L23,15 q9,-3 18,0 L54,6 C57,14 58,24 58,36 C58,50 47,56 32,56 C17,56 6,50 6,36Z", "#F7B267|||M6,36 C6,24 7,14 10,6 L23,15 q3,-1 6,-1 q-4,20 -22,29 q-1,-3 -1,-7Z", "|#7B4030|3.2|M6,36 C6,24 7,14 10,6 L23,15 q9,-3 18,0 L54,6 C57,14 58,24 58,36 C58,50 47,56 32,56 C17,56 6,50 6,36Z", "|#7B4030|3.2|M17,35 q4,4 8,0 M39,35 q4,4 8,0 M29,43 q3,3 6,0", "#DB3F4A|#FFFFFF|3|M36,49 a13,13 0 1 0 26,0 a13,13 0 1 0 -26,0Z", "|#FFFFFF|5|M43,49 h12" } },
        { "gift", new[] { "#F2938F|#7B4030|3.2|M10,28 h44 v25 q0,3 -3,3 h-38 q-3,0 -3,-3Z", "#E5534F|#7B4030|3.2|M6,18 h52 v11 h-52Z", "#FFD766|#7B4030|3.2|M27,18 h10 v38 h-10Z", "#FFD766|#7B4030|3.2|M32,18 c-4,-14 -19,-13 -17,-5 c1,5 11,5 17,5 c6,0 16,0 17,-5 c2,-8 -13,-9 -17,5Z" } },
        { "poke", new[] { "#FFE3C2|#7B4030|3.2|M6,26 h24 a5.500,5.500 0 0 1 0,11 h2 q14,-3 14,4 v8 q0,7 -8,7 h-12 q-7,0 -9,-7 l-2,-12 h-9 a5.500,5.500 0 0 1 0,-11Z|-1,0,0,1,62,0", "|#7B4030|3.2|M12,8 l3,8 M4,17 l7,4 M22,6 v8" } },
        { "pen", new[] { "#FFCF4A|#7B4030|3.2|M12,42 L42,12 q4,-4 8,0 l3,3 q4,4 0,8 L23,53 L9,56Z", "#FFE9CF|#7B4030|3.2|M12,42 L23,53 L9,56Z", "|#7B4030|3.2|M38,16 l11,11" } },
        { "star", new[] { "#FFCF4A|#7B4030|3.2|M32,6 l8,17 l18,2.500 l-13.500,12.500 l3.500,18 l-16,-9 l-16,9 l3.500,-18 l-13.500,-12.500 l18,-2.500Z" } },
        { "sun", new[] { "|#7B4030|4.500|M32,4 v8 M32,52 v8 M4,32 h8 M52,32 h8 M12,12 l6,6 M46,46 l6,6 M52,12 l-6,6 M18,46 l-6,6", "#FFCF4A|#7B4030|3.2|M18,32 a14,14 0 1 0 28,0 a14,14 0 1 0 -28,0Z" } },
        { "moon", new[] { "#8D9BE0|#7B4030|3.2|M40,7 a26,26 0 1 0 17,34 a21,21 0 0 1 -17,-34Z" } },
        { "plus", new[] { "#6DB85C|#7B4030|3.2|M7,32 a25,25 0 1 0 50,0 a25,25 0 1 0 -50,0Z", "|#FFFFFF|7|M32,20 v24 M20,32 h24" } },
        { "less", new[] { "#FFFFFF|#7B4030|3.2|M7,32 a25,25 0 1 0 50,0 a25,25 0 1 0 -50,0Z", "|#7B4030|7|M20,32 h24" } },
        { "more", new[] { "#FFFFFF|#7B4030|3.2|M7,32 a25,25 0 1 0 50,0 a25,25 0 1 0 -50,0Z", "|#7B4030|7|M32,20 v24 M20,32 h24" } },
        { "no", new[] { "#FFFFFF|#7B4030|3.2|M7,32 a25,25 0 1 0 50,0 a25,25 0 1 0 -50,0Z", "|#7B4030|7|M23,23 l18,18 M41,23 l-18,18" } },
        { "horn", new[] { "#C9D3DA|#7B4030|3.2|M14,38 l5,17 h9 l-4,-16", "#F0925A|#7B4030|3.2|M8,24 h14 L48,10 v42 L22,39 h-14 q-3,0 -3,-3 v-9 q0,-3 3,-3Z", "|#7B4030|7|M48,10 v42", "|#7B4030|3.2|M55,24 q5,7 0,14" } },
        { "copy", new[] { "#FFFFFF|#7B4030|3.2|M22,8 h30 v36 h-30Z", "#FFE58A|#7B4030|3.2|M11,20 h30 v36 h-30Z", "|#7B4030|3.2|M18,31 h16 M18,40 h16" } },
        { "sound", new[] { "#6FB7DB|#7B4030|3.2|M8,24 h12 l15,-13 v42 l-15,-13 h-12Z", "|#7B4030|3.2|M43,24 q6,8 0,16 M50,17 q11,15 0,30" } },
        { "keys", new[] { "#FFFFFF|#7B4030|3.2|M5,18 h54 v30 h-54Z", "|#7B4030|5|M14,27 h1 M25,27 h1 M36,27 h1 M47,27 h1 M14,35 h1 M49,35 h1 M22,39 h20" } },
        { "echo", new[] { "#FFFFFF|#7B4030|3.2|M5,9 h34 v22 h-18 l-8,8 v-8 h-8Z", "#FFCF4A|#7B4030|3.2|M25,29 h34 v22 h-8 v8 l-8,-8 h-18Z" } },
        { "mask", new[] { "#5A4A7A|#7B4030|3.2|M5,23 q14,-10 27,-1 q13,-9 27,1 q1,23 -14,23 q-8,0 -13,-9 q-5,9 -13,9 q-15,0 -14,-23Z", "#FFFFFF|||M13,30 a6,4.5 0 1 0 12,0 a6,4.5 0 1 0 -12,0Z", "#FFFFFF|||M39,30 a6,4.5 0 1 0 12,0 a6,4.5 0 1 0 -12,0Z" } },
        { "new", new[] { "#E3A96A|#7B4030|3.2|M9,26 h46 v26 q0,3 -3,3 h-40 q-3,0 -3,-3Z", "|#7B4030|11|M32,5 v25 M22,21 l10,10 l10,-10", "|#6DB85C|5|M32,5 v25 M22,21 l10,10 l10,-10" } },
        { "off", new[] { "#E5534F|#7B4030|3.2|M9,34 a23,23 0 1 0 46,0 a23,23 0 1 0 -46,0Z", "|#FFFFFF|5.500|M32,15 v16 M23,23 a14,14 0 1 0 18,0" } },
        { "unfriend", new[] { "#FFE3C2|#7B4030|3.2|M15,21 a11,11 0 1 0 22,0 a11,11 0 1 0 -22,0Z", "#6FB7DB|#7B4030|3.2|M5,54 q1,-19 21,-19 q20,0 21,19Z", "#DB3F4A|#7B4030|3.2|M35,42 a13,13 0 1 0 26,0 a13,13 0 1 0 -26,0Z", "|#FFFFFF|5|M42,42 h12" } },
        { "leave", new[] { "#C98350|#7B4030|3.2|M10,7 h30 v50 h-30Z", "#E3A673|#7B4030|3.2|M10,7 l17,7 v50 l-17,-7Z", "|#7B4030|10|M36,33 h22 M50,24 l9,9 l-9,9", "|#DB3F4A|4.500|M36,33 h22 M50,24 l9,9 l-9,9" } },
        { "user", new[] { "#FFE3C2|#7B4030|3.2|M20,21 a12,12 0 1 0 24,0 a12,12 0 1 0 -24,0Z", "#6FB7DB|#7B4030|3.2|M9,56 q1,-20 23,-20 q22,0 23,20Z" } },
        { "cat0", new[] { "#B7B9CB|#7B4030|3.2|M6,36 C6,24 7,14 10,6 L23,15 q9,-3 18,0 L54,6 C57,14 58,24 58,36 C58,50 47,56 32,56 C17,56 6,50 6,36Z" } },
        { "back", new[] { "#FFCF4A|#7B4030|3.2|M5,32 a27,27 0 1 0 54,0 a27,27 0 1 0 -54,0Z", "|#7B4030|7|M38,19 l-14,13 l14,13" } },
        { "bin", new[] { "#C9D3DA|#7B4030|3.2|M14,20 h36 l-4,36 h-28Z", "|#7B4030|3.2|M9,20 h46 M25,20 v-8 h14 v8 M26,30 v17 M38,30 v17" } },
        { "pic", new[] { "#8CCBE6|#7B4030|3.2|M7,11 h50 v42 h-50Z", "#8FC25A|||M9,51 v-10 l14,-14 l13,13 l7,-6 l12,11 v6Z", "|#7B4030|3.2|M7,11 h50 v42 h-50Z", "#FFCF4A|||M40.5,22 a4.5,4.5 0 1 0 9,0 a4.5,4.5 0 1 0 -9,0Z" } },
        { "play", new[] { "#6DB85C|#7B4030|3.2|M5,32 a27,27 0 1 0 54,0 a27,27 0 1 0 -54,0Z", "#FFFFFF|||M26,20 v24 l19,-12Z" } },
        { "food", new[] { "#E5534F|#7B4030|3.2|M8,32 h48 q-2,22 -24,22 q-22,0 -24,-22Z", "#FFFFFF|#7B4030|3.2|M12,32 q4,-12 14,-9 q8,-9 17,0 q8,-1 9,9Z", "|#7B4030|3.2|M36,20 L52,5 M43,22 L58,10" } },
        { "bag", new[] { "#E9736F|#7B4030|3.2|M12,24 h40 l4,32 h-48Z", "|#7B4030|3.2|M22,24 v-6 a10,10 0 0 1 20,0 v6" } },
        { "pay", new[] { "#8FCB7B|#7B4030|3.2|M6,18 h52 v30 h-52Z", "#FFE58A|#7B4030|3.2|M24,33 a8,8 0 1 0 16,0 a8,8 0 1 0 -16,0Z" } },
        { "crown", new[] { "#FFCF4A|#7B4030|3.2|M10,50 L6,20 L20,32 L32,10 L44,32 L58,20 L54,50Z" } },
        { "work", new[] { "#8CCBE6|#7B4030|3.2|M8,10 h48 v32 h-48Z", "#C9D3DA|#7B4030|3.2|M3,46 h58 v8 h-58Z" } },
        { "photos", new[] { "#FFFFFF|#7B4030|3.2|M8,10 h38 v42 h-38Z|0.9877,-0.1564,0.1564,0.9877,-9.3237,7.0624", "#8CCBE6|||M13,15 h28 v25 h-28Z|0.9877,-0.1564,0.1564,0.9877,-9.3237,7.0624", "#8FC25A|||M13,40 v-7 q8,-8 14,-1 q6,-6 14,1 v7Z|0.9877,-0.1564,0.1564,0.9877,-9.3237,7.0624", "#FFFFFF|#7B4030|3.2|M32,14 h34 v40 h-34Z|0.9848,0.1736,-0.1736,0.9848,1.6637,-6.1659", "#F7B267|||M37,19 h24 v23 h-24Z|0.9848,0.1736,-0.1736,0.9848,1.6637,-6.1659", "#FFF3D6|||M43,31 a6,6 0 1 0 12,0 a6,6 0 1 0 -12,0Z|0.9848,0.1736,-0.1736,0.9848,1.6637,-6.1659" } },
        { "rod", new[] { "|#7B4030|8|M6,58 Q26,30 62,8", "|#D08B4F|3|M6,58 Q26,30 62,8", "|#7B4030|2|M62,8 v18" } },
        { "dice", new[] { "#FFFFFF|#7B4030|3.2|M10,18 L32,7 L54,18 V46 L32,57 L10,46Z", "|#7B4030|3.2|M10,18 L32,29 L54,18 M32,29 V57", "#7B4030|||M28.5,18 a3.5,3.5 0 1 0 7,0 a3.5,3.5 0 1 0 -7,0Z", "#7B4030|||M15,32 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0Z", "#7B4030|||M21,44 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0Z", "#7B4030|||M40,38 a3,3 0 1 0 6,0 a3,3 0 1 0 -6,0Z" } },
        { "patch", new[] { "#FFFFFF|#7B4030|3.2|M6,32 a26,26 0 1 0 52,0 a26,26 0 1 0 -52,0Z", "#F7B267|#7B4030|3.2|M14,14 q20,-8 18,10 q-4,14 -25,8Z M38,40 q16,-10 18,2 q-6,14 -18,12Z" } },
    };
    static readonly Dictionary<string, Drawing> drawn = new Dictionary<string, Drawing>();

    public static Drawing Of(string name, Brush fill = null) // fill: for the last of its shapes
    {
        Drawing kept; if (fill == null && drawn.TryGetValue(name, out kept)) return kept;
        var all = new DrawingGroup();
        for (int i = 0; i < All[name].Length; i++)
        {
            var p = All[name][i].Split('|'); var g = Palette.Shape(p[3]);
            if (p.Length > 4) { g = g.Clone(); g.Transform = new MatrixTransform(Matrix.Parse(p[4])); }
            all.Children.Add(new GeometryDrawing(i == All[name].Length - 1 && fill != null ? fill : p[0] == "" ? null : Palette.Brush(p[0]), p[1] == "" ? null : Palette.Pen(Palette.Brush(p[1]), double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)), g));
        }
        all.Freeze(); if (fill == null) drawn[name] = all;
        return all;
    }

    // Like a sticker: with a white edge and a little shadow, so that it stands out on any ground. wide: of the edge, in the units of the drawing
    public static Drawing Edged(Drawing d, double wide)
    {
        var edge = new DrawingGroup(); Flat(d, Matrix.Identity, (g, pen, filled) => edge.Children.Add(new GeometryDrawing(filled ? Brushes.White : null, Palette.Pen(Brushes.White, pen + 2 * wide), g)));
        var shade = new DrawingGroup { Opacity = .3, Transform = new TranslateTransform(0, wide) }; Flat(d, Matrix.Identity, (g, pen, filled) => shade.Children.Add(new GeometryDrawing(filled ? Ui.Ink : null, Palette.Pen(Ui.Ink, pen + 2 * wide), g)));
        var all = new DrawingGroup(); all.Children.Add(shade); all.Children.Add(edge); all.Children.Add(d); all.Freeze(); return all;
    }
    static void Flat(Drawing d, Matrix m, Action<Geometry, double, bool> each)
    {
        var group = d as DrawingGroup; var one = d as GeometryDrawing;
        if (group != null && group.ClipGeometry == null && group.Opacity > .5) { if (group.Transform != null) m = Matrix.Multiply(group.Transform.Value, m); foreach (var c in group.Children) Flat(c, m, each); }
        if (one == null) return;
        var g = one.Geometry.Clone(); g.Transform = new MatrixTransform(Matrix.Multiply(g.Transform.Value, m)); each(g, one.Pen == null ? 0 : one.Pen.Thickness * Math.Sqrt(Math.Abs(m.Determinant)), one.Brush != null);
    }

    readonly Drawing what; readonly double zoom;
    public Icon(string name, double size, bool edge = false, Brush fill = null) { what = Of(name, fill); zoom = size / 64; if (edge) { what = Edged(what, 1.8 / zoom); CacheMode = Ui.Once; } Width = Height = size; }
    protected override void OnRender(DrawingContext dc) { dc.PushTransform(new ScaleTransform(zoom, zoom)); dc.DrawDrawing(what); dc.Pop(); }
}

// Anything that can be drawn, fitted into the space there is for it.
class Drawn : FrameworkElement
{
    readonly Drawing what; readonly double turn;
    public Drawn(Action<DrawingContext> draw, double width, double height, bool edge = false, double turn = 0)
    {
        var d = new DrawingGroup(); using (var on = d.Open()) draw(on);
        what = d; if (edge) { what = Icon.Edged(d, 1.8 * Math.Max(d.Bounds.Width / width, d.Bounds.Height / height)); CacheMode = Ui.Once; } this.turn = turn;
        Width = width; Height = height;
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); var b = what.Bounds; if (b.IsEmpty) return;
        double z = Math.Min(Width / b.Width, Height / b.Height); var m = new Matrix(z, 0, 0, z, Width / 2 - z * (b.X + b.Width / 2), Height / 2 - z * (b.Y + b.Height / 2)); m.RotateAt(turn, Width / 2, Height / 2);
        dc.PushTransform(new MatrixTransform(m)); dc.DrawDrawing(what); dc.Pop();
    }
    public static Drawn Toy(Kind kind, double width, double height, bool edge = false, double turn = 0) { return new Drawn(dc => Toys.Draw(dc, new Thing(kind) { VX = 1, Angle = 20 }), width, height, edge, turn); }
    public static Drawn Fish(Species s, double width, double height, bool edge = false) { return new Drawn(dc => s.Draw(dc), width, height, edge); }
}
