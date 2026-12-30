using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Claude Code keeps a log of every chat on this computer. New lines in it tell what the user just asked,
// that Claude is still at it, and that it is done. Only looked at with Reading on. Old chats are not read.
public class ClaudeLog
{
    readonly Dictionary<string, long> read = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> changed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16 << 20 };
    readonly Random rnd = new Random();
    public Action<Moment, string, Place> Noticed = delegate { };
    public string Message;

    public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");

    public void Run(ChatWatch chat, string root)
    {
        if (!Directory.Exists(root)) return;
        using (var watch = new FileSystemWatcher(root, "*.jsonl") { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.Size | NotifyFilters.LastWrite | NotifyFilters.FileName })
        {
            FileSystemEventHandler note = (s, e) => { lock (changed) changed.Add(e.FullPath); };
            watch.Changed += note; watch.Created += note;
            foreach (var f in new DirectoryInfo(root).EnumerateFiles("*.jsonl", SearchOption.AllDirectories)) read[f.FullName] = f.Length;
            watch.EnableRaisingEvents = true;

            DateTime remark = DateTime.MaxValue, active = DateTime.MinValue; // when to say something about the work going on
            for (; ; Thread.Sleep(700))
            {
                string[] files;
                lock (changed) { files = changed.ToArray(); changed.Clear(); }
                foreach (var file in files)
                {
                    if (file.IndexOf("\\subagents\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    foreach (var line in NewLines(file, chat.Reading))
                    {
                        var moment = Feed(line);
                        active = DateTime.Now;
                        if (moment == null) continue;
                        remark = moment == Moment.Done ? DateTime.MaxValue : DateTime.Now.AddSeconds(rnd.Next(40, 80));
                        Noticed(moment.Value, Message, Place.AI);
                    }
                }
                if (DateTime.Now < remark) continue;
                // stopped halfway, by the user or a crash: no more remarks
                bool alive = DateTime.Now - active < TimeSpan.FromMinutes(4);
                remark = alive ? DateTime.Now.AddSeconds(rnd.Next(90, 200)) : DateTime.MaxValue;
                if (alive && chat.Reading) Noticed(Moment.Working, null, Place.AI);
            }
        }
    }

    // The complete lines added since the last time. With wanted off they are skipped unread.
    List<string> NewLines(string file, bool wanted)
    {
        var lines = new List<string>();
        try
        {
            using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long from;
                if (!read.TryGetValue(file, out from) || from > f.Length) from = 0;
                read[file] = f.Length;
                if (!wanted || f.Length == from) return lines;
                f.Position = from;
                var bytes = new byte[Math.Min(f.Length - from, 32 << 20)];
                int got = 0, n;
                while (got < bytes.Length && (n = f.Read(bytes, got, bytes.Length - got)) > 0) got += n;
                int end = Array.LastIndexOf(bytes, (byte)'\n', got - 1);
                read[file] = from + end + 1; // the rest of a half written line comes next time
                if (end > 0) lines.AddRange(Encoding.UTF8.GetString(bytes, 0, end).Split('\n'));
            }
        }
        catch (IOException) { } // gone or locked, the next change brings it back
        catch (UnauthorizedAccessException) { }
        return lines;
    }

    // What one line of the log means, or null.
    public Moment? Feed(string line)
    {
        string start = line.Length > 900 ? line.Substring(0, 900) : line;
        bool user = start.Contains("\"type\":\"user\""), queued = start.Contains("\"operation\":\"remove\"") /* sent while Claude was busy, and now taken in */, done = line.Contains("\"stop_reason\":\"end_turn\"") && start.Contains("\"assistant\"");
        if (!user && !queued && !done) return null;
        Dictionary<string, object> d;
        try { d = json.DeserializeObject(line) as Dictionary<string, object>; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; } // longer than we care to read
        if (d == null || Is(d, "isSidechain") || Is(d, "isMeta")) return null;
        object type, content = null, message;
        d.TryGetValue("type", out type);
        if (d.TryGetValue("message", out message) && message is Dictionary<string, object>) ((Dictionary<string, object>)message).TryGetValue("content", out content);
        else if (queued) d.TryGetValue("content", out content);
        if ((string)type == "assistant") return Texts(content).Any() ? Moment.Done : (Moment?)null;
        if ((string)type != "user" && !queued) return null;
        // what the program itself adds comes in <tags>
        string said = string.Join(" ", Texts(content).Where(t => !t.TrimStart().StartsWith("<"))).Trim();
        if (said == "") return null;
        Message = said;
        return Moment.Sent;
    }

    static bool Is(Dictionary<string, object> d, string key) { object v; return d.TryGetValue(key, out v) && v is bool && (bool)v; }

    static IEnumerable<string> Texts(object content)
    {
        if (content is string) return new[] { (string)content };
        var parts = content as object[];
        if (parts == null) return new string[0];
        return parts.OfType<Dictionary<string, object>>().Where(p => p.ContainsKey("text") && p.ContainsKey("type") && (string)p["type"] == "text").Select(p => p["text"] as string ?? "");
    }
}
