using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// What went to everybody: words and pictures of friends and of mine, what a leader called out, and who is king of the pond. Kept on this computer only.
// What was meant for one person never gets in here, see News.
class Post
{
    public string Kind = "note"; // note, cry, king
    public string Id = "", From = "", Name = ""; // From: a friend, or Feed.Me. Name: what the friend, or the guild, was called then
    public string Text = ""; // of a cry: the words. Of a king: the fish
    public long At; // milliseconds, by the clock of the server
    public bool Picture; // there is a file for it
    public int Color, Mark; // the flag of the guild
    public HashSet<string> Paws = new HashSet<string>(); // who stroked it, as far as this computer knows
    public HashSet<string> Sent = new HashSet<string>(); // mine: the letters it went out with, a friend who strokes it names one of them

    public string Save() { return string.Join("\t", new[] { Kind, Id, From, At.ToString(), Picture ? "1" : "0", Color + " " + Mark, string.Join(" ", Paws), string.Join(" ", Sent), Flat(Name), Flat(Text) }); }
    public static Post Load(string line)
    {
        var p = line.TrimEnd('\r').Split('\t'); long at; int c = 0, m = 0;
        if (p.Length != 10 || p[1] == "" || !long.TryParse(p[3], out at)) return null;
        var flag = p[5].Split(' '); if (flag.Length == 2) { int.TryParse(flag[0], out c); int.TryParse(flag[1], out m); }
        return new Post { Kind = p[0], Id = p[1], From = p[2], At = at, Picture = p[4] == "1", Color = c, Mark = m, Paws = Words(p[6]), Sent = Words(p[7]), Name = p[8], Text = p[9] };
    }
    static HashSet<string> Words(string s) { return new HashSet<string>(s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); }
    static string Flat(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
}

static class Feed
{
    public const string Me = "me";
    public const int Most = 40;
    public static readonly List<Post> All = new List<Post>(); // the newest is first
    public static int Fresh; // came while nobody was looking
    public static Action Changed = delegate { };
    static string Folder { get { return Path.Combine(Saves.Folder, "bang-tin"); } }

    public static void Load(string text)
    {
        All.Clear();
        foreach (var p in text.Split('\n').Select(Post.Load).Where(p => p != null && All.All(o => o.Id != p.Id))) All.Add(p);
        Sort();
    }
    public static string Text { get { return string.Join("\n", All.Select(p => p.Save())); } }
    static void Sort() { var s = All.OrderByDescending(p => p.At).ToList(); All.Clear(); All.AddRange(s); }
    static void Keep() { Saves.Write(Saves.Feed, Text); Changed(); }

    public static void Add(Post p, byte[] picture = null)
    {
        if (All.Any(o => o.Id == p.Id)) return;
        if (picture != null) p.Picture = Put(p.Id, picture);
        foreach (var old in Take(p)) Drop(old);
        if (p.From != Me) Fresh++;
        Keep();
    }
    // Puts it in its place. Gives back those there is no room for any more.
    public static List<Post> Take(Post p)
    {
        if (p.Kind == "king") All.RemoveAll(o => o.Kind == "king"); // there is only one
        All.Add(p); Sort(); return All.Skip(Most).ToList();
    }
    static void Drop(Post p)
    {
        All.Remove(p); if (!p.Picture) return;
        try { File.Delete(Where(p.Id)); } catch (IOException e) { Trouble.Note("feed", e); } catch (UnauthorizedAccessException e) { Trouble.Note("feed", e); }
    }
    public static void Remove(Post p) { Drop(p); Keep(); }
    // Somebody else sits here now.
    public static void Forget() { foreach (var p in All.ToList()) Drop(p); Fresh = 0; Keep(); }

    // the names of letters come from the server
    static string Where(string id) { return Path.Combine(Folder, string.Concat(id.Where(char.IsLetterOrDigit)) + ".jpg"); }
    static bool Put(string id, byte[] picture)
    {
        try { Directory.CreateDirectory(Folder); File.WriteAllBytes(Where(id), picture); return true; }
        catch (IOException e) { Trouble.Note("feed", e); } catch (UnauthorizedAccessException e) { Trouble.Note("feed", e); }
        return false;
    }
    public static byte[] Picture(Post p)
    {
        try { return p.Picture ? File.ReadAllBytes(Where(p.Id)) : null; }
        catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
    }

    // A friend stroked the post of mine that came with this letter. False when there is none.
    public static bool Stroked(string friend, string letter)
    {
        var p = string.IsNullOrEmpty(letter) ? null : All.FirstOrDefault(o => o.From == Me && o.Sent.Contains(letter)); if (p == null) return false;
        if (p.Paws.Add(friend)) Keep();
        return true;
    }
    public static void Stroke(Post p) { if (p.Paws.Add(Me)) Keep(); }

    // The words of a message without what only tells the versions apart. Null when it was not for everybody.
    public static string Words(string text)
    {
        if (!text.StartsWith(Guests.ToAll)) return null;
        text = text.Substring(Guests.ToAll.Length).Replace(Guests.Update, "");
        return (text.StartsWith(Guests.Camera) ? text.Substring(Guests.Camera.Length) : text).Trim();
    }

    public static string Ago(long at, long now)
    {
        double s = (now - at) / 1000.0;
        if (s < 60) return "vừa xong";
        if (s < 3600) return (int)(s / 60) + " phút trước";
        if (s < 86400) return (int)(s / 3600) + " giờ trước";
        return s < 7 * 86400 ? (int)(s / 86400) + " ngày trước" : new DateTime(1970, 1, 1).AddMilliseconds(at).ToLocalTime().ToString("d/M");
    }
}

// What happened to me, for the bell. Words of one person to another are not written to the disk, they are gone with the app.
static class News
{
    public class Item { public string From, Name, Text; public long At; public Action Open; }
    public static readonly List<Item> All = new List<Item>(); // the newest is first
    public static int Fresh;
    public static Action Changed = delegate { };
    public static void Add(string from, string name, string text, long at, Action open = null)
    {
        All.Insert(0, new Item { From = from, Name = name, Text = text, At = at, Open = open });
        if (All.Count > 30) All.RemoveAt(30);
        Fresh++; Changed();
    }
    public static void Forget() { All.Clear(); Fresh = 0; Changed(); }
}
