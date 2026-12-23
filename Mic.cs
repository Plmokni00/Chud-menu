using System;
using Chud.Core;
using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;

namespace Chud.Mods;

/// <summary>
/// Changes what your microphone sends while it keeps running. Restarting it or changing its quality is not an option:
/// other players' games drop a voice after 10 restarts in 10 minutes, and any voice that is not at the game's own quality.
/// </summary>
internal sealed class Mic : IProcessor<float>, IProcessor<short>
{
    private sealed class Sound
    {
        public float[] Data;
        public int Rate;
        public double At;
    }

    private const int CrunchRate = 5000;

    public static volatile bool Crunch;

    private static volatile Sound sound;
    private static LocalVoice tapped;

    private readonly int rate, channels;
    private float last;
    private int hold;

    private Mic(int rate, int channels)
    {
        this.rate = rate;
        this.channels = channels;
    }

    /// <summary>The game makes a new voice in every room, so call this before relying on it.</summary>
    /// <returns>False when nothing is being recorded.</returns>
    public static bool Attach()
    {
        Recorder recorder = Game.Tagger.myRecorder;
        if (recorder == null || recorder.Voice is not LocalVoiceFramedBase voice || voice.Info.FrameSize == 0) return false;
        if (voice == tapped) return true;

        // Sound arrives here at the microphone's own rate, not at the rate it is sent.
        var mic = new Mic((int)((long)voice.FrameSize * voice.Info.SamplingRate / voice.Info.FrameSize), voice.Info.Channels);
        if (voice is LocalVoiceFramed<float> floats) floats.AddPreProcessor(mic);
        else if (voice is LocalVoiceFramed<short> shorts) shorts.AddPreProcessor(mic);
        else return false;
        tapped = voice;
        return true;
    }

    /// <summary>Sends this instead of your voice until Stop.</summary>
    public static void Play(AudioClip clip) => sound = new Sound { Data = Mono(clip), Rate = clip.frequency };

    public static void Stop() => sound = null;

    private static float[] Mono(AudioClip clip)
    {
        const int block = 65536;
        var mono = new float[clip.samples];
        var part = new float[block * clip.channels];
        for (int at = 0; at < mono.Length; at += block)
        {
            clip.GetData(part, at);
            for (int i = 0; i < Math.Min(block, mono.Length - at); i++)
                for (int c = 0; c < clip.channels; c++) mono[at + i] += part[i * clip.channels + c] / clip.channels;
        }
        return mono;
    }

    // ---- on the voice thread ----

    public float[] Process(float[] buf)
    {
        for (int i = 0; i < buf.Length; i++) buf[i] = Next(buf[i], i % channels);
        return buf;
    }

    public short[] Process(short[] buf)
    {
        for (int i = 0; i < buf.Length; i++) buf[i] = (short)(Math.Clamp(Next(buf[i] / 32768f, i % channels), -1f, 1f) * short.MaxValue);
        return buf;
    }

    private float Next(float value, int channel)
    {
        if (channel > 0) return last;
        Sound playing = sound;
        if (playing != null)
        {
            value = playing.At < playing.Data.Length ? playing.Data[(int)playing.At] : 0f;
            playing.At += (double)playing.Rate / rate;
        }

        if (Crunch && --hold > 0) return last;
        hold = rate / CrunchRate;
        return last = value;
    }

    public void Dispose() { }
}
