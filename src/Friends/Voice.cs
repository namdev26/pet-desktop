using System;
using System.IO;
using System.Linq;
using System.Text;

// The sounds of the cats, the dog makes none. Silent in a meeting. The meow is made here.
// The purr is a real cat: "Whiskers' purr edit" by Adam Cuerden, edited by X!, Wikimedia Commons, public domain.
static class Voice
{
    const int Rate = 22050;
    static readonly Random rnd = new Random();
    static System.Media.SoundPlayer player;
    static double meowed = -10, purred = -10;

    // a message has come. Several at once: one meow
    public static void Meow() { if (Program.Now - meowed < 2 || !Play(() => new MemoryStream(MeowWave(.94 + .14 * rnd.NextDouble())))) return; meowed = Program.Now; }
    // stroked again while it purrs: it just goes on, and it does not talk over a meow
    public static void Purr() { if (Program.Now - purred < 3.1 || Program.Now - meowed < .7 || !Play(() => typeof(Voice).Assembly.GetManifestResourceStream("gru.wav"))) return; purred = Program.Now; }

    static bool Play(Func<Stream> wave)
    {
        if (Guests.Mute || Scenes.Meeting) return false;
        if (player != null) player.Dispose();
        player = new System.Media.SoundPlayer(wave());
        player.Play(); // on a thread of its own
        return true;
    }

    static double Mix(double t, params double[] v) // t, value, t, value ... smooth in between
    {
        int i = 2; while (i < v.Length - 2 && t > v[i]) i += 2;
        double k = Math.Max(0, Math.Min(1, (t - v[i - 2]) / (v[i] - v[i - 2])));
        return v[i - 1] + (v[i + 1] - v[i - 1]) * k * k * (3 - 2 * k);
    }

    // a tone that rises and falls, shaped by a mouth that opens and closes (m-ia-ao)
    public static byte[] MeowWave(double pitch)
    {
        const int rate = Rate;
        int n = (int)(rate * .62);
        var sound = new double[n];
        double turn = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            double f = pitch * Mix(t, 0, 560, .3, 830, .55, 800, 1, 500) * (1 + .012 * Math.Sin(2 * Math.PI * 7 * i / rate));
            turn += f / rate;
            double open = Mix(t, 0, .12, .28, 1, .6, .9, 1, .15);
            double f1 = Mix(t, 0, 450, .3, 1050, .6, 1000, 1, 520), f2 = Mix(t, 0, 1500, .25, 2700, .5, 2000, 1, 1000);
            double v = 0;
            for (int k = 1; k <= 11 && k * f < rate * .45; k++)
            {
                double h = k * f, a = (h - f1) / 380, b = (h - f2) / 480;
                v += Math.Sin(2 * Math.PI * k * turn) * ((k == 1 ? .45 : 0) + open * (Math.Exp(-a * a) + .55 * Math.Exp(-b * b) + .05 / k));
            }
            sound[i] = v * Mix(t, 0, 0, .14, .8, .4, 1, .65, .75, 1, 0);
        }
        return File(sound, .4); // not too loud for an office
    }

    static byte[] File(double[] sound, double loud)
    {
        const int rate = Rate; int n = sound.Length;
        double top = sound.Max(x => Math.Abs(x));
        var m = new MemoryStream(); var w = new BinaryWriter(m);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
        foreach (var v in sound) w.Write((short)(v / top * 32767 * loud));
        return m.ToArray();
    }
}
