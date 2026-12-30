using System;
using System.IO;

// The small text files in which the app remembers things, one per subject.
static class Saves
{
    public const string Cats = "cats.txt" /* before cats could be changed */, Herd = "herd.txt", Size = "size.txt", Chat = "chat.txt", Office = "office.txt", Notes = "notes.txt", Friends = "friends.txt", Secret = "friends.key", Fish = "fish.txt";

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
}
