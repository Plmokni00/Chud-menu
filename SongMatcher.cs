using System;
using System.Collections.Generic;
using System.Linq;

namespace Chud.Mods;

internal static class SongMatcher
{
    public const float Step = 0.1f;
    private const int Bands = 72, PerOctave = 12, RepeatEvery = 3;
    private const float Lowest = 110f, Window = 0.093f, Quiet = 0.08f, LeastMatch = 0.2f, LeastLeft = 0.3f;

    internal sealed class Tone
    {
        public int Id;
        public float[] Notes, Shape;
        public float Loud;
    }

    internal struct Beat
    {
        public int Right, Left;
        public float Loud;
    }

    public static Tone Hear(int id, float[] sound, int rate)
    {
        float peak = sound.Length == 0 ? 0f : sound.Max(Math.Abs);
        return peak < 0.001f ? null : Listen(id, sound, rate, Array.FindIndex(sound, s => Math.Abs(s) > peak * 0.1f));
    }

    public static Beat[] Match(float[] song, int rate, List<Tone> sounds)
    {
        var beats = new Beat[(int)(song.Length / (rate * Step))];
        Tone[] heard = beats.Select((_, i) => Listen(0, song, rate, (int)(i * Step * rate))).ToArray();
        float loudest = heard.Length == 0 ? 0f : heard.Max(tone => tone.Loud);
        int[] last = { -1, -1 }, at = { 0, 0 };
        float before = 0f;
        int key = BestKey(heard, sounds, loudest * Quiet);
        for (int i = 0; i < beats.Length; i++)
        {
            Tone now = Moved(heard[i], key);
            beats[i] = new Beat { Right = -1, Left = -1, Loud = loudest > 0f ? (float)Math.Sqrt(now.Loud / loudest) : 0f };
            bool louder = now.Loud > before * 1.15f;
            before = now.Loud;
            if (loudest <= 0f || now.Loud < loudest * Quiet) continue;

            Tone first = Closest(now.Shape, sounds, null);
            if (first == null) continue;
            float[] left = now.Notes.Zip(first.Notes, (song, sound) => Math.Max(0f, song - sound)).ToArray();
            Tone second = left.Max() < LeastLeft ? null : Closest(ShapeOf(left), sounds, first);
            beats[i].Right = Again(0, first);
            beats[i].Left = Again(1, second);

            int Again(int hand, Tone pick)
            {
                if (pick == null || pick.Id == last[hand] && !louder && i - at[hand] < RepeatEvery) return -1;
                last[hand] = pick.Id;
                at[hand] = i;
                return pick.Id;
            }
        }
        return beats;
    }

    private static int BestKey(Tone[] heard, List<Tone> sounds, float quiet)
    {
        int best = 0;
        float most = 0f;
        foreach (int key in Enumerable.Range(-PerOctave, PerOctave * 2 + 1).OrderBy(Math.Abs))
        {
            float fits = 0f;
            foreach (Tone tone in heard)
            {
                if (tone.Loud <= quiet) continue;
                float[] shape = Moved(tone, key).Shape;
                fits += tone.Loud * sounds.Select(sound => Same(shape, sound.Shape)).DefaultIfEmpty(0f).Max();
            }
            if (fits <= most * 1.02f) continue;
            most = fits;
            best = key;
        }
        return best;
    }

    private static Tone Moved(Tone tone, int key)
    {
        if (key == 0) return tone;
        var notes = new float[Bands];
        for (int i = 0; i < Bands; i++)
            if (i - key >= 0 && i - key < Bands) notes[i] = tone.Notes[i - key];
        return new Tone { Id = tone.Id, Notes = notes, Shape = ShapeOf(notes), Loud = tone.Loud };
    }

    private static float Same(float[] a, float[] b)
    {
        float same = 0f;
        for (int i = 0; i < Bands; i++) same += a[i] * b[i];
        return same;
    }

    private static Tone Closest(float[] shape, List<Tone> sounds, Tone not)
    {
        Tone best = null;
        float most = LeastMatch;
        foreach (Tone sound in sounds)
        {
            if (sound == not) continue;
            float same = Same(shape, sound.Shape);
            if (same <= most) continue;
            most = same;
            best = sound;
        }
        return best;
    }

    private static Tone Listen(int id, float[] sound, int rate, int start)
    {
        int size = 2;
        while (size * 1.5f < rate * Window) size *= 2;
        var real = new double[size];
        var imaginary = new double[size];
        double energy = 0;
        for (int i = 0; i < size && start + i < sound.Length; i++)
        {
            real[i] = sound[start + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / size));
            energy += real[i] * real[i];
        }

        Transform(real, imaginary);
        var notes = new float[Bands];
        for (int i = 0; i < Bands; i++)
        {
            double middle = Lowest * Math.Pow(2, (double)i / PerOctave) * size / rate, half = Math.Pow(2, 0.5 / PerOctave);
            int from = (int)Math.Ceiling(middle / half), to = (int)Math.Floor(middle * half);
            if (from > to) from = to = (int)Math.Round(middle);
            double power = 0;
            for (int bin = from; bin <= to && bin < size / 2; bin++) power += real[bin] * real[bin] + imaginary[bin] * imaginary[bin];
            notes[i] = (float)Math.Sqrt(power);
        }

        float most = notes.Max();
        if (most > 0f)
            for (int i = 0; i < Bands; i++) notes[i] /= most;
        return new Tone { Id = id, Notes = notes, Shape = ShapeOf(notes), Loud = (float)Math.Sqrt(energy / size) };
    }

    private static float[] ShapeOf(float[] notes)
    {
        float[] shape = notes.Select(note => (float)Math.Log(1 + 20 * note)).ToArray();
        float middle = shape.Average();
        for (int i = 0; i < Bands; i++) shape[i] -= middle;
        float length = (float)Math.Sqrt(shape.Sum(s => s * s));
        if (length > 0f)
            for (int i = 0; i < Bands; i++) shape[i] /= length;
        return shape;
    }

    private static void Transform(double[] real, double[] imaginary)
    {
        int size = real.Length;
        for (int i = 1, j = 0; i < size; i++)
        {
            int bit = size >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i >= j) continue;
            (real[i], real[j]) = (real[j], real[i]);
            (imaginary[i], imaginary[j]) = (imaginary[j], imaginary[i]);
        }

        for (int span = 2; span <= size; span *= 2)
        {
            int half = span / 2;
            for (int k = 0; k < half; k++)
            {
                double angle = -2 * Math.PI * k / span, cos = Math.Cos(angle), sin = Math.Sin(angle);
                for (int a = k; a < size; a += span)
                {
                    int b = a + half;
                    double r = real[b] * cos - imaginary[b] * sin, m = real[b] * sin + imaginary[b] * cos;
                    real[b] = real[a] - r;
                    imaginary[b] = imaginary[a] - m;
                    real[a] += r;
                    imaginary[a] += m;
                }
            }
        }
    }
}
