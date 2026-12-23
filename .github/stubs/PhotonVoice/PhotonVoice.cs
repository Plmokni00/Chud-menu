// Declarations only: just what the menu uses, so it can be compiled without the game installed.
// The real code comes from the game when the menu runs.

namespace Photon.Voice.Unity
{
    public class Recorder : global::Photon.Voice.Unity.VoiceComponent
    {
        public global::UnityEngine.AudioClip AudioClip { get => throw null; set { } }
        public int Bitrate { get => throw null; set { } }
        public bool LoopAudioClip { get => throw null; set { } }
        public void RestartRecording(bool force = false) => throw null;
        public global::POpusCodec.Enums.SamplingRate SamplingRate { get => throw null; set { } }
        public global::Photon.Voice.Unity.Recorder.InputSourceType SourceType { get => throw null; set { } }
        public enum InputSourceType : int
        {
            Microphone = 0,
            AudioClip = 1,
        }
    }
    public class VoiceComponent : global::UnityEngine.MonoBehaviour
    {
    }
}
