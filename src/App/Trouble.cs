using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using F = System.Windows.Forms;

// When something goes wrong the user hears about it, instead of an app that just is not there.
static class Trouble
{
    static readonly string file = Path.Combine(Saves.Folder, "loi.txt");
    static readonly Queue<DateTime> recent = new Queue<DateTime>();
    static int told;

    public static void Note(string where, Exception e)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (File.Exists(file) && new FileInfo(file).Length > 200000) File.Delete(file);
            File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + "] Windows " + Environment.OSVersion.Version + ", .NET " + Environment.Version + ", " + (IntPtr.Size * 8) + "-bit\r\n" + e + "\r\n\r\n");
        }
        catch (Exception) { } // nowhere to write, the message box has to do
    }

    // One hiccup is no reason to close. Many in a row are.
    public static bool Bearable()
    {
        recent.Enqueue(DateTime.Now);
        while (recent.Count > 0 && DateTime.Now - recent.Peek() > TimeSpan.FromSeconds(20)) recent.Dequeue();
        return recent.Count < 8;
    }

    public static void Fatal(Exception e)
    {
        if (Interlocked.Exchange(ref told, 1) == 1) return;
        if (e == null) e = new Exception("?");
        Note("fatal", e);
        F.MessageBox.Show("Mèo cưng không chạy được trên máy này.\n\n" + e.GetType().Name + ": " + e.Message + "\n\nChi tiết nằm trong file:\n" + file, "Mèo cưng", F.MessageBoxButtons.OK, F.MessageBoxIcon.Error);
        Environment.Exit(1);
    }

    // The helpers on other threads: when one stumbles it is started again, and given up after a few times. The cats live on without it.
    public static void Guard(string name, Action work)
    {
        for (int i = 0; i < 4; i++)
        {
            try { work(); return; }
            catch (Exception e) { Note(name, e); }
            Thread.Sleep(name == "painter" ? 200 : 10000);
        }
    }
}
