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

    public static float[] Land() => Make(0.36f, (t, noise) =>
    {
        float smack = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-55f * t);
        float after = Mathf.Max(0f, t - 0.018f);
        float bubbling = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * 2f * (30f * after + 70f * after * after));
        float squelch = bubbling * Mathf.Min(1f, after / 0.01f) * Mathf.Exp(-10f * after);
        float thump = Mathf.Sin(Mathf.PI * 2f * (70f * t + 1.8f * (1f - Mathf.Exp(-35f * t)))) * Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-28f * t);
        return noise * (0.6f * smack + 1.9f * squelch) + 0.6f * thump + 0.3f * (Drip(t - 0.09f, 420f) + Drip(t - 0.15f, 560f) + Drip(t - 0.23f, 480f));
    }, t => t < 0.05f ? Mathf.Lerp(1900f, 420f, t / 0.05f) : Mathf.Lerp(420f, 1050f, (t - 0.05f) / 0.25f), 0.3f);

    private static float Drip(float t, float pitch) =>
        t < 0f ? 0f : Mathf.Sin(Mathf.PI * 2f * (pitch * t + 9000f * t * t)) * Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-75f * t);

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
