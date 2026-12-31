using System;
using System.Collections.Generic;
using System.Linq;
using F = System.Windows.Forms;

// The cats of this user: how many of which, and their windows.
static partial class Program
{
    public static readonly List<Coat> Coats = new List<Coat>();
    public static int[] Counts; // of each coat
    public static readonly List<CatWindow> cats = new List<CatWindow>();
    public static IEnumerable<CatWindow> Everyone { get { return cats.Concat(Guests.Windows); } }

    public static string HerdText { get { return string.Join("\n", Coats.Select((c, i) => c.Save(Counts[i]))); } }
    public static void SaveHerd() { Saves.Write(Saves.Herd, HerdText); Account.KeepHerd(); }

    static void LoadHerd() { ReadHerd(Saves.Read(Saves.Herd)); }
    static void ReadHerd(string text)
    {
        var counts = new List<int>();
        foreach (var line in text.Split('\n'))
        {
            int n;
            var c = Coat.Load(line, out n);
            if (c != null && !(c.IsDog && Coats.Any(o => o.IsDog))) { Coats.Add(c); counts.Add(n); }
        }
        if (Coats.Count == 0) { Coats.AddRange(Art.Coats); counts.AddRange(Herd.Parse(Saves.Read(Saves.Cats), Coats.Count)); }
        if (!Coats.Any(c => c.IsDog)) { Coats.Add(Art.Dog); counts.Add(1); } // herds from before there was a dog
        Counts = counts.ToArray();
    }

    // The herd as it is on another computer of this user. Cats that are in both stay where they are.
    public static void TakeHerd(string text)
    {
        var old = Coats.ToList(); var had = Counts;
        Coats.Clear(); ReadHerd(text);
        var now = Coats.ToList(); var counts = Counts;
        for (int i = 0; i < now.Count; i++)
        {
            var same = old.FirstOrDefault(o => o.Name == now[i].Name && o.IsDog == now[i].IsDog && !now.Take(i).Contains(o)); if (same == null) continue;
            same.Become(now[i]); now[i] = same;
        }
        Coats.Clear(); Coats.AddRange(old); Counts = had;
        for (int i = 0; i < old.Count; i++) if (!now.Contains(old[i])) { Counts[i] = 0; Fill(i); }
        Coats.Clear(); Coats.AddRange(now); Counts = counts;
        for (int i = 0; i < now.Count; i++) Fill(i);
        Painter.Forget(); Saves.Write(Saves.Herd, HerdText);
        if (manager == null) return;
        ShowOrHide(); manager.CloseEditor();
    }

    // Nobody goes out in clothes that are not paid.
    public static void Undress()
    {
        var bare = Coats.Where(c => c.Clothes != Outfit.None && !Fishing.Game.Owned.Contains(c.Clothes)).ToList(); if (bare.Count == 0) return;
        foreach (var c in bare) { c.Clothes = Outfit.None; c.Changed(); }
        CoatChanged(); Guests.Save(); Fishing.Keep();
    }

    public static void AddCoat(Coat c)
    {
        Coats.Add(c);
        Counts = Counts.Concat(new[] { 0 }).ToArray();
        SetCount(Coats.Count - 1, 1);
    }

    public static void RemoveCoat(Coat c)
    {
        int i = Coats.IndexOf(c);
        Counts[i] = 0;
        Fill(i);
        Coats.RemoveAt(i);
        Counts = Counts.Where((n, k) => k != i).ToArray();
        SaveHerd();
    }

    // The cats on the screen draw themselves from the same coat, only the kept pictures are out of date.
    public static void CoatChanged() { Painter.Forget(); SaveHerd(); }

    public static void SetCount(int coat, int n)
    {
        Counts[coat] = n;
        Fill(coat);
        SaveHerd();
        if (hidden) ToggleHidden(); else manager.Sync();
    }

    // Opens or closes cat windows until this breed has the wanted number. New cats drop in from the top.
    static void Fill(int coat)
    {
        var mine = cats.Where(c => c.Coat == Coats[coat]).ToList();
        foreach (var c in mine.Skip(Counts[coat])) { Scenes.HandOver(c.Mind); c.Mind.Drop(); cats.Remove(c); Brain.Cats.Remove(c.Mind); c.Quiet(); c.Close(); }
        var home = F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
        for (int i = mine.Count; i < Counts[coat]; i++)
        {
            double x = home.X + home.Width * (.1 + .8 * rnd.NextDouble());
            var c = new CatWindow(Coats[coat], new Brain(x / scale, home.Y / scale - 100 * rnd.NextDouble(), new Random(rnd.Next())));
            cats.Add(c);
            Brain.Cats.Add(c.Mind);
            c.Show();
        }
    }

    public static void SetSize(int percent)
    {
        Brain.Size = percent / 100.0;
        Painter.Forget();
        foreach (var c in Everyone) c.ResizeCat();
        foreach (var t in things) t.ResizeThing();
        Fishing.Resize();
        Saves.Write(Saves.Size, percent.ToString());
    }
}
