using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal static class HiddenProjectiles
{
    private static readonly HashSet<GameObject> Hidden = new();
    private static bool on, making;

    public static void Set(bool hide)
    {
        on = hide;
        if (hide) return;
        foreach (GameObject thing in Hidden)
            if (thing != null) Show(thing, true);
        Hidden.Clear();
    }

    private static void Show(GameObject thing, bool visible)
    {
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !visible;
    }

    private static void Hide(GameObject thing)
    {
        if (thing != null && Hidden.Add(thing)) Show(thing, false);
    }

    private static bool IsMine(Component source) => source switch
    {
        null => true,
        SlingshotProjectile projectile => projectile.projectileOwner != null && projectile.projectileOwner.IsLocal,
        TransferrableObject item => item.IsMyItem(),
        _ => Hidden.Contains(source.gameObject)
    };

    [HarmonyPatch(typeof(SlingshotProjectile), "Launch")]
    private static class Launched
    {
        private static void Postfix(SlingshotProjectile __instance)
        {
            if (on && IsMine(__instance)) Hide(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(SnowballThrowable), "SetSnowballActiveLocal")]
    private static class InHand
    {
        private static void Prefix(SnowballThrowable __instance)
        {
            if (on && __instance.IsMine()) Hide(__instance.gameObject);
        }
    }

    [HarmonyPatch]
    private static class Making
    {
        private static IEnumerable<MethodBase> TargetMethods() => new[]
        {
            Find("SlingshotProjectile:SpawnImpactEffect"),
            Find("RoomSystem:SendImpactEffect"),
            Find("ProjectileWeapon:LaunchProjectile"),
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
            if (making) Hide(__result);
            else if (Hidden.Count > 0 && Hidden.Remove(__result)) Show(__result, true);
        }
    }
}
