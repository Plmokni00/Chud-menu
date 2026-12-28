using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal static class QuietProjectiles
{
    private static readonly HashSet<GameObject> Quiet = new();
    private static bool on, making;

    public static void Set(bool mute)
    {
        on = mute;
        if (mute) return;
        foreach (GameObject thing in Quiet)
            if (thing != null) SetMute(thing, false);
        Quiet.Clear();
    }

    private static void SetMute(GameObject thing, bool mute)
    {
        foreach (AudioSource sound in thing.GetComponentsInChildren<AudioSource>(true)) sound.mute = mute;
    }

    private static void Mute(GameObject thing)
    {
        if (thing != null && Quiet.Add(thing)) SetMute(thing, true);
    }

    private static bool IsMine(Component source) => source switch
    {
        null => true,
        SlingshotProjectile projectile => projectile.projectileOwner != null && projectile.projectileOwner.IsLocal,
        TransferrableObject item => item.IsMyItem(),
        _ => Quiet.Contains(source.gameObject)
    };

    [HarmonyPatch(typeof(SlingshotProjectile), "Launch")]
    private static class Launched
    {
        private static void Postfix(SlingshotProjectile __instance)
        {
            if (on && IsMine(__instance)) Mute(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(SnowballThrowable), "SetSnowballActiveLocal")]
    private static class InHand
    {
        private static void Postfix(SnowballThrowable __instance)
        {
            if (!on || !__instance.IsMine()) return;
            Mute(__instance.gameObject);
            if (__instance.pickupSoundBankPlayer != null) Mute(__instance.pickupSoundBankPlayer.gameObject);
        }
    }

    [HarmonyPatch(typeof(ProjectileWeapon), "PlayLaunchSfx")]
    private static class Shot { private static bool Prefix(ProjectileWeapon __instance) => !on || !__instance.IsMyItem(); }

    [HarmonyPatch]
    private static class Making
    {
        private static IEnumerable<MethodBase> TargetMethods() => new[]
        {
            Find("SlingshotProjectile:SpawnImpactEffect"),
            Find("RoomSystem:SendImpactEffect"),
            Find("PaperPlaneThrowable:LaunchProjectileLocal"),
            Find("GorillaTag.Cosmetics.ThrowableHoldableCosmetic:OnThrowLocal"),
            Find("GorillaTag.Cosmetics.FartBagThrowable:DeflateLocal"),
            Find("GorillaTag.Shared.Scripts.FirecrackerProjectile:Detonate", typeof(Vector3), typeof(Vector3))
        }.Where(method => method != null);

        private static MethodBase Find(string name, params Type[] takes) => AccessTools.Method(name, takes.Length == 0 ? null : takes);

        private static void Prefix(object __instance, out bool __state)
        {
            __state = making;
            making = on && IsMine(__instance as Component);
        }

        private static void Finalizer(bool __state) => making = __state;
    }

    [HarmonyPatch(typeof(SinglePool), "Instantiate")]
    private static class Pooled
    {
        private static void Postfix(GameObject __result)
        {
            if (making) Mute(__result);
            else if (Quiet.Count > 0 && Quiet.Remove(__result)) SetMute(__result, false);
        }
    }
}
