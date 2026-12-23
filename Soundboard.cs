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

/// <summary>Plays the files in "Chud Menu/Sounds" through your microphone.</summary>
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
        yield return new Command { Name = "Stop sound", Tip = "Gives you your microphone back", Run = Stop };
        yield return new Command { Name = "Open sounds folder", Tip = "Drop mp3, wav or ogg files in there", Run = OpenFolder };

        foreach (string file in Files())
        {
            yield return new Command
            {
                Name = Path.GetFileName(file), Tip = "Plays through your microphone",
                Run = () => Load(new Uri(file).AbsoluteUri, clip => Play(clip))
            };
        }
    }

    private static IEnumerable<string> Files()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            return Directory.GetFiles(Folder).Where(f => Types.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).ToList();
        }
        catch (Exception ex)
        {
            Log.Error("Reading the sounds folder", ex);
            return Enumerable.Empty<string>();
        }
    }

    private static void OpenFolder()
    {
        Directory.CreateDirectory(Folder);
        Application.OpenURL(new Uri(Folder).AbsoluteUri);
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

        using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(url, type);
        yield return request.SendWebRequest();
        AudioClip clip = null;
        if (request.result == UnityWebRequest.Result.Success) Log.Try("Decoding " + url, () => clip = DownloadHandlerAudioClip.GetContent(request));
        if (clip != null) done(clip);
        else Toasts.Show("Couldn't load that sound", Uri.UnescapeDataString(Path.GetFileName(url)), Tone.Alert);
    }

    /// <summary>Hands over null when it could not be loaded.</summary>
    public static void LoadText(string url, Action<string> done) => Runner.Instance.StartCoroutine(FetchText(url, done));

    private static IEnumerator FetchText(string url, Action<string> done)
    {
        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();
        done(request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null);
    }

    public static void PlayLocal(AudioClip clip)
    {
        if (clip == null) return;
        if (speaker == null)
        {
            speaker = Runner.Instance.gameObject.AddComponent<AudioSource>();
            speaker.spatialBlend = 0f;
        }
        speaker.PlayOneShot(clip);
    }

    /// <summary>Plays for you and, through your microphone, for the room.</summary>
    /// <param name="keep">True when the caller plays this clip again later.</param>
    public static void Play(AudioClip clip, bool keep = false)
    {
        if (clip == null) return;
        Recorder mic = Game.Tagger.myRecorder;
        if (mic == null)
        {
            if (keep) { PlayLocal(clip); return; }
            Toasts.Show("No microphone yet", "Join a room first", Tone.Warn);
            UnityEngine.Object.Destroy(clip);
            return;
        }

        Stop();
        playing = clip;
        keepClip = keep;
        mic.SourceType = Recorder.InputSourceType.AudioClip;
        mic.AudioClip = clip;
        mic.LoopAudioClip = false;
        mic.RestartRecording(true);
        PlayLocal(clip);
        ending = Runner.Instance.StartCoroutine(StopAfter(clip.length + 0.3f));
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
        Recorder mic = Game.Tagger.myRecorder;
        if (mic != null)
        {
            mic.SourceType = Recorder.InputSourceType.Microphone;
            mic.AudioClip = null;
            mic.RestartRecording(true);
        }
        if (!keepClip) UnityEngine.Object.Destroy(playing);
        playing = null;
    }
}
