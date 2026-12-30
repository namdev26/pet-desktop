using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;

// Guilds on the network. A guild is one place on the server that all its members read. Nobody listens there: whoever changes something
// rings at the others, and they look. Everything runs on the thread that sends.
public partial class Cloud
{
    public Action<string> PutOut = delegate { }; // I am no longer in it, and did not leave by myself. Gets its name, or null.
    public Action<string, string> Cried = delegate { }; // guild, words

    Guild guild;
    volatile bool guildless; // looked, and the server has the rules from before there were guilds
    volatile bool looked;
    string rung; // the last ring I heard
    long heard; // the last cry
    string flagged; readonly HashSet<string> flaggedTo = new HashSet<string>(); // the flag I show, and who has got it

    public Guild Guild { get { lock (gate) return guild; } }
    public bool HasGuilds { get { return looked && !guildless; } } // false as well while that is not known yet
    public bool NoGuilds { get { return guildless; } }

    // The flag of a friend, or null.
    public Flag FlagOf(string friend)
    {
        lock (gate)
        {
            if (!trusted.Contains(friend)) return null;
            if (guild != null && guild.Has(friend)) return guild;
            var f = ToFlag(Children(Children(feed, "flag"), friend), new Flag());
            return f == null || guild != null && f.Id == guild.Id ? null : f; // says so, but is not one of us
        }
    }
    public List<Invitation> Invitations()
    {
        lock (gate) return guild != null ? new List<Invitation>() : Children(feed, "invite").Select(i =>
        {
            var d = i.Value as Dictionary<string, object>; if (d == null) return null;
            var one = (Invitation)ToFlag(new Dictionary<string, object>(d) { { "g", i.Key } }, new Invitation());
            if (one != null) one.From = Str(d, "f");
            return one;
        }).Where(i => i != null && trusted.Contains(i.From)).ToList();
    }
    static Flag ToFlag(Dictionary<string, object> d, Flag into)
    {
        into.Id = Str(d, "g"); into.Name = Guild.Clean(Str(d, "n"), Guild.NameLength); into.Color = (int)Num(d, "c"); into.Mark = (int)Num(d, "m");
        return into.Id == null || into.Name == "" ? null : into;
    }
    static Dictionary<string, object> Colours(Flag f) { return new Dictionary<string, object> { { "n", f.Name }, { "c", f.Color }, { "m", f.Mark } }; }

    // ---- what the app asks for. done gets null when it worked, otherwise what is wrong ----

    public void Found(Flag flag, Action<string> done)
    {
        Try(done, () =>
        {
            if (LookGuild() != null) return "Bạn đang ở hội khác";
            if (guildless) return "Server chưa mở phần hội";
            string g = Guid.NewGuid().ToString("N").Substring(0, 16);
            var all = Colours(flag);
            all["o"] = id; all["t"] = Stamp; all["seen"] = Stamp;
            all["who"] = new Dictionary<string, object> { { id, Me() } };
            All(new Dictionary<string, object> { { "guilds/" + g, all }, { "guildof/" + id, g } });
            return null;
        });
    }

    public void Invite(string friend, Action<string> done)
    {
        Try(done, () =>
        {
            var guild = LookGuild();
            if (guild == null || guild.Leader != id) return "Chỉ chủ hội mời được";
            if (guild.Full) return "Hội đủ " + Guild.Most + " người rồi";
            var i = Colours(guild); i["f"] = id; i["t"] = Stamp;
            Put("feed/" + friend + "/invite/" + guild.Id, i);
            return null;
        });
    }
    public void Refuse(string g) { Sure(() => Delete("feed/" + id + "/invite/" + g)); }

    public void Join(string g, Action<string> done)
    {
        Try(done, () =>
        {
            Guild there = null;
            try { there = ToGuild(g, Get("guilds/" + g)); } catch (Denied) { }
            if (there == null) { Delete("feed/" + id + "/invite/" + g); return "Hội này không còn nữa"; }
            // shortcut: counted here and not by the server, two who join in the same second can be one too many
            if (there.Full) return "Hội đủ " + Guild.Most + " người rồi";
            try { All(new Dictionary<string, object> { { "guilds/" + g + "/who/" + id, Me() }, { "guildof/" + id, g }, { "feed/" + id + "/invite/" + g, null } }); }
            catch (Denied) { Delete("feed/" + id + "/invite/" + g); return "Lời mời hết hạn rồi, nhờ mời lại nha"; }
            All(Rings(g, there.Mates.Select(m => m.Id)));
            return null;
        });
    }

    public void Leave(Action<string> done)
    {
        Try(done, () =>
        {
            var guild = LookGuild(); // who leads next has to be somebody who is still there
            if (guild == null) return null;
            string at = "guilds/" + guild.Id, next = guild.After(id);
            var all = new Dictionary<string, object> { { "guildof/" + id, null } };
            foreach (var f in Close()) all["feed/" + f + "/flag/" + id] = null;
            if (next == null) all[at] = null;
            else
            {
                all[at + "/who/" + id] = null;
                if (guild.Leader == id) { all[at + "/o"] = next; all[at + "/seen"] = Stamp; }
                foreach (var r in Rings(guild.Id, guild.Mates.Where(m => m.Id != id).Select(m => m.Id))) all.Add(r.Key, r.Value);
            }
            All(all);
            return null;
        });
    }

    // the rest only for the leader
    public void PutOutMate(string mate, Action<string> done)
    {
        Change(done, g =>
        {
            var all = Rings(g.Id, g.Mates.Where(m => m.Id != id).Select(m => m.Id));
            all["guilds/" + g.Id + "/who/" + mate] = null;
            return all;
        });
    }
    public void Repaint(Flag flag, Action<string> done)
    {
        Change(done, g =>
        {
            var all = Rings(g.Id, g.Mates.Where(m => m.Id != id).Select(m => m.Id));
            foreach (var c in Colours(flag)) all["guilds/" + g.Id + "/" + c.Key] = c.Value;
            return all;
        });
    }
    public void CryOut(string words, int today, Action<string> done)
    {
        Change(done, g =>
        {
            int left = g.CriesLeft(today); if (left == 0) return null;
            var all = Rings(g.Id, g.Mates.Where(m => m.Id != id).Select(m => m.Id));
            all["guilds/" + g.Id + "/say"] = new Dictionary<string, object> { { "x", words }, { "t", Stamp }, { "d", today }, { "k", Guild.Cries - left + 1 } };
            return all;
        }, "Hôm nay hô đủ " + Guild.Cries + " lần rồi");
    }
    void Change(Action<string> done, Func<Guild, Dictionary<string, object>> what, string not = null)
    {
        Try(done, () =>
        {
            var guild = LookGuild();
            if (guild == null || guild.Leader != id) return "Bạn không còn là chủ hội";
            var all = what(guild); if (all == null) return not;
            All(all);
            return null;
        });
    }

    // When the leader was not seen for two weeks.
    public void TakeOver(Action<string> done)
    {
        Try(done, () =>
        {
            var guild = LookGuild();
            if (guild == null || !guild.Leaderless(Now)) return "Chủ hội vẫn còn đây";
            var all = Rings(guild.Id, guild.Mates.Where(m => m.Id != id).Select(m => m.Id));
            all["guilds/" + guild.Id + "/o"] = id; all["guilds/" + guild.Id + "/seen"] = Stamp;
            All(all);
            return null;
        });
    }

    void Try(Action<string> done, Func<string> act)
    {
        if (!connected) { done("Đang mất mạng, chờ chút nha"); return; }
        Do(() =>
        {
            string wrong = "Không gửi được, thử lại sau";
            try { wrong = act(); if (wrong == null) LookGuild(); }
            catch (Denied) { wrong = guildless ? "Server chưa mở phần hội" : "Server không cho, thử lại sau"; throw; }
            finally { done(wrong); }
        });
    }

    Dictionary<string, object> Me() { return new Dictionary<string, object> { { "n", name }, { "t", Stamp } }; }
    void All(Dictionary<string, object> places) { if (places.Count > 0) Request("PATCH", "", places); } // all of it or nothing
    static Dictionary<string, object> Rings(string g, IEnumerable<string> mates) { return mates.ToDictionary(m => "feed/" + m + "/bell", m => (object)new Dictionary<string, object> { { "g", g }, { "t", Stamp } }); }

    // ---- what is there ----

    static Guild ToGuild(string g, object value)
    {
        var d = value as Dictionary<string, object>; if (d == null) return null;
        var made = (Guild)ToFlag(new Dictionary<string, object>(d) { { "g", g } }, new Guild()); if (made == null) return null;
        made.Leader = Str(d, "o"); made.Seen = Num(d, "seen");
        made.Mates = Children(d, "who").Where(w => w.Value is Dictionary<string, object>).Select(w => new Mate { Id = w.Key, Name = Str((Dictionary<string, object>)w.Value, "n") ?? "?", Since = Num((Dictionary<string, object>)w.Value, "t") }).OrderBy(m => m.Since).ThenBy(m => m.Id, StringComparer.Ordinal).ToList();
        var say = Children(d, "say"); made.Cry = Guild.Clean(Str(say, "x"), Guild.CryLength); made.CriedAt = Num(say, "t"); made.CryDay = (int)Num(say, "d"); made.Cried = (int)Num(say, "k");
        return made;
    }

    // Called when the line is up, when somebody rang, and after everything I did myself.
    Guild LookGuild()
    {
        string g; Guild now = null;
        try { g = Get("guildof/" + id) as string; guildless = false; }
        catch (Denied) { guildless = true; looked = true; Changed(); return null; }
        if (g != null)
        {
            try { now = ToGuild(g, Get("guilds/" + g)); } catch (Denied) { } // only members may read it
            if (now != null && !now.Has(id)) now = null;
        }
        string was; lock (gate) { was = guild == null ? null : guild.Name; guild = now; }
        looked = true;
        if (g != null && now == null)
        {
            Delete("guildof/" + id);
            foreach (var f in Close()) Delete("feed/" + f + "/flag/" + id);
            PutOut(was);
        }
        if (now != null)
        {
            string at = "guilds/" + g;
            if (now.Leader == id && Now - now.Seen > 12 * 3600000L) Put(at + "/seen", Stamp);
            if (now.Mates.First(m => m.Id == id).Name != name) Put(at + "/who/" + id + "/n", name);
            if (now.CriedAt > heard) { heard = now.CriedAt; if (now.Cry != "" && Now - now.CriedAt < 120000) Cried(g, now.Cry); }
        }
        ShowFlag();
        Changed();
        return now;
    }

    // To all friends who have not got it yet.
    void ShowFlag()
    {
        Guild mine; string[] to;
        lock (gate)
        {
            mine = guild; string look = mine == null ? null : mine.Look;
            if (look != flagged) { flagged = look; flaggedTo.Clear(); }
            if (mine == null) return; // taken back when I left
            to = Close().Where(f => !flaggedTo.Contains(f)).ToArray();
        }
        if (to.Length == 0) return;
        var flag = Colours(mine); flag["g"] = mine.Id;
        try { Request("PATCH", "feed", to.ToDictionary(f => f + "/flag/" + id, f => (object)flag)); }
        catch (Denied) { foreach (var f in to) try { Put("feed/" + f + "/flag/" + id, flag); } catch (Denied) { } } // one of them no longer wants to see me, Tell finds out who
        lock (gate) foreach (var f in to) flaggedTo.Add(f);
    }

    // After news: did somebody ring?
    void Listened(bool fresh)
    {
        string bell; lock (gate) { var b = Children(feed, "bell"); bell = Str(b, "g") + Str(b, "t"); }
        if (bell != rung) { rung = bell; if (looked) Sure(() => LookGuild()); }
        else if (fresh && looked) Sure(ShowFlag); // a new friend
    }
    void ForgetGuild() { lock (gate) { guild = null; flagged = null; flaggedTo.Clear(); } looked = false; guildless = false; rung = null; }
}
