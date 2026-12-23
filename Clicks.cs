using UnityEngine;

namespace Chud.UI;

/// <summary>Button sounds: the recorded ones from the Chud-menu-files repository, then a few generated here.</summary>
internal static class Clicks
{
    public static readonly string[] Names = { "Default button click", "Clicker trainer", "DDLC", "Minecraft Lever", "Skype", "Wood", "Tick", "Bubble", "Off" };
    private static int Kind;
    public static float Volume = 0.5f;

    private const int Rate = 44100;
    private const string Folder = "https://raw.githubusercontent.com/Plmokni00/Chud-menu-files/main/";
    private static readonly string[] Files = { "button%20click.mp3", "button%20click%202.mp3", "button%20click%203.mp3", "Button%20click%204.mp3", "Button%20click%205.mp3" };
    private static readonly AudioClip[] Clips = new AudioClip[Files.Length + 3];
    private static AudioSource source;

    public static void Select(int kind)
    {
        Kind = kind;
        if (kind >= Clips.Length || Clips[kind] != null) return;
        if (kind >= Files.Length) Clips[kind] = Make(kind - Files.Length);
        else Mods.Soundboard.Load(Folder + Files[kind], clip => Clips[kind] = clip);
    }

    public static void Play()
    {
        if (Kind >= Clips.Length) return;
        if (source == null)
        {
            source = Core.Runner.Instance.gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
        }
        if (Clips[Kind] != null) source.PlayOneShot(Clips[Kind], Volume);
    }

    private static AudioClip Make(int kind)
    {
        // Start pitch, end pitch, how fast it dies away, length in seconds.
        (float from, float to, float decay, float length) = kind switch
        {
            0 => (520f, 380f, 70f, 0.08f),
            1 => (2600f, 2200f, 220f, 0.03f),
            _ => (420f, 980f, 32f, 0.11f)
        };

        var samples = new float[(int)(Rate * length)];
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.PI * 2f * Mathf.Lerp(from, to, t / length) / Rate;
            samples[i] = Mathf.Sin(phase) * Mathf.Exp(-decay * t) * Mathf.Min(1f, i / 40f);
        }

        AudioClip clip = AudioClip.Create("Chud click", samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
