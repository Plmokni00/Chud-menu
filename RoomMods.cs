using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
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
    private static bool tellMoves;

    public static IEnumerable<Item> Items()
    {
        yield return new Command { Name = "Players", Tip = "Everyone in the room. Teleport to them, mute them, copy their ID", Run = Players.Open };
        yield return new Command { Name = "Join Random Public", Tip = "A public room for the map you are on", Run = JoinRandom };
        yield return new Choice { Name = "Room Code", Tip = "Pick one, then press Join Code", Options = Codes, Changed = i => code = i };
        yield return new Command { Name = "Join Code", Tip = "Goes to the code picked above", Run = () => Join(Codes[code]) };
        yield return new Info { Name = "Room Status", Text = Status };
        yield return new Command { Name = "Join Copied Code", Tip = "Goes to the code on your clipboard", Run = () => Join(Clean(GUIUtility.systemCopyBuffer)) };
        yield return new Command { Name = "Join Last Room", Tip = "Back to the room you were in before", Run = () => Join(Game.InRoom ? lastRoom : current) };
        yield return new Command { Name = "Copy Room Code", Tip = "Puts this room's code on the clipboard", Run = () => Fun.Copy("Room code", PhotonNetwork.CurrentRoom?.Name) };
        yield return new Command { Name = "Mute Everyone", Tip = "Only for you", Run = () => MuteAll(true) };
        yield return new Command { Name = "Unmute Everyone", Tip = "Only for you", Run = () => MuteAll(false) };
        yield return Safety.Switch("Join and Leave Alerts", "Says who comes and goes", true, on => tellMoves = on);
    }

    private static string Status() => !Game.InRoom
        ? "Not in a room"
        : (PhotonNetwork.CurrentRoom.IsVisible ? "Public " : "Private ") + PhotonNetwork.CurrentRoom.Name + ", "
          + PhotonNetwork.CurrentRoom.PlayerCount + " of " + PhotonNetwork.CurrentRoom.MaxPlayers + " players";

    public static string MasterName() => PhotonNetwork.MasterClient?.NickName ?? "nobody";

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
        if (trigger == PhotonNetworkController.Instance.privateTrigger) trigger = null;
        if (trigger == null && ZoneManagement.instance != null)
            trigger = ZoneManagement.instance.activeZones.Select(zone => GorillaComputer.instance.GetJoinTriggerForZone(zone.GetName())).FirstOrDefault(t => t != null);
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

    public static void GroupKick()
    {
        if (!Game.InRoom || !NetworkSystem.Instance.SessionIsPrivate) { Toasts.Show("Only works in private rooms", null, Tone.Warn); return; }
        string room = PhotonNetwork.CurrentRoom.Name;
        GorillaComputer computer = GorillaComputer.instance;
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
        float limit = Time.unscaledTime + 30f;
        while (!Game.InRoom || PhotonNetwork.CurrentRoom.Name == room)
        {
            if (Time.unscaledTime > limit) yield break;
            yield return null;
        }
        yield return new WaitForSeconds(3f);
        Join(room);
    }

    private static string lastMove;
    private static int lastMoveFrame, lastJoinFrame;

    public static void Moved(Player player, string what)
    {
        if (player == null || player.IsLocal) return;
        ReportLog.Forget(player.UserId);
        string move = player.UserId + what;
        if (move == lastMove && Time.frameCount == lastMoveFrame) return;
        lastMove = move;
        lastMoveFrame = Time.frameCount;
        if (tellMoves) Toasts.Show(player.NickName + " " + what, PhotonNetwork.CurrentRoom?.PlayerCount + " players", what == "joined" ? Tone.Join : Tone.Leave);
    }

    public static void JoinedRoom()
    {
        if (Time.frameCount == lastJoinFrame || !Game.InRoom) return;
        ReportLog.Clear();
        lastJoinFrame = Time.frameCount;
        if (current != null && current != PhotonNetwork.CurrentRoom.Name) lastRoom = current;
        current = PhotonNetwork.CurrentRoom.Name;
        if (tellMoves) Toasts.Show("Joined " + current, PhotonNetwork.CurrentRoom.PlayerCount + " players", Tone.Join);
    }

    private static string current;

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
    public MuteGun() { Name = "Mute Gun"; Tip = "Shoot someone to mute or unmute them for you"; }

    protected override void Fire(VRRig rig)
    {
        if (rig != null) Toggle(rig);
    }

    public static void Toggle(VRRig rig)
    {
        bool? muted = Game.ToggleMute(rig);
        if (muted == null) Toasts.Show(rig.Creator.NickName, "Not on the scoreboard yet", Tone.Warn);
        else Toasts.Show(rig.Creator.NickName, muted.Value ? "Muted" : "Unmuted", muted.Value ? Tone.Off : Tone.Done);
    }
}
