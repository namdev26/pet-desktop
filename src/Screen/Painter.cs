using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Draws the pictures on threads of its own, so a slow computer shows fewer poses but the mouse and the movement
// never wait for them. Pictures that come back again and again, like the steps of a walk, are drawn once and kept.
static class Painter
{
    [StructLayout(LayoutKind.Sequential)] public struct XY { public int X, Y; public XY(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, XPels, YPels, Used, Important, Colors; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, IntPtr sameplace, ref XY size, IntPtr source, ref XY from, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, int usage, out IntPtr bits, IntPtr section, int offset);

    public class Job { public Drawing Picture; public string Key; public XY Size; }

    public static readonly int Hands = Math.Max(1, Math.Min(3, Environment.ProcessorCount / 4)); // how many draw at the same time
    const long Room = 40 << 20; // bytes for kept pictures
    static readonly Queue<Overlay> waiting = new Queue<Overlay>(); // also the lock for InHand and busy
    static readonly Dictionary<string, IntPtr> kept = new Dictionary<string, IntPtr>(); // also the lock for the pictures in it: only one hand at a time can show one
    static long used;
    static double busy;
    static readonly double Tick = 1.0 / Stopwatch.Frequency;

    public static double Busy { get { lock (waiting) return busy; } } // seconds of work so far, of all hands together

    public static bool Has(string key) { lock (kept) return kept.ContainsKey(key); }

    public static void Add(Overlay o)
    {
        lock (waiting) { if (!o.InHand && !waiting.Contains(o)) waiting.Enqueue(o); Monitor.Pulse(waiting); }
    }

    // The pictures of the old size or coat are of no more use.
    public static void Forget()
    {
        lock (kept) { foreach (var old in kept.Values) DeleteObject(old); kept.Clear(); used = 0; }
    }

    public static void Run()
    {
        var hand = new Hand();
        try
        {
            for (; ; )
            {
                Overlay o;
                lock (waiting) { while (waiting.Count == 0) Monitor.Wait(waiting); o = waiting.Dequeue(); o.InHand = true; }
                long begin = Stopwatch.GetTimestamp();
                try { hand.Paint(o); }
                finally
                {
                    // one window is never in two hands, or an older pose could come out last
                    lock (waiting)
                    {
                        busy += (Stopwatch.GetTimestamp() - begin) * Tick;
                        o.InHand = false;
                        if (o.HasJob) { waiting.Enqueue(o); Monitor.Pulse(waiting); }
                    }
                }
            }
        }
        finally { hand.Drop(); }
    }

    class Hand
    {
        readonly IntPtr memory = CreateCompatibleDC(IntPtr.Zero);
        readonly DrawingVisual visual = new DrawingVisual();
        RenderTargetBitmap canvas;
        IntPtr sheet, bits;
        XY size;

        public void Drop() { if (sheet != IntPtr.Zero) DeleteObject(sheet); DeleteDC(memory); }

        public void Paint(Overlay o)
        {
            Job job = o.TakeJob();
            if (job == null) return;
            o.Done();
            if (job.Key != null)
                lock (kept)
                {
                    IntPtr picture;
                    if (kept.TryGetValue(job.Key, out picture)) { Show(o, picture, job.Size); return; }
                }
            if (job.Picture == null) return; // was kept when it was asked for, and thrown out since
            if (canvas == null || size.X != job.Size.X || size.Y != job.Size.Y)
            {
                size = job.Size;
                canvas = new RenderTargetBitmap(size.X, size.Y, 96 * Program.Scale, 96 * Program.Scale, PixelFormats.Pbgra32);
                if (sheet != IntPtr.Zero) DeleteObject(sheet);
                sheet = Sheet(out bits);
            }
            using (var dc = visual.RenderOpen()) dc.DrawDrawing(job.Picture);
            canvas.Clear();
            canvas.Render(visual);
            int bytes = size.X * size.Y * 4;
            if (job.Key != null)
                lock (kept)
                    if (used < Room && !kept.ContainsKey(job.Key))
                    {
                        IntPtr to, picture = Sheet(out to);
                        canvas.CopyPixels(Int32Rect.Empty, to, bytes, size.X * 4);
                        kept[job.Key] = picture; used += bytes;
                        Show(o, picture, size);
                        return;
                    }
            canvas.CopyPixels(Int32Rect.Empty, bits, bytes, size.X * 4);
            Show(o, sheet, size);
        }

        void Show(Overlay o, IntPtr picture, XY size)
        {
            IntPtr before = SelectObject(memory, picture);
            var from = new XY();
            var blend = new Blend { Alpha = 255, Format = 1 };
            UpdateLayeredWindow(o.Window, IntPtr.Zero, IntPtr.Zero, ref size, memory, ref from, 0, ref blend, 2); // fails harmlessly when the window is gone
            SelectObject(memory, before);
        }

        IntPtr Sheet(out IntPtr bits)
        {
            var info = new BitmapInfo { Size = 40, Width = size.X, Height = -size.Y, Planes = 1, Bits = 32 };
            return CreateDIBSection(memory, ref info, 0, out bits, IntPtr.Zero, 0);
        }
    }
}
