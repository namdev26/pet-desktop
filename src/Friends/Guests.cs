using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using F = System.Windows.Forms;

// The cats of friends on this screen, and what goes back and forth between the friends.
static class Guests
{
    const int Most = 10; // on the screen at once, to stay smooth

    class Guest { public CatWindow Window; public string Id, Line, Name, Status; public int Sign = 1, Caught; public double LeavingSince = -1; } // Sign: see Fishing.Sign

    public static Cloud Cloud;
    public static bool Online, Quiet, Mute, Alone; // Quiet: friends see only online or offline. Mute: no meow, no purr. Alone: does not want an account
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
            if (key == "alone") Alone = value == "1";
            if (key == "name") MyName = value;
            if (key == "cat") MyCat = value;
            if (key == "hide") foreach (var id in value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) Unpinned.Add(id);
        }
        Cloud = Make(secret);
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += delegate { if (Online) Tell(); if (Online || guests.Count > 0) { Sync(); Program.ShowState(); } }; // offline: until the last guest has left
        t.Start();
        GoOnline();
    }

    static readonly object keeping = new object();
    static Cloud Make(string secret)
    {
        var ui = Dispatcher.CurrentDispatcher; Cloud made = null;
        made = new Cloud(secret)
        {
            Keep = s => { lock (keeping) { if (made != Cloud) return; Saves.Lock(Saves.Secret, s); } ui.BeginInvoke(new Action(Account.KeepFriends)); }, // one that was replaced may still have a word on its way
            Changed = () => ui.BeginInvoke(new Action(() => { Sync(); Changed(); Program.ShowState(); })),
            Arrived = l => ui.BeginInvoke(new Action(() => Open(l))),
            PutOut = name => ui.BeginInvoke(new Action(() => Scenes.Remind("Bạn đã rời hội" + (name == null ? "" : " " + name)))),
            Cried = (g, words) => ui.BeginInvoke(new Action(() => CryOut(g, words))),
            Refused = () => ui.BeginInvoke(new Action(() => Scenes.Remind("Ảnh chưa gửi được, server từ chối"))),
            Trouble = (where, e) => { if (!(e is System.Net.WebException)) Trouble.Note("friends " + where, e); },
            Alone = Account.Ready, // until the account has had a look
        };
        return made;
    }
    // From here on I am somebody else for the friends: the one another computer of mine is, or with "" nobody yet.
    public static void Adopt(string secret)
    {
        Cloud.Stop();
        string was = Cloud.Id;
        lock (keeping) { Cloud = Make(secret); Saves.Lock(Saves.Secret, secret); }
        Invited.Clear(); told.Clear();
        if (was != null && was != Cloud.Id) { Feed.Forget(); News.Forget(); }
        GoOnline(); Changed();
    }
    public static void GoOnline() { if (Online && Cloud.Ready && Account.Knows(Cloud.Id)) { Tell(); Cloud.Start(); } }

    public static void Save()
    {
        Saves.Write(Saves.Friends, string.Join("\n", "online " + (Online ? 1 : 0), "quiet " + (Quiet ? 1 : 0), "mute " + (Mute ? 1 : 0), "alone " + (Alone ? 1 : 0), "name " + MyName.Replace('\n', ' '), "cat " + MyCat.Replace('\n', ' '), "hide " + string.Join(" ", Unpinned)));
        if (Online) Tell();
        Sync();
        Account.KeepHerd();
    }

    public static void Pin(IEnumerable<string> ids, bool show)
    {
        foreach (var id in ids) if (show) Unpinned.Remove(id); else Unpinned.Add(id);
        Save(); Changed();
    }

    public static void Switch(bool on)
    {
        Online = on;
        if (on) { WakeMine(); GoOnline(); Account.Befriend(); } else Cloud.Stop();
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

        foreach (var i in Cloud.Invitations().Where(i => told.Add(i.Id + i.From)))
        {
            var from = Cloud.Friends().FirstOrDefault(f => f.Id == i.From);
            Scenes.Remind(new Note { Text = "🚩 Mời bạn vào hội " + i.Name, Time = Office.Show(DateTime.Now.TimeOfDay), Who = from == null ? null : from.Name, Open = Program.ShowFriends }, null);
        }
        foreach (var c in Program.cats) c.Flag = Online && c.Coat == MyCoat ? Cloud.Guild : null;
        foreach (var g in guests) g.Window.Flag = Cloud.FlagOf(g.Id);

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
    public static IEnumerable<Friend> Anglers { get { int today; return Cloud.Friends().Where(f => Alive(f) && Fishes(f, out today)); } } // friends at their ponds right now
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
        var w = new CatWindow(ToCoat(f), new Brain(x, a.Y / Program.Scale - 80, new Random(rnd.Next()))) { Friend = f.Id, Flag = Cloud.FlagOf(f.Id) };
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

    // The leader called something out: all cats of the guild that are here join in, one after the other.
    static void CryOut(string guild, string words)
    {
        var g = Cloud.Guild;
        if (g != null && g.Id == guild) Feed.Add(new Post { Kind = "cry", Id = "cry" + g.Id + g.CriedAt, From = g.Leader == Cloud.Id ? Feed.Me : g.Leader, Name = g.Name, Text = words, At = Cloud.Now, Color = g.Color, Mark = g.Mark });
        if (Program.Away || Scenes.Meeting) return;
        int i = 0;
        foreach (var c in Program.cats.Concat(Windows).Where(c => c.Flag != null && c.Flag.Id == guild && !c.Mind.Out).ToList())
        {
            var m = c.Mind; if (m.Note != null) continue; // busy with a message
            Scenes.Later(.25 * i++, () => { m.Stay(Mood.Happy, 4, null); m.Tell(words, 6); });
        }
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
    // a version from before these clothes would lose them, and the fish with them
    public static bool Knows(string id, Outfit o) { var c = CoatOf(id); return c != null && o <= c.Newest; }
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
        if (id != null) { Send(id, "note", text, picture); return; }
        string key = Cloud.NewKey(); // the post is called the same everywhere, so that all can talk about it
        foreach (var f in Cloud.Friends()) Cloud.Send(f.Id, "note", ToAll + text, picture, key);
        Feed.Add(new Post { From = Feed.Me, Id = key, Text = Feed.Words(ToAll + text), At = Cloud.Now }, picture);
    }

    // What I think of a post, for everybody who can see it: l like, u no longer, c comment, d without that comment.
    // It travels as a stroke with words in it, the server knows no other kinds. Who has an older version only hears of it when it is about the own post.
    public static void React(Post p, char what, string rest = null)
    {
        string key = Cloud.NewKey(), words = what + " " + p.Id + (rest == null ? "" : " " + rest); var guild = Cloud.Guild;
        foreach (var f in Cloud.Friends().Where(f => p.Kind != "cry" || guild != null && guild.Has(f.Id)))
        {
            var c = CoatOf(f.Id);
            if (c != null && c.Talks) Cloud.Send(f.Id, "pet", words, null, key);
            else if (f.Id == p.From && what == 'l') Send(f.Id, "pet", p.Kind == "note" ? p.Id : null);
            else if (f.Id == p.From && what == 'c') Cloud.Send(f.Id, "note", "💬 " + rest);
        }
        Post about; Feed.Hear(Feed.Me, MyName, words, key, Cloud.Now, out about);
    }
    public static int Room(Post p) { return 120 - 3 - p.Id.Length; } // for the words of a comment

    static void Open(Letter l)
    {
        var f = Cloud.Friends().FirstOrDefault(x => x.Id == l.From);
        if (f == null) return;
        var guest = guests.FirstOrDefault(g => g.Id == l.From && g.LeavingSince < 0);
        if (Account.Ready && l.Kind == "fish" && !string.IsNullOrEmpty(l.Text)) { Scenes.Remind(f.Name + " tặng quà nhưng đang dùng bản cũ, quà chưa tới được. Nhắn họ bấm Cập nhật nha"); return; } // whatever that app says, it is not from the server
        string fish; int n;
        if (l.Kind == "fish" && Fishing.Game.Unpack(l.Text, out fish, out n))
        {
            Fishing.Keep();
            Unwrap(l.From, f.Name, l.At, fish, n);
            return;
        }
        Wardrobe suit; bool had;
        if (l.Kind == "fish" && Fishing.Game.UnpackClothes(l.Text, out suit, out had))
        {
            Fishing.Keep();
            Unwrap(l.From, f.Name, l.At, suit, had);
            return;
        }
        if (l.Kind == "note")
        {
            if (string.IsNullOrWhiteSpace(l.Text)) return;
            var at = new DateTime(1970, 1, 1).AddMilliseconds(l.At).ToLocalTime();
            var note = new Note { Text = l.Text.Trim(), Time = Office.Show(at.TimeOfDay), Who = f.Name };
            string all = Feed.Words(note.Text);
            if (!l.Picture)
            {
                if (all != null) Feed.Add(new Post { Id = l.Id, From = l.From, Name = f.Name, Text = all, At = l.At }); else News.Add(l.From, f.Name, note.Text, l.At, () => new Write(f.Id, f.Name).Show());
                Scenes.Remind(note, guest == null ? null : guest.Window.Mind); return;
            }
            var ui = Dispatcher.CurrentDispatcher;
            Cloud.Fetch(l.Id, (picture, why) => ui.BeginInvoke(new Action(() =>
            {
                note.Text = note.Text.Replace(Update, "");
                string words = note.Text.Replace(Camera, "");
                // without the picture it is a note with a camera on it, and opening that tries again
                if (picture != null) try { note.Picture = Snap.Print(Snap.Read(picture), Program.Scale); note.Text = words; } catch (Exception e) { if (!Snap.Bad(e)) throw; }
                note.Open = () => new Photo(l.Id, f.Name, words, picture).Show();
                if (all != null) Feed.Add(new Post { Id = l.Id, From = l.From, Name = f.Name, Text = picture == null ? Camera + all : all, At = l.At }, picture); else News.Add(l.From, f.Name, Camera + words, l.At, note.Open);
                var carrier = guests.FirstOrDefault(g => g.Id == l.From && g.LeavingSince < 0);
                Scenes.Remind(note, carrier == null ? null : carrier.Window.Mind);
            })));
            return;
        }
        if (l.Kind == "pet" && l.Text != null && l.Text.StartsWith(Weather.Sign)) { if (Weather.Hear(l.Text) && guest != null) guest.Window.Mind.Tell(f.Name + " gọi mưa nè!", 4); return; }
        string says = l.Kind == "pet" ? " vuốt nè~" : l.Kind == "fish" ? " cho cá nè!" : " chọc nè!";
        if (l.Kind == "poke") News.Add(l.From, f.Name, "chọc bạn", l.At);
        if (l.Kind == "pet")
        {
            Post p; char did = Feed.Hear(l.From, f.Name, l.Text, l.Id, l.At, out p);
            if (did == '?') News.Add(l.From, f.Name, "vuốt mèo của bạn", l.At); // no post at all, only the cat
            else
            {
                bool my = p != null && p.From == Feed.Me; string words = did == 'c' ? ": " + p.Comments.First(c => c.Id == l.Id).Text : "";
                if (did == 'l' && my) News.Add(l.From, f.Name, "vuốt bài của bạn", l.At, () => Program.ShowPost(p.Id));
                else if (did == 'c' && (my || p.Comments.Any(c => c.From == Feed.Me))) News.Add(l.From, f.Name, (my ? "bình luận bài của bạn" : "cũng bình luận") + words, l.At, () => Program.ShowPost(p.Id));
                if (!my || did != 'l' && did != 'c') return; // what others say to each other moves no cat here
                if (did == 'c') says = " bình luận nè!";
            }
        }
        if (Program.Away) return;
        if (l.Kind == "poke" && guest != null && guest.Window.Mind.Free) { guest.Window.Raise(); guest.Window.Mind.MockAt(Program.ChatSpot(), Mimic.Pick(rnd, "Ê ê!", "Hú!", "Làm gì đó?", "Chọc nè!", "Rảnh hông?", "É é é~")); return; }
        var mine = Program.cats.FirstOrDefault(c => c.Coat == MyCoat && c.Mind.Free) ?? Program.cats.FirstOrDefault(c => c.Mind.Free);
        if (l.Kind == "fish") Program.DropFish();
        if (mine == null) return;
        if (l.Kind == "pet") { mine.Mind.Stay(Mood.Happy, 3, null); if (!mine.Coat.IsDog) Voice.Purr(); }
        mine.Mind.Tell(f.Name + says, 6);
    }

    // A present that is in the bag already. name: of the giver, for as long as the friends have not come yet.
    public static void Unwrap(string from, string name, long at, string fish, int n) { Unwrap(from, name, at, "🐟 Cho bạn " + n + " " + fish + " nè!", null); }
    public static void Unwrap(string from, string name, long at, Wardrobe suit, bool had) { Unwrap(from, name, at, "🎁 Tặng bạn bộ " + suit.Name + (had ? "! Có rồi nên thành cá nha" : " nè!"), Program.ShowCloset); }
    static void Unwrap(string from, string name, long at, string words, Action open)
    {
        var f = Cloud.Friends().FirstOrDefault(x => x.Id == from); var guest = guests.FirstOrDefault(g => g.Id == from && g.LeavingSince < 0);
        if (f == null && !Cloud.Knows(from)) return; // the server takes presents from anybody who has my number: they are in the bag, but strangers do not get to write on my screen
        News.Add(from, f != null ? f.Name : string.IsNullOrEmpty(name) ? "Bạn bè" : name, words, at, open);
        Scenes.Remind(new Note { Text = words, Time = Office.Show(new DateTime(1970, 1, 1).AddMilliseconds(at).ToLocalTime().TimeOfDay), Who = f != null ? f.Name : string.IsNullOrEmpty(name) ? "Bạn bè" : name, Open = open }, guest == null ? null : guest.Window.Mind);
    }

    static readonly HashSet<string> told = new HashSet<string>(); // invitations I know of
    public static readonly HashSet<string> Invited = new HashSet<string>(); // since the app was started
    public static void Invite(string id, string name)
    {
        var ui = Dispatcher.CurrentDispatcher;
        Cloud.Invite(id, wrong => ui.BeginInvoke(new Action(() =>
        {
            if (wrong != null) { Scenes.Remind(wrong); return; }
            Invited.Add(id);
            var g = guests.FirstOrDefault(x => x.Id == id); if (g != null) g.Window.Mind.Tell("Để tui nghĩ đã~", 6);
            Changed();
        })));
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
        var mine = Cloud.Guild; var theirs = Cloud.FlagOf(id);
        if (mine != null && mine.Leader == Cloud.Id && !mine.Full && theirs == null) m.Items.Add("Mời vào hội " + mine.Name).Click += delegate { Invite(id, f.Name); };
        m.Items.Add("Ẩn mèo này").Click += delegate { Pin(new[] { id }, false); };
        Program.Popup(m);
    }
}
