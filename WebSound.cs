using UnityEngine;

namespace Chud.UI;

internal static class WebSound
{
    public const int Rate = 44100;

    public static float[] Shoot() => Make(0.24f, (t, noise) =>
    {
        float thread = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-60f * t);
        float whip = Mathf.Min(1f, Mathf.Max(0f, t - 0.035f) / 0.02f) * Mathf.Exp(-22f * Mathf.Max(0f, t - 0.055f));
        return noise * (0.5f * thread + whip);
    }, t => Mathf.Lerp(900f, 4200f, Mathf.Min(1f, t / 0.13f)), 0.45f);

    public static float[] Land() => Make(0.16f, (t, noise) =>
        noise * Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-48f * t) + 0.7f * Mathf.Sin(Mathf.PI * 2f * (95f * t + 1.6f * (1f - Mathf.Exp(-40f * t)))) * Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-32f * t),
        t => Mathf.Lerp(1500f, 500f, Mathf.Min(1f, t / 0.06f)), 0.8f);

    private static float[] Make(float length, System.Func<float, float, float> shape, System.Func<float, float> pitch, float width)
    {
        var random = new System.Random(7);
        var samples = new float[(int)(Rate * length)];
        float low = 0f, band = 0f, loudest = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate;
            float step = 2f * Mathf.Sin(Mathf.PI * pitch(t) / Rate);
            low += step * band;
            band += step * ((float)random.NextDouble() * 2f - 1f - low - width * band);
            samples[i] = shape(t, band) * Mathf.Min(1f, (samples.Length - i) / 400f);
            loudest = Mathf.Max(loudest, Mathf.Abs(samples[i]));
        }

        for (int i = 0; i < samples.Length; i++) samples[i] *= 0.85f / loudest;
        return samples;
    }
}
