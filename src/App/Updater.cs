using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

// Gets the newest MeoCung.exe from the public repository and takes its place.
// latest.txt there holds the SHA-256 of the newest exe: another one than ours means there is something new.
// Its second line is the signature of the first, made by release.cmd with a key that never leaves the computer of the maker:
// whoever gets hold of the repository still cannot decide what everybody runs. Versions from before that only read the first line.
// shortcut: an older version with its own signature can be put back that way. Sign a version number along when an old version must never run again.
static class Updater
{
    public static string Site = "https://raw.githubusercontent.com/namdev26/pet-desktop/main/";
    public static string PublicKey = "<RSAKeyValue><Modulus>1loq27xKa5c3FmadoGQPJvjbg0qZowT0NjCL9ZEDEmkgz0omRY2f22tmT8ZS32+RuaiWzH/Eu9rvp2hlIIQZuxu6TSXSKJ0s6YKlIjpEXdXwOfbj80g/DTfGxaPSLWKlIzvB6qRhZbjFmwbkQ8rMqWk7zf1cd9ou2BjwUPmKx4xTJAu4IDTBbwmsaZsgsRm82EEjHAEqD81suvCyBhYJGC5Zfb+UZ/XwpdFlD8qKiqoiUH2yYLkopfZFy25RHb5Do4wIOwnClKwK5yk7QqKZLZZ1c27wkGzASO/kALAklIwRA2FZpRxAUrXEuO53aieJEmFfBi5IRmWNSOrAqYiqotm7pt5/92VgN1HHEd9Pmj/Mf77Tl22DRWwVCapXJL0mFZ52kC4oYEzImxzVBiROoFx/T9V3anZj2rcM1xd/Mv1nXd/4FSQDg4eA85tHcxeMHq/SB75BYU2hkAUg1pKfnrIN/1W/l8jeZEIMbtx5wat6IcrH0T3/FMXUI/mF9IwB</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>"; // RSA as XML, put here by tao-khoa.cmd. Empty: updates are not signed yet
    public static string State = "Cập nhật"; // for the button
    public static bool Ready; // there is a newer one
    public static Action Changed = delegate { }; // called on another thread
    public static Action<string> Blocked = delegate { }; // Windows keeps the folder closed: only the user can help. Called on another thread
    static readonly string here = typeof(Updater).Assembly.Location;
    static string mine; // hash of what is running, taken before anything can replace the file
    static int busy;

    public static void Start()
    {
        mine = Hash(File.ReadAllBytes(here));
        try { foreach (var ending in new[] { ".cu*", ".moi*" }) foreach (var f in Directory.GetFiles(Path.GetDirectoryName(here), Path.GetFileName(here) + ending)) Gone(f); }
        catch (IOException) { } // next time
        catch (UnauthorizedAccessException) { }
    }

    static bool Gone(string file)
    {
        try { File.SetAttributes(file, FileAttributes.Normal); File.Delete(file); return true; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return false;
    }
    // A name next to the exe. What is left of an earlier update may still be in use, then it is the next one.
    static string Free(string ending)
    {
        for (int i = 0; ; i++) { string f = here + ending + (i == 0 ? "" : i.ToString()); if (!File.Exists(f) || Gone(f)) return f; }
    }
    // A virus scanner likes to hold on to a new file for a moment.
    static void Move(string from, string to)
    {
        for (int i = 0; ; i++)
        {
            try { File.Move(from, to); return; }
            catch (IOException) { if (i > 30) throw; }
            catch (UnauthorizedAccessException) { if (i > 30) throw; }
            Thread.Sleep(250);
        }
    }

    // The new copy was started by the one it replaces, and lets it finish first.
    public static void WaitForOld(string[] args)
    {
        int id;
        if (args.Length < 3 || args[1] != "sau" || !int.TryParse(args[2], out id)) return;
        try { using (var p = Process.GetProcessById(id)) p.WaitForExit(10000); }
        catch (ArgumentException) { } // gone already
    }

    public static void Check() { InBackground("Đang xem...", () => { Ready = Wanted() != mine; Say(Ready ? "Có bản mới" : "Mới nhất rồi"); }); }

    // quit: ends this copy, once the new one is waiting
    public static void Install(Action quit)
    {
        InBackground("Đang tải...", () =>
        {
            string want = Wanted();
            var exe = Get("MeoCung.exe", 30 << 20);
            if (Hash(exe) != want) { Say("Thử lại sau 5 phút"); return; } // the two files do not reach everybody at the same moment
            string fresh = Free(".moi"), old = Free(".cu");
            File.WriteAllBytes(fresh, exe);
            Move(here, old); // a running program can be renamed, not overwritten
            try
            {
                Move(fresh, here);
                Process.Start(new ProcessStartInfo(here, "sau " + Process.GetCurrentProcess().Id) { UseShellExecute = false }).Dispose();
            }
            catch (Exception e)
            {
                // back to what worked
                File.Delete(here);
                Move(old, here);
                if (!(e is Win32Exception)) throw;
                Trouble.Note("update", e);
                Say("Windows chặn bản mới");
                return;
            }
            quit();
        });
    }

    static void InBackground(string now, Action job)
    {
        if (Interlocked.Exchange(ref busy, 1) == 1) return;
        Say(now);
        ThreadPool.QueueUserWorkItem(delegate
        {
            try { job(); }
            catch (WebException) { Say("Chưa kết nối được"); }
            catch (CryptographicException) { Say("Bản mới lạ quá, không tải nha"); }
            catch (IOException e) { Trouble.Note("update", e); Say("Không ghi được"); Blocked(e.Message); }
            catch (UnauthorizedAccessException e) { Trouble.Note("update", e); Say("Không ghi được"); Blocked(e.Message); }
            finally { busy = 0; }
        });
    }
    static void Say(string s) { State = s; Changed(); }

    static string Wanted()
    {
        var m = Regex.Match(System.Text.Encoding.ASCII.GetString(Get("latest.txt", 1000)), "^([0-9A-F]{64})(?:\r?\n([A-Za-z0-9+/=]+))?");
        if (!m.Success) throw new WebException("latest.txt makes no sense");
        if (PublicKey != "" && !Signed(m.Groups[1].Value, m.Groups[2].Value)) throw new CryptographicException("not signed by us");
        return m.Groups[1].Value;
    }

    public static bool Signed(string line, string signature)
    {
        using (var rsa = new RSACryptoServiceProvider())
        {
            rsa.FromXmlString(PublicKey);
            try { return rsa.VerifyData(System.Text.Encoding.ASCII.GetBytes(line), "SHA256", Convert.FromBase64String(signature)); }
            catch (FormatException) { return false; }
        }
    }

    static byte[] Get(string file, int most)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var r = (HttpWebRequest)WebRequest.Create(Site + file);
        r.Timeout = r.ReadWriteTimeout = 20000; r.UserAgent = "MeoCung";
        using (var a = r.GetResponse())
        using (var s = a.GetResponseStream())
        using (var m = new MemoryStream())
        {
            var part = new byte[1 << 16];
            for (int n; (n = s.Read(part, 0, part.Length)) > 0; ) { m.Write(part, 0, n); if (m.Length > most) throw new WebException("too big"); }
            return m.ToArray();
        }
    }

    public static string Hash(byte[] b) { using (var h = new SHA256CryptoServiceProvider()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", ""); }
}
