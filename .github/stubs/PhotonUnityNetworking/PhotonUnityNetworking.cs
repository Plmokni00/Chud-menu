// Declarations only: just what the menu uses, so it can be compiled without the game installed.
// The real code comes from the game when the menu runs.

namespace Photon.Pun
{
    public class MonoBehaviourPun : global::UnityEngine.MonoBehaviour
    {
    }
    public class MonoBehaviourPunCallbacks : global::Photon.Pun.MonoBehaviourPun
    {
    }
    public static class PhotonNetwork
    {
        public static global::Photon.Realtime.Room CurrentRoom { get => throw null; }
        public static bool InRoom { get => throw null; }
        public static bool IsMasterClient { get => throw null; }
        public static global::Photon.Realtime.Player LocalPlayer { get => throw null; }
        public static global::Photon.Realtime.Player MasterClient { get => throw null; }
    }
    public enum RpcTarget : int
    {
        Others = 1,
    }
}
