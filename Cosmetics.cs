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
        yield return new UnlockCosmetics();
        yield return Safety.Switch("Unlock VIM/Subscription", "Only on your side. Stay out of VIM-only rooms with it on.", false, on => Subscribed = on);
        yield return new MirrorCycle("SS tryon all cosmetics (Mirror)", "At the mirror: goes through every cosmetic one by one", true);
        yield return new MirrorCycle("Remove all cosmetics (Mirror)", "At the mirror: takes off everything you wear", false);
    }

    /// <summary>Puts a cosmetic on the list your own game keeps of what you own.</summary>
    public static readonly System.Reflection.MethodInfo Own = AccessTools.Method(typeof(VRRig), "AddCosmetic");

    /// <summary>The game's cosmetics, or null until it has loaded them.</summary>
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

    public UnlockCosmetics() { Name = "Unlock all cosmetics"; Tip = "Wear any cosmetic, and see the ones other people don't own"; }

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

    /// <summary>The game only asks what someone may wear when they change clothes, so ask again for everyone already here.</summary>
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
        // Listed first, because unlocking a bundle also unlocks what is in it.
        var owned = new HashSet<string>(shop.unlockedCosmetics.Select(i => i.itemName));
        foreach (CosmeticsController.CosmeticItem item in shop.allCosmetics
                     .Where(i => !string.IsNullOrEmpty(i.itemName) && !owned.Contains(i.itemName)).ToList())
        {
            // Not ProcessExternalUnlock: that one asks the game's server to go over your inventory, once per cosmetic.
            Log.Try("Unlocking " + item.itemName, () =>
            {
                shop.UnlockItem(item.itemName);
                Cosmetics.Own?.Invoke(Game.Me, new object[] { item.itemName, 0 });
            });
        }
    }

    /// <summary>
    /// Every time your inventory loads, the game empties the unlocked list and then drops what you wear if it is not on it.
    /// This is right in between.
    /// </summary>
    [HarmonyPatch(typeof(CosmeticsController.CosmeticSet), "LoadFromPlayerPreferences")]
    private static class InventoryLoaded
    {
        private static void Prefix(CosmeticsController controller)
        {
            if (Cosmetics.Allowed && controller.allCosmeticsDict_isInitialized) Unlock(controller);
        }
    }
}

/// <summary>Puts every cosmetic on the mirror's try-on set in turn, then switches itself off.</summary>
internal sealed class MirrorCycle : Mod
{
    private const string TreePin = "LBAAA.";

    private readonly bool wear;
    private List<CosmeticsController.CosmeticItem> queue;
    private CosmeticsController.CosmeticItem[] worn;
    private float next;

    public MirrorCycle(string name, string tip, bool wear)
    {
        Name = name;
        Tip = tip;
        Group = "mirror";
        Remembered = false;
        Blocked = () => Cosmetics.Loaded == null ? "Cosmetics are still loading" : null;
        this.wear = wear;
    }

    public override void Enable()
    {
        CosmeticsController shop = Cosmetics.Loaded;
        queue = shop.allCosmetics.Where(Usable).ToList();
        if (!wear) return;

        // Trying on only shows over something worn, so every slot gets the free tree pin meanwhile.
        CosmeticsController.CosmeticItem pin = shop.GetItemFromDict(TreePin);
        worn = (CosmeticsController.CosmeticItem[])shop.currentWornSet.items.Clone();
        for (int i = 0; i < worn.Length; i++) shop.currentWornSet.items[i] = pin.isNullItem ? shop.nullItem : pin;
        shop.UpdateWornCosmetics(true);
    }

    public override void Tick()
    {
        if (Time.time < next) return;
        next = Time.time + 0.05f;
        if (queue.Count == 0)
        {
            Catalog.Set(this, false);
            return;
        }

        CosmeticsController shop = Cosmetics.Loaded;
        CosmeticsController.CosmeticItem item = queue[0];
        queue.RemoveAt(0);
        shop.tryOnSet.ClearSet(shop.nullItem);
        shop.ApplyCosmeticItemToSet(shop.tryOnSet, item, false, false);
        if (wear) Cosmetics.Own?.Invoke(Game.Me, new object[] { item.itemName, 0 });
        shop.UpdateWornCosmetics(true);
    }

    public override void Disable()
    {
        CosmeticsController shop = CosmeticsController.instance;
        if (shop == null) return;
        if (worn != null)
        {
            // Leave alone any slot you changed yourself meanwhile.
            for (int i = 0; i < worn.Length; i++)
                if (shop.currentWornSet.items[i].itemName == TreePin || shop.currentWornSet.items[i].isNullItem) shop.currentWornSet.items[i] = worn[i];
            worn = null;
        }
        shop.tryOnSet.ClearSet(shop.nullItem);
        shop.UpdateWornCosmetics(true);
    }

    private static bool Usable(CosmeticsController.CosmeticItem item) =>
        !item.isNullItem && !string.IsNullOrEmpty(item.itemName) && item.itemName is not ("null" or "Slingshot" or TreePin)
        && item.itemCategory is not (CosmeticsController.CosmeticCategory.Collectable or CosmeticsController.CosmeticCategory.Face or CosmeticsController.CosmeticCategory.Paw)
        && item.cost > 0;
}
