using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using D = System.Drawing;
using F = System.Windows.Forms;

// What the user puts out for them, and what they break.
static partial class Program
{
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

    static readonly List<ThingWindow> things = new List<ThingWindow>();
    static readonly List<MessWindow> messes = new List<MessWindow>();
    public static bool IsOut(Kind kind) { return things.Any(t => t.Thing.Kind == kind); }

    // The ball and the box: out, or put away again.
    public static void Toggle(Kind kind)
    {
        var out_ = things.FirstOrDefault(t => t.Thing.Kind == kind);
        if (out_ != null) PutAway(out_);
        else Drop(kind);
        ballItem.Text = BallText; boxItem.Text = BoxText;
        manager.Sync();
    }

    public static string BallText { get { return IsOut(Kind.Ball) ? "Cất cuộn len" : "Thả cuộn len"; } }
    public static string BoxText { get { return IsOut(Kind.Box) ? "Cất thùng giấy" : "Đặt thùng giấy"; } }
    public static void DropFish() { if (things.Count(t => t.Thing.Kind == Kind.Fish) < 8) Drop(Kind.Fish); }

    static void Drop(Kind kind)
    {
        if (hidden) ToggleHidden();
        var area = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        var t = new Thing(kind) { X = (area.X + area.Width * (.2 + .6 * rnd.NextDouble())) / scale, Y = (area.Y + 60) / scale, VX = kind == Kind.Box ? 0 : rnd.Next(2) * 600 - 300 };
        var window = new ThingWindow(t);
        things.Add(window);
        Brain.Things.Add(t);
        window.Show();
        foreach (var c in Brain.Cats) c.Notice(kind == Kind.Fish ? "Cá kìa!" : kind == Kind.Ball ? "Len kìa!" : "Thùng!!!");
    }

    static void PutAway(ThingWindow t)
    {
        things.Remove(t);
        Brain.Things.Remove(t.Thing);
        if (t.Thing.User != null) { t.Thing.User.Drop(); }
        t.Close();
    }

    // A cat clawed at (x, y): copy the bit of screen under its paw and let the copy fall.
    public static void Knock(Point at)
    {
        if (hidden) return;
        int w = (int)(64 * scale), h = (int)(24 * scale);
        using (var b = new D.Bitmap(w, h, D.Imaging.PixelFormat.Format32bppRgb))
        {
            try { using (var g = D.Graphics.FromImage(b)) g.CopyFromScreen((int)(at.X * scale) - w / 2, (int)(at.Y * scale) + 6, 0, 0, b.Size); }
            catch (Win32Exception) { return; } // the screen is locked
            IntPtr copy = b.GetHbitmap();
            var bit = Imaging.CreateBitmapSourceFromHBitmap(copy, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            DeleteObject(copy);
            var mess = new MessWindow(at, bit, rnd.Next(2) * 2 - 1);
            messes.Add(mess);
            mess.Show();
        }
    }
}
