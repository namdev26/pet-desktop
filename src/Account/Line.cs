using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// The line to the server of the accounts (server/PROTOCOL.md), and before that the way through the browser to Google.
// All of it on threads of its own, the cats never wait for it. What the messages mean is up to Account.
class Line
{
    // called on the threads of the line
    public Action<Dictionary<string, object>> Heard = delegate { };
    public Action Broke = delegate { }; // no line right now, it is tried again
    public Action<int> Ended = delegate { }; // the server does not want this one: 401, 403, 426, 4001 or 4003. It is not tried again.

    const int Silence = 75000, Beat = 30000;
    readonly string site, session;
    volatile bool over;
    volatile ClientWebSocket socket;
    volatile BlockingCollection<string> going; // null while the line is down
    readonly ManualResetEvent done = new ManualResetEvent(true); // no line, or the other side has heard everything and closed it as well

    public Line(string site, string session) { this.site = site.TrimEnd('/'); this.session = session; }
    public void Start() { new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start(); }

    // What was said before still goes out. wait: here, because the app is closing.
    public void Stop(bool wait)
    {
        over = true;
        var g = going; if (g != null) g.CompleteAdding();
        Action end = () => { done.WaitOne(1500); Drop(); };
        if (wait) end(); else ThreadPool.QueueUserWorkItem(delegate { end(); });
    }
    public void Drop() { var s = socket; if (s != null) s.Abort(); }
    // false: there is no line
    public bool Say(object message)
    {
        var g = going; if (g == null) return false;
        try { g.Add(new JavaScriptSerializer().Serialize(message)); return true; } catch (InvalidOperationException) { return false; }
    }
    // null when it is nothing one can read
    public static Dictionary<string, object> Read(string text)
    {
        try { return new JavaScriptSerializer { MaxJsonLength = 4 << 20 }.DeserializeObject(text) as Dictionary<string, object>; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    void Run()
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        int failed = 0; var rnd = new Random();
        while (!over)
        {
            int why = 0;
            try { why = Talk(() => failed = 0); }
            catch (AggregateException) { }
            catch (WebSocketException) { }
            catch (InvalidOperationException) { } // dropped in the middle of it
            catch (NotSupportedException) { } // Windows 7 has no WebSocket: always offline
            if (over) return;
            if (why == 401 || why == 403 || why == 426 || why == 4001 || why == 4003) { over = true; Ended(why); return; }
            Broke();
            if (why >= 4000) failed = 5; // too much or too many: not again right away
            // 2, 4, 8 ... up to 60 seconds, not all computers at the same moment
            for (int wait = (int)(Math.Min(60, 2 << Math.Min(5, failed++)) * (700 + rnd.Next(600))); wait > 0 && !over; wait -= 200) Thread.Sleep(200);
        }
    }

    // Until the line is down. Gives back why, 0 when nobody said.
    int Talk(Action good)
    {
        using (var s = new ClientWebSocket())
        {
            s.Options.SetRequestHeader("Authorization", "Bearer " + session);
            s.Options.KeepAliveInterval = Timeout.InfiniteTimeSpan; // the "p" does that, and it wakes nobody over there
            socket = s;
            try { if (!s.ConnectAsync(new Uri("ws" + site.Substring(4) + "/play?v=1"), CancellationToken.None).Wait(20000)) { s.Abort(); return 0; } }
            catch (AggregateException e) { return Refused(e); }
            var mine = new BlockingCollection<string>(); done.Reset(); going = mine;
            if (over) mine.CompleteAdding(); // stopped just now
            new Thread(() => Send(s, mine)) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
            try { return Listen(s, good); }
            finally { going = null; mine.CompleteAdding(); s.Abort(); done.Set(); }
        }
    }

    // A proxy on the way can say 401 or 403 as well. It has a page to show for that, the server says nothing more.
    static int Refused(Exception e)
    {
        for (; e != null; e = e.InnerException)
        {
            var w = e as WebException; var a = w == null ? null : w.Response as HttpWebResponse;
            if (a != null) return Body(w) == "" ? (int)a.StatusCode : 0;
        }
        return 0;
    }
    static string Body(WebException e)
    {
        try { using (var text = new StreamReader(e.Response.GetResponseStream())) return text.ReadToEnd(); }
        catch (IOException) { return "?"; }
        catch (WebException) { return "?"; }
    }

    int Listen(ClientWebSocket s, Action good)
    {
        var part = new ArraySegment<byte>(new byte[16384]); var all = new MemoryStream();
        for (; ; )
        {
            var r = s.ReceiveAsync(part, CancellationToken.None);
            if (!r.Wait(Silence)) return 0;
            if (r.Result.MessageType == WebSocketMessageType.Close) return (int)(s.CloseStatus ?? 0);
            all.Write(part.Array, 0, r.Result.Count);
            if (all.Length > 1 << 20) return 0;
            if (!r.Result.EndOfMessage) continue; // comes in pieces
            string text = Encoding.UTF8.GetString(all.ToArray()); all.SetLength(0);
            var m = text == "q" ? null : Read(text); if (m == null) continue;
            if (Cloud.Str(m, "t") == "me") good();
            Heard(m);
        }
    }

    void Send(ClientWebSocket s, BlockingCollection<string> todo)
    {
        try
        {
            for (int beat = Environment.TickCount; !todo.IsCompleted; )
            {
                string m; int left = Beat - (Environment.TickCount - beat);
                if (left <= 0) { m = "p"; beat = Environment.TickCount; } else if (!todo.TryTake(out m, left)) continue;
                if (!s.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(m)), WebSocketMessageType.Text, true, CancellationToken.None).Wait(20000)) break;
            }
            if (over) s.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); // Listen ends when that is answered. To drop it now would throw away what is still on its way.
        }
        catch (AggregateException) { }
        catch (WebSocketException) { }
        catch (InvalidOperationException) { }
        if (!over) s.Abort(); // Listen hears of that
    }

    // ---- the browser ----

    // done gets the session, or null and what is wrong. The answer gives it up, then done gets null twice.
    public static Action SignIn(string site, Action<string, string> done)
    {
        var known = new ManualResetEvent(false);
        new Thread(() =>
        {
            string session = null, wrong = null, code = null; TcpListener door = null;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                door = new TcpListener(IPAddress.Loopback, 0) { ExclusiveAddressUse = true }; door.Start(); // not HttpListener, that one needs rights
                int port = ((IPEndPoint)door.LocalEndpoint).Port;
                string state = Secret(), verifier = Secret(), at = site.TrimEnd('/') + "/login";
                using (var sha = SHA256.Create()) System.Diagnostics.Process.Start(at + "?port=" + port + "&state=" + state + "&challenge=" + Base64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier))));
                for (var until = DateTime.UtcNow.AddMinutes(5); !known.WaitOne(50); )
                {
                    if (DateTime.UtcNow > until) { wrong = "Chờ lâu quá, bấm đăng nhập lại nha"; break; }
                    if (!door.Pending()) continue;
                    var guest = door.AcceptTcpClient(); // each on its own: browsers open lines in advance and say nothing
                    ThreadPool.QueueUserWorkItem(delegate { Answer(guest, state, (c, no) => { code = c; wrong = no; known.Set(); }); });
                }
                if (code != null) session = Swap(at, code, verifier, port, out wrong);
            }
            catch (SocketException) { wrong = "Máy chưa cho đăng nhập, khởi động lại máy rồi thử lại nha"; }
            catch (Win32Exception) { wrong = "Không mở được trình duyệt"; }
            finally { if (door != null) door.Stop(); }
            done(session, wrong);
        }) { IsBackground = true }.Start();
        return () => known.Set();
    }

    static string Swap(string at, string code, string verifier, int port, out string wrong)
    {
        wrong = "Đang mất mạng, thử lại sau nha";
        try
        {
            var r = (HttpWebRequest)WebRequest.Create(at);
            r.Method = "POST"; r.Timeout = r.ReadWriteTimeout = 20000; r.ContentType = "application/json"; r.UserAgent = "MeoCung";
            var b = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new { code, verifier, port }));
            using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
            using (var a = r.GetResponse()) using (var text = new StreamReader(a.GetResponseStream()))
            {
                var d = Read(text.ReadToEnd()); string session = d == null ? null : Cloud.Str(d, "session");
                if (session != null) wrong = null;
                return session;
            }
        }
        catch (WebException e)
        {
            var d = e.Response == null ? null : Read(Body(e)); string why = d == null ? null : Cloud.Str(d, "why");
            if (why != null) wrong = why == "banned" ? "Tài khoản này đang bị khoá" : why == "busy" ? "Đông quá, chờ chút rồi đăng nhập lại nha" : "Google chưa cho vào, bấm đăng nhập lại nha";
        }
        catch (IOException) { }
        return null;
    }

    static void Answer(TcpClient guest, string state, Action<string, string> found)
    {
        try
        {
            using (guest)
            {
                guest.ReceiveTimeout = guest.SendTimeout = 5000;
                var s = guest.GetStream(); var b = new byte[8192]; int n = 0, k; string head = "";
                while (!head.Contains("\r\n\r\n") && n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) { n += k; head = Encoding.ASCII.GetString(b, 0, n); }
                string code, no; bool mine = Ours(head, state, out code, out no);
                string words = !mine ? "Không có gì ở đây hết trơn." : code != null ? "Xong rồi nè! Quay lại Mèo cưng chơi tiếp nha." : "Chưa đăng nhập được. Quay lại Mèo cưng bấm lại nha.";
                var page = Encoding.UTF8.GetBytes("<!DOCTYPE html><html lang=vi><meta charset=utf-8><meta name=viewport content='width=device-width'><title>Mèo cưng</title><body style='font:20px Segoe UI,sans-serif;background:#FFFBF3;color:#5A3A30;text-align:center;padding-top:30vh'>" + words);
                var top = Encoding.ASCII.GetBytes("HTTP/1.1 " + (mine ? "200 OK" : "404 Not Found") + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + page.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                s.Write(top, 0, top.Length); s.Write(page, 0, page.Length);
                if (mine) found(code, no);
            }
        }
        catch (IOException) { }
        catch (SocketException) { }
    }
    // Is it Google who comes back, with what we sent along? Then the code, or why there is none. Everything else is somebody else.
    public static bool Ours(string head, string state, out string code, out string no)
    {
        code = no = null;
        var line = Regex.Match(head, @"^GET /\?(\S*) HTTP/1"); if (!line.Success) return false;
        string back = null;
        foreach (var part in line.Groups[1].Value.Split('&'))
        {
            int i = part.IndexOf('='); if (i < 0) continue;
            string key = part.Substring(0, i), value = Uri.UnescapeDataString(part.Substring(i + 1).Replace('+', ' '));
            if (key == "state") back = value; else if (key == "code") code = value; else if (key == "error") no = "Bạn chưa đồng ý bên trang Google, bấm đăng nhập lại nha";
        }
        if (back == state && (code != null || no != null)) return true;
        code = no = null; return false;
    }

    static string Base64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    static string Secret() { var b = new byte[32]; using (var dice = new RNGCryptoServiceProvider()) dice.GetBytes(b); return Base64(b); }
}
