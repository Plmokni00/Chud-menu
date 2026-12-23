using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.Patches;
using Chud.UI;
using GorillaGameModes;
using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace Chud.Mods;

internal static class RoomMods
{
    private static readonly string[] Codes = { "chud", "MODS", "MOD", "PIXEL", "MBEACHY", "CONTENT", "CREATOR", "FOGGY", "LUCIO", "PBBV", "ECHO", "RUN" };

    private static int code;
    private static string lastRoom;
    private static bool joining;
    private static bool tellMoves, tellRares;

    public static IEnumerable<Item> Items()
    {
        yield return new Info { Name = "Room status", Text = Status };
        yield return new Choice { Name = "Room code", Tip = "Pick one, then press Join code", Options = Codes, Changed = i => code = i };
        yield return new Command { Name = "Join code", Tip = "Goes to the code picked above", Run = () => Join(Codes[code]) };
        yield return new Command { Name = "Join copied code", Tip = "Goes to the code on your clipboard", Run = () => Join(Clean(GUIUtility.systemCopyBuffer)) };
        yield return new Command { Name = "Join last room", Tip = "Back to the room you were in before", Run = () => Join(Game.InRoom ? lastRoom : current) };
        yield return new Command { Name = "Join random public", Tip = "A public room for the map you are on", Run = JoinRandom };
        yield return new Command { Name = "Copy room code", Tip = "Puts this room's code on the clipboard", Run = () => Fun.Copy("Room code", PhotonNetwork.CurrentRoom?.Name) };
        yield return new Command { Name = "Group kick all (Stump)", Tip = "Private rooms only. Kicks everyone in stump, then you rejoin.", Run = GroupKick };
        yield return new MuteGun();
        yield return new Command { Name = "Mute everyone", Tip = "Only for you", Run = () => MuteAll(true) };
        yield return new Command { Name = "Unmute everyone", Tip = "Only for you", Run = () => MuteAll(false) };
        yield return Safety.Switch("Join and leave alerts", "Says who comes and goes", true, on => tellMoves = on);
        yield return Safety.Switch("Rare cosmetic alerts", "Says when someone has a rare cosmetic", false, on => tellRares = on);
        yield return Safety.Switch("Keep room between maps", "Walking to another map does not switch rooms", false, on => JoinTriggerHook.Off = on);
    }

    private static string Status() => !Game.InRoom
        ? "Not in a room"
        : (PhotonNetwork.CurrentRoom.IsVisible ? "Public " : "Private ") + PhotonNetwork.CurrentRoom.Name + ", "
          + PhotonNetwork.CurrentRoom.PlayerCount + " of " + PhotonNetwork.CurrentRoom.MaxPlayers + " players";

    public static string MasterName() => PhotonNetwork.MasterClient?.NickName ?? "nobody";

    // ---- moving between rooms ----

    public static string Clean(string text) =>
        new((text ?? "").Trim().Where(char.IsLetterOrDigit).Take(10).ToArray());

    public static void Leave()
    {
        if (Game.InRoom) NetworkSystem.Instance.ReturnToSinglePlayer();
    }

    private static void Join(string room)
    {
        if (string.IsNullOrEmpty(room)) { Toasts.Show("No code to join", null, Tone.Warn); return; }
        if (Game.InRoom && string.Equals(PhotonNetwork.CurrentRoom.Name, room, StringComparison.OrdinalIgnoreCase))
        {
            Toasts.Show("You are already in " + room);
            return;
        }
        Go("Joining " + room, () => PhotonNetworkController.Instance.AttemptToJoinSpecificRoom(room, JoinType.Solo));
    }

    private static void JoinRandom()
    {
        GorillaNetworkJoinTrigger trigger = PhotonNetworkController.Instance.currentJoinTrigger;
        if (trigger == null && ZoneManagement.instance != null && ZoneManagement.instance.activeZones.Count > 0)
            trigger = GorillaComputer.instance.GetJoinTriggerForZone(ZoneManagement.instance.activeZones[0].GetName());
        if (trigger == null) trigger = GorillaComputer.instance.primaryTriggersByZone.Values.FirstOrDefault(t => t != null);
        if (trigger == null) { Toasts.Show("No public rooms here", "Walk into a map first", Tone.Warn); return; }
        Go("Finding a public room", () => PhotonNetworkController.Instance.AttemptToJoinPublicRoom(trigger));
    }

    private static void Go(string message, Action join)
    {
        if (joining) return;
        Toasts.Show(message);
        Runner.Instance.StartCoroutine(LeaveThen(join));
    }

    private static IEnumerator LeaveThen(Action join)
    {
        joining = true;
        Leave();
        float limit = Time.unscaledTime + 8f;
        yield return null;
        while (Game.InRoom || (NetworkSystem.Instance.netState != NetSystemState.Idle && Time.unscaledTime < limit))
        {
            if (Time.unscaledTime > limit) break;
            yield return null;
        }
        joining = false;
        Log.Try("Joining", join);
    }

    private static void GroupKick()
    {
        if (!Game.InRoom || !NetworkSystem.Instance.SessionIsPrivate) { Toasts.Show("Only works in private rooms", null, Tone.Warn); return; }
        string room = PhotonNetwork.CurrentRoom.Name;
        GorillaComputer computer = GorillaComputer.instance;
        // Players' games report it as a kick unless you have both been in stump for over 4 seconds.
        var stump = computer.friendJoinCollider.playerIDsCurrentlyTouching;
        if (!stump.Any(p => p.UserID == PhotonNetwork.LocalPlayer.UserId) || stump.Any(p => Time.time - p.EnteredTime < 5f))
        {
            Toasts.Show("Not yet", "You and everyone in stump have to be there 5 seconds", Tone.Warn);
            return;
        }
        computer.OnGroupJoinButtonPress(computer.groupMapJoinIndex, computer.friendJoinCollider);
        Runner.Instance.StartCoroutine(ComeBack(room));
    }

    private static IEnumerator ComeBack(string room)
    {
        // Wait until the group really has moved; if it never does, there is nothing to come back from.
        float limit = Time.unscaledTime + 30f;
        while (!Game.InRoom || PhotonNetwork.CurrentRoom.Name == room)
        {
            if (Time.unscaledTime > limit) yield break;
            yield return null;
        }
        yield return new WaitForSeconds(3f);
        Join(room);
    }

    // ---- who is here ----

    private static string lastMove;
    private static int lastMoveFrame, lastJoinFrame;

    public static void Moved(Player player, string what)
    {
        if (player == null || player.IsLocal) return;
        string move = player.UserId + what;
        if (move == lastMove && Time.frameCount == lastMoveFrame) return;
        lastMove = move;
        lastMoveFrame = Time.frameCount;
        if (tellMoves) Toasts.Show(player.NickName + " " + what, PhotonNetwork.CurrentRoom?.PlayerCount + " players", what == "joined" ? Tone.Join : Tone.Leave);
        if (tellRares && what == "joined") Runner.Instance.StartCoroutine(TellRares(player.UserId));
    }

    public static void JoinedRoom()
    {
        if (Time.frameCount == lastJoinFrame || !Game.InRoom) return;
        lastJoinFrame = Time.frameCount;
        if (current != null && current != PhotonNetwork.CurrentRoom.Name) lastRoom = current;
        current = PhotonNetwork.CurrentRoom.Name;
        if (tellMoves) Toasts.Show("Joined " + current, PhotonNetwork.CurrentRoom.PlayerCount + " players", Tone.Join);
        if (tellRares) Runner.Instance.StartCoroutine(TellRares(null));
    }

    private static string current;

    private static IEnumerator TellRares(string userId)
    {
        // The game asks its server who owns what; give it time to answer.
        yield return new WaitForSeconds(6f);
        foreach (VRRig rig in Game.Others().Where(r => userId == null || r.Creator.UserId == userId))
        {
            string rares = string.Join(", ", RareCosmetics.Owned(rig));
            if (rares.Length > 0) Toasts.Show(rig.Creator.NickName, rares);
        }
    }

    private static void MuteAll(bool mute)
    {
        foreach (VRRig rig in Game.Others())
        {
            GorillaPlayerScoreboardLine line = Game.LinesFor(rig).FirstOrDefault();
            if (line != null && line.muteButton.isOn != mute) Game.ToggleMute(rig);
        }
        Toasts.Show(mute ? "Everyone is muted" : "Everyone is unmuted", null, mute ? Tone.Off : Tone.Done);
    }
}

internal sealed class MuteGun : Gun
{
    public MuteGun() { Name = "Mute gun"; Tip = "Shoot someone to mute or unmute them for you"; }

    protected override void Fire(VRRig rig)
    {
        if (rig == null) return;
        bool? muted = Game.ToggleMute(rig);
        if (muted == null) Toasts.Show(rig.Creator.NickName, "Not on the scoreboard yet", Tone.Warn);
        else Toasts.Show(rig.Creator.NickName, muted.Value ? "Muted" : "Unmuted", muted.Value ? Tone.Off : Tone.Done);
    }
}
