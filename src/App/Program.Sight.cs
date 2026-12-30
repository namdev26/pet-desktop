using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using D = System.Drawing;
using F = System.Windows.Forms;

// Looks for places to stand on, on a thread of its own.
static partial class Program
{
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Bounds r);
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);
    static volatile D.Rectangle[] spots = new D.Rectangle[0]; // where the own windows are, they are not to be stood on

    static Ledge[] Floors()
    {
        return F.Screen.AllScreens.Select(s => new Ledge(s.WorkingArea.Left / scale, s.WorkingArea.Right / scale, s.WorkingArea.Bottom / scale)).ToArray();
    }

    static void Watch()
    {
        var eyes = new Eyes();
        var input = new LastInput { Size = 8 };
        int began = Environment.TickCount - 60000, rest = 0;
        Ledge[] seen = null; Bounds where = new Bounds();
        for (; ; )
        {
            // Looking costs everyone a little smoothness. Windows hardly change by themselves,
            // so look after the user did something, and otherwise only now and then.
            int now = Environment.TickCount;
            GetLastInputInfo(ref input);
            bool busy = input.Time - (began - 1500) > 0;
            int state;
            bool full = SHQueryUserNotificationState(out state) == 0 && (state == 2 || state == 3 || state == 4) || Scenes.Meeting; // a full screen app, game or presentation, or a call
            if (full != away) { away = full; Application.Current.Dispatcher.BeginInvoke(new Action(ShowOrHide)); }
            Bounds front;
            GetWindowRect(GetForegroundWindow(), out front);
            if (!front.Equals(where)) { where = front; rest = 0; } // another window, or it was moved
            // Someone who types changes the picture all the time but not what one can stand on, so rest when the last look found nothing new.
            if (hidden || away || spots.Length == 0 || now - began < (busy ? rest : 8000)) { Thread.Sleep(200); continue; }
            began = now;
            var next = new World { Floors = Floors(), Old = World.Ledges };
            try
            {
                eyes.Pause = Strain;
                next.Ledges = eyes.Look(F.SystemInformation.VirtualScreen, () => spots).Where(Usable)
                    .Select(l => new Ledge(l.X1 / scale, l.X2 / scale, l.Y / scale)).ToArray();
                rest = seen != null && seen.SequenceEqual(next.Ledges) ? 3000 : 0;
                seen = next.Ledges;
            }
            catch (Win32Exception) { Thread.Sleep(900); } // lock screen or a UAC prompt: nothing to see, the cats drop to the floor
            World = next;
        }
    }

    // Not where a cat's head would leave the screen, and not in or right above the taskbar.
    static bool Usable(Ledge l)
    {
        var a = F.Screen.FromPoint(new D.Point((int)(l.X1 + l.X2) / 2, (int)l.Y)).WorkingArea;
        return l.Y > a.Top + 135 * Brain.Size * scale && l.Y < a.Bottom - 30 * scale;
    }
}
