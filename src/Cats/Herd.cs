using System;

// What the manager saves: how many cats of each breed as "1 0 2 1", and the size in percent.
public static class Herd
{
    public const int Max = 5; // every cat costs some CPU
    public const int Smallest = 25, Biggest = 120;
    public static double ParseSize(string text)
    {
        int n;
        return int.TryParse(text, out n) ? Math.Max(Smallest, Math.Min(Biggest, n)) / 100.0 : .55;
    }
    public static int[] Parse(string text, int breeds)
    {
        var parts = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        var counts = new int[breeds];
        for (int i = 0; i < breeds; i++)
        {
            int n;
            counts[i] = i < parts.Length && int.TryParse(parts[i], out n) ? Math.Max(0, Math.Min(Max, n)) : 1;
        }
        return counts;
    }
}
