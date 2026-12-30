using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using F = System.Windows.Forms;

// The cats of friends on this screen, and what goes back and forth between the friends.
static class Guests
{
    const int Most = 10; // on the screen at once, to stay smooth

    class Guest { public CatWindow Window; public string Id, Line, Name, Status; public int Sign = 1, Caught; public double LeavingSince = -1; } // Sign: see Fishing.Sign

    public static Cloud Cloud;
    public static bool Online, Quiet, Mute; // Quiet: friends see only online or offline. Mute: no meow, no purr
    public static string MyName = "", MyCat = "";
    public static readonly HashSet<string> Unpinned = new HashSet<string>(); // friends whose cat should not run about here
    public static Action Changed = delegate { }; // for the page
    public static DateTime WentHome = DateTime.MinValue;

    static readonly List<Guest> guests = new List<Guest>();
    static readonly Random rnd = new Random();
    static readonly Dictionary<string, double> sent = new Dictionary<string, double>();

    public static IEnumerable<CatWindow> Windows { get { return guests.Select(g => g.Window); } }

    // ---- settings ----

    public static void Load(string settings, string secret)
    {
        foreach (var line in settings.Split('\n'))
        {
            int i = line.IndexOf(' '); if (i < 0) continue;
            string key = line.Substring(0, i), value = line.Substring(i + 1).Trim();
            if (key == "online") Online = value == "1";
            if (key == "quiet") Quiet = value == "1";
            if (key == "mute") Mute = value == "1";
            if (key == "name") MyName = value;
            if (key == "cat") MyCat = value;
            if (key == "hide") foreach (var id in value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) Unpinned.Add(id);
        }
        string open = "";
        try { if (secret != "") open = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret), null, DataProtectionScope.CurrentUser)); }
        catch (CryptographicException e) { Trouble.Note("identity", e); } // from another computer or user: start as someone new
        catch (FormatException e) { Trouble.Note("identity", e); }

        var ui = Dispatcher.CurrentDispatcher;
        Cloud = new Cloud(open)
        {
            Keep = s => Program.SaveFriendSecret(Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser))),
            Changed = () => ui.BeginInvoke(new Action(() => { Sync(); Changed(); Program.ShowState(); })),
            Arrived = l => ui.BeginInvoke(new Action(() => Open(l))),
            Refused = () => ui.BeginInvoke(new Action(() => Scenes.Remind("Ảnh chưa gửi được, server từ chối"))),
            Trouble = (where, e) => { if (!(e is System.Net.WebException)) Trouble.Note("friends " + where, e); },
        };
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += delegate { if (Online) Tell(); if (Online || guests.Count > 0) { Sync(); Program.ShowState(); } }; // offline: until the last guest has left
        t.Start();
        if (Online && Cloud.Ready) { Tell(); Cloud.Start(); }
    }

    public static void Save()
    {
        Program.SaveFriendSettings(string.Join("\n", "online " + (Online ? 1 : 0), "quiet " + (Quiet ? 1 : 0), "mute " + (Mute ? 1 : 0), "name " + MyName.Replace('\n', ' '), "cat " + MyCat.Replace('\n', ' '), "hide " + string.Join(" ", Unpinned)));
        if (Online) Tell();
        Sync();
    }

    public static void Pin(IEnumerable<string> ids, bool show)
    {
        foreach (var id in ids) if (show) Unpinned.Remove(id); else Unpinned.Add(id);
        Save(); Changed();
    }

    public static void Switch(bool on)
    {
        Online = on;
        if (on) { WakeMine(); Tell(); Cloud.Start(); } else Cloud.Stop();
        Save();
        Changed();
    }

    public static Coat MyCoat { get { return Program.Coats.FirstOrDefault(c => c.Name == MyCat) ?? Program.Coats[0]; } }

    // What a cat of mine is called on the screen. Online the one that stands for me has my name, the one friends see.
    public static string Label(Coat c) { return Online && MyName != "" && c == MyCoat ? MyName : c.Name; }

    // The cat that stands for me is out where I can see it as well.
    public static void WakeMine() { int i = Program.Coats.IndexOf(MyCoat); if (Program.Counts[i] == 0) Program.SetCount(i, 1); }

    static void Tell() { Cloud.Publish(MyName == "" ? "Bạn" : MyName, MyCoat.Save(Fishing.Sign), Status()); }

    static string Status()
    {
        if (Quiet) return "on";
        if (Scenes.Meeting) return "meet";
        var now = DateTime.Now;
        if (now - WentHome < TimeSpan.FromMinutes(15)) return "home";
        var o = Scenes.Office;
        if (Scenes.Idle > 120 && o.On && now.TimeOfDay >= o.Lunch && now.TimeOfDay < o.Afternoon) return "lunch";
        return Scenes.Idle > 300 ? "away" : "on";
    }

    // ---- their cats here ----

    public static bool Alive(Friend f) { return f.Status != "off" && Cloud.Now - f.Seen < Cloud.GoneAfter; }

    static void Sync()
    {
        var want = Online && Cloud.Connected ? Cloud.Friends().Where(f => Alive(f) && !Unpinned.Contains(f.Id)).Take(Most).ToList() : new List<Friend>();
        // while the line is down for a moment the cats stay
        if (Online && !Cloud.Connected && Cloud.Problem != null) return;

        foreach (var g in guests.Where(g => want.All(f => f.Id != g.Id)).ToList())
        {
            if (Unpinned.Contains(g.Id)) { Remove(g); continue; } // unticked: at once, like the own cats
            if (g.LeavingSince < 0) { g.LeavingSince = Program.Now; Scenes.HandOver(g.Window.Mind); g.Window.Mind.Hold = null; g.Window.Mind.Leave(Edge(g.Window.Mind.X), "Bái bai~"); }
            if (g.Window.Mind.Out || Program.Now - g.LeavingSince > 12 || Program.Away) Remove(g);
        }
        foreach (var f in want)
        {
            var g = guests.FirstOrDefault(x => x.Id == f.Id);
            if (g != null && g.LeavingSince >= 0) { Remove(g); g = null; }
            if (g == null) g = Welcome(f);
            if (g.Line != f.Cat || g.Name != f.Name) { g.Window.Coat.Become(ToCoat(f)); g.Line = f.Cat; g.Name = f.Name; }
            int sign, today; Species fish;
            Fishing.Read(f.Cat, out sign, out fish, out today);
            if (sign > 1 && today != g.Caught) { g.Window.Follow(g.Caught == 0 && g.Sign == 1 ? null : fish, today); g.Caught = today; } // what was caught before I looked is only in the bucket
            if (g.Status != f.Status || g.Sign != sign) { bool proud = sign == 3 && g.Sign != 3; g.Sign = sign; Act(g, f.Status); g.Status = f.Status; if (proud) { g.Window.Mind.Stay(Mood.Happy, 4, null); g.Window.Mind.Tell("Câu được cá hiếm nè!!!", 7); } }
            else if ((f.Status == "home" || f.Status == "lunch") && !g.Window.Mind.Out && !g.Window.Mind.Leaving) Act(g, f.Status); // was in the air or in a hand when it should have left
        }
    }

    static bool Fishes(Friend f, out int today) { int sign; Species fish; Fishing.Read(f.Cat, out sign, out fish, out today); return sign > 1 && (f.Status == "on" || f.Status == "away"); }
    public static string Doing(Friend f, string otherwise) { int today; return Alive(f) && Fishes(f, out today) ? "đang câu cá" + (today > 0 ? ", " + today + " con" : "") : otherwise; }

    static Coat ToCoat(Friend f)
    {
        int n;
        var c = Coat.Load(f.Cat, out n) ?? new Coat("?", Fur.Plain, "#FFFFFF");
        c.Name = f.Name;
        return c;
    }

    static Guest Welcome(Friend f)
    {
        var a = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        double x = (a.X + a.Width * (.1 + .8 * rnd.NextDouble())) / Program.Scale;
        var w = new CatWindow(ToCoat(f), new Brain(x, a.Y / Program.Scale - 80, new Random(rnd.Next()))) { Friend = f.Id };
        var g = new Guest { Window = w, Id = f.Id, Line = f.Cat, Name = f.Name };
        guests.Add(g);
        Brain.Cats.Add(w.Mind);
        if (!Program.Away) w.Show();
        if (f.Status == "on") w.Mind.Say(f.Name + " tới chơi nè!", 1);
        return g;
    }

    static void Remove(Guest g)
    {
        Scenes.HandOver(g.Window.Mind);
        g.Window.Mind.Drop();
        guests.Remove(g); Brain.Cats.Remove(g.Window.Mind);
        g.Window.Quiet(); g.Window.Close();
    }

    static double Edge(double x)
    {
        double left = Program.World.Floors.Min(f => f.X1), right = Program.World.Floors.Max(f => f.X2);
        return x - left < right - x ? left + Brain.Margin : right - Brain.Margin;
    }

    // After everybody went home together: back in, except for those whose owner has left as well.
    public static void ComeBack() { foreach (var g in guests) if (g.LeavingSince < 0) Act(g, g.Status); }

    static void Act(Guest g, string status)
    {
        var m = g.Window.Mind;
        bool gone = status == "lunch" || status == "home";
        m.Hold = status == "away" ? Mood.Sleep : status == "meet" ? Mood.Sit : (Mood?)null;
        if (Scenes.GoingHome) return; // stays in line with the others, ComeBack sees to the rest
        bool fishes = g.Sign > 1 && (status == "on" || status == "away");
        if (fishes) m.Hold = Mood.Sit;
        m.Wear = status == "meet" ? Prop.Headset : gone ? Prop.Backpack : fishes ? Prop.Rod : Prop.None;
        if (gone) { m.StopLeaving(); m.Leave(Edge(m.X), status == "lunch" ? g.Name + " đi ăn nha~" : g.Name + " về nha, bái bai!"); return; }
        if (m.Out) { var s = F.Screen.PrimaryScreen.WorkingArea; m.Return((s.X + s.Width * rnd.NextDouble()) / Program.Scale, s.Y / Program.Scale - 80); m.Wear = status == "meet" ? Prop.Headset : fishes ? Prop.Rod : Prop.None; if (!Program.Away) g.Window.Show(); }
        else m.StopLeaving();
        m.Stir();
    }

    // ---- back and forth ----

    // false when it was too soon after the last one
    public static bool Send(string id, string kind, string text = null, byte[] picture = null)
    {
        double last;
        if (kind != "note" && sent.TryGetValue(id + kind, out last) && Program.Now - last < 1.5) return false;
        sent[id + kind] = Program.Now;
        Cloud.Send(id, kind, text, picture);
        return true;
    }

    // Whether fish given to this friend get there: the line is up, and the app over there knows what to do with them.
    public static bool CanTake(string id) { var c = CoatOf(id); return Cloud.Connected && c != null && c.Modern; }
    public static bool CanDress(string id) { var c = CoatOf(id); return Cloud.Connected && c != null && c.Dresses; }
    public static Coat CoatOf(string id)
    {
        int n; var f = Cloud.Friends().FirstOrDefault(x => x.Id == id);
        return f == null ? null : Coat.Load(f.Cat, out n);
    }

    // One message for every friend, online or not. The sign in front tells them that the others got it as well.
    public const string ToAll = "📢 ";
    // A note, to everybody when there is no id. With a picture it has a camera in front, and older versions show the hint to update.
    public const string Camera = "📷 ", Update = " (bấm Cập nhật để xem ảnh)";
    public static void Write(string id, string text, byte[] picture)
    {
        if (picture != null) { text = Camera + (text == "" ? "Gửi bạn ảnh nè!" : text); if (ToAll.Length + text.Length + Update.Length <= 120) text += Update; }
        if (id != null) Send(id, "note", text, picture); else foreach (var f in Cloud.Friends()) Send(f.Id, "note", ToAll + text, picture);
    }

    static void Open(Letter l)
    {
        var f = Cloud.Friends().FirstOrDefault(x => x.Id == l.From);
        if (f == null) return;
        var guest = guests.FirstOrDefault(g => g.Id == l.From && g.LeavingSince < 0);
        string fish; int n;
        if (l.Kind == "fish" && Fishing.Game.Unpack(l.Text, out fish, out n))
        {
            Fishing.Keep();
            var when = new DateTime(1970, 1, 1).AddMilliseconds(l.At).ToLocalTime();
            Scenes.Remind(new Note { Text = "🐟 Cho bạn " + n + " " + fish + " nè!", Time = Office.Show(when.TimeOfDay), Who = f.Name }, guest == null ? null : guest.Window.Mind);
            return;
        }
        Wardrobe suit; bool had;
        if (l.Kind == "fish" && Fishing.Game.UnpackClothes(l.Text, out suit, out had))
        {
            Fishing.Keep();
            var when = new DateTime(1970, 1, 1).AddMilliseconds(l.At).ToLocalTime();
            Scenes.Remind(new Note { Text = "🎁 Tặng bạn bộ " + suit.Name + (had ? "! Có rồi nên thành cá nha" : " nè!"), Time = Office.Show(when.TimeOfDay), Who = f.Name, Open = Program.ShowCloset }, guest == null ? null : guest.Window.Mind);
            return;
        }
        if (l.Kind == "note")
        {
            if (string.IsNullOrWhiteSpace(l.Text)) return;
            var at = new DateTime(1970, 1, 1).AddMilliseconds(l.At).ToLocalTime();
            var note = new Note { Text = l.Text.Trim(), Time = Office.Show(at.TimeOfDay), Who = f.Name };
            if (!l.Picture) { Scenes.Remind(note, guest == null ? null : guest.Window.Mind); return; }
            var ui = Dispatcher.CurrentDispatcher;
            Cloud.Fetch(l.Id, (picture, why) => ui.BeginInvoke(new Action(() =>
            {
                note.Text = note.Text.Replace(Update, "");
                string words = note.Text.Replace(Camera, "");
                // without the picture it is a note with a camera on it, and opening that tries again
                if (picture != null) try { note.Picture = Snap.Print(Snap.Read(picture), Program.Scale); note.Text = words; } catch (Exception e) { if (!Snap.Bad(e)) throw; }
                note.Open = () => new Photo(l.Id, f.Name, words, picture).Show();
                var carrier = guests.FirstOrDefault(g => g.Id == l.From && g.LeavingSince < 0);
                Scenes.Remind(note, carrier == null ? null : carrier.Window.Mind);
            })));
            return;
        }
        if (Program.Away) return;
        if (l.Kind == "poke" && guest != null && guest.Window.Mind.Free) { guest.Window.Raise(); guest.Window.Mind.MockAt(Program.ChatSpot(), Mimic.Pick(rnd, "Ê ê!", "Hú!", "Làm gì đó?", "Chọc nè!", "Rảnh hông?", "É é é~")); return; }
        var mine = Program.cats.FirstOrDefault(c => c.Coat == MyCoat && c.Mind.Free) ?? Program.cats.FirstOrDefault(c => c.Mind.Free);
        if (l.Kind == "fish") Program.DropFish();
        if (mine == null) return;
        if (l.Kind == "pet") { mine.Mind.Stay(Mood.Happy, 3, null); if (!mine.Coat.IsDog) Voice.Purr(); }
        mine.Mind.Tell(f.Name + (l.Kind == "pet" ? " vuốt nè~" : l.Kind == "fish" ? " cho cá nè!" : " chọc nè!"), 6);
    }

    public static void Menu(string id)
    {
        var f = Cloud.Friends().FirstOrDefault(x => x.Id == id);
        if (f == null) return;
        var m = new F.ContextMenuStrip();
        m.Items.Add("Nhắn " + f.Name + "...").Click += delegate { new Write(id, f.Name).Show(); };
        if (Cloud.Friends().Count > 1) m.Items.Add("Nhắn tất cả...").Click += delegate { new Write(null, "tất cả").Show(); };
        m.Items.Add("Tặng quà...").Click += delegate { Give.Open(id, f.Name); };
        m.Items.Add("Chọc").Click += delegate { Send(id, "poke"); };
        m.Items.Add("Ẩn mèo này").Click += delegate { Pin(new[] { id }, false); };
        Program.Popup(m);
    }
}

// The sounds of the cats, the dog makes none. Silent in a meeting. The meow is made here.
// The purr is a real cat: "Whiskers' purr edit" by Adam Cuerden, edited by X!, Wikimedia Commons, public domain.
static class Voice
{
    const int Rate = 22050;
    static readonly Random rnd = new Random();
    static System.Media.SoundPlayer player;
    static double meowed = -10, purred = -10;

    // a message has come. Several at once: one meow
    public static void Meow() { if (Program.Now - meowed < 2 || !Play(() => new MemoryStream(MeowWave(.94 + .14 * rnd.NextDouble())))) return; meowed = Program.Now; }
    // stroked again while it purrs: it just goes on, and it does not talk over a meow
    public static void Purr() { if (Program.Now - purred < 3.1 || Program.Now - meowed < .7 || !Play(() => typeof(Voice).Assembly.GetManifestResourceStream("gru.wav"))) return; purred = Program.Now; }

    static bool Play(Func<Stream> wave)
    {
        if (Guests.Mute || Scenes.Meeting) return false;
        if (player != null) player.Dispose();
        player = new System.Media.SoundPlayer(wave());
        player.Play(); // on a thread of its own
        return true;
    }

    static double Mix(double t, params double[] v) // t, value, t, value ... smooth in between
    {
        int i = 2; while (i < v.Length - 2 && t > v[i]) i += 2;
        double k = Math.Max(0, Math.Min(1, (t - v[i - 2]) / (v[i] - v[i - 2])));
        return v[i - 1] + (v[i + 1] - v[i - 1]) * k * k * (3 - 2 * k);
    }

    // a tone that rises and falls, shaped by a mouth that opens and closes (m-ia-ao)
    public static byte[] MeowWave(double pitch)
    {
        const int rate = Rate;
        int n = (int)(rate * .62);
        var sound = new double[n];
        double turn = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            double f = pitch * Mix(t, 0, 560, .3, 830, .55, 800, 1, 500) * (1 + .012 * Math.Sin(2 * Math.PI * 7 * i / rate));
            turn += f / rate;
            double open = Mix(t, 0, .12, .28, 1, .6, .9, 1, .15);
            double f1 = Mix(t, 0, 450, .3, 1050, .6, 1000, 1, 520), f2 = Mix(t, 0, 1500, .25, 2700, .5, 2000, 1, 1000);
            double v = 0;
            for (int k = 1; k <= 11 && k * f < rate * .45; k++)
            {
                double h = k * f, a = (h - f1) / 380, b = (h - f2) / 480;
                v += Math.Sin(2 * Math.PI * k * turn) * ((k == 1 ? .45 : 0) + open * (Math.Exp(-a * a) + .55 * Math.Exp(-b * b) + .05 / k));
            }
            sound[i] = v * Mix(t, 0, 0, .14, .8, .4, 1, .65, .75, 1, 0);
        }
        return File(sound, .4); // not too loud for an office
    }

    static byte[] File(double[] sound, double loud)
    {
        const int rate = Rate; int n = sound.Length;
        double top = sound.Max(x => Math.Abs(x));
        var m = new MemoryStream(); var w = new BinaryWriter(m);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
        foreach (var v in sound) w.Write((short)(v / top * 32767 * loud));
        return m.ToArray();
    }
}

// A line to write to a friend, or to all of them when there is no id.
class Write : Window
{
    public Write(string id, string name)
    {
        Title = "Nhắn " + name; FontFamily = new System.Windows.Media.FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true;
        var box = new TextBox { Width = 330, MaxLength = 120 - Guests.Camera.Length - (id == null ? Guests.ToAll.Length : 0), FontSize = 15 };
        System.Windows.Automation.AutomationProperties.SetName(box, "Lời nhắn");
        byte[] picture = null;
        var small = new Image { MaxWidth = 420, MaxHeight = 220, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(small, System.Windows.Media.BitmapScalingMode.HighQuality);
        var shown = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
        var wrong = Manager.Hint("Không mở được ảnh này"); wrong.Margin = new Thickness(0, 0, 0, 8); wrong.Visibility = Visibility.Collapsed;
        // false when get has no picture to give
        Func<Func<BitmapSource>, bool> take = get =>
        {
            wrong.Visibility = Visibility.Collapsed;
            try { var b = get(); if (b == null) return false; picture = Snap.Pack(b); small.Source = Snap.Read(picture); shown.Visibility = Visibility.Visible; }
            catch (Exception e) { if (!Snap.Bad(e)) throw; wrong.Visibility = Visibility.Visible; }
            box.Focus();
            return true;
        };
        var drop = Manager.Press(Manager.Text("✕", 13, true), Manager.Cream, "Bỏ ảnh", () => { picture = null; small.Source = null; shown.Visibility = Visibility.Collapsed; box.Focus(); });
        drop.Padding = new Thickness(8, 3, 8, 3); drop.Margin = new Thickness(6); drop.HorizontalAlignment = HorizontalAlignment.Right; drop.VerticalAlignment = VerticalAlignment.Top; drop.ToolTip = "Bỏ ảnh";
        shown.Children.Add(small); shown.Children.Add(drop);
        var pick = Manager.Press(Manager.Text("🖼", 16, false), System.Windows.Media.Brushes.White, "Chọn ảnh", () =>
        {
            var ask = new Microsoft.Win32.OpenFileDialog { Title = "Chọn ảnh", Filter = "Ảnh|" + string.Join(";", Snap.Endings.Select(e => "*" + e)) };
            if (ask.ShowDialog(this) == true) take(() => Snap.Read(File.ReadAllBytes(ask.FileName)));
        });
        pick.Padding = new Thickness(10, 4, 10, 4); pick.Margin = new Thickness(8, 0, 0, 0); pick.ToolTip = "Chọn ảnh. Hoặc chụp màn hình rồi Ctrl+V";
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control) e.Handled = take(() => Snap.From(Clipboard.GetDataObject())); }; // words go into the box as always
        Action send = () => { if (box.Text.Trim() == "" && picture == null) return; Guests.Write(id, box.Text.Trim(), picture); Close(); };
        var go = Manager.Press(Manager.Text("Gửi", 14, true), Manager.Yellow, "Gửi", send);
        go.Padding = new Thickness(18, 6, 18, 6); go.Margin = new Thickness(8, 0, 0, 0);
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) send(); if (e.Key == Key.Escape) Close(); };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(box); row.Children.Add(pick); row.Children.Add(go);
        var all = new StackPanel { Margin = new Thickness(16) };
        all.Children.Add(shown); all.Children.Add(wrong); all.Children.Add(row);
        Content = all;
        Loaded += delegate { Activate(); box.Focus(); };
    }
}

// A picture from a friend in full size. Fetched here only when that did not work as it came.
class Photo : Window
{
    readonly Image image = new Image { StretchDirection = StretchDirection.DownOnly };
    readonly TextBlock state = Manager.Text("Đang tải...", 15, false);
    readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
    readonly string id;

    public Photo(string id, string from, string words, byte[] picture)
    {
        this.id = id;
        Title = "Ảnh từ " + from; FontFamily = new System.Windows.Media.FontFamily("Segoe UI"); Background = Manager.Cream;
        Resources.MergedDictionaries.Add(Manager.Look);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterScreen; MinWidth = 260; MinHeight = 130;
        image.MaxWidth = SystemParameters.WorkArea.Width * .85; image.MaxHeight = SystemParameters.WorkArea.Height * .8;
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(image, System.Windows.Media.BitmapScalingMode.HighQuality);
        System.Windows.Automation.AutomationProperties.SetName(image, Title);
        var all = new StackPanel { Margin = new Thickness(16) };
        var said = Manager.Text(words, 15, true); said.TextWrapping = TextWrapping.Wrap; said.TextAlignment = TextAlignment.Center; said.MaxWidth = 520; said.Margin = new Thickness(0, 0, 0, 10);
        all.Children.Add(said); all.Children.Add(image); all.Children.Add(state); all.Children.Add(row);
        Content = all;
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
        Loaded += delegate { Activate(); if (picture == null) Load(); else Show(picture, null); };
    }

    void Load()
    {
        state.Text = "Đang tải..."; row.Children.Clear();
        Guests.Cloud.Fetch(id, (picture, why) => Dispatcher.BeginInvoke(new Action(() => Show(picture, why))));
    }

    public void Show(byte[] picture, string why)
    {
        BitmapSource b = null;
        if (picture != null) try { b = Snap.Read(picture); } catch (Exception e) { if (!Snap.Bad(e)) throw; why = "Ảnh bị hỏng"; }
        if (b == null) { state.Text = why; if (picture == null) Add("Thử lại", Load); return; }
        image.Source = b; state.Visibility = Visibility.Collapsed;
        Add("Copy", () => { try { Clipboard.SetImage(b); Say("Đã copy"); } catch (System.Runtime.InteropServices.ExternalException) { Say("Clipboard đang bận, thử lại nha"); } });
        Add("Lưu", () =>
        {
            var ask = new Microsoft.Win32.SaveFileDialog { FileName = "meo-cung-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), DefaultExt = ".jpg", Filter = "Ảnh|*.jpg" };
            if (ask.ShowDialog(this) != true) return;
            try { File.WriteAllBytes(ask.FileName, picture); Say("Đã lưu"); }
            catch (IOException) { Say("Không lưu được vào đó"); }
            catch (UnauthorizedAccessException) { Say("Không lưu được vào đó"); }
        });
        // it has grown out of the middle
        UpdateLayout(); var a = SystemParameters.WorkArea; Left = a.Left + (a.Width - ActualWidth) / 2; Top = a.Top + (a.Height - ActualHeight) / 2;
    }

    void Say(string words) { state.Text = words; state.Margin = new Thickness(0, 8, 0, 0); state.Visibility = Visibility.Visible; }
    void Add(string label, Action act)
    {
        var b = Manager.Press(Manager.Text(label, 14, true), row.Children.Count == 0 ? Manager.Yellow : System.Windows.Media.Brushes.White, label, act);
        b.Padding = new Thickness(18, 6, 18, 6); b.Margin = new Thickness(4, 0, 4, 0);
        row.Children.Add(b);
    }
}

// The page: who I am, my code, and the friends.
class FriendsPage
{
    public static UIElement Make() { return new FriendsPage().page; }

    readonly StackPanel page = Manager.Page("Bạn bè");
    readonly StackPanel online = new StackPanel(), asking = new StackPanel(), friends = new StackPanel();
    readonly WrapPanel picks = new WrapPanel { Margin = new Thickness(-3, 4, -3, 0) };
    readonly StackPanel myself = new StackPanel { Width = 170, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock code = Manager.Text("", 24, true), note = Manager.Hint("");
    string drawn;

    FriendsPage()
    {
        // which cat is whose, in the colours they have on the screen
        var key = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -6, 0, 14) };
        key.Children.Add(Tag("Tên bạn bè", "#D6ECFF", true)); key.Children.Add(Meaning("mèo bạn bè"));
        key.Children.Add(Tag("Tên mèo", "#FFF3D6", false)); key.Children.Add(Meaning("mèo của bạn"));
        page.Children.Add(key);

        // me: my cat, big, and everything to change about it
        var me = new DockPanel();
        DockPanel.SetDock(myself, Dock.Left); me.Children.Add(myself);
        var about = new StackPanel { Margin = new Thickness(18, 0, 0, 0) };
        var row = new DockPanel();
        var label = Manager.Text("Tên bạn", 15, true); label.Margin = new Thickness(0, 0, 14, 0);
        var name = new TextBox { Text = Guests.MyName, MaxLength = 12 };
        System.Windows.Automation.AutomationProperties.SetName(name, "Tên bạn");
        name.TextChanged += delegate { Guests.MyName = name.Text.Trim(); Guests.Save(); };
        row.Children.Add(label); row.Children.Add(name);
        about.Children.Add(row);
        var change = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 12, 0, 0) };
        change.Children.Add(Button("Sửa mèo", Manager.Yellow, () => Program.Edit(Guests.MyCoat), "Sửa mèo của bạn"));
        change.Children.Add(Button("Mèo mới", Brushes_White, () => { Guests.MyCat = Program.EditNew().Name; Guests.Save(); }, "Tạo mèo mới cho bạn"));
        about.Children.Add(change);
        var pick = Manager.Hint("Hoặc chọn con khác"); pick.Margin = new Thickness(0, 14, 0, 0);
        about.Children.Add(pick); about.Children.Add(picks);
        me.Children.Add(about);
        page.Children.Add(Manager.Group(me));
        page.Children.Add(asking);
        page.Children.Add(friends);

        var codes = new DockPanel { LastChildFill = false };
        var ml = Manager.Text("Mã của bạn", 15, true); ml.Margin = new Thickness(0, 0, 16, 0);
        codes.Children.Add(ml); codes.Children.Add(code);
        var copy = Button("Chép", Brushes_White, () => { if (Guests.Cloud.Code != null) try { Clipboard.SetText(Guests.Cloud.Code); note.Text = "Đã chép"; } catch (System.Runtime.InteropServices.COMException) { } });
        DockPanel.SetDock(copy, Dock.Right); codes.Children.Add(copy);
        var ask = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var box = new TextBox { MaxLength = 6, CharacterCasing = CharacterCasing.Upper, FontSize = 16 };
        System.Windows.Automation.AutomationProperties.SetName(box, "Mã của bạn bè");
        Action go = () => Guests.Cloud.Ask(box.Text, wrong => page.Dispatcher.BeginInvoke(new Action(() => { note.Text = wrong ?? "Đã gửi, chờ đồng ý"; if (wrong == null) box.Text = ""; })));
        box.KeyDown += (s, e) => { if (e.Key == Key.Enter) go(); };
        var add = Button("Kết bạn", Manager.Yellow, go);
        DockPanel.SetDock(add, Dock.Right); ask.Children.Add(add); ask.Children.Add(box);
        note.Margin = new Thickness(2, 6, 0, 0);
        var link = new StackPanel(); link.Children.Add(codes); link.Children.Add(ask); link.Children.Add(note);
        online.Children.Add(Manager.Group(link));

        online.Children.Add(Manager.Group(Manager.Switch("Ẩn trạng thái", "", "Bạn bè chỉ thấy online hoặc offline.", Guests.Quiet, q => { Guests.Quiet = q; Guests.Save(); })));
        page.Children.Add(online);
        page.IsVisibleChanged += delegate { drawn = null; Draw(); };
        Guests.Changed += Draw;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; // friends also go silent without a word
        t.Tick += delegate { Draw(); };
        t.Start();
        Draw();
    }

    static System.Windows.Media.Brush Brushes_White { get { return System.Windows.Media.Brushes.White; } }
    static Button Button(string label, System.Windows.Media.Brush back, Action act, string name = null)
    {
        var b = Manager.Press(Manager.Text(label, 13.5, true), back, name ?? label, act);
        b.Padding = new Thickness(13, 6, 13, 6); b.Margin = new Thickness(8, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]> { { "on", new[] { "online", "#6BBF7B" } }, { "away", new[] { "đi vắng", "#E8B84A" } }, { "meet", new[] { "đang họp", "#D9665E" } }, { "lunch", new[] { "đi ăn", "#E8963C" } }, { "home", new[] { "đã về", "#8E93A8" } }, { "off", new[] { "offline", "#C9BBA8" } } };

    void Draw()
    {
        if (!page.IsVisible) return;
        var c = Guests.Cloud;
        code.Text = c.Code ?? "······";
        if (Guests.Online && !c.Connected) note.Text = c.Problem ?? "Đang kết nối..."; else if (note.Text == "Đang kết nối..." || note.Text.StartsWith("Mất mạng")) note.Text = "";
        if (c.Waiting == 0 && note.Text.StartsWith("Đã gửi")) note.Text = "";
        var all = c.Friends(); var ask = c.Asking();
        // only draw anew what looks different, or a button would vanish under the mouse
        string look = Guests.MyCat + "|" + string.Join("|", Program.Coats.Select(x => x.Name + x.Look)) + "|" + string.Join("|", ask.Select(f => f.Id + f.Name + f.Cat)) + "|" + c.Waiting + "|" + string.Join("|", all.Select(f => f.Id + f.Name + f.Cat.Substring(f.Cat.IndexOf('\t') + 1) + Guests.Doing(f, "") + (Guests.Alive(f) ? f.Status : "off") + Guests.Unpinned.Contains(f.Id)));
        if (look == drawn) return;
        drawn = look;

        myself.Children.Clear();
        var big = Manager.Press(new Portrait(.62) { Coat = Guests.MyCoat, On = true, Rig = new Rig(2) }, Manager.Lit, "Mèo của bạn: " + Guests.MyCoat.Name, () => Program.Edit(Guests.MyCoat));
        big.ToolTip = "Bấm để sửa"; big.Padding = new Thickness(4);
        myself.Children.Add(big);
        var seen = Manager.Text("Bạn bè thấy bạn là con này", 12, false); seen.Foreground = Manager.Quiet; seen.Margin = new Thickness(0, 6, 0, 0);
        myself.Children.Add(seen);

        picks.Children.Clear();
        foreach (var coat in Program.Coats)
        {
            var mine = coat; bool chosen = coat == Guests.MyCoat;
            var b = Manager.Press(new Portrait(.29) { Coat = coat, On = true, Rig = new Rig(2) }, chosen ? Manager.Lit : System.Windows.Media.Brushes.White, "Đại diện: " + coat.Name, () => { Guests.MyCat = mine.Name; Guests.WakeMine(); Guests.Save(); Draw(); });
            b.Margin = new Thickness(3); b.ToolTip = coat.Name;
            if (chosen) { b.BorderBrush = Manager.Ink; b.BorderThickness = new Thickness(2); }
            picks.Children.Add(b);
        }

        asking.Children.Clear();
        foreach (var f in ask)
        {
            string id = f.Id;
            asking.Children.Add(Manager.Group(Row(f, "muốn kết bạn", "#F0709A", true, Button("Đồng ý", Manager.Yellow, () => c.Accept(id), "Đồng ý " + f.Name), Button("Bỏ", System.Windows.Media.Brushes.White, () => c.Decline(id), "Bỏ " + f.Name)), 10));
        }

        friends.Children.Clear();
        if (c.Waiting > 0) { var w = Manager.Hint("Đang chờ " + c.Waiting + " người đồng ý"); w.Margin = new Thickness(4, 0, 0, 10); friends.Children.Add(w); }
        if (all.Count > 0)
        {
            var ids = all.Select(f => f.Id).ToArray();
            var top = new DockPanel { LastChildFill = false, Margin = new Thickness(4, 0, 0, 10) };
            top.Children.Add(Manager.Text("Hiện " + ids.Count(i => !Guests.Unpinned.Contains(i)) + "/" + ids.Length + " bạn", 15, true));
            foreach (var b in new[] { Button("Ẩn hết", System.Windows.Media.Brushes.White, () => Guests.Pin(ids, false), "Ẩn hết mèo bạn bè"), Button("Hiện hết", System.Windows.Media.Brushes.White, () => Guests.Pin(ids, true), "Hiện hết mèo bạn bè"), Button("Nhắn tất cả", Manager.Yellow, () => new Write(null, "tất cả " + ids.Length + " bạn").Show(), "Nhắn tất cả bạn bè") }) { DockPanel.SetDock(b, Dock.Right); top.Children.Add(b); }
            friends.Children.Add(top);
        }
        bool? alive = null;
        foreach (var f in all.OrderBy(f => Guests.Alive(f) ? 0 : 1))
        {
            if (alive != Guests.Alive(f))
            {
                alive = Guests.Alive(f);
                var title = Manager.Text((alive.Value ? "Đang online" : "Offline") + " (" + all.Count(x => Guests.Alive(x) == alive) + ")", 13.5, true);
                title.Foreground = Manager.Quiet; title.HorizontalAlignment = HorizontalAlignment.Left; title.Margin = new Thickness(4, 4, 0, 6);
                friends.Children.Add(title);
            }
            string id = f.Id, who = f.Name;
            var state = Words[Guests.Alive(f) && Words.ContainsKey(f.Status) ? f.Status : "off"];
            bool here = !Guests.Unpinned.Contains(id);
            Button drop = null; bool sure = false;
            drop = Button("Xoá", System.Windows.Media.Brushes.White, () => { if (!sure) { sure = true; ((TextBlock)drop.Content).Text = "Xoá thật?"; return; } c.Unfriend(id); }, "Xoá bạn " + who);
            var tick = new CheckBox { Style = (Style)Manager.Look["Tick"], IsChecked = here, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-6, 0, 8, 0), ToolTip = "Hiện mèo của " + who };
            System.Windows.Automation.AutomationProperties.SetName(tick, "Hiện mèo của " + who);
            tick.Checked += delegate { Guests.Pin(new[] { id }, true); };
            tick.Unchecked += delegate { Guests.Pin(new[] { id }, false); };
            var row = Row(f, Guests.Doing(f, state[0]), state[1], here,
                Button("Nhắn", Manager.Yellow, () => new Write(id, who).Show(), "Nhắn " + who),
                Button("Tặng", System.Windows.Media.Brushes.White, () => Give.Open(id, who), "Tặng cá hoặc đồ cho " + who),
                Button("Chọc", System.Windows.Media.Brushes.White, () => Guests.Send(id, "poke"), "Chọc " + who),
                drop);
            row.Children.Insert(0, tick);
            var frame = Manager.Group(row, 10);
            if (here) { frame.Background = Manager.Lit; frame.BorderBrush = Manager.Yellow; }
            friends.Children.Add(frame);
        }
    }

    static UIElement Tag(string text, string color, bool dot)
    {
        var inside = new StackPanel { Orientation = Orientation.Horizontal };
        if (dot) inside.Children.Add(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = Manager.Paint("#3FAE5A"), Margin = new Thickness(0, 1, 5, 0) });
        inside.Children.Add(Manager.Text(text, 12, true));
        return new Border { Child = inside, Background = Manager.Paint(color), BorderBrush = Manager.Ink, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(11), Padding = new Thickness(9, 1, 9, 3) };
    }
    static UIElement Meaning(string text) { var t = Manager.Hint(text); t.Margin = new Thickness(7, 2, 20, 0); return t; }

    static DockPanel Row(Friend f, string state, string color, bool here, params Button[] buttons)
    {
        int n;
        var row = new DockPanel();
        var coat = Coat.Load(f.Cat, out n) ?? new Coat(f.Name, Fur.Plain, "#FFFFFF");
        row.Children.Add(new Portrait(.27) { Coat = coat, On = here, Rig = new Rig(2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-6, -4, 6, -4) });
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var b in buttons) { b.Margin = new Thickness(6, 0, 0, 0); b.Padding = new Thickness(11, 5, 11, 5); right.Children.Add(b); }
        DockPanel.SetDock(right, Dock.Right); row.Children.Add(right);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var name = Manager.Text(f.Name, 15, true); name.HorizontalAlignment = HorizontalAlignment.Left; name.TextTrimming = TextTrimming.CharacterEllipsis;
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, Fill = Manager.Paint(color), Margin = new Thickness(0, 2, 5, 0) }); line.Children.Add(Manager.Hint(state));
        words.Children.Add(name); words.Children.Add(line);
        row.Children.Add(words);
        return row;
    }
}
