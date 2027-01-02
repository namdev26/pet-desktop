using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D = System.Drawing;

// Test.exe [preview.png] [screenshot.png ...]: checks the cats' behaviour, then draws every pose and cat.ico.
// Test.exe screens <folder> [name]: see Screens.cs.
// Test.exe rules: writes server/src/rules.json, what the server has to know of fish and clothes.
static class Test
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception("FAIL: " + what); }

    [STAThread]
    static void Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "rules") { File.WriteAllText(RulesFile, Rules()); return; }
        Saves.Folder = Path.Combine(Path.GetTempPath(), "MeoCungTest"); // never what the user has
        if (a.Length > 1 && a[0] == "screens") { Screens.Run(a[1], a.Length > 2 ? a[2] : null); return; }
        Looks(); Life(); Chasing(); Angling(); Sight(); Chatting(); OfficeDay(); Paws(); Pictures(); Strangers(); Turns(); Giants(); Shots(); Guilded(); Judged(); Presents(); Lined(); Signed(); Welcomed(); Storms(); Posted();
        Check(File.Exists(RulesFile) && File.ReadAllText(RulesFile).Replace("\r", "") == Rules(), "the server has other fish or prices: run Test.exe rules in the folder of the project");
        Check(string.Join(" ", Herd.Parse("0 3 x 99", 5)) == "0 3 1 5 1", "reads the saved herd, damaged parts become 1");
        Check(string.Join(" ", Herd.Parse("", 4)) == "1 1 1 1", "first start shows every cat");
        Check(Herd.ParseSize("") == .55 && Herd.ParseSize("80") == .8 && Herd.ParseSize("9999") == 1.2 && Herd.ParseSize("x") == .55, "reads the saved size");
        Console.WriteLine("OK");
        if (a.Length > 0) { Preview(a[0]); MakeIcon(Path.Combine(Path.GetDirectoryName(a[0]), "cat.ico")); }
        foreach (var f in a.Skip(1))
            using (var b = new D.Bitmap(f))
                foreach (var l in new Eyes().Find(b, new D.Rectangle[0])) Console.WriteLine("{0}: x {1}-{2}, y {3}", Path.GetFileName(f), l.X1, l.X2, l.Y);
    }

    // The feed: comes back from the disk as it was, keeps its limit and one king, and never shows what was meant for one.
    static void Posted()
    {
        Feed.Load(""); Check(Feed.All.Count == 0 && Feed.Text == "", "nothing to begin with");
        Feed.Take(new Post { Id = "a", From = "f1", Name = "Li\tnh", Text = "hai\r\ndòng\tnè", At = 5, Picture = true, Paws = new HashSet<string> { "f2", Feed.Me } });
        Feed.Take(new Post { Id = "b", Kind = "cry", From = "f2", Name = "Cá Khô", Text = "", At = 9, Color = 3, Mark = 7 });
        Feed.Take(new Post { Id = "c", From = Feed.Me, Text = "của tui", At = 7, Sent = new HashSet<string> { "l1", "l2" } });
        string text = Feed.Text; Feed.Load("rubbish\n" + text.Replace("\n", "\r\n") + "\nnote\tx\n" + text);
        Check(Feed.Text == text && string.Join("", Feed.All.Select(p => p.Id)) == "bca", "the same comes back, the newest first, damaged and double lines are left out");
        var one = Feed.All[2]; Check(one.Picture && one.Paws.SetEquals(new[] { "f2", Feed.Me }) && one.Name == "Li nh" && !one.Text.Contains("\n") && Feed.All[0].Color == 3 && Feed.All[0].Mark == 7 && Feed.All[1].Sent.Contains("l2"), "with everything in it");
        // what others think of it, without the disk: Hear writes, so only its rules are tried here
        var talk = new Post { Id = "t", From = "f1" }; int letter = 0; Func<string, string, bool> says = (who, words) => Feed.Do(talk, Feed.Read(who, who, words, "l" + letter++, letter));
        Check(Feed.Read("f9", "", "", "l", 1) == null && Feed.Read("f9", "", null, "l", 1) == null, "a stroke for the cat is none for a post");
        Check(Feed.Read("f9", "", "0199abc", "l", 1).What == 'l' && Feed.Read("f9", "", "0199abc", "l", 1).Post == "0199abc", "the first version with a feed only likes");
        Check(says("f2", "l t") && !says("f2", "l t") && talk.Paws.Count == 1 && says("f2", "u t") && !says("f2", "u t") && talk.Paws.Count == 0, "liked once, and taken back");
        Check(says("f2", "c t  xin\u001fchào\tnhé ") && talk.Comments[0].Text == "xin chào nhé" && !says("f2", "c t") && !says("f2", "c t   "), "a comment is one clean line, and never empty");
        string cid = talk.Comments[0].Id; Check(!says("f3", "d t " + cid) && says("f2", "d t " + cid) && talk.Comments.Count == 0, "nobody else takes it away");
        says("f3", "c t hỗn"); Check(says("f1", "d t " + talk.Comments[0].Id), "but who posted it does");
        for (int i = 0; i < Feed.Longest + 5; i++) says("f2", "c t " + i); Check(talk.Comments.Count == Feed.Longest && talk.Comments[0].Text == "5" && Post.Load(talk.Save()).Save() == talk.Save() && Post.Load(talk.Save()).Comments.Count == Feed.Longest, "the oldest make room, and they come back from the disk");
        Check(Post.Load("note\tx\tf1\t5\t0\t0 0\t\t\tLinh\tchào").Comments.Count == 0, "posts from the version before there were comments are read");
        Check(PostView.Who(new[] { "An" }) == "An" && PostView.Who(new[] { "An", "Hà" }) == "An và Hà" && PostView.Who(new[] { "An", "Hà", "Chi", "Vy" }) == "An, Hà và 2 bạn khác", "who liked it");
        Feed.Take(new Post { Id = "k1", Kind = "king", At = 20 }); Feed.Take(new Post { Id = "k2", Kind = "king", At = 21 });
        Check(Feed.All.Count(p => p.Kind == "king") == 1 && Feed.All[0].Id == "k2", "only one king");
        for (int i = Feed.All.Count; i < Feed.Most; i++) Check(Feed.Take(new Post { Id = "n" + i, At = 100 + i }).Count == 0, "room for it");
        var gone = Feed.Take(new Post { Id = "last", At = 999 }); Check(gone.Count == 1 && gone[0].Id == "a" && Feed.All[0].Id == "last", "the oldest makes room");
        Check(Feed.Words("chào") == null && Feed.Words("📷 Gửi bạn ảnh nè!") == null, "what one person gets stays with that person");
        Check(Feed.Words(Guests.ToAll + "chào") == "chào" && Feed.Words(Guests.ToAll + Guests.Camera + "đẹp hông" + Guests.Update) == "đẹp hông", "for everybody, without the signs");
        long now = 1000000000000; Check(Feed.Ago(now + 5000, now) == "vừa xong" && Feed.Ago(now - 61000, now) == "1 phút trước" && Feed.Ago(now - 7200000, now) == "2 giờ trước" && Feed.Ago(now - 90000000, now) == "1 ngày trước" && Feed.Ago(now - 9 * 86400000L, now).Contains("/"), "how long ago");
        Feed.Load("");

        var o = Office.Parse(""); o.Reminders.Add(new Reminder { At = new TimeSpan(15, 0, 0), Text = "nước" }); o.Reminders.Add(new Reminder { At = new TimeSpan(16, 0, 0), Text = "" }); o.Reminders.Add(new Reminder { At = new TimeSpan(9, 0, 0), Text = "mỗi ngày", Everyday = true });
        Func<DateTime, string> plan = d => string.Join(" ", o.Coming(d).Select(p => Office.Show(p.Key)));
        Check(plan(new DateTime(2026, 12, 31, 8, 0, 0)) == "9:00 11:45 15:00 18:00" && plan(new DateTime(2026, 12, 31, 15, 30, 0)) == "18:00", "what is still to come today");
        Check(plan(new DateTime(2027, 1, 2, 8, 0, 0)) == "9:00", "on a Saturday only what is for every day");
    }

    // The rain cloud: comes to an end whatever the cats do, stays on the screen, and leaves nobody standing.
    static void Storms()
    {
        double old = Brain.Size; int hats = 0, dodged = 0, most = 0, pops = 0; double longest = 0;
        for (int seed = 0; seed < 120; seed++)
        {
            Brain.Size = seed % 3 == 0 ? .3 : seed % 3 == 1 ? .55 : 1.2; Brain.Things.Clear(); Brain.Cats.Clear();
            var rnd = new Random(seed); var w = new World { Floors = new[] { new Ledge(0, 1920, 1032), new Ledge(1920, 3840, 900) }, Ledges = Enumerable.Range(0, 6).Select(k => { double x = rnd.Next(3300); return new Ledge(x, x + 300, 250 + rnd.Next(600)); }).ToArray() };
            for (int k = 0; k <= seed % 4; k++) Brain.Cats.Add(new Brain(rnd.Next(100, 3700), 0, new Random(seed * 9 + k)) { Dog = k == 2, Clothes = k == 0 && seed % 2 == 0 ? Outfit.Rain : Outfit.None });
            for (int i = 0; i < 300; i++) foreach (var c in Brain.Cats) c.Update(.016, w, new Point());
            while (!Storm.Fits(Brain.Cats[0])) Brain.Cats[0].Update(.016, w, new Point());
            var s = new Storm(Brain.Cats[0], w, rnd); double t = 0, before = 9;
            while (s.Step(.016, w, Brain.Cats))
            {
                t += .016;
                foreach (var c in Brain.Cats) { c.Update(.016, w, new Point()); if (c.Mood == Mood.Run && c.WordsLeft > 0) dodged++; }
                if (seed % 10 == 9 && Math.Abs(t - 14) < .01) Brain.Cats[0].Set(Mood.Held, 0); // picked up by the user, and put down
                if (seed % 10 == 9 && Math.Abs(t - 18) < .01) Brain.Cats[0].Drop();
                if (s.Popped < before) { pops++; Check(before > .7, "it does not flicker"); } before = s.Popped;
                Check(t < 90 && !double.IsNaN(s.X + s.Y + s.Size), "the cloud does not come to an end, " + seed);
                Check(s.X > -300 * Brain.Size && s.X < 3840 + 300 * Brain.Size, "the cloud left the screen: " + s.X);
                most = Math.Max(most, s.Drops.Count + s.Bits.Count);
            }
            longest = Math.Max(longest, t); if (s.Hatted) hats++; Check(!s.Hatted || seed % 2 == 0, "a hat is only for a raincoat");
            s.Free(); Check(Brain.Cats.All(c => c.Out || c.Free || c.Mood != Mood.Sit || c.Since < 25), "nobody is kept");
        }
        Console.WriteLine("Rain: {0} hats out of 60, at most {1} drops, {2:0} s at the longest, pops up {3:0.0} times", hats, most, longest, pops / 120.0);
        Check(hats > 40 && pops > 100 && dodged > 1000 && most < 260, "the raincoat gets its hat, the others run"); Brain.Cats.Clear();
        // at the pond: gets wet, says something, and stays where it is
        Brain.Size = .3;
        for (int seed = 0; seed < 40; seed++)
        {
            var w = new World { Floors = new[] { new Ledge(0, 1920, 1032) } }; var rnd = new Random(seed); int said = 0; double t = 0, wet = 0; var picked = new List<Brain>();
            var fisher = new Brain(300 + 30 * seed, seed % 2 == 0 ? 1032 : 700, rnd) { Wear = Prop.Rod, Hold = Mood.Sit, Clothes = seed % 4 == 1 ? Outfit.Rain : Outfit.None }; fisher.Set(Mood.Sit, 1); // the pond may hang anywhere on the screen
            var other = new Brain(900, 1000, new Random(seed + 7)); var both = new List<Brain> { fisher }; if (seed % 3 == 0) { both.Add(other); Brain.Cats.Add(other); for (int i = 0; i < 400; i++) other.Update(.016, w, new Point()); }
            Check(Storm.Fits(fisher), "who fishes can be rained on"); double x = fisher.X, y = fisher.Y;
            var s = new Storm(fisher, w, rnd) { Choose = some => { picked.Add(some[0]); return some[0]; } };
            while (s.Step(.016, w, both)) { t += .016; if (seed % 3 == 0) other.Update(.016, w, new Point()); if (fisher.WordsLeft > 0) { said++; fisher.WordsLeft = 0; } if (s.Drops.Any(d => Math.Abs(d.X - x) < 40 * Brain.Size)) wet += .016; Check(t < 90, "it comes to an end at the pond, " + seed); }
            Check(said > 0 && wet > 2 && fisher.X == x && fisher.Y == y && fisher.Mood == Mood.Sit && fisher.Wear == Prop.Rod && fisher.Free, "it got wet and fishes on: " + seed + ", " + said + ", " + wet); Check(!s.Hatted || seed % 3 == 0, "no hat at the pond"); Brain.Cats.Clear();
        }
        // the same for everybody
        var ids = new[] { "a1", "b2", "c3", "d4" }; Check(Enumerable.Range(0, 50).All(i => Weather.Lot(i, ids) == Weather.Lot(i, ids.Reverse())) && Enumerable.Range(0, 60).Select(i => Weather.Lot(i, ids)).Distinct().Count() == 4 && Weather.Lot(1, new string[0]) == null, "one cat for all screens, and everybody gets a turn");
        var rains = Enumerable.Range(0, 500).Select(i => Weather.Start(240000 + i)).ToArray(); Check(rains.Skip(1).Zip(rains, (b, a) => b - a).All(d => d >= 1800 && d <= 12600), "two of them are never close together");
        // shaking itself dry it stays whole
        foreach (var coat in Art.Coats.Concat(new[] { Art.Dog })) for (int i = 0; i < 28; i++)
        {
            var rig = new Rig(2) { Cutout = true }; for (int k = 0; k < 90; k++) rig.Update(.016, Mood.Sit, 0, 0, 0, i % 2 == 0, new Vector());
            rig.Shake = i / 30.0; var g = new DrawingGroup(); using (var dc = g.Open()) rig.Draw(dc, coat, false);
            Check(new Rect(0, 0, Art.W, Art.H).Contains(g.Bounds), "cut off while it shakes itself: " + coat.Name + " " + g.Bounds);
        }
        Brain.Size = old;
    }

    // The fish that everybody pulls out together: the same for all, and neither a gift nor hopeless.
    static void Giants()
    {
        var starts = Enumerable.Range(0, 2000).Select(i => Giant.Start(4000000 + i)).ToArray(); var gaps = starts.Skip(1).Zip(starts, (b, a0) => b - a0).ToArray();
        Check(gaps.Min() >= 300 && gaps.Max() <= 600 && gaps.Distinct().Count() > 100, "one every five to ten minutes: " + gaps.Min() + " to " + gaps.Max());
        Check(Enumerable.Range(3970000, 1000).All(s => Giant.Start(s) == s * 450L + 20 + Giant.Dice(s, 0, 151)), "older versions are there at the same second");
        Check(gaps.Min() > Giant.Gather + Giant.Length + Giant.Tally + Giant.Over, "one is over before the next");
        Check(starts.All(r => Giant.Planned(r - 19) == r && Giant.Planned(r + 20) == r && Giant.Planned(r - 25) == 0 && Giant.Planned(r + 50) == 0), "it is there at its time, and not joined at the very end");
        for (long r = 1000; r < 1200; r++) for (int k = 0; k < Giant.Calls; k++)
        {
            double c = Giant.Call(r, k); Check(c >= 0 && c + Giant.CallLength < Giant.Length - 1 && (k == 0 || c > Giant.Call(r, k - 1) + Giant.CallLength + 2), "the calls do not run into each other");
            Check(Giant.Calling(r, c + 1) == k && Giant.Calling(r, c - .1) == -1, "and are heard in time");
        }
        // after seconds of work each, with so many of them in time for every call
        Func<int, int, int, double> done = (people, work, heave) => Giant.Done(Enumerable.Range(0, people).Select(i => new Pull { Id = "p" + i, Effort = work, Heaves = i < heave ? 15 : 0, Awake = true }).ToList());
        foreach (int n in new[] { 2, 5, 10 })
        {
            Check(done(n, 45, 0) >= 1 && done(n, 25, n) >= 1, n + " who work and heave get it out");
            Check(done(n, 25, 0) < 1 && done(n, 0, n) < 1 && done(n, 30, n / 2) < 1, n + " who hardly do anything do not");
        }
        var sleeper = new List<Pull> { new Pull { Id = "b", Effort = 50, Awake = true }, new Pull { Id = "a", Effort = 45, Awake = true }, new Pull { Id = "c" } };
        Check(Giant.Heads(sleeper) == 2 && Giant.Done(sleeper) == 1 && Giant.Best(sleeper).Id == "b", "one who is not at the desk makes it no heavier");
        sleeper.Reverse(); Check(Giant.Best(sleeper).Id == "b" && Giant.Best(new[] { new Pull { Id = "z" } }) == null, "the strongest is the same in every order");
        var crew = Giant.Everybody(new[] { new Pull { Id = "a", Joined = true }, new Pull { Id = "z", Host = true }, new Pull { Id = "b", Offers = true }, new Pull { Id = "o", Effort = 9 }, new Pull { Id = "m", Effort = 9 } }, new[] { new Friend { Id = "m" }, new Friend { Id = "b" } });
        Check(string.Join("", crew.Select(p => p.Id)) == "zam", "the host, who joined, who fishes with an older version, and nobody who was not asked");
        var three = new[] { new Pull { Id = "a", Effort = 9 }, new Pull { Id = "b", Effort = 9, Host = true }, new Pull { Id = "c", Effort = 9 } }; var luck = new int[3];
        for (long r = 0; r < 20000; r++) luck["abc".IndexOf(Giant.Draw(r, three).Id)]++;
        Check(Math.Abs(luck[1] - 10000) < 400 && Math.Abs(luck[0] - 5000) < 300, "who helps is half as lucky as the host: " + string.Join(" ", luck));
        Check(Giant.Draw(3, new[] { three[1] }) == three[1] && done(1, 45, 0) == 1, "one alone gets it out, and gets it");
        var hosts = new int[3]; for (long r = 0; r < 3000; r++) hosts["abc".IndexOf(Giant.First(r, three).Id)]++;
        Check(hosts.All(n => n > 850), "it bites at everybody as often: " + string.Join(" ", hosts));
        foreach (int kind in new[] { 1, 2, 3 }) foreach (int who in new[] { 0, 1, Giant.Hash("somebody"), 1048575 }) foreach (int ago in new[] { 0, 1, 63 }) foreach (int work in new[] { 0, 1, 20, 21, 59 })
        {
            var p = new Pull { Offers = kind == 1, Joined = kind == 2, Host = kind == 3, King = who, Ago = ago }; double sent = work + Giant.Mark(p); var o = new Pull();
            var json = new System.Web.Script.Serialization.JavaScriptSerializer(); Giant.Read(o, Convert.ToDouble(((System.Collections.Generic.Dictionary<string, object>)json.DeserializeObject("{\"e\":" + json.Serialize(sent) + "}"))["e"]) % 1); // as it goes to the server and back
            Check(o.Offers == p.Offers && o.Joined == p.Joined && o.Host == p.Host && o.King == who && o.Ago == ago && Convert.ToInt64(sent) == work && sent <= 60, "what is behind the comma comes through, and older versions cut it off");
        }
        var old = new Pull(); Giant.Read(old, .25); var older = new Pull(); Giant.Read(older, .125); var oldest = new Pull(); Giant.Read(oldest, 0); Check(old.Joined && older.Joined && !oldest.In, "the marks of the last versions are understood");
        for (int k = 0; k < 100; k++) { int step = Giant.Arrow(4, 7, (k + 1) / 100.0) - Giant.Arrow(4, 7, k / 100.0); Check(step == 0 || step == 1 || step == -6, "the arrow skips nobody"); }
        var a = new Angler(new Random(1)); a.Haul(Giant.Fish(77), Giant.Weight(77), Giant.Share(77));
        Check(a.Book[Giant.Fish(77).Name].Count == 1 && Giant.Share(77).All(s => a.Stock(s.Key.Name) == s.Value), "it is in the book, the rest in the stock");
        var again = new Angler(new Random(1)); again.Load(a.Save()); Check(again.Save() == a.Save() && again.Book.ContainsKey(Giant.Fish(77).Name), "and still there after a restart");
        string f; int m; Check(!a.Unpack(Species.Giants[0].Name + "|1", out f, out m), "a giant is no present");
        Check(Enumerable.Range(0, 60).Select(r => Giant.Fish(r)).Distinct().Count() == Species.Giants.Length, "all of them come");
    }

    // The pictures to keep: nothing cut off in any clothes, see-through where nothing is, and the very colour that was chosen.
    static void Shots()
    {
        const int n = 160;
        Func<BitmapSource, byte[]> read = b => { var all = new byte[n * n * 4]; new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0).CopyPixels(all, n * 4, 0); return all; };
        foreach (var coat in new[] { Art.Coats[0], Art.Dog })
            foreach (Outfit o in Enum.GetValues(typeof(Outfit)))
                foreach (var pose in Studio.Poses)
                {
                    var dressed = coat.Copy(); dressed.Clothes = o;
                    var dots = read(new Shot { Coat = dressed, Pose = pose, Left = (int)o % 2 == 0 }.Print(n));
                    Check(Enumerable.Range(0, n).All(i => dots[i * 4 + 3] == 0 && dots[(i * n) * 4 + 3] == 0 && dots[(i * n + n - 1) * 4 + 3] == 0 && dots[((n - 1) * n + i) * 4 + 3] == 0), "whole, with air around it: " + o + " " + pose);
                    Check(Enumerable.Range(0, n * n).Count(i => dots[i * 4 + 3] == 255) > n * n / 12, "and there is a cat: " + o + " " + pose);
                }
        var plain = read(new Shot { Coat = Art.Coats[0], Back = Art.C("#A9DAE3"), Glow = false }.Print(n));
        Check(plain[0] == 0xE3 && plain[1] == 0xDA && plain[2] == 0xA9 && plain[3] == 255, "the colour that was chosen");
        var packed = Studio.Pack(new Shot { Coat = Art.Coats[0] }); var c = new byte[4];
        BitmapFrame.Create((Stream)packed.GetData("PNG")).CopyPixels(new Int32Rect(0, 0, 1, 1), c, 4, 0); Check(c[3] == 0, "copied see-through");
        packed.GetImage().CopyPixels(new Int32Rect(0, 0, 1, 1), c, 4, 0); Check(c.All(x => x == 255), "and white for those who cannot take that");
    }

    // What follows from who is in a guild. The network part and the rules of the server are tried by Guilds.cs.
    static void Guilded()
    {
        Check(Guild.Clean("  Cá \n Khô\t ", 12) == "Cá Khô" && Guild.Clean(" \r\n ", 12) == "" && Guild.Clean(null, 12) == "" && Guild.Clean("Hội những người lười", 12) == "Hội những ng" && Guild.Clean("12345678901😺", 12) == "12345678901", "a name is one short line");
        var g = new Guild { Id = "x", Name = "x", Leader = "a", Seen = 1000, Mates = { new Mate { Id = "a" }, new Mate { Id = "b" }, new Mate { Id = "c" } }, CryDay = 7, Cried = 2 };
        Check(g.After("a") == "b" && g.After("b") == "a" && new Guild { Mates = { new Mate { Id = "a" } } }.After("a") == null, "the one who was there first leads next");
        Check(g.CriesLeft(7) == 1 && g.CriesLeft(8) == 3 && new Guild { CryDay = 7, Cried = 9 }.CriesLeft(7) == 0, "so many cries a day");
        Check(!g.Leaderless(1000 + Guild.Lost) && g.Leaderless(1001 + Guild.Lost), "two weeks");
        Check(Flag.Marks.All(m => Species.Find(m) != null) && Flag.Strong.Length == Flag.Pale.Length && Flag.Strong.Length == Flag.ColorNames.Length && Guild.Price.All(p => Species.Find(p.Key) != null), "there are such pictures, colours and fish");
        Check(new Flag { Color = 99, Mark = -1 }.Ink == Flag.Strong[0], "a colour from a newer version");
        var a = new Angler(new Random(1)); foreach (var p in Guild.Price) a.Move(p.Key, p.Value); Check(a.Pay(Guild.Price) && !a.Enough(Guild.Price) && !a.Pay(Guild.Price) && Guild.Price.All(p => a.Stock(p.Key) == 0), "paid once");
    }

    // How often a new pose is drawn on a screen with 60 refreshes a second, and that a crowd takes turns.
    static void Turns()
    {
        var frame = typeof(Program).GetField("frame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Func<bool, int, int[]> poses = (calm, seat) => Enumerable.Range(0, 60).Where(i => { frame.SetValue(null, i); return Program.Due(calm, seat); }).ToArray();
        Check(poses(false, 0).Length == 30, "a cat that does something is drawn 30 times a second: " + poses(false, 0).Length);
        Check(poses(true, 0).Length == 20, "a cat that sits 20 times: " + poses(true, 0).Length);
        Check(!poses(true, 0).Intersect(poses(true, 1)).Any() && !poses(true, 1).Intersect(poses(true, 2)).Any(), "neighbours are not drawn in the same moment");
        Program.Strain = 2; Check(poses(true, 0).Length == 10, "half as often on a computer that does not keep up"); Program.Strain = 1;
    }

    // What others write must never come out of the cat as if the user had sent it.
    static void Strangers()
    {
        var mine = new System.Windows.Controls.TextBox { AcceptsReturn = false }; var theirs = new System.Windows.Controls.TextBox { IsReadOnly = true }; var page = new System.Windows.Controls.RichTextBox { IsReadOnly = true };
        var all = new System.Windows.Controls.StackPanel(); foreach (var c in new System.Windows.Controls.Control[] { mine, theirs, page }) { c.Height = 40; all.Children.Add(c); }
        System.Windows.Automation.AutomationProperties.SetAutomationId(mine, "mine"); System.Windows.Automation.AutomationProperties.SetAutomationId(theirs, "theirs"); System.Windows.Automation.AutomationProperties.SetAutomationId(page, "page");
        var w = new Window { Content = all, Width = 300, Height = 200, Left = -5000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, ShowInTaskbar = false }; w.Show();
        var root = System.Windows.Automation.AutomationElement.FromHandle(new System.Windows.Interop.WindowInteropHelper(w).Handle);
        Action<string, string> write = (id, s) => w.Dispatcher.Invoke(new Action(() => { if (id == "page") { page.Document.Blocks.Clear(); page.AppendText(s); } else (id == "mine" ? mine : theirs).Text = s; }));
        // letter by letter, and then it is gone: a message that was sent. keys: somebody is typing here
        Func<string, bool, List<string>> act = (id, keys) =>
        {
            var said = new List<string>(); var chat = new ChatWatch { Reading = true, Teasing = false }; chat.Noticed = (m, s, p) => { if (m == Moment.Sent) said.Add(s); };
            Func<System.Windows.Automation.AutomationElement> focus = () => root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.AutomationIdProperty, id));
            write(id, ""); chat.Step(Place.Friends, true, focus);
            for (int i = 1; i <= 14; i++) { write(id, "tối nay ăn lẩu".Substring(0, i)); if (!keys && i == 1) for (int k = 0; k < 8; k++) chat.Step(Place.Friends, false, focus); chat.Step(Place.Friends, keys, focus); }
            write(id, ""); chat.Step(Place.Friends, keys, focus);
            return said;
        };
        List<string> a = null, b = null, c1 = null, d = null; Exception wrong = null;
        var t = new System.Threading.Thread(() => { try { a = act("mine", true); b = act("theirs", true); c1 = act("page", true); d = act("mine", false); } catch (Exception e) { wrong = e; } }); t.Start();
        while (t.IsAlive) { w.Dispatcher.Invoke(new Action(() => { }), System.Windows.Threading.DispatcherPriority.Background); System.Threading.Thread.Sleep(1); }
        w.Close(); if (wrong != null) throw wrong;
        Check(a.Count == 1 && a[0] == "tối nay ăn lẩu", "what the user types and sends is noticed: " + string.Join("|", a));
        Check(b.Count == 0, "a message that can only be read is not the user's: " + string.Join("|", b));
        Check(c1.Count == 0, "nor is the page with the messages: " + string.Join("|", c1));
        Check(d.Count == 0, "nor what appears without a key being pressed: " + string.Join("|", d));
    }

    static void Pictures()
    {
        var rnd = new Random(5);
        foreach (var size in new[] { new[] { 3840, 2160 }, new[] { 900, 9000 }, new[] { 1, 1 }, new[] { 640, 400 } })
        {
            var noise = new byte[size[0] * size[1] * 4]; rnd.NextBytes(noise); // nothing is harder to make small
            var p = Snap.Pack(BitmapSource.Create(size[0], size[1], 96, 96, PixelFormats.Bgr32, null, noise, size[0] * 4)); var back = Snap.Read(p);
            Check(p.Length <= Snap.Most && back.PixelWidth <= size[0] && Math.Abs(back.PixelWidth / (double)back.PixelHeight / (size[0] / (double)size[1]) - 1) < .02, "small enough, and not squeezed: " + size[0] + "x" + size[1] + ", " + p.Length);
        }
        Func<BitmapSource, int, int, Color> at = (b, x, y) => { var c = new byte[4]; new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0).CopyPixels(new Int32Rect(x, y, 1, 1), c, 4, 0); return Color.FromRgb(c[2], c[1], c[0]); };
        // red on the left, blue on the right, and an alpha of nothing at all as screenshots have it
        var dots = new byte[40 * 20 * 4]; for (int i = 0; i < 800; i++) dots[i * 4 + (i % 40 < 20 ? 2 : 0)] = 255;
        var shot = BitmapSource.Create(40, 20, 96, 96, PixelFormats.Bgra32, null, dots, 160);
        var d = new DataObject(); d.SetData(DataFormats.Bitmap, shot);
        var got = Snap.Read(Snap.Pack(Snap.From(d)));
        Check(got.PixelWidth == 40 && at(got, 5, 10).R > 200 && at(got, 5, 10).B < 60 && at(got, 35, 10).B > 200, "a screenshot keeps its colours");
        Check(at(Snap.Read(Snap.Pack(shot)), 5, 10).G > 240, "see-through becomes white");
        d.SetData(DataFormats.UnicodeText, "words"); Check(Snap.From(d) == null && Snap.From(new DataObject()) == null, "words are pasted as words");
        foreach (var size in new[] { new[] { 1920, 1080 }, new[] { 300, 4000 }, new[] { 30, 20 } })
            foreach (var scale in new[] { 1, 1.25, 2 })
            {
                var big = BitmapSource.Create(size[0], size[1], 96, 96, PixelFormats.Bgr32, null, new byte[size[0] * size[1] * 4], size[0] * 4); var print = Snap.Print(big, scale);
                Check(print.Width <= 210.5 && print.Height <= 160.5 && print.PixelWidth <= size[0] && print.PixelHeight <= size[1], "fits into the paws, and is not blown up: " + size[0] + " at " + scale + ", " + print.Width + "x" + print.Height);
            }
        // a photo taken upright
        var about = new BitmapMetadata("jpg"); about.SetQuery("/app1/ifd/{ushort=274}", (ushort)6);
        var e = new JpegBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(shot, PixelFormats.Bgr24, null, 0), null, about, null));
        string file = Path.Combine(Path.GetTempPath(), "MeoCungTest.jpg"); using (var f = File.Create(file)) e.Save(f);
        d = new DataObject(); d.SetData(DataFormats.FileDrop, new[] { "C:\\x.txt", file }); var up = Snap.From(d); File.Delete(file);
        Check(up.PixelWidth == 20 && up.PixelHeight == 40 && at(up, 10, 5).R > 200 && at(up, 10, 35).B > 200, "a photo from a phone stands upright");
        try { Snap.Read(new byte[] { 1, 2, 3 }); Check(false, "rubbish is no picture"); } catch (Exception x) { Check(Snap.Bad(x), "rubbish is turned down: " + x.GetType()); }
    }

    static void Looks()
    {
        int n;
        var rnd = new Random(3);
        for (int i = 0; i < 200; i++)
        {
            var c = Coat.New(rnd, Art.Coats);
            var again = Coat.Load(c.Save(2), out n);
            Check(again != null && n == 2 && again.Look == c.Look && again.Name == c.Name, "a cat is saved and read again: " + c.Save(2));
        }
        Check(Coat.Load("1\tPlain\t#FFFFFF\t#FFFFFF\t#FFFFFF\t-\tNone\t#FFFFFF\t ", out n) == null && Coat.Load("1\tPlain\tpurpleish\t#FFFFFF\t#FFFFFF\t-\tNone\t#FFFFFF\tBơ", out n) == null && Coat.Load("rubbish", out n) == null && Coat.Load("1\t77\t#FFFFFF\t#FFFFFF\t#FFFFFF\t-\tNone\t#FFFFFF\tBơ", out n) == null, "damaged lines are left out");
        Check(Coat.Load(Art.Coats[0].Save(99), out n) != null && n == Herd.Max, "not more cats than allowed");
        Coat dog = Coat.Load(Art.Dog.Save(5), out n);
        Check(dog != null && dog.IsDog && dog.Look == Art.Dog.Look && n == 1, "the dog is saved and loaded, and never more than one");
        var dice = new Random(3); var other = Art.Coats[0].Copy();
        Check(Enumerable.Range(0, 500).All(k => { other.Shuffle(dice); return !other.IsDog; }), "chance makes no second dog");
    }

    // A paw on the ground stays where it is while the body moves on: no gliding, neither slow, nor fast, nor while speeding up.
    static void Paws()
    {
        var w = new World { Floors = new[] { new Ledge(0, 4000, 1000) } };
        double slid = 0, went = 0;
        foreach (double distance in new[] { 40.0, 120, 400, 1500 })
            for (int times = 0; times < 2; times++)
            {
                var b = new Brain(500, 1000, new Random(1));
                b.Set(Mood.Sit, 0);
                b.Leave(500 + distance, "");
                if (times == 1) b.Mood = Mood.Walk;
                var rig = new Rig(1);
                var last = new double[4];
                bool[] down = new bool[4];
                for (int i = 0; i < 8000 && !b.Out; i++)
                {
                    b.Update(.008, w, new Point());
                    rig.Update(.008, b.Mood, b.Step, b.VX / Brain.Size, 0, b.Left, new Vector());
                    var feet = rig.PawsOnGround();
                    for (int k = 0; k < 4; k++)
                    {
                        double x = b.X + feet[k].X * Brain.Size;
                        bool now = feet[k].Y > -9;
                        if (now && down[k] && b.Since > .3) slid += Math.Abs(x - last[k]);
                        last[k] = x; down[k] = now;
                    }
                }
                Check(b.Out, "arrives after " + distance);
                went += distance;
            }
        Console.WriteLine("paws slid {0:N0}% of the way", slid / went / 2.2 * 100); // about 2.2 paws are down at a time
        Check(slid / went / 2.2 < .3, "paws hold the ground");
    }

    static void OfficeDay()
    {
        Check(Office.Parse("1 8:30 11h45 13:30 18h 5").ToString() == "1 8:30 11:45 13:30 18:00 5" && Office.Parse("0 9 8 7 6 99").ToString() == "0 8:30 11:45 13:30 18:00 5" && Office.Parse("").On, "reads the hours, nonsense keeps the usual day");
        Check(Office.Endless("bao_cao_final_v2_sua_lan_cuoi.docx - Word") && Office.Endless("Hợp đồng bản chốt (3).pdf") && !Office.Endless("Final Fantasy.docx") && !Office.Endless("Kế hoạch 2027.xlsx"), "knows a file that never ends");
        var mine = new Office();
        mine.LoadNotes("note 1 Ăn cơm mẹ nấu nha\nat 15:00 0 0001-01-01 uống thuốc 2 viên\nat 9h 1 2027-01-04 tưới cây\nrubbish\nat 99:00 1 x y");
        Check(mine.Notes[1] == "Ăn cơm mẹ nấu nha" && mine.Reminders.Count == 2, "reads the notes");
        var again = new Office(); again.LoadNotes(mine.SaveNotes());
        Check(again.SaveNotes() == mine.SaveNotes() && again.Reminders[0].Text == "uống thuốc 2 viên", "and writes them");
        var mon = new DateTime(2027, 1, 4, 15, 0, 0);
        Check(mine.Due(mon.AddMinutes(-1), 0) == null && mine.Due(mon, 300) == null && mine.Due(mon.AddMinutes(20), 0).Text == "uống thuốc 2 viên" && mine.Due(mon.AddMinutes(21), 0) == null, "says it once, and waits for a user who is away");
        var reopened = new Office(); reopened.LoadNotes(mine.SaveNotes());
        Check(reopened.Due(mon.AddMinutes(30), 0) != null, "says it again when the app was closed before it was read");
        Check(mine.Due(new DateTime(2027, 1, 9, 9, 0, 0), 0).Text == "tưới cây" && mine.Due(new DateTime(2027, 1, 9, 15, 0, 0), 0) == null, "at the weekend only what is meant for every day");
        // two weeks at the desk from Monday 4 January 2027, lunch away from the computer
        var o = new Office();
        var seen = new List<string>();
        for (var t = new DateTime(2027, 1, 4, 8, 0, 0); t < new DateTime(2027, 1, 16); t = t.AddSeconds(1))
        {
            if (t.Hour >= 20 || t.Hour < 8) continue;
            string app = t.Hour == 9 ? "EXCEL" : t.Hour == 10 ? "chrome" : "devenv", title = t.Hour == 9 ? "so_lieu_final_v3.xlsx - Excel" : t.Hour == 10 ? (t.Minute < 20 ? "Shopee - Google Chrome" : "Nhạc chill - YouTube - Google Chrome") : "Code";
            double idle = t.Hour == 12 ? (t - t.Date.AddHours(12)).TotalSeconds : 1;
            var s = o.Step(t, app, title, idle);
            if (s != null) seen.Add(t.ToString("ddd HH:mm:ss ", System.Globalization.CultureInfo.InvariantCulture) + s);
        }
        Console.WriteLine("Monday: " + string.Join(", ", seen.TakeWhile(x => x.StartsWith("Mon")).Select(x => x.Substring(4))));
        Func<string, int> times = x => seen.Count(y => y.EndsWith(" " + x));
        Check(times("Lunch") == 10 && times("Home") == 10 && times("PackUp") == 10 && times("Monday") == 2 && times("Payday") == 1 && times("Yawns") == 10, "every scene on its day, once: " + string.Join(" ", seen.GroupBy(x => x.Substring(13)).Select(g => g.Key + g.Count())));
        Check(seen.Contains("Mon 11:45:00 Lunch") && seen.Contains("Mon 18:00:00 Home") && seen.Contains("Mon 17:55:00 PackUp") && seen.Any(x => x.StartsWith("Tue") && x.EndsWith("Payday")), "on the minute");
        Check(!seen.Any(x => x.StartsWith("Sat") && !x.EndsWith("Stretch")), "Saturday is free");
        Check(!seen.Any(x => x.EndsWith("17:59:59 Stretch") && !x.StartsWith("S")), "nobody lies in the way of going home");
        Check(times("Boss") == 20 && times("Excel") >= 10 && times("Shopping") >= 10 && times("FinalFile") >= 10 && times("Overtime") >= 10, "notices what the user is up to");
    }

    static void Chatting()
    {
        Func<string[], string> run = texts => { var b = new ChatBox(); return string.Join("|", texts.Select(t => { var m = b.Feed(t); return m == Moment.Sent ? b.Message : m == null ? null : "<" + m + ">"; }).Where(m => m != null)); };
        Check(run(new[] { "", "a", "an", "anh ơi", "" }) == "anh ơi", "a sent message is noticed");
        Check(run(new[] { "Aa", "h", "hi", "hihi", "Aa", "o", "ok", "Aa" }) == "hihi|ok", "a placeholder is not a message");
        Check(run(new[] { "Nhập tin nhắn tới Nam", "c", "chào", "Nhập tin nhắn tới Nam" }) == "chào", "a long placeholder is not a message either");
        Check(run(new[] { "", "t", "th", "thôi mà", "thôi", "th", "t", "" }) == "<Erased>", "second thoughts are noticed");
        Check(run(new[] { "", "a", new string('a', 5), new string('a', 170), new string('a', 172), "" }).StartsWith("<Essay>|aaa"), "a long message is an essay, once");
        Check(run(new[] { "", "abc", "abcd", "abc", "ab" }) == "", "deleting a few letters is not sending");
        var other = new ChatBox(); foreach (var s in new[] { "", "t", "tố", "tối nay" }) other.Feed(s, false); Check(other.Feed("", false) == null, "words that came by themselves were not sent by the user");
        foreach (var s in new[] { "", "o", "ok", "ok nha" }) other.Feed(s); Check(other.Feed("", false) == Moment.Sent && other.Message == "ok nha", "sent with a click on the button");
        Check(Mimic.Whine("Anh ăn cơm chưa") == "Enh en kem che", "whines: " + Mimic.Whine("Anh ăn cơm chưa"));
        Check(Mimic.Whine("Mai đi làm nhé") == "Me đe lèm nhé", "keeps the tones: " + Mimic.Whine("Mai đi làm nhé"));
        Check(Mimic.Private("mã là 123456") && Mimic.Private("https://a.b") && Mimic.Private("a@b.c") && !Mimic.Private("2 giờ nha"), "codes, links and addresses stay private");
        var dice = new Random(1);
        Func<string, string> about = t => Mimic.Answer(t, new[] { new[] { "ăn,cơm", "food" }, new[] { "mệt", "tired" }, new[] { "=))", "laugh" } }, dice);
        Check(about("tối nay ăn gì") == "food" && about("Mệt quá!") == "tired" && about("vui ghê =))") == "laugh" && about("để mai xem") == null && about("anh Căn") == null && about("toi nay an gi") == "food" && about("met qua") == "tired", "answers fit the words, whole words only");
        Check(ChatWatch.Where("Telegram", "") == Place.Friends && ChatWatch.Where("chrome", "(1) Messenger - Google Chrome") == Place.Friends && ChatWatch.Where("chrome", "ChatGPT - Google Chrome") == Place.AI && ChatWatch.Where("claude", "") == Place.AI
            && ChatWatch.Where("chrome", "Sổ tay - Google Chrome") == Place.Elsewhere && ChatWatch.Where("Code", "zalo.cs") == Place.Elsewhere, "knows chat apps");

        var log = new ClaudeLog();
        Check(log.Feed(@"{""isSidechain"":false,""type"":""user"",""message"":{""role"":""user"",""content"":[{""type"":""text"",""text"":""<ide_opened_file>x</ide_opened_file>""},{""type"":""text"",""text"":""sửa bug đi""}]}}") == Moment.Sent && log.Message == "sửa bug đi", "sees what Claude was asked");
        Check(log.Feed(@"{""type"":""user"",""message"":{""role"":""user"",""content"":[{""type"":""tool_result"",""content"":""ok""}]}}") == null, "a tool result is not a question");
        Check(log.Feed(@"{""isSidechain"":true,""type"":""user"",""message"":{""content"":""x""}}") == null && log.Feed(@"{""type"":""user"",""isMeta"":true,""message"":{""content"":""x""}}") == null, "neither are helpers and notes");
        Check(log.Feed(@"{""type"":""queue-operation"",""operation"":""remove"",""content"":""<task-notification>""}") == null, "or notices");
        Check(log.Feed(@"{""type"":""queue-operation"",""operation"":""remove"",""content"":""cho nhỏ lại""}") == Moment.Sent && log.Message == "cho nhỏ lại", "hears what is said while Claude works");
        Check(log.Feed(@"{""type"":""assistant"",""message"":{""stop_reason"":""end_turn"",""content"":[{""type"":""text"",""text"":""Xong""}]}}") == Moment.Done && log.Feed(@"{""type"":""assistant"",""message"":{""stop_reason"":""tool_use"",""content"":[{""type"":""text"",""text"":""x""}]}}") == null, "knows when Claude is done");
        Check(log.Feed("{broken") == null, "survives a broken line");
        var heard = Enumerable.Range(0, 11).Select(i => Mimic.ReactToAI(Moment.Done, null, dice)).ToList();
        Check(heard.Distinct().Count() == 11, "does not tell the same joke twice in a row");
        Check(Mimic.Tet(new DateTime(2026, 12, 29)) == new DateTime(2027, 2, 6) && Mimic.Tet(new DateTime(2027, 2, 6)) == new DateTime(2027, 2, 6) && Mimic.Tet(new DateTime(2027, 2, 7)) == new DateTime(2028, 1, 26), "knows when Tet is");
        Check(Mimic.Season(new DateTime(2026, 12, 29)).Contains("Còn 39 ngày nữa Tết!") && Mimic.Season(new DateTime(2027, 2, 6)).Length > 0 && Mimic.Season(new DateTime(2027, 6, 1)).Length == 0 && Enumerable.Range(0, 800).All(d => Mimic.Season(new DateTime(2026, 12, 1).AddDays(d)) != null), "and talks about it only then");
    }

    // 20 rounds of 10 minutes with two cats on two screens, ledges that come and go, and things to play with
    static void Life()
    {
        var floors = new[] { new Ledge(0, 1920, 1032), new Ledge(1920, 3840, 900) };
        var moods = new Dictionary<Mood, double>();
        int onLedge = 0, crossed = 0, knocks = 0, hits = 0, eaten = 0, fishes = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            var rnd = new Random(seed);
            var w = new World { Floors = floors };
            Brain.Things.Clear(); Brain.Cats.Clear();
            for (int k = 0; k < 2; k++) Brain.Cats.Add(new Brain(500 + 400 * k, 0, new Random(seed * 2 + k)) { Knock = delegate { knocks++; } });
            if (seed % 2 == 1) Brain.Cats.Add(new Brain(1500, 0, new Random(seed + 77)) { Dog = true });
            Thing ball = null;
            if (seed % 2 == 0) Brain.Things.Add(ball = new Thing(Kind.Ball) { X = 900, Y = 100, VX = 200 });
            if (seed % 3 == 0) Brain.Things.Add(new Thing(Kind.Box) { X = 1200, Y = 100 });
            for (int i = 0; i < 40000; i++)
            {
                if (i % 2000 == 0)
                    w = new World { Floors = floors, Old = w.Ledges, Ledges = Enumerable.Range(0, 6).Select(k => { double x = rnd.Next(3300); return new Ledge(x, x + 200 + rnd.Next(300), 150 + rnd.Next(700)); }).ToArray() };
                if (i % 4000 == 0) { fishes++; Brain.Things.Add(new Thing(Kind.Fish) { X = rnd.Next(3800), Y = 100 }); }
                double rolling = ball != null ? ball.VX : 0;
                foreach (var b in Brain.Cats)
                {
                    b.Update(.015, w, new Point(rnd.Next(3840), rnd.Next(1000)));
                    double time; moods.TryGetValue(b.Mood, out time); moods[b.Mood] = time + .015;
                    Check(b.X >= 0 && b.X <= 3840 && b.Y <= 1032.01 && !double.IsNaN(b.X + b.Y), "cat left the screen: " + b.X + "," + b.Y);
                    if (b.Mood == Mood.Sit && w.Ledges.Any(l => l.Y == b.Y)) onLedge++;
                    if (b.X > 1950) crossed++;
                }
                if (ball != null && ball.VX != rolling) hits++;
                foreach (var t in Brain.Things.ToArray())
                {
                    t.Update(.015, w);
                    Check(t.X >= 0 && t.X <= 3840 && t.Y <= 1032.01 && t.Y > -3000, t.Kind + " left the screen: " + t.X + "," + t.Y);
                    Check(t.User == null || Brain.Cats.Contains(t.User) && (t.User.Mood == Mood.Eat || t.User.Mood == Mood.Box || t.User.Mood == Mood.Crouch || t.User.Mood == Mood.Jump), t.Kind + " is still taken by a cat that is " + (t.User == null ? "" : t.User.Mood.ToString()));
                    if (t.Gone) { eaten++; Brain.Things.Remove(t); }
                }
            }
        }
        Brain.Things.Clear(); Brain.Cats.Clear();
        double all = moods.Values.Sum();
        Console.WriteLine("{0} messes, {1} hits on the ball, {2} of {3} fish eaten", knocks, hits, eaten, fishes);
        Console.WriteLine(string.Join("  ", moods.OrderByDescending(m => m.Value).Select(m => m.Key + " " + (m.Value / all * 100).ToString("0.0") + "%")));
        Check(onLedge > 1000, "cats reach ledges");
        Check(crossed > 1000, "cats cross to the other screen");
        Check(knocks > 20 && hits > 20 && eaten > fishes * .8, "cats make a mess, play with the ball and eat");
        foreach (Mood m in Enum.GetValues(typeof(Mood))) if (m != Mood.Held && m != Mood.Yawn && m != Mood.Pull) Check(moods.ContainsKey(m), "never " + m);

        // called to a chat box, from anywhere: arrives soon, stands on it and speaks
        var bar = new World { Floors = floors, Ledges = new[] { new Ledge(1000, 1800, 950), new Ledge(1000, 1800, 700) } };
        var spot = bar.Beside(new Point(1200, 965), new Rect(900, 100, 1000, 932));
        Check(spot.X == 1330 && spot.Y == 950, "stands on the edge next to the mouse: " + spot);
        for (int i = 0; i < 40; i++)
        {
            var b = new Brain(100 + i * 90, i % 3 == 0 ? 300 : i > 20 ? 900 : 1032, new Random(i));
            for (int k = 0; k < 100 * (i % 4); k++) b.Update(.015, bar, new Point());
            b.MockAt(spot, "é é");
            for (int k = 0; k < 170 && b.WordsLeft <= 0; k++) b.Update(.015, bar, new Point());
            Check(b.Words == "é é" && Math.Abs(b.X - spot.X) < 90 && Math.Abs(b.Y - spot.Y) < 6, "comes to the chat box from " + (100 + i * 90) + ": " + b.X + "," + b.Y + " " + b.Mood);
        }

        // the race home over two screens, level, a step up or a step down between them, and with a fall on the way
        foreach (double other in new[] { 1032.0, 900, 1100 })
            foreach (bool back in new[] { false, true })
                foreach (bool trips in new[] { false, true })
                {
                    var two = new World { Floors = new[] { new Ledge(0, 1920, 1032), new Ledge(1920, 3840, other) } };
                    var racer = new Brain(back ? 3700 : 100, back ? other : 1032, new Random(5));
                    racer.Set(Mood.Sit, 9);
                    racer.Leave(back ? 24 : 3816, "về!", 1, trips ? 1500 : (double?)null);
                    int ticks = 0;
                    var on = new HashSet<Mood>();
                    for (; ticks < 3000 && !racer.Out; ticks++) { racer.Update(.015, two, new Point()); on.Add(racer.Mood); }
                    Check(racer.Out && on.Contains(Mood.Dizzy) == trips, "gets home, other floor at " + other + (back ? " backwards" : "") + (trips ? " after a fall" : "") + ": " + racer.X + "," + racer.Y + " " + racer.Mood + " " + string.Join(" ", on));
                }

        var gone = new Brain(500, 400, new Random(1));
        gone.Set(Mood.Sleep, 99);
        gone.Update(.015, new World { Floors = floors, Ledges = new[] { new Ledge(400, 700, 400) } }, new Point());
        Check(gone.Mood == Mood.Sleep, "ledge holds the cat");
        gone.Update(.015, new World { Floors = floors }, new Point());
        Check(gone.Mood == Mood.Fall, "cat falls when its ledge is gone");
    }

    // the dog and the cats
    static void Chasing()
    {
        var floor = new[] { new Ledge(0, 1920, 1032) };
        Func<World, double, int, Tuple<double, int, bool>> play = (w, catY, seed) =>
        {
            Brain.Cats.Clear();
            var dog = new Brain(200, 1032, new Random(seed)) { Dog = true }; dog.Set(Mood.Sit, .1);
            var cat = new Brain(1000, catY, new Random(seed + 99)); cat.Set(Mood.Sit, 999);
            Brain.Cats.Add(dog); Brain.Cats.Add(cat);
            double top = 9999; int falls = 0; bool met = false; var was = Mood.Sit;
            for (double t = 0; t < 40; t += .015)
            {
                dog.Update(.015, w, new Point(1900, 0)); cat.Update(.015, w, new Point(1900, 0));
                if (dog.Mood == Mood.Sit || dog.Mood == Mood.Run || dog.Mood == Mood.Nuzzle) top = Math.Min(top, dog.Y);
                if (dog.Mood == Mood.Tumble && was != Mood.Tumble) falls++;
                was = dog.Mood;
                met |= dog.Mood == Mood.Nuzzle || cat.Mood == Mood.Swat && Math.Abs(cat.X - dog.X) < 90;
                Check(dog.X >= 0 && dog.X <= 1920 && dog.Y <= 1032.01 && !double.IsNaN(dog.X + dog.Y), "the dog left the screen: " + dog.X + "," + dog.Y);
            }
            return Tuple.Create(top, falls, met);
        };
        var stairs = new World { Floors = floor, Ledges = new[] { new Ledge(300, 600, 880), new Ledge(620, 900, 730), new Ledge(800, 1200, 580) } };
        var wall = new World { Floors = floor, Ledges = new[] { new Ledge(800, 1200, 580) } };
        var up = Enumerable.Range(0, 40).Select(k => play(stairs, 580, k)).ToList();
        var no = Enumerable.Range(0, 40).Select(k => play(wall, 580, k)).ToList();
        var flat = Enumerable.Range(0, 40).Select(k => play(new World { Floors = floor }, 1032, k)).ToList();
        Brain.Cats.Clear();
        Console.WriteLine("dog: climbs to the cat {0} of 40, without steps {1} of 40 with {2} falls, catches it on the floor {3} of 40", up.Count(x => x.Item1 < 590), no.Count(x => x.Item1 < 590), no.Sum(x => x.Item2), flat.Count(x => x.Item3));
        Check(up.Count(x => x.Item1 < 590) > 25, "the dog takes the stairs");
        Check(no.All(x => x.Item1 > 590), "but cannot jump as high as a cat");
        Check(no.Sum(x => x.Item2) > 20, "and falls when it tries");
        Check(flat.Count(x => x.Item3) > 10, "gets hold of a cat now and then");
    }

    // days at the desk with the cat fishing
    static void Angling()
    {
        Func<int, int, Func<double, bool>, Angler> day = (seed, hours, at) => { var a = new Angler(new Random(seed)); var d = new Random(seed); for (double t = 0; t < hours * 3600; t += .1) a.Step(.1, at(t) && d.NextDouble() < .5); return a; };
        Func<Angler, int> all = a => a.Book.Values.Sum(e => e.Count);
        Func<Angler, int> rare = a => a.Book.Where(b => Species.Find(b.Key).Rank >= Rank.Rare).Sum(b => b.Value.Count);
        Func<double, bool> breaks = t => t % 3300 < 3000; // five minutes off every 55
        var normal = Enumerable.Range(0, 30).Select(k => day(k, 8, breaks)).ToList();
        var never = Enumerable.Range(0, 30).Select(k => day(k, 8, t => true)).ToList();
        var away = Enumerable.Range(0, 5).Select(k => day(k, 8, t => false)).ToList();
        var slow = Enumerable.Range(0, 30).Select(k => day(k, 8, t => breaks(t) && t % 1 < .15)).ToList();
        Console.WriteLine("fishing, 8 hours: {0:N0} with breaks, {1:N1} of them rare, {2:N0} dried fish, {3:N0} of {4} kinds; {5:N0} without a break; {6:N0} typing slowly", normal.Average(all), normal.Average(rare), normal.Average(a => a.Dried), normal.Average(a => a.Book.Count), Species.All.Length, never.Average(all), slow.Average(all));
        Check(normal.Average(all) > 330 && normal.Average(all) < 560, "about a fish a minute");
        Check(never.Average(all) < .7 * normal.Average(all), "breaks pay off");
        Check(Math.Abs(slow.Average(all) / normal.Average(all) - 1) < .15, "hammering the keys does not");
        Check(away.All(a => all(a) == 0 && a.Now == Angler.Doing.Bite), "a fish waits for somebody to be back");
        var saved = normal[0]; var again = new Angler(new Random(1)); again.Load("on 1\nat 5 6\n" + saved.Save() + "\nrubbish\n3 x Cá rô\n5 1.5 Cá không có");
        Check(again.Save() == saved.Save() && again.Dried == saved.Dried && again.Book.Count == saved.Book.Count, "the book is saved and read");
        // rod and line through a day, also with long pauses between two pictures: never tangled, never off the picture
        var tackle = new Tackle(); var day2 = new Angler(new Random(8)); var shaky = new Random(2); int thrown = 0; bool wet = true;
        for (double t = 0; t < 1500; t += .05)
        {
            double dt = shaky.NextDouble() < .02 ? .4 : .05;
            day2.Step(dt, true); tackle.Step(dt, day2);
            var tip = tackle.Rod(1);
            Check(tip.X > 60 && tip.X < 290 && tip.Y > 20 && tip.Y < 215, "the rod is where it belongs: " + tip);
            foreach (var p in tackle.Line) Check(p.X > -20 && p.X < 350 && p.Y > -40 && p.Y < 260, "so is the line: " + p + " " + day2.Now + " " + day2.Since);
            if (tackle.Wet && !wet) thrown++; wet = tackle.Wet;
            Check(day2.Now != Angler.Doing.Waiting || day2.Since < 4 || tackle.Wet && Math.Abs(tackle.Float.X - 250) < 25, "the float is on the water: " + tackle.Float);
        }
        Check(thrown > 3, "casts again after every catch: " + thrown);
        Check(Species.All.Select(s => s.Name).Distinct().Count() == Species.All.Length, "every kind once");
        int n; var line = Art.Coats[1].Save(37 * 1000 + 10 * 4 + 2);
        Check(line.StartsWith("37042\t") && line.Length < 160 && Coat.Load(line, out n).Look == Art.Coats[1].Look, "friends with an older version still see the cat of one who fishes");

        // the shop: paid with fish, the book stays as it is
        foreach (var w in Wardrobe.All) Check(w.Price.All(p => Species.Find(p.Key) != null && p.Value > 0) && Wardrobe.All.Count(o => o.Kind == w.Kind) == 1, "there is such a fish: " + w.Name);
        Check(Enum.GetValues(typeof(Outfit)).Length == Wardrobe.All.Length + 1, "everything can be bought");
        var shop = new Angler(new Random(1)); var hat = Wardrobe.Of(Outfit.Straw); string fish;
        Check(!shop.Buy(hat), "not without fish");
        shop.Load("41 1 Cá lòng tong\n14 2 Cá lóc"); Check(!shop.Buy(hat), "not with too few");
        Check(shop.Unpack(Angler.Pack("Cá lóc", 1), out fish, out n) && shop.Stock("Cá lóc") == 15 && shop.Book["Cá lóc"].Count == 14, "a present counts for the shop, not for the book");
        foreach (var bad in new[] { null, "", "Cá lóc", "Cá lóc|0", "Cá lóc|-5", "Cá lóc|100", "Cá lóc|x", "Cá gì đó|3", "Cá lóc|3|3" }) Check(!shop.Unpack(bad, out fish, out n) && shop.Stock("Cá lóc") == 15, "no such present: " + bad);
        Check(shop.Buy(hat) && shop.Stock("Cá lòng tong") == 1 && shop.Stock("Cá lóc") == 0 && shop.Book["Cá lòng tong"].Count == 41 && !shop.Buy(hat), "paid once, and the book is as it was");
        // clothes for a friend: the giver pays, the friend has them, or the fish when they were there already
        var giver = new Angler(new Random(1)); var taker = new Angler(new Random(1)); var pirate = Wardrobe.Of(Outfit.Pirate); Wardrobe got; bool had;
        Check(!giver.Pay(pirate) && giver.Stock("Cá bống") == 0, "nothing is paid without the fish");
        foreach (var p in pirate.Price) giver.Move(p.Key, p.Value + 1);
        Check(giver.Pay(pirate) && pirate.Price.All(p => giver.Stock(p.Key) == 1) && !giver.Owned.Contains(Outfit.Pirate), "the giver pays and does not keep them");
        Check(!giver.UnpackClothes(Angler.Pack("Cá lóc", 1), out got, out had) && !giver.Unpack(Angler.PackClothes(pirate), out fish, out n), "fish are no clothes, clothes are no fish");
        Check(taker.UnpackClothes(Angler.PackClothes(pirate), out got, out had) && got == pirate && !had && taker.Owned.Contains(Outfit.Pirate) && pirate.Price.All(p => taker.Stock(p.Key) == 0), "the friend has them");
        Check(taker.UnpackClothes(Angler.PackClothes(pirate), out got, out had) && had && taker.Owned.Count == 1 && pirate.Price.All(p => taker.Stock(p.Key) == p.Value), "a second time it is the fish");
        foreach (var bad in new[] { null, "", "skin", "skin|", "skin|None", "skin|Tank", "skin|99", "skin|Pirate|1" }) Check(!taker.UnpackClothes(bad, out got, out had) && taker.Owned.Count == 1, "no such clothes: " + bad);
        var shop2 = new Angler(new Random(1)); shop2.Load(shop.Save()); Check(shop2.Owned.Contains(Outfit.Straw) && shop2.Stock("Cá lòng tong") == 1 && shop2.Stock("Cá lóc") == 0 && shop2.Save() == shop.Save(), "clothes and fish are saved");
        foreach (Outfit o in Enum.GetValues(typeof(Outfit)))
        {
            var c = Art.Coats[2].Copy(); c.Clothes = o; line = c.Save(1); var back = Coat.Load(line, out n);
            Check(back.Clothes == o && back.Modern && back.Dresses && back.Base == c.Base && back.Look == c.Look && line.Length < 160 && line.Split('\t').Length == 9, "dressed the same over there: " + line);
            Check(back.Newest == Wardrobe.All.Max(w => w.Kind), "and it is known there which clothes this version has");
        }
        // every costume has a voice of its own
        var heard = new HashSet<string>(); int spoken = 0;
        foreach (var w in Wardrobe.All) foreach (When m in Enum.GetValues(typeof(When)))
        {
            var lines = Voices.Of(w.Kind, m);
            Check(lines.Length >= (m == When.Idle ? 8 : m == When.Pond ? 3 : 2), "enough to say: " + w.Name + " " + m);
            foreach (var l in lines) { spoken++; Check(l.Length > 1 && l.Length <= 52 && heard.Add(l), "short, and said by nobody else: " + l); }
        }
        foreach (var s in Species.All) foreach (var l in Laughs.At(s).Concat(Laughs.Back)) Check(string.Format(l, "Mười hai chữ").Length <= 62 && (s.Rank != Rank.Junk || Laughs.At(s).Length == 4 && Laughs.At(s) != Laughs.At(Species.All[0])), "a laugh for " + s.Name + ": " + l);
        var actor = new Brain(0, 0, new Random(4)) { Clothes = Outfit.King }; var plain = new Brain(0, 0, new Random(4));
        int inRole = Enumerable.Range(0, 400).Count(i => Voices.Of(Outfit.King, When.Idle).Contains(actor.InRole(When.Idle, "Meo~")));
        Check(inRole > 230 && inRole < 330 && plain.InRole(When.Idle, "Meo~") == "Meo~", "in the role most of the time, without a costume never: " + inRole);
        Console.WriteLine(spoken + " lines for " + Wardrobe.All.Length + " costumes");
        var old = Coat.Load("1\tPlain\t#FFFFFF\t#FFFFFF\t#FFFFFF\t-\tBow\t#E9504A\tBơ", out n); Check(old != null && old.Clothes == Outfit.None && !old.Modern && !old.Dresses, "cats from before there were clothes");
        old = Coat.Load("1\tPlain\t#FEFFFFFF\t#FFFFFF\t#FFFFFF\t-\tBow\t#FEE9504A\tBơ", out n); Check(old.Dresses && old.Newest == Outfit.Witch, "a version that ends with the witch is not given what came later, it would be lost");
    }

    const string RulesFile = "server/src/rules.json";
    static string Rules()
    {
        var json = new System.Web.Script.Serialization.JavaScriptSerializer();
        Func<IEnumerable<object>, string> list = all => "[\n    " + string.Join(",\n    ", all.Select(json.Serialize)) + "\n  ]";
        Func<Species, object> fish = s => new { name = s.Name, rank = (int)s.Rank, least = s.Least, most = s.Most, worth = s.Worth };
        Func<IEnumerable<KeyValuePair<string, int>>, Dictionary<string, int>> price = p => p.ToDictionary(x => x.Key, x => x.Value);
        long length = Giant.Start(1000000) / 1000000; int spread = (int)Enumerable.Range(0, 5000).Max(k => Giant.Start(k) - k * length - (long)Giant.Gather); // private in there, but they show
        // some rounds with what comes out of them, so that the server can try its own version of Giant
        var check = Enumerable.Range(0, 20).Select(k => 3997000L + 7919 * k).Select(k => { long r = Giant.Start(k); return (object)new { slot = k, round = r, fish = Giant.Fish(r).Name, weight = Giant.Weight(r), share = Giant.Share(r).ToDictionary(x => x.Key.Name, x => x.Value) }; });
        return "{\n  \"species\": " + list(Species.All.Select(fish)) + ",\n  \"giants\": " + list(Species.Giants.Select(fish))
            + ",\n  \"clothes\": {\n    " + string.Join(",\n    ", Wardrobe.All.Select(w => json.Serialize(w.Kind.ToString()) + ": " + json.Serialize(price(w.Price)))) + "\n  },\n  \"guild\": " + json.Serialize(price(Guild.Price))
            + ",\n  \"slot\": " + length + ",\n  \"spread\": " + spread + ",\n  \"gather\": " + Giant.Gather + ",\n  \"check\": " + list(check) + "\n}\n";
    }

    // The pond when the server decides: it asks, waits for the answer, and never knows better.
    static void Judged()
    {
        var a = new Angler(new Random(1)); var asked = new List<double>(); int out_ = 0, bites = 0, lands = 0;
        a.Load("5 1 Cá rô\nown Straw"); a.Bites = () => bites++; a.Lands = () => lands++;
        a.Obey(new Judge { Bite = asked.Add, Land = () => out_++ });
        Action<double, bool> run = (seconds, touched) => { for (double t = 0; t < seconds; t += .05) a.Step(.05, touched); };
        Check(a.Book.Count == 0 && a.Owned.Count == 0, "what was on this computer does not count");
        run(600, true); Check(asked.Count == 0 && a.Now == Angler.Doing.Waiting && a.Nibble == 0, "nothing bites without a line");
        a.Cast(40, 0); run(38, true); Check(asked.Count == 0 && a.Nibble > 0, "a nibble first");
        run(5, true); Check(asked.Count == 1 && a.Now == Angler.Doing.Waiting && a.Nibble > .99, "asks once, and it goes on nibbling until there is an answer: " + a.Nibble);
        run(9, true); Check(asked.Count == 1 && a.Nibble == 0, "but not for hours: " + a.Nibble);
        a.Again(); run(1, true); Check(asked.Count == 2, "asks again when it was too early or the line was down");
        var bag = Line.Read("{\"fish\":{\"Cá rô\":[1,0.5,3],\"Cá lóc\":[0,0,2],\"Cá lạ\":[1,1,1]},\"own\":[\"Pirate\",\"Tank\",\"None\"],\"dried\":12,\"today\":7,\"left\":493}");
        Check(a.Take(bag) == Species.Find("Cá rô") && a.Take(bag) == null && a.Dried == 12 && a.Today == 7 && a.Stock("Cá rô") == 3 && a.Book["Cá rô"].Count == 1 && a.Stock("Cá lóc") == 2 && !a.Book.ContainsKey("Cá lóc") && a.Book.Count == 1 && a.Owned.SetEquals(new[] { Outfit.Pirate }), "reads the bag, and what is new in it only once");
        a.Hook(Species.Find("Cá rô"), .6, 7); Check(a.Now == Angler.Doing.Bite && bites == 1 && a.Catch.Name == "Cá rô" && a.Weight == .6, "on the hook");
        a.Hook(Species.Find("Cá lóc"), 1, 7); Check(a.Catch.Name == "Cá rô", "the same answer twice changes nothing");
        run(60, false); Check(a.Now == Angler.Doing.Bite, "waits for somebody to pull");
        run(1, true); Check(a.Now == Angler.Doing.Landed && lands == 1 && out_ == 1 && a.Record && a.Stock("Cá rô") == 3 && a.Today == 7 && a.Dried == 12, "it is out at once, but only the server puts it into the bag");
        a.Cast(50, -5); Check(a.Now == Angler.Doing.Landed, "the catch is shown before the next cast");
        run(5, true); Check(a.Now == Angler.Doing.Waiting && a.Since < 1, "thrown again");
        run(48, true); Check(asked.Count == 2, "takes as long as the server says"); run(3, true); Check(asked.Count == 3, "then asks");
        // no line when it comes out: it sits there until there is a new cast
        a.Hook(Species.Find("Chiếc dép"), .1, 6); run(600, true); Check(a.Now == Angler.Doing.Waiting && asked.Count == 3 && out_ == 2, "no new cast, no fish");
        // another computer of the same user
        double since = a.Since; a.Cast(40, 0); Check(a.Since == since, "its cast does not throw mine again"); int spoken = bites;
        a.Hook(Species.Find("Cá lóc"), 1, 7); Check(a.Now == Angler.Doing.Bite && bites == spoken, "its bite is here as well, without a word");
        a.Cast(40, -5); Check(a.Now == Angler.Doing.Waiting && lands == 2, "its catch ends that");
        a.Cast(40, 90000); run(1, true); Check(asked.Count == 3 && a.Nibble > 0, "a line from yesterday does not bite in the first second"); run(5, true); Check(asked.Count == 4, "but soon");
        a.Cast(40, 0); for (double t = 0; t < 300; t += .05) a.Step(.05, false); Check(asked.Count == 5 && asked[4] > .5 && asked[0] == 0, "says how calm it was: " + asked[4]);
        a.Hook(null, 1, 6); run(5, true); Check(out_ == 3 && a.Now == Angler.Doing.Landed, "a fish this version does not know comes out as well");
    }

    // The server lets everybody give who knows my number.
    static void Presents()
    {
        var notes = (List<Note>)typeof(Scenes).GetField("waiting", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        Guests.Cloud = new Cloud("me\nr\nCODE22\nfriend");
        Guests.Unwrap("stranger", "Chữ gì cũng được", 0, "Cá rô", 1); Check(notes.Count == 0, "strangers write nothing on my screen");
        Guests.Unwrap("friend", "Mun", 0, "Cá rô", 1); Check(notes.Count == 1 && notes[0].Who == "Mun", "friends do, also before the line is up");
        notes.Clear(); Guests.Cloud = null;
    }

    // What comes from the server and from the browser.
    static void Lined()
    {
        foreach (var bad in new[] { "", "q", "{", "[1]", "7", "\"x\"", "{\"t\":}" }) Check(Line.Read(bad) == null, "nothing to read: " + bad);
        var m = Line.Read("{\"t\":\"cast\",\"id\":4294967295,\"need\":40.5}"); Check(Cloud.Str(m, "t") == "cast" && Cloud.Num(m, "id") == 4294967295 && Cloud.Str(m, "no") == null, "reads a message");
        string code, no; const string State = "s-_1";
        Check(Line.Ours("GET /?state=s-_1&code=4%2F0A HTTP/1.1\r\nHost: x\r\n\r\n", State, out code, out no) && code == "4/0A" && no == null, "Google comes back with a code");
        Check(Line.Ours("GET /?error=access_denied&state=s-_1 HTTP/1.1\r\n\r\n", State, out code, out no) && code == null && no != null, "or without one");
        foreach (var bad in new[] { "", "GET / HTTP/1.1", "GET /favicon.ico HTTP/1.1", "GET /?code=1 HTTP/1.1", "GET /?code=1&state=other HTTP/1.1", "GET /?state=s-_1 HTTP/1.1", "POST /?code=1&state=s-_1 HTTP/1.1", "GET /x?code=1&state=s-_1 HTTP/1.1" }) Check(!Line.Ours(bad, State, out code, out no) && code == null && no == null, "somebody else: " + bad);
    }

    // The way in fits into every window, in all three states.
    static void Welcomed()
    {
        var coats = Program.Coats.ToList(); var counts = Program.Counts; string cat = Guests.MyCat, me = Guests.MyName; Screens.Cats(1); // one of them is mine
        foreach (var size in new[] { new Size(684, 381), new Size(864, 633), new Size(684, 900), new Size(1920, 1040) })
            for (int state = 0; state < 3; state++)
            {
                var w = new Welcome { Waiting = state == 1, Problem = state == 2 ? "Máy chưa cho đăng nhập, khởi động lại máy rồi thử lại nha" : null };
                w.Measure(size); w.Arrange(new Rect(size)); w.Tick(.1); w.UpdateLayout();
                foreach (var name in state == 1 ? new[] { "Huỷ đăng nhập" } : new[] { "Đăng nhập bằng Google", "Chơi offline" })
                {
                    var b = Screens.Find<System.Windows.Controls.Button>(w, name); Check(b != null, "there is a button " + name); if (b == null) continue;
                    var box = b.TransformToAncestor(w).TransformBounds(new Rect(b.RenderSize)); Check(new Rect(size).Contains(box), name + " is inside a window of " + size + ": " + box);
                }
                new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32).Render(w);
            }
        Program.Coats.Clear(); Program.Coats.AddRange(coats); Program.Counts = counts; Guests.MyCat = cat; Guests.MyName = me;
    }

    static void Signed()
    {
        string was = Updater.PublicKey, line = new string('A', 64);
        using (var rsa = new System.Security.Cryptography.RSACryptoServiceProvider(2048))
        {
            Updater.PublicKey = rsa.ToXmlString(false);
            string good = Convert.ToBase64String(rsa.SignData(System.Text.Encoding.ASCII.GetBytes(line), "SHA256"));
            Check(Updater.Signed(line, good), "an update signed with our key is taken");
            Check(!Updater.Signed(line.Replace('A', 'B'), good) && !Updater.Signed(line, "") && !Updater.Signed(line, "x"), "and nothing else is");
        }
        Updater.PublicKey = was;
    }

    static void Sight()
    {
        using (var b = new D.Bitmap(900, 300))
        using (var g = D.Graphics.FromImage(b))
        {
            g.Clear(D.Color.FromArgb(26, 26, 26));
            g.FillRectangle(new D.SolidBrush(D.Color.FromArgb(48, 48, 48)), 100, 200, 700, 45);
            g.DrawString("Some text that is long enough to look like a line but is not one", new D.Font("Segoe UI", 14), D.Brushes.White, 100, 60);
            var clean = new Eyes().Find(b, new D.Rectangle[0]);
            Check(clean.Count == 2 && clean[0].Y == 200 && Math.Abs(clean[0].X1 - 100) < 5 && Math.Abs(clean[0].X2 - 800) < 5, "finds the bar, not the text");

            var cat = new D.Rectangle(400, 60, 150, 143);
            g.FillEllipse(D.Brushes.Orange, cat);
            var behind = new Eyes().Find(b, new[] { cat }).First();
            Check(behind.Y == 200 && behind.X1 < 105 && behind.X2 > 790, "sees the bar behind a cat");

            var atEnd = new D.Rectangle(710, 60, 150, 143);
            g.FillEllipse(D.Brushes.Orange, atEnd);
            var end = new Eyes().Find(b, new[] { cat, atEnd }).First();
            Check(end.Spans(785) && end.X2 - Brain.Margin <= 790, "a cat at the end keeps its footing but cannot walk on air");
        }
    }

    static byte[] Face(int size)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen())
        {
            double k = size / 128.0;
            dc.PushTransform(new ScaleTransform(k, k));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, 128, 128), 28, 28));
            dc.DrawRectangle(new SolidColorBrush(Art.C("#FFD35C")), null, new Rect(0, 0, 128, 128));
            dc.PushTransform(new TranslateTransform(64 - Art.W / 2, 74 - 100));
            new Rig(2).Draw(dc, Art.Coats[0], false);
        }
        var b = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
        using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); }
    }

    static void MakeIcon(string file)
    {
        var sizes = new[] { 16, 32, 48, 256 };
        var faces = sizes.Select(Face).ToArray();
        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int at = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); // 256 wraps to 0, which is how .ico says 256
                w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(faces[i].Length); w.Write(at);
                at += faces[i].Length;
            }
            foreach (var f in faces) w.Write(f);
        }
    }

    static Rig Settled(Mood m, double step, double vx, double vy, bool left, double start = 2)
    {
        var r = new Rig(start);
        for (int i = 0; i < (m == Mood.Tumble ? 12 : 90); i++) r.Update(.016, m, step, vx, vy, left, new Vector(60, -40));
        return r;
    }

    // top rows: every pose of every cat. then a hop, a walk and a gallop, frame by frame, to see that they flow.
    static void Preview(string file)
    {
        const double z = 1;
        const int columns = 10;
        var v = new DrawingVisual();
        double w = Art.W * columns, h = Art.H * (Art.Coats.Length + 6);
        using (var dc = v.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Art.C("#DFF3EE"), Art.C("#FDE7A9"), 90), null, new Rect(0, 0, w, h));
            for (int r = 0; r < Art.Coats.Length; r++)
            {
                var all = new[] { Settled(Mood.Sit, 0, 0, 0, false), Settled(Mood.Walk, 1.3, 75, 0, false), Settled(Mood.Sit, 0, 0, 0, false, 12.5), Settled(Mood.Run, 1.5, 380, 0, false), Settled(Mood.Run, 4.4, 380, 0, false),
                    Settled(Mood.Crouch, 0, 0, 0, false), Settled(Mood.Jump, 0, 400, -900, false), Settled(Mood.Sleep, 0, 0, 0, false), Settled(Mood.Happy, 0, 0, 0, false), Settled(Mood.Held, 0, 200, 0, false) };
                for (int i = 0; i < columns; i++) Put(dc, all[i], Art.Coats[r], i, r, i == 0);
            }
            for (int i = 0; i < columns; i++)
            {
                double phase = i * 2 * Math.PI / columns;
                Put(dc, Settled(Mood.Walk, phase, 78, 0, false), Art.Coats[1], i, Art.Coats.Length + 1, false);
                Put(dc, Settled(Mood.Run, phase, 380, 0, false), Art.Coats[0], i, Art.Coats.Length + 2, false);
            }
            var tricks = new[] { Mood.Swat, Mood.Groom, Mood.Stretch, Mood.Roll, Mood.Spin, Mood.Slip, Mood.Tumble, Mood.Dizzy, Mood.Eat, Mood.Yawn };
            for (int i = 0; i < tricks.Length; i++) Put(dc, Settled(tricks[i], 1, 0, 0, false), Art.Coats[i % 4], i, Art.Coats.Length + 3, false);
            // bottom row: together, ducked in the box, talking, and the things themselves
            int last = Art.Coats.Length + 4;
            Put(dc, Settled(Mood.Nuzzle, 0, 0, 0, false), Art.Coats[1], 0, last, false);
            dc.PushTransform(new TranslateTransform(112 - Art.W, 0)); Put(dc, Settled(Mood.Nuzzle, 0, 0, 0, true), Art.Coats[3], 1, last, false); dc.Pop();
            var ducked = new Rig(2); for (int i = 0; i < 130; i++) ducked.Update(.016, Mood.Box, 0, 0, 0, false, new Vector());
            Put(dc, ducked, Art.Coats[0], 2, last, false);
            dc.PushTransform(new TranslateTransform(3 * Art.W, last * Art.H)); Settled(Mood.Sit, 0, 0, 0, false).Draw(dc, Art.Coats[2], false); dc.PushTransform(new TranslateTransform(Art.W / 2 + 4, 50)); Toys.DrawBubble(dc, Toys.BubbleText(Mimic.Whine("Tối nay đi ăn lẩu không mọi người ơi") + "~"), 10); dc.Pop(); dc.Pop();
            dc.PushTransform(new TranslateTransform(4 * Art.W, last * Art.H)); Settled(Mood.Held, 0, 0, 0, false).Draw(dc, Art.Coats[3], false); dc.PushTransform(new TranslateTransform(Art.W / 2 + 4, 46)); Toys.DrawBubble(dc, Toys.BubbleText("Làm việc đi!"), 10); dc.Pop(); dc.Pop();
            // dressed for the office
            var dressed = new[] { Mood.Sit, Mood.Walk, Mood.Run, Mood.Jump, Mood.Happy };
            for (int i = 0; i < 10; i++)
            {
                dc.PushTransform(new TranslateTransform(i * Art.W, (last + 1) * Art.H));
                Settled(dressed[i % 5], 1.3, i % 5 == 1 ? 78 : i % 5 == 2 ? 380 : i % 5 == 3 ? 400 : 0, i % 5 == 3 ? -600 : 0, false).Draw(dc, Art.Coats[i % 4], false, i < 5 ? Prop.Backpack : Prop.Tie);
                dc.Pop();
            }
            FormattedText title, body, hint;
            Toys.NoteText(new Note { Text = "Ăn cơm mẹ nấu nha, đừng có mì gói nữa!", Time = "11:45" }, out title, out body, out hint);
            dc.PushTransform(new TranslateTransform(1.6 * Art.W, last * Art.H + 170)); Toys.DrawNote(dc, title, body, hint, 60, false); dc.Pop();
            for (int i = 0; i < 5; i++)
            {
                dc.PushTransform(new TranslateTransform((5.4 + i * .8) * Art.W, last * Art.H + Art.Floor));
                Toys.Draw(dc, new Thing(i == 0 ? Kind.Ball : i == 4 ? Kind.Box : Kind.Fish) { VX = 200, Age = 1, Angle = 20, Eaten = (i - 1) * .5 });
                dc.Pop();
            }
            var hop = new Rig(2);
            for (int i = 0; i < columns; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    int f = i * 4 + k; // 60 frames a second
                    double vy = -1100 + (f - 14) * 100;
                    var m = f < 6 ? Mood.Sit : f < 14 ? Mood.Crouch : f < 36 ? Mood.Jump : Mood.Sit;
                    hop.Update(.016, m, 0, m == Mood.Jump ? 500 : 0, m == Mood.Jump ? vy : 0, false, new Vector());
                }
                Put(dc, hop, Art.Coats[0], i, Art.Coats.Length, false);
            }
        }
        var b = new RenderTargetBitmap((int)(w * z), (int)(h * z), 96 * z, 96 * z, PixelFormats.Pbgra32);
        b.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
        using (var f = File.Create(file)) e.Save(f);
    }

    static void Put(DrawingContext dc, Rig r, Coat c, int column, int row, bool name)
    {
        dc.PushTransform(new TranslateTransform(column * Art.W, row * Art.H));
        r.Draw(dc, c, name);
        dc.Pop();
    }
}
