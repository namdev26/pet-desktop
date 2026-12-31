using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using D = System.Drawing;
using F = System.Windows.Forms;

// The icon next to the clock with its menu, the window of the app, and hiding everything.
static partial class Program
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    static F.ContextMenuStrip menu;
    static F.ToolStripItem toggle, ballItem, boxItem;

    static D.Icon MakeTray(Application app)
    {
        D.Icon icon;
        using (var file = typeof(Program).Assembly.GetManifestResourceStream("cat.ico")) icon = new D.Icon(file, 32, 32);
        menu = new F.ContextMenuStrip();
        menu.Items.Add("Quản lý mèo").Click += delegate { ShowManager(); };
        menu.Items.Add("Thả cá").Click += delegate { DropFish(); };
        menu.Items.Add("Giờ giấc và lời nhắc").Click += delegate { OpenPage(Tab.Hours); };
        ballItem = menu.Items.Add(BallText);
        ballItem.Click += delegate { Toggle(Kind.Ball); };
        boxItem = menu.Items.Add(BoxText);
        boxItem.Click += delegate { Toggle(Kind.Box); };
        menu.Items.Add("Gọi mây mưa").Click += delegate { Weather.Call(); };
        toggle = menu.Items.Add("Giấu mèo");
        toggle.Click += delegate { ToggleHidden(); };
        menu.Items.Add("Thoát").Click += delegate { Quit(); };
        var tray = new F.NotifyIcon { Icon = icon, Text = "Mèo cưng", ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += delegate { ShowManager(); };
        app.Exit += delegate { tray.Dispose(); };

        return icon;
    }

    public static void ShowMenu()
    {
        Popup(menu);
    }

    public static void Popup(F.ContextMenuStrip menu)
    {
        SetForegroundWindow(menu.Handle); // without this the menu stays open when you click elsewhere
        menu.Show(F.Cursor.Position);
    }

    static void ShowManager()
    {
        manager.Show();
        manager.WindowState = WindowState.Normal;
        manager.Activate();
    }

    public static void OpenPage(Tab page) { ShowManager(); manager.Open(page); }

    public static void ShowFriends() { OpenPage(Tab.Friends); }
    public static void ShowCloset() { OpenPage(Tab.Closet); }

    public static void Edit(Coat c) { manager.Edit(c); }
    public static void Dress(Coat c) { manager.Edit(c, true); }
    public static void ShowPost(string id) { OpenPage(Tab.Feed); manager.ShowPost(id); }
    public static void Visit(string friend) { manager.Visit(friend); }

    public static Coat EditNew()
    {
        var c = Coat.New(new Random(), Coats);
        AddCoat(c);
        Edit(c);
        return c;
    }

    public static void AskWho() { manager.AskWho(); }

    public static void ShowState() { if (manager != null) manager.Sync(); }

    public static void ToggleHidden()
    {
        hidden = !hidden;
        toggle.Text = hidden ? "Hiện mèo" : "Giấu mèo";
        ShowOrHide();
        manager.Sync();
    }

    static void ShowOrHide()
    {
        foreach (var c in Everyone.Concat<Overlay>(messes).Concat(things).Where(c => !c.IsDisposed).ToList()) c.Visible = !hidden && !away && !(c is CatWindow && ((CatWindow)c).Mind.Out);
        foreach (var c in Everyone) c.Quiet();
    }
}
