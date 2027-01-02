using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using F = System.Windows.Forms;

static partial class Program
{
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();

    public static volatile World World = new World();
    static volatile bool hidden, away; // by the user, because of a full screen app
    public static bool Hidden { get { return hidden; } }
    public static bool Away { get { return hidden || away; } }
    static double scale = 1;
    public static double Scale { get { return scale; } }
    static readonly Random rnd = new Random();
    static readonly Stopwatch clock = Stopwatch.StartNew();
    public static double Now { get { return clock.Elapsed.TotalSeconds; } }
    static Manager manager;

    public static Point Mouse { get { var p = F.Cursor.Position; return new Point(p.X / scale, p.Y / scale); } }

    public static void Quit() { Application.Current.Shutdown(); }

    public static void SaveNotes() { Saves.Write(Saves.Notes, Scenes.Office.SaveNotes()); }
    public static void SaveOffice() { Saves.Write(Saves.Office, Scenes.Office.ToString()); }

    [STAThread]
    static void Main()
    {
        AppDomain.CurrentDomain.UnhandledException += (o, e) => Trouble.Fatal(e.ExceptionObject as Exception);
        try { Updater.WaitForOld(Environment.GetCommandLineArgs()); Start(); }
        catch (Exception e) { Trouble.Fatal(e); }
    }

    // Not inlined into Main: when something this needs is missing, Main must still be able to say so.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Start()
    {
        bool first, fresh;
        using (var again = new EventWaitHandle(false, EventResetMode.AutoReset, "MeoCung.DesktopPets", out first))
        using (var heard = new EventWaitHandle(false, EventResetMode.AutoReset, "MeoCung.DesktopPets.Heard", out fresh))
        {
            if (first) { Run(again, heard); return; }
            // already running: ask that copy to come forward with its window
            AllowSetForegroundWindow(-1);
            again.Set();
            if (heard.WaitOne(4000)) return;
        }
        // It does not answer: it hangs, or it is an older version.
        if (MessageBox.Show("Đang có một bản Mèo cưng khác chạy. Tắt nó và mở bản này?", "Mèo cưng", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName)) if (p.Id != me) { p.Kill(); p.WaitForExit(3000); }
        Process.Start(typeof(Program).Assembly.Location);
    }

    static void Run(EventWaitHandle again, EventWaitHandle heard)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // only the small manager window is left to WPF, not worth the memory of a graphics device
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (o, e) => { Trouble.Note("window", e.Exception); e.Handled = Trouble.Bearable(); };
        // creating any window makes the process DPI aware, only then is the scale right
        using (var probe = new HwndSource(new HwndSourceParameters("probe", 1, 1) { WindowStyle = 0 }))
            scale = probe.CompositionTarget.TransformToDevice.M11;
        LoadSettings();
        LookForNews(app);
        app.Exit += delegate { Account.Stop(); Guests.Cloud.Stop(); };

        var icon = MakeTray(app);
        for (int i = 0; i < Painter.Hands; i++) new Thread(() => Trouble.Guard("painter", Painter.Run)) { IsBackground = true }.Start();
        Thread.CurrentThread.Priority = ThreadPriority.AboveNormal; // answers the mouse and moves the cats, a millisecond of work at a time
        manager = new Manager { Icon = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()) };
        for (int i = 0; i < Counts.Length; i++) Fill(i);
        ShowManager();
        ThreadPool.RegisterWaitForSingleObject(again, delegate { heard.Set(); app.Dispatcher.BeginInvoke(new Action(ShowManager)); }, null, -1, false);
        Chat.Noticed = (moment, message, place) => app.Dispatcher.BeginInvoke(new Action(() => Tease(moment, message, place)));
        var claude = new ClaudeLog { Noticed = Chat.Noticed };
        new Thread(() => Trouble.Guard("claude log", () => claude.Run(Chat, ClaudeLog.Home))) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        new Thread(() => Trouble.Guard("chat", Chat.Run)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        new Thread(() => Trouble.Guard("eyes", Watch)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();

        // Another thread waits for the screen refresh and asks for one frame at a time, so clicks always get their turn.
        new Thread(() =>
        {
            for (; ; )
            {
                if (DwmFlush() != 0) Thread.Sleep(15);
                if ((hidden || away) && !manager.Showing) Thread.Sleep(100);
                refreshed = clock.Elapsed.TotalSeconds;
                try { app.Dispatcher.Invoke(new Action(Frame), DispatcherPriority.Input); }
                catch (OperationCanceledException) { return; } // the app is closing
            }
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
        app.Run();
    }

    static void LoadSettings()
    {
        World = new World { Floors = Floors() };
        LoadHerd();
        Brain.Size = Herd.ParseSize(Saves.Read(Saves.Size));
        string chat = Saves.Read(Saves.Chat); // teasing, reading. Reading is off until the user asks for it.
        Chat.Teasing = !chat.StartsWith("0");
        Chat.Reading = chat.EndsWith("1") && chat.Length > 1;

        Scenes.Office = Office.Parse(Saves.Read(Saves.Office));
        Scenes.Office.LoadNotes(Saves.Read(Saves.Notes));
        Scenes.Start();
        Account.Load();
        Feed.Load(Saves.Read(Saves.Feed));
        Guests.Load(Saves.Read(Saves.Friends), Saves.Open(Saves.Secret));
        Fishing.Load(Saves.Read(Saves.Fish));
    }

    static void LookForNews(Application app)
    {
        Updater.Start();
        // looks for a new version by itself only for those who are online anyway
        bool told = false;
        Updater.Blocked = why => app.Dispatcher.BeginInvoke(new Action(() => MessageBox.Show("Windows không cho ghi vào thư mục đang để app:\n" + Path.GetDirectoryName(typeof(Program).Assembly.Location) + "\n\nBấm Tắt hẳn, chuyển MeoCung.exe sang thư mục khác (ví dụ Downloads), mở lại rồi bấm Cập nhật. Mèo và bạn bè vẫn còn nguyên.\n\n" + why, "Mèo cưng")));
        Updater.Changed = () => app.Dispatcher.BeginInvoke(new Action(() =>
        {
            manager.Sync();
            if (Updater.Ready && !told && !manager.IsActive) { told = true; Scenes.Remind("Có bản mới nè! Mở app, vào Cài đặt bấm Cập nhật nha"); }
        }));
        var news = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        news.Tick += delegate { if (!Guests.Online || Updater.Ready) return; news.Interval = TimeSpan.FromHours(4); Updater.Check(); };
        news.Start();
    }
}
