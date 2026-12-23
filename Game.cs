using System;
using System.Collections.Generic;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;

namespace Chud.Core;

/// <summary>The parts of the game the mods touch, in one place.</summary>
internal static class Game
{
    public static GTPlayer Player => GTPlayer.Instance;
    public static GorillaTagger Tagger => GorillaTagger.Instance;
    public static VRRig Me => VRRig.LocalRig;
    public static Rigidbody Body => Player.playerRigidBody;
    public static Transform Head => Player.headCollider.transform;
    public static bool InRoom => PhotonNetwork.InRoom;

    /// <summary>A room strangers can walk into. Lobbies made for mods do not count.</summary>
    public static bool InPublicRoom => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.IsVisible
        && NetworkSystem.Instance.GameModeString.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) < 0;

    public static bool IsMaster => PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient;
    public static float Scale => Player.scale > 0f ? Player.scale : 1f;

    public static bool Ready =>
        Player != null && Player.playerRigidBody != null && Tagger != null && Me != null && ControllerInputPoller.instance != null;

    public static GorillaTagManager Infection => GorillaGameManager.instance as GorillaTagManager;
    public static GorillaPaintbrawlManager Paintbrawl => GorillaGameManager.instance as GorillaPaintbrawlManager;

    /// <summary>Everyone else in the room. A copy, because the game edits its list mid-frame.</summary>
    public static List<VRRig> Others()
    {
        var rigs = new List<VRRig>();
        for (int i = 0; i < VRRigCache.ActiveRigs.Count; i++)
        {
            VRRig rig = VRRigCache.ActiveRigs[i];
            if (rig != null && !rig.isLocal && rig.Creator != null) rigs.Add(rig);
        }
        return rigs;
    }

    public static bool IsTagged(VRRig rig)
    {
        GorillaTagManager tag = Infection;
        return tag != null && rig != null && rig.Creator != null && tag.IsInfected(rig.Creator);
    }

    public static Color ColorOf(VRRig rig)
    {
        if (IsTagged(rig)) return new Color(1f, 0.45f, 0.1f);
        Color c = rig.playerColor;
        // Black players would vanish against dark maps.
        return c.maxColorComponent < 0.15f ? Color.white : new Color(c.r, c.g, c.b, 1f);
    }

    public static Vector3 HeadOf(VRRig rig) =>
        rig.headMesh != null ? rig.headMesh.transform.position : rig.transform.position + Vector3.up * 0.3f;

    public static void MoveBy(Vector3 delta)
    {
        Player.transform.position += delta;
        Body.linearVelocity = Vector3.zero;
    }

    public static void TeleportTo(Vector3 destination)
    {
        Vector3 offset = Player.transform.position - Player.bodyCollider.transform.position;
        Player.TeleportTo(destination + offset, Player.transform.rotation, true, false);
    }

    public static IEnumerable<GorillaPlayerScoreboardLine> LinesFor(VRRig rig)
    {
        foreach (GorillaPlayerScoreboardLine line in GorillaScoreboardTotalUpdater.allScoreboardLines.ToArray())
        {
            if (line != null && line.linePlayer != null && line.linePlayer.UserId == rig.Creator.UserId) yield return line;
        }
    }

    public static bool? ToggleMute(VRRig rig)
    {
        bool? muted = null;
        foreach (GorillaPlayerScoreboardLine line in LinesFor(rig))
        {
            muted ??= !line.muteButton.isOn;
            line.muteButton.isOn = muted.Value;
            line.PressButton(muted.Value, GorillaPlayerLineButton.ButtonType.Mute);
        }
        return muted;
    }
}

/// <summary>Replaces gravity while any mod asks for it. The most recent request wins.</summary>
internal static class Gravity
{
    private static readonly List<(object Owner, Func<Vector3> Pull)> Requests = new();

    public static void Set(object owner, Func<Vector3> pull)
    {
        Requests.RemoveAll(r => r.Owner == owner);
        Requests.Add((owner, pull));
        Game.Player.SetGravityOverride(Runner.Instance,
            player => player.AddForce(Requests[Requests.Count - 1].Pull() * Game.Scale, ForceMode.Acceleration));
    }

    public static void Clear(object owner)
    {
        Requests.RemoveAll(r => r.Owner == owner);
        if (Requests.Count == 0 && Game.Player != null) Game.Player.UnsetGravityOverride(Runner.Instance);
    }
}
