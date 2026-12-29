using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chud.Core;
using Chud.Menu;
using Chud.Mods;
using Chud.UI;
using GorillaLocomotion;
using GorillaNetworking;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Patches;

[HarmonyPatch(typeof(VRRig), "PostTick")]
internal static class RigHook
{
    private static void Postfix(VRRig __instance)
    {
        if (__instance.isLocal && Game.Ready) Catalog.RigTick(__instance);
    }
}

[HarmonyPatch(typeof(VRRig), "SerializeWriteShared")]
internal static class SentHook
{
    private static void Postfix(VRRig __instance)
    {
        if (__instance.isLocal) RigPose.Count();
    }
}

[HarmonyPatch(typeof(GorillaIK), "SkeletonUpdate")]
internal static class BodyTrackingHook
{
    private static bool Prefix(GorillaIK __instance)
    {
        if (RigPose.Driven) __instance.usingUpdatedIK = false;
        return !RigPose.Driven;
    }
}

[HarmonyPatch(typeof(Slingshot), "GetLaunchVelocity")]
internal static class SlingshotHook
{
    private static void Postfix(Slingshot __instance, ref Vector3 __result)
    {
        if (SlingshotAim.Active && __instance.center != null) __result = SlingshotAim.Aim(__instance.center.position) ?? __result;
    }
}

[HarmonyPatch(typeof(GorillaQuitBox), "OnBoxTriggered")]
internal static class QuitBoxHook
{
    public static bool Off;

    private static bool Prefix() => !Off;
}

[HarmonyPatch(typeof(GorillaNetworkJoinTrigger), "OnBoxTriggered")]
internal static class JoinTriggerHook
{
    public static bool Off;

    private static bool Prefix() => !Off;
}

[HarmonyPatch(typeof(VRRig), "PlayHandTapLocal")]
internal static class HandTapHook
{
    public static bool Off;

    private static bool Prefix(VRRig __instance, int audioClipIndex) =>
        !Off || __instance.isLocal || audioClipIndex < 336 || audioClipIndex > 338;
}

internal static class Shove
{
    public static bool Off;

    [HarmonyPatch(typeof(GTPlayer), "ApplyClampedKnockback")]
    private static class Clamped { private static bool Prefix() => !Off; }

    [HarmonyPatch(typeof(GTPlayer), "ApplyKnockback")]
    private static class Knockback { private static bool Prefix() => !Off; }

    [HarmonyPatch(typeof(GTPlayer), "DoLaunch")]
    private static class Launch { private static bool Prefix() => !Off; }

    [HarmonyPatch(typeof(VRRig), "ApplyLocalTrajectoryOverride")]
    private static class Trajectory { private static bool Prefix() => !Off; }

    [HarmonyPatch(typeof(VRRig), "GrabbedByPlayer")]
    private static class Grabbed { private static bool Prefix() => !Off; }
}

internal static class RoomHooks
{
    [HarmonyPatch(typeof(MonoBehaviourPunCallbacks), "OnPlayerEnteredRoom")]
    private static class Entered { private static void Postfix(Player newPlayer) => RoomMods.Moved(newPlayer, "joined"); }

    [HarmonyPatch(typeof(MonoBehaviourPunCallbacks), "OnPlayerLeftRoom")]
    private static class Left { private static void Postfix(Player otherPlayer) => RoomMods.Moved(otherPlayer, "left"); }

    [HarmonyPatch(typeof(MonoBehaviourPunCallbacks), "OnJoinedRoom")]
    private static class Joined { private static void Postfix() => RoomMods.JoinedRoom(); }
}

[HarmonyPatch(typeof(VRRig), "SetNameTagText")]
internal static class NameHook
{
    private static void Postfix(VRRig __instance)
    {
        if (__instance.playerText1 == null || NetworkSystem.Instance == null) return;
        string name = __instance.Creator != null ? __instance.Creator.NickName : NetworkSystem.Instance.GetMyNickName();
        if (string.IsNullOrEmpty(name)) return;
        if (name.Length > 32) name = name.Substring(0, 32);
        __instance.playerText1.text = name.Replace("<size", "<SIZE").Replace("size=", "SIZE=");
        Paint(__instance);
    }

    public static void Paint(VRRig rig)
    {
        if (rig.playerText1 != null)
            rig.playerText1.color = rig.playerColor.maxColorComponent < 0.02f ? Color.white : rig.playerColor;
    }
}

[HarmonyPatch(typeof(VRRig), "OnSubscriptionData")]
internal static class OwnNameColorHook
{
    private static void Postfix(VRRig __instance) => NameHook.Paint(__instance);
}

[HarmonyPatch(typeof(VRRig), "SerializeReadShared")]
internal static class NameColorHook
{
    private static void Postfix(VRRig __instance) => NameHook.Paint(__instance);
}

[HarmonyPatch(typeof(GorillaGameManager), "OnPlayerPropertiesUpdate")]
internal static class RenameHook
{
    private static void Postfix(Player targetPlayer)
    {
        if (targetPlayer == null) return;
        foreach (VRRig rig in Game.Others())
            if (rig.Creator.ActorNumber == targetPlayer.ActorNumber) rig.UpdateName();
    }
}

[HarmonyPatch(typeof(GorillaPlayerScoreboardLine), "UpdatePlayerText")]
internal static class ScoreboardHook
{
    private static bool Prefix(GorillaPlayerScoreboardLine __instance, Object ___playerName) => __instance.linePlayer != null && ___playerName != null;
}

[HarmonyPatch(typeof(GorillaPlayerScoreboardLine), "UpdateLine")]
internal static class LostLineHook
{
    private static bool Prefix(GorillaPlayerScoreboardLine __instance, ref RigContainer ___rigContainer)
    {
        VRRig rig = __instance.playerVRRig;
        NetPlayer player = __instance.linePlayer;
        if (player == null || rig == null || (rig.Creator != null && rig.Creator.UserId == player.UserId)) return true;
        RigContainer right = VRRigCache.ActiveRigContainers.FirstOrDefault(r => r != null && r.Creator != null && r.Creator.UserId == player.UserId);
        if (right == null) return rig.Creator != null;
        ___rigContainer = right;
        __instance.playerVRRig = right.Rig;
        __instance.playerActorNumber = player.ActorNumber;
        __instance.InitializeLine();
        return true;
    }
}

[HarmonyPatch]
internal static class VoicePacketHook
{
    private static IEnumerable<MethodBase> TargetMethods() => new[]
    {
        "Photon.Voice.PhotonTransportProtocol:onVoiceEvent",
        "Photon.Voice.LoadBalancingTransport:onEventActionVoiceClient",
        "Photon.Voice.Unity.VoiceConnection:Dispatch"
    }.Select(name => (MethodBase)AccessTools.Method(name)).Where(method => method != null);

    private static Exception Finalizer(Exception __exception) =>
        __exception is InvalidCastException or NullReferenceException or KeyNotFoundException or IndexOutOfRangeException ? null : __exception;
}
