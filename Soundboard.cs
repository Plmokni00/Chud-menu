using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.Networking;

namespace Chud.Mods;

internal static class Soundboard
{
    private static string Folder => Path.Combine(Config.Folder, "Sounds");

    private static readonly string[] Types = { ".mp3", ".wav", ".ogg" };

    private static AudioSource speaker;
    private static AudioClip playing;
    private static bool keepClip;
    private static Coroutine ending;

    public static IEnumerable<Item> Items()
    {
        yield return new Command { Name = "Stop Sound", Tip = "Stops the sound", Run = Stop };
        yield return new Command { Name = "Open Sounds Folder", Tip = "Opens your sounds folder", Run = () => OpenFolder(Folder) };
        yield return new Command { Name = "Hand Songs", Tip = "Plays songs with the game's sounds", Run = HandSongs.Open };

        List<string> files = Files(Folder).ToList();
        foreach (string file in files)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            yield return new Command
            {
                Name = files.Count(f => string.Equals(Path.GetFileNameWithoutExtension(f), name, StringComparison.OrdinalIgnoreCase)) > 1 ? Path.GetFileName(file) : name, File = Path.GetFileName(file), Tip = "Plays this sound through your mic",
                Run = () => Load(new Uri(file).AbsoluteUri, clip => Play(clip))
            };
        }
    }

    public static IEnumerable<string> Files(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            return Directory.GetFiles(folder).Where(f => Types.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).ToList();
        }
        catch (Exception ex)
        {
            Log.Error("Reading the sounds folder", ex);
            return Enumerable.Empty<string>();
        }
    }

    public static void OpenFolder(string folder)
    {
        Directory.CreateDirectory(folder);
        Application.OpenURL(new Uri(folder).AbsoluteUri);
    }

    public static void Load(string url, Action<AudioClip> done) => Runner.Instance.StartCoroutine(Fetch(url, done));

    private static IEnumerator Fetch(string url, Action<AudioClip> done)
    {
        AudioType type = Path.GetExtension(url).ToLowerInvariant() switch
        {
            ".wav" => AudioType.WAV,
            ".ogg" => AudioType.OGGVORBIS,
            _ => AudioType.MPEG
        };

        string kept = url.StartsWith("http") ? Path.Combine(Config.Folder, "Cache", Uri.UnescapeDataString(Path.GetFileName(url))) : null;
        bool cached = kept != null && File.Exists(kept);
        using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(cached ? new Uri(kept).AbsoluteUri : url, type);
        yield return request.SendWebRequest();
        AudioClip clip = null;
        if (request.result == UnityWebRequest.Result.Success) Log.Try("Decoding " + url, () => clip = DownloadHandlerAudioClip.GetContent(request));
        if (clip == null && cached)
        {
            File.Delete(kept);
            yield return Fetch(url, done);
            yield break;
        }
        if (clip != null && kept != null && !cached) Log.Try("Keeping " + url, () =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(kept));
            File.WriteAllBytes(kept, request.downloadHandler.data);
        });
        if (clip != null) done(clip);
        else Toasts.Show("Couldn't load that sound", Uri.UnescapeDataString(Path.GetFileName(url)), Tone.Alert);
    }

    public static void LoadText(string url, Action<string> done) => Runner.Instance.StartCoroutine(FetchText(url, done));

    private static IEnumerator FetchText(string url, Action<string> done)
    {
        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();
        done(request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null);
    }

    private static void PlayLocal(AudioClip clip, bool loud)
    {
        if (clip == null) return;
        if (speaker == null)
        {
            speaker = Runner.Instance.gameObject.AddComponent<AudioSource>();
            speaker.spatialBlend = 0f;
        }
        speaker.PlayOneShot(clip, loud ? 2f : 1f);
    }

    public static void Play(AudioClip clip, bool keep = false)
    {
        if (clip == null) return;
        SendSilenceWithoutMic();
        if (!Mic.Attach())
        {
            if (keep) { PlayLocal(clip, true); return; }
            Toasts.Show("No microphone yet", "Join a room first", Tone.Warn);
            UnityEngine.Object.Destroy(clip);
            return;
        }

        Stop();
        playing = clip;
        keepClip = keep;
        Mic.Play(clip);
        PlayLocal(clip, keep);
        ending = Runner.Instance.StartCoroutine(StopAfter(clip.length + 0.3f));
    }

    private static void SendSilenceWithoutMic()
    {
        Recorder recorder = Game.Tagger.myRecorder;
        if (recorder == null || recorder.SourceType != Recorder.InputSourceType.Microphone || Microphone.devices.Length > 0) return;
        recorder.SourceType = Recorder.InputSourceType.AudioClip;
        recorder.AudioClip = AudioClip.Create("Silence", 24000, 1, 24000, false);
        recorder.LoopAudioClip = true;
        recorder.RestartRecording(true);
        Runner.Instance.StartCoroutine(UseMicOnceThere(recorder));
    }

    private static IEnumerator UseMicOnceThere(Recorder recorder)
    {
        while (recorder != null && (playing != null || Microphone.devices.Length == 0)) yield return new WaitForSecondsRealtime(2f);
        if (recorder == null) yield break;
        recorder.SourceType = Recorder.InputSourceType.Microphone;
        recorder.RestartRecording(true);
    }

    private static IEnumerator StopAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        ending = null;
        Stop();
    }

    public static void Stop()
    {
        if (ending != null) Runner.Instance.StopCoroutine(ending);
        ending = null;
        if (playing == null) return;

        if (speaker != null) speaker.Stop();
        Mic.Stop();
        if (!keepClip) UnityEngine.Object.Destroy(playing);
        playing = null;
    }
}
