using System;
using System.Linq;
using UnityEngine;

namespace Chud.UI;

internal static class Clicks
{
    public static readonly string[] Names = { "Default button click", "Clicker trainer", "DDLC", "Minecraft Lever", "Skype", "Off" };
    private static int Kind;
    public static float Volume = 0.5f;

    private const string Folder = "https://raw.githubusercontent.com/Plmokni00/Chud-menu-files/main/";
    private static readonly string[] Files = { "button%20click.mp3", "button%20click%202.mp3", "button%20click%203.mp3", "Button%20click%204.mp3", "Button%20click%205.mp3" };
    private static readonly AudioClip[] Clips = new AudioClip[Files.Length];
    private static AudioSource source;
    private static bool waiting;

    public static void Select(int kind)
    {
        Kind = kind;
        waiting = false;
        if (kind >= Clips.Length || Clips[kind] != null) return;
        Mods.Soundboard.Load(Folder + Files[kind], clip =>
        {
            Clips[kind] = WithoutSilence(clip);
            if (waiting && Kind == kind) Play();
        });
    }

    public static void Play()
    {
        if (Kind >= Clips.Length) return;
        if (source == null)
        {
            source = Core.Runner.Instance.gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
        }
        waiting = Clips[Kind] == null;
        if (!waiting) source.PlayOneShot(Clips[Kind], Volume);
    }

    private static AudioClip WithoutSilence(AudioClip clip)
    {
        var samples = new float[clip.samples * clip.channels];
        if (!clip.GetData(samples, 0)) return clip;
        float loudest = samples.Max(sample => Mathf.Abs(sample));
        int start = Array.FindIndex(samples, sample => Mathf.Abs(sample) > loudest * 0.05f) / clip.channels - clip.frequency / 1000;
        if (start <= 0) return clip;
        AudioClip trimmed = AudioClip.Create("Chud click", clip.samples - start, clip.channels, clip.frequency, false);
        trimmed.SetData(samples.Skip(start * clip.channels).ToArray(), 0);
        UnityEngine.Object.Destroy(clip);
        return trimmed;
    }
}
