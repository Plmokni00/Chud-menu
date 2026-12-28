using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Mods;

internal static class HandSongs
{
    private const float Longest = 1.5f, Volume = 0.1f, OwnVolume = 0.5f;
    private const int Ears = 8;

    private static List<SongMatcher.Tone> sounds;
    private static Coroutine playing;

    private static string Folder => Path.Combine(Config.Folder, "Songs");

    public static void Open() => Catalog.Open("Hand Songs", Page);

    private static List<Item> Page()
    {
        var items = new List<Item>
        {
            new Command { Name = "Stop Song", Tip = "Stops the song", Run = Stop },
            new Command { Name = "Open Songs Folder", Tip = "Opens your songs folder", Run = () => Soundboard.OpenFolder(Folder) }
        };
        items.AddRange(Soundboard.Files(Folder).Select(file => new Command
        {
            Name = Path.GetFileNameWithoutExtension(file), File = Path.GetFileName(file), Tip = "Plays this song with game sounds",
            Run = () => Soundboard.Load(new Uri(file).AbsoluteUri, clip => Begin(Path.GetFileNameWithoutExtension(file), clip))
        }));
        if (items.Count == 2) items.Add(new Info { Name = "Empty", Text = () => "Put mp3 files in your songs folder" });
        return items;
    }

    private static void Begin(string name, AudioClip clip)
    {
        Stop();
        playing = Runner.Instance.StartCoroutine(Play(name, clip));
    }

    private static void Stop()
    {
        if (playing != null) Runner.Instance.StopCoroutine(playing);
        playing = null;
        foreach (Ear ear in Runner.Instance.GetComponentsInChildren<Ear>()) Object.Destroy(ear.gameObject);
    }

    private static IEnumerator Play(string name, AudioClip clip)
    {
        float[] song = Mic.Mono(clip);
        int rate = clip.frequency;
        Object.Destroy(clip);
        if (sounds == null)
        {
            Toasts.Show("Learning the game's sounds", "Only the first time");
            yield return Learn();
        }

        Task<SongMatcher.Beat[]> work = Task.Run(() => SongMatcher.Match(song, rate, sounds));
        while (!work.IsCompleted) yield return null;
        if (work.IsFaulted || sounds.Count == 0)
        {
            Log.Error("Working out " + name, work.Exception);
            Toasts.Show("Couldn't play that song", name, Tone.Alert);
            sounds = null;
            yield break;
        }

        Toasts.Show("Playing " + name, sounds.Count + " game sounds", Tone.Done);
        float start = Time.unscaledTime;
        for (int last = -1, now = 0; now < work.Result.Length; now = (int)((Time.unscaledTime - start) / SongMatcher.Step))
        {
            if (now != last && Game.Ready)
            {
                last = now;
                SongMatcher.Beat beat = work.Result[now];
                Tap(beat.Right, false, beat.Loud);
                Tap(beat.Left, true, beat.Loud);
            }
            yield return null;
        }
        playing = null;
    }

    private static void Tap(int sound, bool left, float loud)
    {
        if (sound < 0) return;
        Game.Me.PlayHandTapLocal(sound, left, OwnVolume * loud);
        if (Game.InRoom && Game.Tagger.myVRRig != null)
            Game.Tagger.myVRRig.SendRPC("RPC_PlayHandTap", RpcTarget.Others, sound, left, Volume * loud);
    }

    private static IEnumerator Learn()
    {
        var found = new List<SongMatcher.Tone>();
        var hard = new Queue<(int Id, AudioClip Clip)>();
        var seen = new HashSet<AudioClip>();
        List<GTPlayer.MaterialData> all = Game.Player.materialData;
        for (int i = 0; i < all.Count; i++)
        {
            AudioClip clip = all[i].audio;
            if (clip == null || i > 0 && !all[i].overrideAudio || clip.length > Longest || !seen.Add(clip)) continue;
            if (clip.loadType == AudioClipLoadType.DecompressOnLoad && clip.loadState == AudioDataLoadState.Loaded) Add(SongMatcher.Hear(i, Mic.Mono(clip), clip.frequency));
            else hard.Enqueue((i, clip));
            if (i % 20 == 19) yield return null;
        }

        while (hard.Count > 0)
        {
            var ears = new List<Ear>();
            while (hard.Count > 0 && ears.Count < Ears)
            {
                (int id, AudioClip clip) = hard.Dequeue();
                clip.LoadAudioData();
                var ear = new GameObject("Chud ear", typeof(AudioSource)).AddComponent<Ear>();
                ear.transform.SetParent(Runner.Instance.transform);
                ear.Listen(id, clip);
                ears.Add(ear);
            }

            yield return new WaitForSecondsRealtime(Ear.Length + 0.1f);
            foreach (Ear ear in ears)
            {
                Add(SongMatcher.Hear(ear.Id, ear.Heard, AudioSettings.outputSampleRate));
                Object.Destroy(ear.gameObject);
            }
        }

        sounds = found;
        Log.Info("Hand Songs: learned " + found.Count + " of " + seen.Count + " game sounds");

        void Add(SongMatcher.Tone tone)
        {
            if (tone != null) found.Add(tone);
        }
    }
}

internal sealed class Ear : MonoBehaviour
{
    public const float Length = 0.35f;

    public int Id;
    public float[] Heard;
    private int at;

    public void Listen(int id, AudioClip clip)
    {
        Id = id;
        Heard = new float[(int)(AudioSettings.outputSampleRate * Length)];
        var source = GetComponent<AudioSource>();
        source.spatialBlend = 0f;
        source.priority = 0;
        source.clip = clip;
        source.Play();
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; Heard != null && i + channels <= data.Length && at < Heard.Length; i += channels, at++)
            for (int c = 0; c < channels; c++) Heard[at] += data[i + c] / channels;
        Array.Clear(data, 0, data.Length);
    }
}
