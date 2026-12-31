using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

public class Friend
{
    public string Id, Name, Cat, Status; // Cat: a line for Coat.Load. Status: on, away, meet, lunch, home, off
    public long Seen; // server time of the last sign of life, in milliseconds
}

public class Letter { public string Id, From, Kind, Text; public long At; public bool Picture; } // Kind: pet, fish, poke, note. Picture: there is one to fetch with this Id

// The friends on the network: a Firebase Realtime Database, spoken to with plain web requests.
// Nothing here runs before the user goes online. One connection waits for news, everything else is a short request when something happens.
// All of it on two threads of its own, the cats never wait for the network.
public partial class Cloud
{
    // The address and the web key of the database. Both are public by nature, what protects the data are the rules (docs/firebase-rules.json).
    public static string Url = "https://desktop-pets-aadab-default-rtdb.asia-southeast1.firebasedatabase.app", Key = "AIzaSyA1jfgdt6jC0noVQHZBnwySs7bqX2yBm-4", Space = "";
    public static string SignUpUrl = "https://identitytoolkit.googleapis.com/v1/accounts:signUp", TokenUrl = "https://securetoken.googleapis.com/v1/token";
    public static bool Ready { get { return Url != "" && Key != ""; } }

    public const int BeatSeconds = 60;
    public const long GoneAfter = 150000; // no sign of life for this long: offline

    public Action Changed = delegate { }; // something to show is different. Called on the network threads.
    public Action<Letter> Arrived = delegate { };
    public Action Refused = delegate { }; // the server did not take a picture
    public Action<string, Exception> Trouble = delegate { };
    public Action<string> Keep = delegate { }; // save this secret text, it comes back through the constructor

    readonly object gate = new object();
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 4 << 20 };
    BlockingCollection<Action> jobs;
    volatile int run; // counts up with every start and stop, a thread of an older run ends itself
    HttpWebRequest listening;
    Thread worker; // the one that sends

    string id, refresh, code, token;
    DateTime tokenEnds = DateTime.MinValue;
    long clockAhead; // of the server, in milliseconds
    string name = "?", cat = "", status = "on";
    object feed; // everything under feed/<id>
    HashSet<string> trusted = new HashSet<string>(); // those I said yes to
    readonly HashSet<string> met = new HashSet<string>(), greeted = new HashSet<string>(), read = new HashSet<string>();
    volatile bool connected;

    public bool Connected { get { return connected; } }
    public string Id { get { return id; } }
    public string Code { get { return code; } }
    public string Problem { get; private set; }
    public bool Knows(string friend) { lock (gate) return met.Contains(friend); } // a friend, also while the line is down

    // Another computer of mine is the one in use: that one shows my cat, this one only listens.
    volatile bool silent;
    public bool Silent { set { if (silent == value) return; silent = value; if (!value) Sure(() => Tell(Close())); } }
    // Nobody is here who could read a letter, but perhaps at another computer of mine: they stay on the server.
    volatile bool alone;
    public bool Alone { set { if (alone == value) return; alone = value; if (!value) Sure(Collect); } }
    static long Here { get { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds; } }
    public long Now { get { return Here + Interlocked.Read(ref clockAhead); } }

    // secret: what Keep was given before, or empty for someone new
    public Cloud(string secret)
    {
        var p = (secret ?? "").Split('\n');
        if (p.Length < 4) return;
        id = p[0]; refresh = p[1]; code = p[2] == "" ? null : p[2];
        foreach (var f in p[3].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) met.Add(f);
    }
    public string Secret { get { lock (gate) return id == null ? "" : id + "\n" + refresh + "\n" + code + "\n" + string.Join(" ", met.OrderBy(f => f, StringComparer.Ordinal)); } }
    void Remember() { Keep(Secret); }

    // What another computer with this identity has kept. both: there is something new here as well.
    public void Merge(string secret, bool both)
    {
        var p = secret.Split('\n'); if (p.Length < 4 || p[0] != id || p[1] == "") return;
        lock (gate)
        {
            var theirs = p[3].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (!both) foreach (var f in met.Except(theirs).ToArray()) { met.Remove(f); trusted.Remove(f); greeted.Remove(f); }
            foreach (var f in theirs) { met.Add(f); trusted.Add(f); }
            refresh = p[1]; if (p[2] != "") code = p[2];
        }
        Remember(); Changed();
    }

    // Proof of who I am for the server of the accounts. done gets null when it cannot be had right now. Also while this is not started.
    public void Token(Action<string> done)
    {
        new Thread(() =>
        {
            string proof = null;
            try { SignIn(); proof = token; }
            catch (WebException e) { Trouble("token", e); }
            catch (IOException e) { Trouble("token", e); }
            done(proof);
        }) { IsBackground = true }.Start();
    }

    // ---- what the app asks for ----

    public void Start()
    {
        if (jobs != null || !Ready) return;
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        ServicePointManager.DefaultConnectionLimit = Math.Max(6, ServicePointManager.DefaultConnectionLimit);
        Problem = null;
        jobs = new BlockingCollection<Action>();
        Interlocked.Exchange(ref pulling, 0); unknown = false;
        int mine = ++run;
        var todo = jobs; var before = worker;
        new Thread(() => Listen(mine)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
        worker = new Thread(() => { if (before != null) before.Join(); Work(mine, todo); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; // a goodbye still on its way must not arrive after the hello
        worker.Start();
    }

    // Says goodbye and ends the connection. Waits for that no longer than a moment.
    public void Stop()
    {
        if (jobs == null) return;
        var bye = new ManualResetEvent(false);
        jobs.Add(() => { try { if (connected) Tell(Close(), "off"); } finally { bye.Set(); } });
        bye.WaitOne(1500);
        run++;
        jobs.CompleteAdding(); jobs = null;
        var l = listening; if (l != null) try { l.Abort(); } catch (WebException) { }
        connected = false;
        lock (gate) { feed = null; greeted.Clear(); }
        ForgetGuild();
        Changed();
    }

    // Who I am now. Sent only when it is different.
    public void Publish(string newName, string newCat, string newStatus)
    {
        newName = newName.Trim(); if (newName == "") newName = "?";
        if (newName.Length > 16) newName = newName.Substring(0, 16);
        if (newCat.Length > 160) newCat = "";
        if (newName == name && newCat == cat && newStatus == status) return;
        name = newName; cat = newCat; status = newStatus;
        Sure(() => Tell(Close()));
    }

    public List<Friend> Friends()
    {
        lock (gate) return Children(feed, "who").Where(w => trusted.Contains(w.Key)).Select(w => ToFriend(w.Key, w.Value)).Where(f => f != null).OrderBy(f => f.Name).ToList();
    }
    public List<Friend> Asking()
    {
        lock (gate) return Children(feed, "ask").Where(w => !trusted.Contains(w.Key)).Select(w => ToFriend(w.Key, w.Value)).Where(f => f != null).ToList();
    }
    // asked by me, no answer yet
    public int Waiting { get { lock (gate) return trusted.Count(t => !met.Contains(t)); } }

    // done gets null when the request is on its way, otherwise what is wrong
    public void Ask(string friendCode, Action<string> done)
    {
        friendCode = friendCode.Trim().ToUpperInvariant();
        if (friendCode == code) { done("Đây là mã của bạn mà"); return; }
        if (friendCode.Length != 6 || !friendCode.All(c => c < 128 && char.IsLetterOrDigit(c))) { done("Mã có 6 chữ và số"); return; }
        if (!connected) { done("Chưa kết nối"); return; }
        Do(() =>
        {
            string answer = "Không gửi được, thử lại sau";
            try
            {
                var who = Get("codes/" + friendCode) as string;
                if (who == null) { answer = "Không có mã này"; return; }
                Put("ok/" + id + "/" + who, true);
                lock (gate) trusted.Add(who);
                if (Children(feed, "ask").ContainsKey(who)) { Accept(who); answer = null; return; } // both asked each other
                Put("feed/" + who + "/ask/" + id, new Dictionary<string, object> { { "n", name }, { "c", cat }, { "t", Stamp } });
                answer = null;
            }
            finally { done(answer); Changed(); }
        });
    }

    public void Accept(string friend)
    {
        Sure(() =>
        {
            Put("ok/" + id + "/" + friend, true);
            lock (gate) trusted.Add(friend);
            Delete("feed/" + id + "/ask/" + friend);
            Tell(new[] { friend });
            Changed();
        });
    }
    public void Decline(string friend) { Sure(() => Delete("feed/" + id + "/ask/" + friend)); }

    public void Unfriend(string friend)
    {
        lock (gate) { trusted.Remove(friend); met.Remove(friend); greeted.Remove(friend); flaggedTo.Remove(friend); }
        Changed();
        Remember();
        Sure(() =>
        {
            Delete("feed/" + friend + "/who/" + id);
            Delete("feed/" + friend + "/ask/" + id);
            Delete("ok/" + id + "/" + friend);
            Delete("feed/" + id + "/who/" + friend);
            Delete("feed/" + friend + "/flag/" + id);
            Delete("feed/" + id + "/flag/" + friend);
        });
    }

    // The name of a letter starts with the time: sent twice it is still one letter, and they stay in order.
    public string NewKey() { return Now.ToString("x12") + Guid.NewGuid().ToString("N").Substring(0, 8); }
    // key: when several get the same letter, it has the same name for all of them.
    public void Send(string friend, string kind, string text = null, byte[] picture = null, string key = null)
    {
        var m = new Dictionary<string, object> { { "f", id }, { "k", kind }, { "t", Stamp } };
        if (text != null) m["x"] = text.Length > 120 ? text.Substring(0, 120) : text;
        if (key == null) key = NewKey();
        string path = "feed/" + friend + "/in/" + key;
        if (picture != null)
        {
            m["p"] = true;
            // The picture first, so it is there when the letter comes. Not in the letter: all letters are read again with every new connection.
            Sure(() =>
            {
                try { Put("pics/" + friend + "/" + key, Convert.ToBase64String(picture)); Put(path, m); }
                catch (Denied) { Refused(); throw; }
            });
        }
        else if (text != null) Sure(() => Put(path, m)); else Do(() => Put(path, m)); // a late poke is no fun
    }

    // done gets the picture, or null and why not. It is gone from the server after that. Called on the network thread.
    public void Fetch(string key, Action<byte[], string> done)
    {
        if (!connected) { done(null, "Đang mất mạng"); return; }
        Do(() =>
        {
            byte[] picture = null; string why = "Chưa tải được";
            try
            {
                var s = Get("pics/" + id + "/" + key) as string;
                if (s == null) why = "Ảnh không còn nữa"; else picture = Convert.FromBase64String(s);
            }
            catch (FormatException) { why = "Ảnh bị hỏng"; }
            finally { done(picture, why); }
            if (picture != null) Sure(() => Delete("pics/" + id + "/" + key));
        });
    }

    // Pictures nobody opened in three days. The name of a picture starts with the time.
    void Sweep()
    {
        try
        {
            var all = Answer(Address("pics/" + id) + "&shallow=true", "GET", null, null) as Dictionary<string, object>;
            if (all != null) foreach (var key in all.Keys.Where(k => string.CompareOrdinal(k, (Now - 3 * 24 * 3600000L).ToString("x12")) < 0)) Delete("pics/" + id + "/" + key);
        }
        catch (Denied) { } // a server with the rules from before there were pictures
    }

    // ---- pulling together ----

    Pull latest; int pulling; // what is still to be sent, and whether that is under way
    volatile bool unknown; // the server has the rules from before there were giants
    long pulledAt, stamped; // when mine was sent, by the clock here, and the time the server gave to it

    // How far I am, to all friends and to my own box: from the time the server puts on that one the clock is set.
    public void Send(Pull p)
    {
        if (unknown) return;
        lock (gate) latest = p;
        if (Interlocked.Exchange(ref pulling, 1) == 1) return; // the one on its way takes this along
        Do(() =>
        {
            Interlocked.Exchange(ref pulling, 0);
            Pull now; lock (gate) now = latest;
            var m = new Dictionary<string, object> { { "r", now.Round }, { "e", now.Effort + Giant.Mark(now) }, { "h", now.Heaves }, { "a", now.Active }, { "w", now.Awake }, { "t", Stamp } };
            Interlocked.Exchange(ref pulledAt, Here);
            var all = new[] { id }.Concat(Close()).ToArray();
            try { Request("PATCH", "feed", all.ToDictionary(f => f + "/pull/" + id, f => (object)m)); }
            catch (Denied) // one of them no longer wants to see me, Tell finds out who
            {
                foreach (var f in all) try { Put("feed/" + f + "/pull/" + id, m); } catch (Denied) { if (f == id) { unknown = true; return; } }
            }
        });
    }

    // What friends did in this round, and what I did as far as the server knows.
    public List<Pull> Pulls(long round) { return Pulls().Where(p => p.Round == round).ToList(); }
    // The last one of everybody.
    public List<Pull> Pulls()
    {
        lock (gate)
            return Children(feed, "pull").Where(p => p.Key == id || trusted.Contains(p.Key)).Select(p => new { p.Key, Data = p.Value as Dictionary<string, object> }).Where(p => p.Data != null).Select(p =>
            {
                var o = new Pull { Id = p.Key, Round = Num(p.Data, "r"), Effort = (int)Num(p.Data, "e"), Heaves = (int)Num(p.Data, "h"), Active = Is(p.Data, "a"), Awake = Is(p.Data, "w") };
                Giant.Read(o, Part(p.Data, "e"));
                return o;
            }).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
    }
    static double Part(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && (v is decimal || v is double) ? Convert.ToDouble(v) % 1 : 0; } // what is behind the comma
    static bool Is(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v is bool && (bool)v; }

    // The server says it either way: {"path":"/pull/x"} or {"path":"/","data":{"pull/x":...}}
    static bool OnlyPulls(string path, object data)
    {
        var parts = data as Dictionary<string, object>;
        return path.StartsWith("/pull/") || path == "/" && parts != null && parts.Count > 0 && parts.Keys.All(k => k.StartsWith("pull/"));
    }

    // The date on an answer is only good to the second. This is, up to half the way there and back.
    void SetClock()
    {
        long at; lock (gate) { var mine = Children(Children(feed, "pull"), id); at = Num(mine, "t"); }
        if (at == 0 || at == stamped) return;
        stamped = at;
        long sent = Interlocked.Read(ref pulledAt), here = Here;
        if (sent != 0 && here - sent < 1500) Interlocked.Exchange(ref clockAhead, at - (sent + here) / 2);
    }

    // ---- the thread that sends ----

    void Do(Action job) { var j = jobs; if (j != null && !j.IsAddingCompleted) try { j.Add(job); } catch (InvalidOperationException) { } }

    // Tried again when the line is back.
    // shortcut: kept in memory only, closing the app without a line loses it. Save to a file if that ever hurts.
    readonly ConcurrentQueue<Action> unsent = new ConcurrentQueue<Action>();
    void Sure(Action job)
    {
        Do(() =>
        {
            try { job(); }
            catch (Denied) { throw; }
            catch (WebException e) { var a = e.Response as HttpWebResponse; if (a == null || (int)a.StatusCode >= 500) unsent.Enqueue(() => Sure(job)); throw; } // the server is ill, not saying no
            catch (IOException) { unsent.Enqueue(() => Sure(job)); throw; }
        });
    }

    void Work(int mine, BlockingCollection<Action> todo)
    {
        var beat = DateTime.UtcNow;
        while (mine == run)
        {
            Action job;
            try { if (!todo.TryTake(out job, 1000)) job = null; }
            catch (InvalidOperationException) { return; }
            try
            {
                if (job != null) job();
                else if (connected && unsent.TryDequeue(out job)) job();
                else if (connected && (DateTime.UtcNow - beat).TotalSeconds >= BeatSeconds) { beat = DateTime.UtcNow; Tell(Close()); }
            }
            catch (WebException e) { Trouble("send", e); }
            catch (IOException e) { Trouble("send", e); }
        }
    }

    // the friends who said yes as well
    string[] Close() { lock (gate) return Children(feed, "who").Keys.Where(trusted.Contains).ToArray(); }

    static readonly Dictionary<string, object> Stamp = new Dictionary<string, object> { { ".sv", "timestamp" } };

    // Shows my cat to these friends, all in one request. Every minute again in full: whatever went wrong before, it is right after that.
    void Tell(string[] friends, string state = null)
    {
        if (friends.Length == 0 || silent) return;
        try { Request("PATCH", "feed", friends.ToDictionary(f => f + "/who/" + id, f => (object)new Dictionary<string, object> { { "n", name }, { "c", cat }, { "s", state ?? status }, { "t", Stamp } })); }
        catch (Denied)
        {
            if (friends.Length > 1) { foreach (var f in friends) Tell(new[] { f }, state); return; }
            // this one no longer wants to see me
            lock (gate) { trusted.Remove(friends[0]); met.Remove(friends[0]); greeted.Remove(friends[0]); }
            Delete("ok/" + id + "/" + friends[0]);
            Delete("feed/" + id + "/who/" + friends[0]);
            Remember(); Changed();
        }
    }

    // ---- the thread that waits for news ----

    void Listen(int mine)
    {
        int failed = 0;
        while (mine == run)
        {
            try
            {
                SignIn();
                if (code == null) MakeCode();
                var mineOk = Get("ok/" + id) as Dictionary<string, object>;
                lock (gate) { trusted = new HashSet<string>(mineOk == null ? new string[0] : mineOk.Keys.ToArray()); greeted.Clear(); }
                Sweep();
                Stream(mine, () => failed = 0);
            }
            catch (Denied e) { Problem = "Server từ chối"; Trouble("listen", e); token = null; }
            catch (WebException e) { if (mine == run) { Problem = "Mất mạng, đang nối lại"; Trouble("listen", e); } }
            catch (IOException) { Problem = "Mất mạng, đang nối lại"; }
            catch (ObjectDisposedException) { }
            if (mine != run) return;
            connected = false;
            Changed();
            // 2, 4, 8 ... up to 60 seconds, not all computers at the same moment
            int wait = (int)(Math.Min(60, 2 << Math.Min(5, failed++)) * (700 + new Random().Next(600)));
            for (; wait > 0 && mine == run; wait -= 200) Thread.Sleep(200);
        }
    }

    void Stream(int mine, Action good)
    {
        var r = (HttpWebRequest)WebRequest.Create(Address("feed/" + id));
        r.Accept = "text/event-stream";
        r.AllowAutoRedirect = true;
        r.ReadWriteTimeout = 75000; // the server says something at least every 30 seconds
        r.Timeout = 20000;
        r.KeepAlive = true;
        listening = r;
        using (var answer = r.GetResponse())
        using (var lines = new StreamReader(answer.GetResponseStream(), Encoding.UTF8))
        {
            string what = null, line;
            while (mine == run && (line = lines.ReadLine()) != null)
            {
                if (line.StartsWith("event: ")) { what = line.Substring(7); continue; }
                if (!line.StartsWith("data: ")) continue;
                if (what == "put" || what == "patch")
                {
                    var d = (Dictionary<string, object>)json.DeserializeObject(line.Substring(6));
                    lock (gate) feed = Tree.Apply(feed, (string)d["path"], d["data"], what == "patch");
                    if (!connected) { connected = true; Problem = null; good(); lock (gate) flaggedTo.Clear(); Sure(() => LookGuild()); }
                    // these come many times a second while everybody pulls, and change nothing else
                    if (OnlyPulls((string)d["path"], d["data"])) SetClock(); else News();
                }
                else if (what == "auth_revoked") { tokenEnds = DateTime.MinValue; return; } // comes about every hour
                else if (what == "cancel") throw new Denied("cancel");
            }
        }
    }

    // Looks through what is there after every change.
    void News()
    {
        string[] fresh; string[] left;
        bool newFaces;
        lock (gate)
        {
            var who = Children(feed, "who");
            fresh = who.Keys.Where(f => trusted.Contains(f) && greeted.Add(f)).ToArray();
            newFaces = fresh.Count(met.Add) > 0;
            left = met.Where(f => !who.ContainsKey(f)).ToArray(); // was a friend, took the cat back
            foreach (var f in left) { met.Remove(f); trusted.Remove(f); greeted.Remove(f); flaggedTo.Remove(f); }
        }
        if (fresh.Length > 0) Sure(() => Tell(fresh)); // they show up here: show up there
        foreach (var f in left) { var gone = f; Sure(() => { Delete("ok/" + id + "/" + gone); Delete("feed/" + id + "/flag/" + gone); }); }
        if (newFaces || left.Length > 0) Remember();
        Collect();
        Listened(fresh.Length > 0);
        Changed();
    }

    void Collect()
    {
        if (alone) return;
        var letters = new List<KeyValuePair<string, Letter>>();
        lock (gate)
            foreach (var x in Children(feed, "in"))
            {
                if (!read.Add(x.Key)) continue;
                var m = x.Value as Dictionary<string, object>;
                letters.Add(new KeyValuePair<string, Letter>(x.Key, m == null ? null : new Letter { Id = x.Key, Picture = m.ContainsKey("p"), From = Str(m, "f"), Kind = Str(m, "k"), Text = Str(m, "x"), At = Num(m, "t") }));
            }
        foreach (var l in letters)
        {
            string key = l.Key;
            Sure(() => Delete("feed/" + id + "/in/" + key));
            // a pat from yesterday is nothing to wake up for, a message or a present is
            if (l.Value != null && trusted.Contains(l.Value.From) && Now - l.Value.At < (!string.IsNullOrEmpty(l.Value.Text) ? 3 * 24 * 3600000L : 300000)) Arrived(l.Value);
        }
    }

    // ---- who I am for the server ----

    readonly object signing = new object();
    void SignIn()
    {
        lock (signing)
        {
            if (token != null && DateTime.UtcNow < tokenEnds) return;
            Dictionary<string, object> a;
            if (string.IsNullOrEmpty(refresh))
            {
                a = (Dictionary<string, object>)Post(SignUpUrl + "?key=" + Key, "application/json", "{\"returnSecureToken\":true}");
                id = Str(a, "localId"); refresh = Str(a, "refreshToken"); token = Str(a, "idToken"); code = null;
                Remember();
            }
            else
            {
                a = (Dictionary<string, object>)Post(TokenUrl + "?key=" + Key, "application/x-www-form-urlencoded", "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refresh));
                token = Str(a, "id_token");
                string next = Str(a, "refresh_token");
                if (!string.IsNullOrEmpty(next) && next != refresh) { refresh = next; Remember(); }
            }
            int seconds; if (!int.TryParse(Str(a, "expiresIn") ?? Str(a, "expires_in"), out seconds)) seconds = 3600;
            tokenEnds = DateTime.UtcNow.AddSeconds(seconds - 300);
        }
    }

    void MakeCode()
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // none that look alike
        for (int i = 0; ; i++)
        {
            var bytes = new byte[6];
            using (var dice = new RNGCryptoServiceProvider()) dice.GetBytes(bytes);
            string c = new string(bytes.Select(b => letters[b % letters.Length]).ToArray());
            try { Put("codes/" + c, id); code = c; Remember(); Changed(); return; }
            catch (Denied) { if (i > 5) throw; } // taken
        }
    }

    // ---- requests ----

    public class Denied : IOException { public Denied(string s) : base(s) { } }

    string Address(string path) { return Url.TrimEnd('/') + "/" + path + ".json?auth=" + token + (Space == "" ? "" : "&ns=" + Space); }

    object Get(string path) { return Request("GET", path, null); }
    void Put(string path, object value) { Request("PUT", path, value); }
    void Delete(string path) { try { Request("DELETE", path, null); } catch (Denied) { } } // gone, or never was mine

    object Request(string method, string path, object body)
    {
        SignIn();
        string address = Address(path) + (method == "GET" ? "" : "&print=silent");
        return Answer(address, method, body == null ? null : json.Serialize(body), "application/json");
    }
    object Post(string address, string type, string body) { return Answer(address, "POST", body, type); }

    object Answer(string address, string method, string body, string type)
    {
        var r = (HttpWebRequest)WebRequest.Create(address);
        r.Method = method; r.Timeout = 15000; r.ReadWriteTimeout = 15000; r.UserAgent = "MeoCung";
        if (body != null)
        {
            var b = Encoding.UTF8.GetBytes(body);
            r.ContentType = type; r.ContentLength = b.Length;
            using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
        }
        try
        {
            using (var a = (HttpWebResponse)r.GetResponse())
            using (var text = new StreamReader(a.GetResponseStream(), Encoding.UTF8))
            {
                DateTime there;
                if (DateTime.TryParse(a.Headers["Date"], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out there))
                {
                    long ahead = (long)(there - DateTime.UtcNow).TotalMilliseconds + 500; // the rest of that second is cut off
                    if (Math.Abs(ahead - Interlocked.Read(ref clockAhead)) > 1000) Interlocked.Exchange(ref clockAhead, ahead); // SetClock knows better
                }
                string s = text.ReadToEnd();
                return s == "" ? null : json.DeserializeObject(s);
            }
        }
        catch (WebException e)
        {
            var a = e.Response as HttpWebResponse;
            if (a == null) throw;
            int n = (int)a.StatusCode;
            string why = ""; using (var t = new StreamReader(a.GetResponseStream())) why = t.ReadToEnd();
            if (n == 401 || n == 403) throw new Denied(method + " " + new Uri(address).AbsolutePath + ": " + why);
            if (why.Contains("TOKEN_EXPIRED") || why.Contains("USER_NOT_FOUND") || why.Contains("INVALID_REFRESH_TOKEN")) { refresh = null; token = null; } // the server forgot me: start over
            throw;
        }
    }

    // ---- reading what comes ----

    static Friend ToFriend(string key, object value)
    {
        var d = value as Dictionary<string, object>;
        return d == null || Str(d, "n") == null ? null : new Friend { Id = key, Name = Str(d, "n"), Cat = Str(d, "c") ?? "", Status = Str(d, "s") ?? "off", Seen = Num(d, "t") };
    }
    internal static Dictionary<string, object> Children(object node, string name)
    {
        object v; var d = node as Dictionary<string, object>;
        return d != null && d.TryGetValue(name, out v) && v is Dictionary<string, object> ? (Dictionary<string, object>)v : new Dictionary<string, object>();
    }
    internal static string Str(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : null; }
    internal static long Num(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && (v is long || v is int || v is decimal || v is double) ? Convert.ToInt64(v) : 0; }
}

// A copy of a part of the database, kept up to date by the changes the server sends.
public static class Tree
{
    public static object Apply(object root, string path, object data, bool merge)
    {
        var steps = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (merge)
        {
            var parts = data as Dictionary<string, object>;
            if (parts != null) foreach (var p in parts) root = Put(root, steps.Concat(p.Key.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)).ToArray(), 0, p.Value);
            return root;
        }
        return Put(root, steps, 0, data);
    }

    // null when nothing is left, like in the database
    static object Put(object node, string[] steps, int at, object data)
    {
        if (at == steps.Length) return data;
        var old = node as Dictionary<string, object>;
        var d = old == null ? new Dictionary<string, object>() : new Dictionary<string, object>(old); // readers may still hold the old one
        object child; d.TryGetValue(steps[at], out child);
        child = Put(child, steps, at + 1, data);
        if (child == null) d.Remove(steps[at]); else d[steps[at]] = child;
        return d.Count == 0 ? null : d;
    }
}
