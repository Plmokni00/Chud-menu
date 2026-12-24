namespace Photon.Realtime
{
    public class Player
    {
        public int ActorNumber { get => throw null; }
        public global::ExitGames.Client.Photon.Hashtable CustomProperties { get => throw null; set { } }
        public readonly bool IsLocal;
        public string NickName { get => throw null; set { } }
        public string UserId { get => throw null; }
    }
    public class Room : global::Photon.Realtime.RoomInfo
    {
        public bool IsVisible { get => throw null; set { } }
        public byte MaxPlayers { get => throw null; set { } }
        public string Name { get => throw null; }
        public byte PlayerCount { get => throw null; }
    }
    public class RoomInfo
    {
    }
}
