using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

// The small text files in which the app remembers things, one per subject.
static class Saves
{
    public const string Cats = "cats.txt" /* before cats could be changed */, Herd = "herd.txt", Size = "size.txt", Chat = "chat.txt", Office = "office.txt", Notes = "notes.txt", Friends = "friends.txt", Secret = "friends.key", Feed = "feed.txt", Fish = "fish.txt",
        Session = "account.key", Unsent = "chua-gui.txt" /* presents without an answer */, OldFish = "fish-truoc-tai-khoan.txt", OldHerd = "herd-truoc-tai-khoan.txt", OldSecret = "friends-cu.key" /* who was here before somebody signed in, or an identity the server may not have yet */;

    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoCung");

    public static string Read(string name)
    {
        string path = Path.Combine(Folder, name);
        return File.Exists(path) ? File.ReadAllText(path) : "";
    }

    public static void Write(string name, string text)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, name), text);
        }
        catch (IOException e) { Trouble.Note("save", e); } // full or locked: the cats play on, the change is forgotten next time
        catch (UnauthorizedAccessException e) { Trouble.Note("save", e); }
    }

    // What only this user on this computer can read again.
    public static string Open(string name)
    {
        string secret = Read(name);
        try { return secret == "" ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret), null, DataProtectionScope.CurrentUser)); }
        catch (CryptographicException e) { Trouble.Note(name, e); } // from another computer or user: start as someone new
        catch (FormatException e) { Trouble.Note(name, e); }
        return "";
    }
    public static void Lock(string name, string text) { Write(name, text == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser))); }
}
