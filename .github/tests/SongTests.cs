using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Mods;

internal static class SongTests
{
    private const int Rate = 44100;

    private static float[] Note(float pitch, float seconds, float fade, float noise = 0f)
    {
        var random = new Random(1);
        return Enumerable.Range(0, (int)(Rate * seconds)).Select(i => (float)i / Rate).Select(t =>
            MathF.Exp(-fade * t) * (0.6f * MathF.Sin(2 * MathF.PI * pitch * t) + 0.2f * MathF.Sin(4 * MathF.PI * pitch * t) + noise * (float)(random.NextDouble() - 0.5))).ToArray();
    }

    public static void Run(Action<bool, string> check)
    {
        float[] pitches = { 220f, 262f, 330f, 440f, 523f, 880f };
        List<SongMatcher.Tone> sounds = pitches.Select((pitch, i) => SongMatcher.Hear(i, new float[500].Concat(Note(pitch, 0.3f, 12f, 0.2f)).ToArray(), Rate)).ToList();
        check(SongMatcher.Hear(0, new float[100], Rate) == null, "Songs: a silent game sound is skipped");

        int[] tune = { 0, 3, 1, 5, 2, 4 };
        float[] song = tune.SelectMany(i => Note(pitches[i] * 1.01f, 0.4f, 1f)).Concat(new float[Rate / 2]).ToArray();
        SongMatcher.Beat[] beats = SongMatcher.Match(song, Rate, sounds);
        for (int i = 0; i < tune.Length; i++) check(beats[i * 4 + 1].Right == tune[i] || beats[i * 4].Right == tune[i], "Songs: note " + i + " picks the closest sound");
        check(beats.Skip(tune.Length * 4 + 1).All(beat => beat.Right < 0 && beat.Left < 0), "Songs: silence plays nothing");
        check(beats.Count(beat => beat.Right >= 0) < tune.Length * 4, "Songs: a held note is not hit on every step");

        int[] white = { 0, 2, 4, 5, 7, 9, 11 };
        List<SongMatcher.Tone> crystals = Enumerable.Range(0, 21).Select(i => SongMatcher.Hear(i, Note(261.63f * MathF.Pow(2f, i / 7 + white[i % 7] / 12f), 0.5f, 6f), Rate)).ToList();
        int[] steps = { 7, 7, 11, 11, 12, 12, 11, 10, 10, 9, 9, 8, 8, 7 };
        float[] twinkle = steps.SelectMany(i => Note(261.63f * MathF.Pow(2f, i / 7 + (white[i % 7] + 1) / 12f), 0.4f, 2f)).ToArray();
        SongMatcher.Beat[] played = SongMatcher.Match(twinkle, Rate, crystals);
        int[] got = Enumerable.Range(0, steps.Length).Select(i => Math.Max(played[i * 4].Right, played[i * 4 + 1].Right)).ToArray();
        check(got.Zip(steps, (a, b) => a - b).Distinct().Count() == 1, "Songs: a tune in another key keeps its melody, not " + string.Join(",", got));

        float[] both = Note(262f, 0.5f, 1f).Zip(Note(880f, 0.5f, 1f), (a, b) => (a + b) / 2f).ToArray();
        SongMatcher.Beat chord = SongMatcher.Match(both, Rate, sounds)[0];
        check(new[] { chord.Right, chord.Left }.OrderBy(i => i).SequenceEqual(new[] { 1, 5 }), "Songs: two notes at once use both hands, not " + chord.Right + " and " + chord.Left);
        check(SongMatcher.Match(new float[10], Rate, sounds).Length == 0 && SongMatcher.Match(song, Rate, new List<SongMatcher.Tone>()).All(beat => beat.Right < 0), "Songs: nothing to play is fine");
    }
}
