using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

// Follows the text of one chat box and tells what the user just did with it.
public class ChatBox
{
    string last = "", blank = ""; // blank: what an empty box shows, often a placeholder like "Type a message"
    int typed, longest; // typed: how often the text grew bit by bit. A placeholder appears in one go.
    bool essay;
    public string Message; // what was sent, for Moment.Sent

    public bool Unsent { get { return typed > 1 && last.Length >= 4; } }

    // Give it the text of the box a few times a second. typing: a key was pressed just now.
    public Moment? Feed(string text, bool typing = true)
    {
        text = (text ?? "").Trim();
        if (!typing && text != last && text != "" && text != blank) { last = text; typed = longest = 0; essay = false; return null; } // came by itself, so the user did not write it
        string before = last;
        last = text;
        if (text == before) return null;
        int same = 0;
        while (same < text.Length && same < before.Length && text[same] == before[same]) same++;
        if (same > 0 && text != blank)
        {
            if (Math.Abs(text.Length - before.Length) <= 6) typed++;
            longest = Math.Max(longest, text.Length);
            if (essay || text.Length < 160) return null;
            essay = true;
            return Moment.Essay;
        }
        int was = longest, steps = typed;
        if (steps == 0 && before != "") blank = before;
        typed = 0; longest = text.Length; essay = false;
        if (steps == 0 || text != "" && text != blank && text.Length >= before.Length) return null;
        // emptied: letter by letter is second thoughts, all at once is sent
        if (was >= 6 && before.Length <= 2) return Moment.Erased;
        if (before.Length < 2) return null;
        Message = before;
        return Moment.Sent;
    }

    public void Forget() { last = blank = ""; typed = longest = 0; essay = false; }
}

// Notices that the user is writing in a chat app. No keyboard hook: it only sees that some key was pressed, not which.
// With Reading on it also looks at the text of the box being typed in, in chat apps only and never in password boxes.
// The text is kept in memory for one message, never saved or sent.
public class ChatWatch
{
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size, Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);

    static readonly string[] Apps = { "telegram", "zalo", "discord", "messenger", "whatsapp", "whatsapp.root", "ms-teams", "teams", "slack", "viber", "skype", "line", "kakaotalk", "wechat", "weixin", "signal" };
    static readonly string[] Browsers = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "browser", "coccoc" };
    static readonly string[] Sites = { "messenger", "zalo", "telegram", "discord", "slack", "whatsapp", "instagram", "microsoft teams", "google chat" };

    public volatile bool Teasing = true, Reading;
    public Action<Moment, string, Place> Noticed = delegate { };
    public volatile Tuple<System.Windows.Rect> Box; // where the chat box is on the screen, when it could be read

    static readonly string[] Robots = { "claude", "chatgpt", "gemini", "copilot", "deepseek", "perplexity", "grok" };

    public static Place Where(string process, string title)
    {
        process = process.ToLowerInvariant(); title = title.ToLowerInvariant();
        bool browser = Browsers.Contains(process);
        if (Robots.Contains(process) || (browser || process == "windowsterminal") && Robots.Any(title.Contains)) return Place.AI;
        return Apps.Contains(process) || browser && Sites.Any(title.Contains) ? Place.Friends : Place.Elsewhere;
    }

    public void Run()
    {
        var input = new LastInput { Size = 8 };
        var mouse = System.Windows.Forms.Cursor.Position;
        int lastTime = 0, pid = 0;
        string known = null;
        var chat = Place.Elsewhere;
        for (; ; Thread.Sleep(200))
        {
            if (!Teasing && !Reading) { Thread.Sleep(800); continue; }
            IntPtr window = GetForegroundWindow();
            var title = new StringBuilder(256);
            GetWindowText(window, title, 256);
            string now = window + "|" + title;
            if (now != known)
            {
                known = now;
                GetWindowThreadProcessId(window, out pid);
                try { using (var p = Process.GetProcessById(pid)) chat = Where(p.ProcessName, title.ToString()); }
                catch (ArgumentException) { chat = Place.Elsewhere; } // it closed in the meantime
                catch (InvalidOperationException) { chat = Place.Elsewhere; }
            }
            GetLastInputInfo(ref input);
            var at = System.Windows.Forms.Cursor.Position;
            if (Teasing && input.Time != lastTime && lastTime != 0 && input.Time - lastTime > 5 * 60 * 1000) Noticed(Moment.Back, null, Place.Elsewhere);
            // input without a mouse move: a key (or the wheel, close enough)
            bool key = input.Time != lastTime && at == mouse;
            lastTime = input.Time; mouse = at;
            Step(chat, key, () => Focused(pid));
        }
    }

    readonly ChatBox box = new ChatBox();
    string boxId;
    int keys, quiet;

    // One look, five times a second. focus gives the box being typed in, or null.
    public void Step(Place chat, bool key, Func<AutomationElement> focus)
    {
        if (chat == Place.Elsewhere) { keys = 0; box.Forget(); boxId = null; Box = null; return; }
        if (key) { keys++; quiet = 0; } else if (++quiet > 25) keys = 0;
        if (Teasing && keys >= 8) { keys = 0; Noticed(Moment.Typing, null, chat); }
        if (Reading && quiet == 25 && box.Unsent) Noticed(Moment.Waiting, null, chat);
        // nothing typed for two seconds: nothing to read, unless a message is still waiting to be sent (for a minute)
        if (!Reading || quiet > (box.Unsent ? 300 : 10)) return;

        System.Windows.Rect place;
        string id, text = Read(focus, out id, out place);
        Box = text == null || place.IsEmpty ? null : Tuple.Create(place);
        if (id != boxId) { boxId = id; box.Forget(); }
        if (text == null) return;
        var moment = box.Feed(text, quiet <= 7);
        if (moment == null || moment == Moment.Sent && Mimic.Private(box.Message)) return;
        Noticed(moment.Value, box.Message, chat);
    }

    static AutomationElement Focused(int pid)
    {
        var e = AutomationElement.FocusedElement;
        return e != null && (e.Current.ProcessId == pid || Same(e.Current.ProcessId, pid)) ? e : null;
    }

    // The text of the box, or null when there is none that may be read. Only what can be written in counts:
    // a click on the messages puts the focus there, and then it would be the words of the others.
    static string Read(Func<AutomationElement> focus, out string id, out System.Windows.Rect place)
    {
        id = null; place = System.Windows.Rect.Empty;
        try
        {
            var e = focus();
            if (e == null || e.Current.IsPassword) return null;
            id = string.Join(".", e.GetRuntimeId());
            place = e.Current.BoundingRectangle;
            object pattern;
            if (e.TryGetCurrentPattern(ValuePattern.Pattern, out pattern))
            {
                var value = ((ValuePattern)pattern).Current;
                if (!value.IsReadOnly && value.Value != "") return Short(value.Value);
                if (value.IsReadOnly && e.Current.ControlType == ControlType.Edit) return null;
            }
            var kind = e.Current.ControlType;
            if (kind != ControlType.Edit && kind != ControlType.Document && kind != ControlType.Group) return null;
            if (!e.TryGetCurrentPattern(TextPattern.Pattern, out pattern)) return kind == ControlType.Edit ? "" : null;
            var all = ((TextPattern)pattern).DocumentRange;
            // a page or a part of one has to say that it can be written in
            if (kind != ControlType.Edit && !false.Equals(all.GetAttributeValue(TextPattern.IsReadOnlyAttribute))) return null;
            return Short(all.GetText(400));
        }
        catch (ElementNotAvailableException) { return null; } // the box is gone
        catch (InvalidOperationException) { return null; }
        catch (COMException) { return null; } // the app does not answer
        catch (TimeoutException) { return null; }
    }
    static string Short(string s) { return s.Length > 400 ? s.Substring(0, 400) : s; }

    // Browsers draw their pages in other processes of the same name.
    static bool Same(int a, int b)
    {
        try { using (var x = Process.GetProcessById(a)) using (var y = Process.GetProcessById(b)) return x.ProcessName == y.ProcessName; }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
    }
}
