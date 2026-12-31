using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Threading;

// The account of this user: the app asks, the server decides (server/PROTOCOL.md). Everything in here is on the UI thread.
static class Account
{
    public static string Site = "https://meo-cung.petdesktop.workers.dev"; // "" until there is a server: then the bag is on this computer, as it always was
    public static bool Ready { get { return Site != ""; } }
    public static bool SignedIn { get { return session != null; } }
    public static bool Open { get { return !Ready || SignedIn; } } // may fish, buy clothes and have friends
    public static bool Up { get; private set; } // the line is up, and the server has said how things stand
    public static bool Busy { get; private set; } // signing in
    public static string Problem { get; private set; } // for the user, or null
    public static bool Trying { get { return line != null; } } // the line is up or will be. If not, Problem says why
    public static int Sessions { get; private set; }
    public static int Left { get; private set; } // fish that can still be caught today
    public static string Id { get; private set; }
    public static Action Changed = delegate { };

    // Something that all computers of this user have in common. There: as the server has it, null when it never got any. Mine: hash of what I sent last, the answer may have got lost.
    class Shared { public string What, There, Mine; public long Rev; public bool Dirty, Sent; public double Next; }
    static readonly Shared herd = new Shared { What = "herd" }, friends = new Shared { What = "friends" };

    static Dispatcher ui; static Line line; static string session, linked; // linked: who I am for the friends, as the server knows it
    static Action cancel; static int tries; // the sign-in that is under way
    static int number; static readonly Dictionary<int, Action<string, Dictionary<string, object>>> waiting = new Dictionary<int, Action<string, Dictionary<string, object>>>(); static double askedAt; // requests without an answer
    static long cast = -1; static bool landed; static double again; // the line in the water; its fish is out, but not yet in the bag; when to ask once more
    static DateTime enough; // the day on which the cat has said that it is enough
    static bool linking, settled, moving; static double linkAt; // moving: the old bag of this computer was put away just now
    static bool here = true; static double nextHere; // of all computers of this account this is the one that was used last. The others are silent for the friends.
    static readonly HashSet<string> shown = new HashSet<string>(); // presents
    const string Offline = "Đang mất mạng, chờ chút nha";

    public static void Load()
    {
        if (!Ready) return;
        ui = Dispatcher.CurrentDispatcher;
        Fishing.Game.Obey(judge);
        foreach (var l in Saves.Read(Saves.Unsent).Split('\n')) { var m = Line.Read(l); if (m != null) unsent.Add(m); }
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += delegate { Tick(); }; t.Start();
        var p = Saves.Open(Saves.Session).Split('\n'); // the session, the herd here comes from that one of the server, was it changed after that, what was sent last, and are there changes to the friends
        if (p[0] == "") return;
        session = p[0];
        if (p.Length == 5) { long.TryParse(p[1], out herd.Rev); herd.Dirty = p[2] == "1"; herd.Mine = p[3]; friends.Dirty = p[4] == "1"; }
        Connect();
    }
    static void Remember() { Saves.Lock(Saves.Session, session == null ? "" : string.Join("\n", session, herd.Rev, herd.Dirty || herd.Sent ? 1 : 0, herd.Mine, friends.Dirty || friends.Sent ? 1 : 0)); }

    public static void Stop()
    {
        if (line == null) return;
        Push(true);
        line.Stop(true); line = null;
    }

    static void Connect()
    {
        var made = new Line(Site, session); line = made;
        Action<Action> here = act => ui.BeginInvoke(new Action(() => { if (line == made) act(); })); // one that was given up may still have a word on its way
        made.Heard = m => here(() => Hear(m));
        made.Broke = () => here(() => { Down(); Problem = "Mất mạng, đang nối lại"; Changed(); });
        made.Ended = why => here(() =>
        {
            if (why == 401 || why == 4001) { Forget("Máy này đã đăng xuất, đăng nhập lại nha"); return; }
            line = null; Down();
            Problem = why == 426 ? "Bản này cũ rồi, bấm Cập nhật nha" : "Tài khoản này đang bị khoá";
            Changed();
        });
        made.Start();
    }

    // Nobody answers any more. What has to get there is asked again later, see unsent.
    static void Down()
    {
        Up = false; linking = false; again = 0;
        var all = waiting.Values.ToList(); waiting.Clear();
        foreach (var w in all) w("line", null);
    }

    // ---- signing in and out ----

    public static void SignIn()
    {
        if (!Ready || SignedIn || Busy) return;
        int mine = ++tries; Busy = true; Problem = null;
        cancel = Line.SignIn(Site, (s, wrong) => ui.BeginInvoke(new Action(() =>
        {
            if (mine != tries) return;
            Busy = false; Problem = wrong;
            if (s != null) { session = s; herd.Rev = 0; herd.Dirty = false; Remember(); Connect(); }
            Changed();
            if (s != null) { herd.Dirty = false; Remember(); } // going online has just saved the name of this computer, but the one of the account counts
        })));
        Changed();
    }
    public static void CancelSignIn() { if (!Busy) return; tries++; cancel(); Busy = false; Changed(); }

    public static void SignOut()
    {
        if (!SignedIn) return;
        if (Up) { Push(true); Ask(Message("out", "me", true), null); }
        Forget(null);
    }
    public static void SignOutOthers(Action<string> done) { Ask(Message("out"), (why, a) => done(Words(why))); }
    public static void Erase(Action<string> done) { Ask(Message("erase"), (why, a) => { done(Words(why)); if (why == null) Forget(null); }); }

    // The account leaves this computer, and with it who I am for the friends.
    static void Forget(string why)
    {
        if (line != null) line.Stop(false); line = null;
        Down();
        bool safe = friends.There != null && friends.There == Guests.Cloud.Secret; // a computer that signs in later gets it from the server
        if (!safe) PutAside();
        session = linked = Id = null; settled = false; here = true; cast = -1; landed = false; Sessions = 0; shown.Clear();
        foreach (var s in new[] { herd, friends }) { s.There = s.Mine = null; s.Rev = 0; s.Dirty = s.Sent = false; }
        Remember();
        Fishing.Game.Obey(judge); Fishing.Changed();
        Guests.Adopt("");
        Problem = why; Changed();
    }

    // Who I am for the friends has to make room for somebody else. The next one who signs in here without an identity gets it back. One that waits there already
    // stays: whoever came after that one was signed in, and most of what they have is on the server.
    static void PutAside() { if (Guests.Cloud.Id != null && Saves.Read(Saves.OldSecret) == "") Saves.Write(Saves.OldSecret, Saves.Read(Saves.Secret)); }

    // ---- questions and answers ----

    static Dictionary<string, object> Message(string t, params object[] more)
    {
        var m = new Dictionary<string, object> { { "t", t } };
        for (int i = 0; i < more.Length; i += 2) m[(string)more[i]] = more[i + 1];
        return m;
    }
    // done gets null, or why not: a word of the server, or "line" when it broke before the answer came.
    static void Ask(Dictionary<string, object> m, Action<string, Dictionary<string, object>> done)
    {
        if (done == null) done = delegate { };
        int n = ++number; var with = new Dictionary<string, object>(m); with["n"] = n;
        if (!Up || !line.Say(with)) { done("line", null); return; }
        if (waiting.Count == 0) askedAt = Program.Now;
        waiting[n] = done;
    }
    static string Words(string why)
    {
        switch (why)
        {
            case null: return null;
            case "line": return "Mạng rớt giữa chừng, xem lại rồi thử tiếp nha";
            case "poor": return "Chưa đủ cá, đi câu thêm nha";
            case "had": return "Bộ này có rồi mà";
            case "nobody": return "Bạn này chưa đăng nhập nên chưa nhận được quà";
            case "self": return "Quà cho chính mình thì hông được nha";
            case "young": return "Tài khoản mới 3 ngày đầu chưa tặng quà được nha";
            case "limit": return "Hôm nay đủ rồi, mai nha";
            case "unknown": return "Món này lạ quá, bấm Cập nhật rồi thử lại nha";
            default: return "Chưa được, chờ chút rồi thử lại nha";
        }
    }

    public static void Buy(Outfit o, Action<string> done) { if (!Up) done(Offline); else Ask(Message("buy", "skin", o.ToString()), (why, a) => done(Words(why))); }
    public static void PayGuild(Action<string> done) { Ask(Message("pay", "what", "guild"), (why, a) => done(Words(why))); }

    // Presents and giants must get there, and only once: they stay in a file until there is an answer, and the server knows them again by their key or round.
    static readonly List<Dictionary<string, object>> unsent = new List<Dictionary<string, object>>(); static readonly Dictionary<string, Action<string>> givers = new Dictionary<string, Action<string>>(); static double unsentAt;
    static void KeepUnsent() { var json = new JavaScriptSerializer(); Saves.Write(Saves.Unsent, string.Join("\n", unsent.Select(m => json.Serialize(m)))); }

    public static void Give(string uid, Species fish, int n, Action<string> done) { Give(Message("give", "to", uid, "fish", fish.Name, "count", n), done); }
    public static void Give(string uid, Wardrobe suit, Action<string> done) { Give(Message("give", "to", uid, "skin", suit.Kind.ToString()), done); }
    static void Give(Dictionary<string, object> m, Action<string> done)
    {
        if (!Up) { done(Offline); return; }
        string key = Guid.NewGuid().ToString("N"); m["key"] = key; givers[key] = done;
        Must(m);
    }
    public static void Giant(long round) { if (SignedIn) Must(Message("giant", "round", round)); }
    static void Must(Dictionary<string, object> m) { m["of"] = Id ?? ""; unsent.Add(m); KeepUnsent(); Send(m); }

    static void Send(Dictionary<string, object> m)
    {
        if (!Up || (string)m["of"] != "" && (string)m["of"] != Id) return; // of somebody else who was signed in here
        Ask(m, (why, a) =>
        {
            if (why == "line") return;
            if (why == "busy" || why == "early") { unsentAt = Program.Now + (why == "busy" ? 60 : 3); return; }
            unsent.Remove(m); KeepUnsent();
            Action<string> done; string key = Cloud.Str(m, "key");
            if (key == null) return; // a giant: what is not in the bag now is too old
            if (givers.TryGetValue(key, out done)) { givers.Remove(key); done(Words(why)); }
            else if (why != null) Scenes.Remind("Có món quà chưa tới. " + Words(why));
        });
    }

    // ---- what the server says ----

    static void Hear(Dictionary<string, object> m)
    {
        switch (Cloud.Str(m, "t"))
        {
            case "me": Me(m); break;
            case "bag": Left = (int)Cloud.Num(m, "left"); Fishing.Take(m, false); break;
            case "cast": Cast(m); break;
            case "bite":
                if (Cloud.Num(m, "id") != cast) break;
                var fish = Species.Find(Cloud.Str(m, "fish"));
                Fishing.Game.Hook(fish, Real(m, "kg"), Real(m, "heavy"));
                if (fish == null) Fishing.Answer("Con này lạ quá, bấm Cập nhật mới biết là con gì nha"); // the server has it right
                break;
            case "wait": if (Cloud.Num(m, "id") == cast) again = Program.Now + Math.Max(.2, Real(m, "s")); break;
            case "full":
                if (Cloud.Num(m, "id") != cast) break;
                again = Program.Now + Math.Max(5, Real(m, "s"));
                if (enough != DateTime.Today) { enough = DateTime.Today; Fishing.Answer("Hôm nay câu đủ rồi, mai câu tiếp nha~"); }
                break;
            case "notice": Unwrap(new object[] { m }); break;
            case "here": here = false; break;
            case "sessions": Sessions = (int)Cloud.Num(m, "n"); Changed(); break;
            case "keep": Kept(Cloud.Str(m, "what") == "herd" ? herd : friends, m); break;
            case "ok": case "no":
                Action<string, Dictionary<string, object>> done; int n = (int)Cloud.Num(m, "n");
                if (!waiting.TryGetValue(n, out done)) break;
                waiting.Remove(n); askedAt = Program.Now;
                done(Cloud.Str(m, "t") == "ok" ? null : Cloud.Str(m, "why") ?? "?", m);
                break;
        }
    }
    static double Real(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is IConvertible && !(v is string) ? Convert.ToDouble(v) : 0; }

    // Always the first one: how things stand, whatever was lost before.
    static void Me(Dictionary<string, object> m)
    {
        Up = true; Problem = null; Id = Cloud.Str(m, "id"); Sessions = (int)Cloud.Num(m, "sessions"); linked = Cloud.Str(m, "linked");
        moving |= Fishing.PutAway();
        var bag = Cloud.Children(m, "bag"); Left = (int)Cloud.Num(bag, "left");
        Fishing.Take(bag, true);
        var c = Cloud.Children(m, "cast");
        if (Cloud.Num(c, "id") != cast) Cast(c); else if (landed) Land(); else Fishing.Game.Again();

        string name = Cloud.Str(m, "name"); told = name;
        var keep = Cloud.Children(m, "keep");
        if (!string.IsNullOrEmpty(name) && !herd.Dirty && name != Guests.MyName) { Guests.MyName = name; Guests.Save(); herd.Dirty = false; }
        foreach (var s in new[] { herd, friends }) { s.Sent = false; s.Next = 0; if (keep.ContainsKey(s.What)) Kept(s, Cloud.Children(keep, s.What)); else { s.Rev = 0; s.There = null; s.Dirty = true; } }

        object notices; if (m.TryGetValue("notices", out notices)) Unwrap(notices as object[] ?? new object[0]);
        foreach (var u in unsent.ToList()) Send(u);
        settled = false; linkAt = 0; Befriend();
        Changed();
    }

    static readonly Judge judge = new Judge { Bite = calm => Say(Message("bite", "id", cast, "calm", Math.Round(calm, 3), "king", Throne.Mine)), Land = () => { landed = true; Land(); } };
    static void Land() { Say(Message("land", "id", cast)); }
    static void Say(object m) { if (Up) line.Say(m); }
    static void Cast(Dictionary<string, object> c) { cast = Cloud.Num(c, "id"); landed = false; again = 0; Fishing.Game.Cast(Real(c, "need"), Real(c, "ago")); }

    static void Unwrap(object[] notices)
    {
        var some = notices.OfType<Dictionary<string, object>>().ToList(); if (some.Count == 0) return;
        foreach (var n in some.Where(n => shown.Add(Cloud.Str(n, "id"))))
        {
            string from = Cloud.Str(n, "from"), name = Cloud.Str(n, "name"); long at = Cloud.Num(n, "at"); Outfit o; object had;
            if (Cloud.Str(n, "what") == "fish") Guests.Unwrap(from, name, at, Cloud.Str(n, "fish"), (int)Cloud.Num(n, "n"));
            else if (Enum.TryParse(Cloud.Str(n, "skin"), out o) && Wardrobe.Of(o) != null) Guests.Unwrap(from, name, at, Wardrobe.Of(o), n.TryGetValue("had", out had) && Equals(had, true));
        }
        Say(Message("seen", "ids", some.Select(n => n["id"]).ToArray()));
    }

    static void Tick()
    {
        double now = Program.Now;
        if (Scenes.Idle < 2 && now > nextHere && (!here || Sessions > 1)) // again every minute: the others may have missed it. Not more often, or two people at two computers would never stop
        {
            nextHere = now + 60; Say(Message("here"));
            here = true;
        }
        Guests.Cloud.Silent = !here; Guests.Cloud.Alone = !here || Sessions != 1 && Scenes.Idle > 300; // 0: not known yet
        if (!Up) return;
        if (again != 0 && now > again) { again = 0; if (landed) Land(); else Fishing.Game.Again(); }
        if (waiting.Count > 0 && now - askedAt > 30) { line.Drop(); return; } // it is up, but nobody is there
        if (unsentAt != 0 && now > unsentAt) { unsentAt = 0; foreach (var u in unsent.ToList()) Send(u); }
        if (linkAt != 0 && now > linkAt) { linkAt = 0; Befriend(); }
        if (settled)
        {
            if (moving && Fishing.OldClothes.Any(o => !Fishing.Game.Owned.Contains(o))) Scenes.Remind("Đồ cũ ở máy này không mang sang tài khoản được, tiếc ghê. Câu cá rồi đổi lại nha");
            moving = false; Program.Undress();
        }
        Push(false);
    }

    // ---- the same cats and friends on every computer ----

    static string told; // the name the server has
    public static void KeepHerd() { if (!SignedIn || herd.Dirty) return; herd.Dirty = true; Remember(); }
    public static void KeepFriends() { if (!SignedIn || friends.Dirty) return; friends.Dirty = true; Remember(); }
    static string HerdText { get { return "cat\t" + Guests.MyCoat.Name + "\n" + Program.HerdText; } } // the one that stands for me comes first, for the herd that is no cat

    static void Push(bool atOnce)
    {
        if (!Up) return;
        if (herd.Dirty && Guests.MyName != "" && Guests.MyName != told && (atOnce || Program.Now > herd.Next)) Say(Message("name", "name", told = Guests.MyName));
        Push(herd, HerdText, atOnce);
        if (linked != null && linked == Guests.Cloud.Id) Push(friends, Guests.Cloud.Secret, atOnce);
    }
    static void Push(Shared s, string text, bool atOnce)
    {
        if (!s.Dirty || s.Sent || !atOnce && Program.Now < s.Next) return;
        s.Dirty = false; s.Next = Program.Now + 10;
        if (text == s.There || Encoding.UTF8.GetByteCount(text) > 8192) { Remember(); return; }
        s.Sent = true; s.Mine = Hash(text); Remember(); // the app may be closed before the answer is here
        Ask(Message("keep", "what", s.What, "rev", s.Rev, "text", text), (why, a) =>
        {
            s.Sent = false;
            if (why == null) { s.There = text; s.Rev = Cloud.Num(a, "rev"); }
            else if (why != "big") { s.Dirty = true; if (why != "line" && why != "old") s.Next = Program.Now + 600; } // old: the newer one comes along, or did just now
            Remember();
        });
    }
    static string Hash(string text) { return Updater.Hash(Encoding.UTF8.GetBytes(text)); }

    // Another computer has changed it, or this one was away.
    static void Kept(Shared s, Dictionary<string, object> k)
    {
        string text = Cloud.Str(k, "text") ?? ""; long rev = Cloud.Num(k, "rev"); bool mine = s.Dirty || s.Sent;
        if (s == herd)
        {
            s.There = text;
            if (mine && (rev == s.Rev || Hash(text) == s.Mine)) { s.Rev = rev; s.Dirty = true; return; } // the one here is newer
            int cut = text.IndexOf('\n'), n;
            if (text != HerdText && cut > 4 && text.Substring(cut + 1).Split('\n').Any(l => Coat.Load(l, out n) != null))
            {
                if (s.Rev == 0 && Saves.Read(Saves.OldHerd) == "") Saves.Write(Saves.OldHerd, Saves.Read(Saves.Herd)); // from before the first sign-in here
                Program.TakeHerd(text.Substring(cut + 1));
                Guests.MyCat = text.Substring(4, cut - 4); Guests.Save();
                Guests.Changed(); Fishing.Changed();
            }
            s.Rev = rev; s.Dirty = false; Remember(); // only now, all of that looked like a change of mine
            return;
        }
        s.There = text; s.Rev = rev;
        string who = text.Split('\n')[0];
        if (who == Guests.Cloud.Id) { Guests.Cloud.Merge(text, mine); s.Dirty |= mine; }
        else if (who == linked) { Problem = null; PutAside(); Guests.Adopt(text); }
    }

    // Is that who I am for the friends? Not when another computer of this account is somebody else.
    public static bool Knows(string id) { return !Ready || SignedIn && id != null && (linked == null || linked == id); }

    // The account and the friends have to know the same me: presents are addressed that way.
    public static void Befriend()
    {
        if (!Up || linking) return;
        if (linked != null)
        {
            settled = true;
            if (linked != Guests.Cloud.Id) Problem = "Mở Mèo cưng ở máy cũ một lần để bạn bè qua máy này nha"; // that one had no time to send them
            Guests.GoOnline();
            return;
        }
        string old = Guests.Cloud.Id == null ? Saves.Open(Saves.OldSecret) : "";
        if (old != "")
        {
            Saves.Write(Saves.OldSecret, ""); Guests.Adopt(old);
            string cats = Saves.Read(Saves.OldHerd);
            if (herd.There == null && cats != "") { Program.TakeHerd(cats); Guests.MyName = Guests.MyCat = ""; Guests.Save(); Guests.Changed(); Fishing.Changed(); } // theirs as well. The name here is that of somebody else, and theirs is not known any more
        }
        if (Guests.Cloud.Id == null && !Guests.Online) { settled = true; return; } // nobody yet. Going online comes back to this.
        linking = true; var c = Guests.Cloud;
        c.Token(token => ui.BeginInvoke(new Action(() =>
        {
            if (!Up || c != Guests.Cloud || token == null) { linking = false; linkAt = Program.Now + 30; return; }
            Ask(Message("link", "token", token, "own", Fishing.OldClothes.Select(o => o.ToString()).ToArray()), (why, a) =>
            {
                linking = false;
                if (why == null) { linked = c.Id; friends.Dirty = true; Befriend(); }
                else if (why == "taken") { Guests.Adopt(""); Befriend(); } // of another account that was signed in here: that one keeps it, I start as someone new
                else if (why == "had") line.Drop(); // another computer was faster, "me" says who I am
                else linkAt = Program.Now + 60;
            });
        })));
    }
}
