namespace Photon.Voice
{
    public interface IProcessor<T> : global::System.IDisposable
    {
        T[] Process(T[] buf);
    }
    public class LocalVoice
    {
        public global::Photon.Voice.VoiceInfo Info { get => throw null; }
    }
    public class LocalVoiceFramedBase : global::Photon.Voice.LocalVoice
    {
        public int FrameSize { get => throw null; }
    }
    public class LocalVoiceFramed<T> : global::Photon.Voice.LocalVoiceFramedBase
    {
        public void AddPreProcessor(params global::Photon.Voice.IProcessor<T>[] processors) => throw null;
    }
    public struct VoiceInfo
    {
        public int Channels { get => throw null; }
        public int FrameSize { get => throw null; }
        public int SamplingRate { get => throw null; }
    }
}
