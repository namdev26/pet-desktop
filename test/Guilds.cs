using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

// Several computers with one guild, against test/Server.js. Guilds.exe <url> <rules now> <rules before there were guilds>
static class Guilds
{
    static string url;
    static void Check(bool ok, string what) { if (!ok) throw new Exception("FAIL: " + what); Console.WriteLine("  ok  " + what); }
    static void Until(Func<bool> ok, string what) { for (int i = 0; i < 100 && !ok(); i++) Thread.Sleep(50); Check(ok(), what); }
    static string Raw(string method, string path, string body, string who = null)
    {
        var r = (HttpWebRequest)WebRequest.Create(url + "/" + path + (who == null ? "" : ".json?auth=" + who)); r.Method = method;
        if (body != null) { var b = Encoding.UTF8.GetBytes(body); using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length); }
        try { using (var a = new StreamReader(r.GetResponse().GetResponseStream())) return a.ReadToEnd(); } catch (WebException e) { return ((int)((HttpWebResponse)e.Response).StatusCode).ToString(); }
    }

    class Pc
    {
        public Cloud C; public string Name, Secret; public int Out; public List<string> Heard = new List<string>();
        public Pc(string name, string secret = "") { Name = name; Secret = secret; Make(); }
        void Make()
        {
            C = new Cloud(Secret) { Keep = s => Secret = s, PutOut = n => Out++, Cried = (g, w) => { lock (Heard) Heard.Add(w); }, Trouble = (w, e) => { if (!(e is IOException) && !(e is WebException)) Console.WriteLine(Name + " " + w + ": " + e); } };
            C.Publish(Name, "cat of " + Name, "on"); C.Start();
        }
        public void Off() { C.Stop(); }
        public void On() { Make(); }
        public string Do(Action<Action<string>> what) { string answer = "no answer"; using (var e = new ManualResetEvent(false)) { what(w => { answer = w; e.Set(); }); e.WaitOne(8000); } return answer; }
        public string Id { get { return C.Id; } }
    }

    static void Main(string[] a)
    {
        url = a[0]; Cloud.Url = url; Cloud.SignUpUrl = url + "/signUp"; Cloud.TokenUrl = url + "/token";
        ServicePointManager.DefaultConnectionLimit = 200;
        var all = new[] { "An", "Binh", "Chi", "Dung" }.Select(n => new Pc(n)).ToList(); Pc an = all[0], binh = all[1], chi = all[2], dung = all[3];
        Until(() => all.All(p => p.C.Connected && p.C.Code != null), "all are online");
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var from = all[i]; var to = all[j]; Check(from.Do(d => from.C.Ask(to.C.Code, d)) == null, from.Name + " asks " + to.Name); Until(() => to.C.Asking().Any(), "it gets there"); to.C.Accept(from.Id); Until(() => to.C.Friends().Any(f => f.Id == from.Id) && from.C.Friends().Any(f => f.Id == to.Id), "friends"); }

        Console.WriteLine("the server still has the rules from before");
        Until(() => all.All(p => p.C.NoGuilds && !p.C.HasGuilds), "they know that there are no guilds");
        var blue = new Flag { Name = "Cá Khô", Color = 0, Mark = 0 };
        Check(an.Do(d => an.C.Found(blue, d)) == "Server chưa mở phần hội", "nothing is founded, nothing is paid");
        Check(all.All(p => p.C.Friends().Count == 3), "and all are still friends");
        Raw("POST", "~rules", File.ReadAllText(a[1]));
        foreach (var p in all) { p.Off(); p.On(); }
        Until(() => all.All(p => p.C.Connected && p.C.HasGuilds && p.C.Friends().Count == 3), "new rules: all are back and still friends");

        Console.WriteLine("founding");
        Check(an.Do(d => an.C.Found(blue, d)) == null && an.C.Guild.Name == "Cá Khô" && an.C.Guild.Leader == an.Id && an.C.Guild.Mates.Count == 1, "it stands");
        string g = an.C.Guild.Id;
        Until(() => dung.C.FlagOf(an.Id) != null && dung.C.FlagOf(an.Id).Name == "Cá Khô", "a friend outside sees the flag");
        Check(an.Do(d => an.C.Found(blue, d)) == "Bạn đang ở hội khác", "only one at a time");

        Console.WriteLine("getting in");
        Check(Raw("GET", "guilds/" + g, null, dung.Id) == "401", "an outsider cannot read it");
        Check(Raw("PUT", "guilds/" + g + "/who/" + dung.Id, "{\"n\":\"Dung\",\"t\":{\".sv\":\"timestamp\"}}", dung.Id) == "401", "nor walk in without being asked");
        foreach (var p in new[] { binh, chi })
        {
            Check(an.Do(d => an.C.Invite(p.Id, d)) == null, "invites " + p.Name); Until(() => p.C.Invitations().Count == 1 && p.C.Invitations()[0].Name == "Cá Khô" && p.C.Invitations()[0].From == an.Id, "the invitation is there");
            Check(p.Do(d => p.C.Join(g, d)) == null && p.C.Guild != null && p.C.Invitations().Count == 0, p.Name + " is in"); Until(() => !Raw("GET", "~all", null).Contains("\"invite\""), "the invitation is used up");
            Until(() => an.C.Guild.Has(p.Id), "the leader sees it");
        }
        Until(() => new[] { an, binh, chi }.All(p => string.Join(" ", p.C.Guild.Mates.Select(m => m.Name)) == "An Binh Chi"), "all three see the same, in the order they came");
        Until(() => dung.C.FlagOf(chi.Id) != null && dung.C.FlagOf(dung.Id) == null, "the flag on the others as well");
        Check(binh.Do(d => binh.C.Invite(dung.Id, d)) == "Chỉ chủ hội mời được", "only the leader invites");
        Check(Raw("PUT", "feed/" + dung.Id + "/invite/" + g, "{\"f\":\"" + binh.Id + "\",\"n\":\"x\",\"c\":0,\"m\":0,\"t\":{\".sv\":\"timestamp\"}}", binh.Id) == "401", "not with a trick either");

        Console.WriteLine("what the leader does");
        Check(an.Do(d => an.C.Repaint(new Flag { Name = "Cá Khô 2", Color = 3, Mark = 5 }, d)) == null, "new colours");
        Until(() => all.All(p => (p == dung ? p.C.FlagOf(binh.Id) : p.C.Guild).Name == "Cá Khô 2") && dung.C.FlagOf(chi.Id).Color == 3, "everybody has them");
        for (int i = 1; i <= 3; i++) { string w = "Lần " + i; Check(an.Do(d => an.C.CryOut(w, 100, d)) == null, "cries " + w); Until(() => new[] { an, binh, chi }.All(p => p.Heard.Count(h => h == w) == 1), "each of them hears it once"); }
        Check(dung.Heard.Count == 0 && an.Do(d => an.C.CryOut("4", 100, d)) == "Hôm nay hô đủ 3 lần rồi" && an.C.Guild.CriesLeft(100) == 0 && an.C.Guild.CriesLeft(101) == 3, "three a day, and only for the guild");
        foreach (var bad in new[] { "o", "n" }) Check(Raw("PUT", "guilds/" + g + "/" + bad, "\"" + binh.Id.Substring(0, 5) + "\"", binh.Id) == "401", "a member cannot write " + bad);
        Check(Raw("PUT", "guilds/" + g + "/o", "\"" + binh.Id + "\"", binh.Id) == "401", "nor make himself the leader");
        Check(Raw("DELETE", "guilds/" + g + "/who/" + chi.Id, null, binh.Id) == "401" && Raw("DELETE", "guilds/" + g, null, binh.Id) == "401", "nor put somebody out or end it");
        Check(Raw("PUT", "guilds/" + g + "/say", "{\"x\":\"hi\",\"t\":{\".sv\":\"timestamp\"},\"d\":1,\"k\":1}", binh.Id) == "401", "nor cry");

        Console.WriteLine("put out, while the app is closed");
        chi.Off(); Check(an.Do(d => an.C.PutOutMate(chi.Id, d)) == null, "Chi is put out"); Until(() => binh.C.Guild.Mates.Count == 2 && binh.C.FlagOf(chi.Id) == null, "and has no flag any more for the guild");
        chi.On(); Until(() => chi.C.HasGuilds && chi.C.Guild == null && chi.Out == 1, "learns it when the app is opened"); Until(() => dung.C.FlagOf(chi.Id) == null, "and the flag is gone for everybody");
        Check(Raw("GET", "guilds/" + g, null, chi.Id) == "401", "cannot read it any more");
        Check(an.Do(d => an.C.Invite(chi.Id, d)) == null, "may be asked again"); Until(() => chi.C.Invitations().Count == 1, "is asked"); Check(chi.Do(d => chi.C.Join(g, d)) == null, "and is back");
        Until(() => an.C.Guild.Has(chi.Id), "seen by the leader");
        Check(an.Do(d => an.C.PutOutMate(chi.Id, d)) == null, "put out while online"); Until(() => chi.C.Guild == null && chi.Out == 2, "learns it at once");
        an.C.Invite(chi.Id, w => { }); Until(() => chi.C.Invitations().Count == 1, "asked once more"); Check(chi.Do(d => chi.C.Join(g, d)) == null, "and back"); Until(() => an.C.Guild.Has(chi.Id) && binh.C.Guild.Has(chi.Id), "all three again");

        Console.WriteLine("the leader goes");
        Check(an.Do(d => an.C.Invite(dung.Id, d)) == null, "Dung is asked, and thinks about it"); Until(() => dung.C.Invitations().Count == 1, "has it");
        Check(an.Do(d => an.C.Leave(d)) == null && an.C.Guild == null && an.Out == 0, "An leaves"); Until(() => binh.C.Guild.Leader == binh.Id && chi.C.Guild.Leader == binh.Id && chi.C.Guild.Mates.Count == 2, "Binh was there first and leads now");
        Until(() => dung.C.FlagOf(an.Id) == null, "no flag on An");
        Check(dung.Do(d => dung.C.Join(g, d)) == "Lời mời hết hạn rồi, nhờ mời lại nha", "what An had promised no longer counts"); Until(() => dung.C.Invitations().Count == 0, "and is gone");
        Check(chi.Do(d => chi.C.TakeOver(d)) == "Chủ hội vẫn còn đây" && Raw("PATCH", "guilds/" + g, "{\"o\":\"" + chi.Id + "\",\"seen\":{\".sv\":\"timestamp\"}}", chi.Id) == "401", "nobody takes over from one who is there");
        binh.Off(); Raw("POST", "~shift", (15L * 24 * 3600000).ToString()); foreach (var p in new[] { chi, dung, an }) { p.Off(); p.On(); }
        Until(() => chi.C.Guild != null && chi.C.Guild.Leaderless(chi.C.Now), "15 days later Binh was not seen"); Check(chi.Do(d => chi.C.TakeOver(d)) == null && chi.C.Guild.Leader == chi.Id, "Chi takes over");
        binh.On(); Until(() => binh.C.Guild != null && binh.C.Guild.Leader == chi.Id, "Binh is back, and a member");

        Console.WriteLine("ten and no more");
        var many = Enumerable.Range(0, 9).Select(i => new Pc("Ban" + i)).ToList(); Until(() => many.All(p => p.C.Connected && p.C.HasGuilds && p.C.Code != null), "nine more");
        foreach (var p in many) { p.C.Ask(chi.C.Code, w => { }); Until(() => chi.C.Asking().Any(), p.Name + " asks"); chi.C.Accept(p.Id); Until(() => chi.C.Friends().Any(f => f.Id == p.Id) && p.C.Friends().Count == 1, "friends"); Check(chi.Do(d => chi.C.Invite(p.Id, d)) == null, "invited"); Until(() => p.C.Invitations().Count == 1, "has it"); }
        foreach (var p in many.Take(8)) Check(p.Do(d => p.C.Join(g, d)) == null, p.Name + " is in");
        Check(many[8].Do(d => many[8].C.Join(g, d)) == "Hội đủ 10 người rồi" && chi.Do(d => chi.C.Invite(dung.Id, d)) == "Hội đủ 10 người rồi", "the eleventh is not");

        Console.WriteLine("the end");
        foreach (var p in many.Take(8).Concat(new[] { chi, binh })) Check(p.Do(d => p.C.Leave(d)) == null && p.C.Guild == null, p.Name + " leaves");
        string rest = Raw("GET", "~all", null); Check(!rest.Contains("\"guilds\"") && !rest.Contains("\"guildof\"") && !rest.Contains("\"flag\""), "nothing is left on the server");
        Check(an.Do(d => an.C.Found(blue, d)) == null, "An starts again"); an.C.Unfriend(dung.Id); Until(() => an.C.FlagOf(dung.Id) == null && dung.C.FlagOf(an.Id) == null && dung.C.Friends().Count == 2, "no friend, no flag");
        foreach (var p in all.Concat(many)) p.Off();
        Console.WriteLine("OK");
    }
}
