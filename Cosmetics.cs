using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using GorillaNetworking;
using GorillaTagScripts;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal static class Cosmetics
{
    public static bool Allowed, Subscribed;

    public static IEnumerable<Item> Items()
    {
        yield return Safety.Switch("Unlock VIM/Subscription", "Only on your side. Stay out of VIM-only rooms with it on.", false, on => Subscribed = on);
        yield return new UnlockCosmetics();
    }

    public static readonly System.Reflection.MethodInfo Own = AccessTools.Method(typeof(VRRig), "AddCosmetic");

    public static CosmeticsController Loaded
    {
        get
        {
            CosmeticsController shop = CosmeticsController.instance;
            return shop != null && shop.v2_allCosmeticsInfoAssetRef_isLoaded ? shop : null;
        }
    }

    [HarmonyPatch(typeof(VRRig), "IsItemAllowed")]
    private static class AllowItems
    {
        private static void Postfix(ref bool __result) => __result |= Allowed;
    }

    [HarmonyPatch(typeof(SubscriptionManager), "IsLocalSubscribed")]
    private static class Subscription
    {
        private static void Postfix(ref bool __result) => __result |= Subscribed;
    }
}

internal sealed class UnlockCosmetics : Mod
{
    private bool done;

    public UnlockCosmetics() { Name = "Unlock All Cosmetics"; Tip = "Wear any cosmetic, and see the ones other people don't own"; }

    public override void Enable()
    {
        Cosmetics.Allowed = true;
        done = false;
        RedrawOthers();
    }

    public override void Tick()
    {
        if (done || Cosmetics.Loaded is not { allCosmeticsDict_isInitialized: true } shop) return;
        done = true;
        Unlock(shop);
        shop.RefreshWardrobesAfterUnlockChange();
    }

    public override void Disable()
    {
        Cosmetics.Allowed = false;
        RedrawOthers();
    }

    private static void RedrawOthers()
    {
        foreach (VRRig rig in Game.Others())
        {
            Log.Try("Redrawing cosmetics", () =>
            {
                rig.RefreshCosmetics();
                rig.myBodyDockPositions.RefreshTransferrableItems();
            });
        }
    }

    private static void Unlock(CosmeticsController shop)
    {
        var owned = new HashSet<string>(shop.unlockedCosmetics.Select(i => i.itemName));
        foreach (CosmeticsController.CosmeticItem item in shop.allCosmetics
                     .Where(i => !string.IsNullOrEmpty(i.itemName) && !owned.Contains(i.itemName)
                                 && (i.itemCategory != CosmeticsController.CosmeticCategory.Set || i.bundledItems != null)).ToList())
        {
            Log.Try("Unlocking " + item.itemName, () =>
            {
                shop.UnlockItem(item.itemName);
                Cosmetics.Own?.Invoke(Game.Me, new object[] { item.itemName, 0 });
            });
        }
    }

    [HarmonyPatch(typeof(CosmeticsController.CosmeticSet), "LoadFromPlayerPreferences")]
    private static class InventoryLoaded
    {
        private static void Prefix(CosmeticsController controller)
        {
            if (Cosmetics.Allowed && controller.allCosmeticsDict_isInitialized) Unlock(controller);
        }
    }
}
