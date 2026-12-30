using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal static class MasterMods
{
    public static IEnumerable<Item> Items()
    {
        yield return new Info { Name = "Master Status", Text = () => !Game.InRoom ? "Not in a room" : Game.IsMaster ? "You are master" : "Master: " + RoomMods.MasterName() };
        yield return new FlickerTag("Spaz Self", "Tags and untags you over and over", () => new[] { Game.Me });
        yield return new Command { Name = "Untag Self", Tip = "Untags you", Run = () => Untag(Game.Me) };
        yield return new FlickerTag("Spaz All", "Tags and untags everyone over and over", () => Game.Others().Append(Game.Me));
        yield return new MasterGun("Untag Gun", "Untags whoever you shoot", InfectionMaster, Untag);
        yield return new Command { Name = "Paint Brawl Kill All", Tip = "Kills everyone in paintbrawl", Run = KillAll };
        yield return new MasterGun("Paint Brawl Kill Gun", "Kills whoever you shoot in paintbrawl",
            PaintbrawlMaster,
            rig => Game.Paintbrawl.HitPlayer(rig.Creator));
        yield return new Command { Name = "Tag Self", Tip = "Tags you", Run = () => Mark(Game.Me, true) };
        yield return new MasterGun("Master Tag Gun", "Tags whoever you shoot as master", InfectionMaster, rig => Mark(rig, true));
        yield return new Command { Name = "Master Tag All", Tip = "Tags everyone as master", Run = TagAll };
        yield return new Command { Name = "Untag All", Tip = "Untags everyone", Run = UntagAll };
        yield return new AntiTag();
    }

    private static string NotMaster() => Game.IsMaster ? null : "You are not master";

    private static string PaintbrawlMaster() =>
        NotMaster() ?? (Game.Paintbrawl == null ? "This room is not playing paintbrawl" : null);

    private static void KillAll()
    {
        string reason = PaintbrawlMaster();
        if (reason != null) { Toasts.Show("Can't do that", reason, Tone.Warn); return; }
        foreach (VRRig rig in Game.Others()) Game.Paintbrawl.HitPlayer(rig.Creator);
    }

    public static string InfectionMaster() => NotMaster() ?? TagMods.WhyNot();

    private static void TagAll()
    {
        string reason = InfectionMaster() ?? (Game.Infection.isCurrentlyTag ? "Only one person can be tagged until 4 people are playing" : null);
        if (reason != null) { Toasts.Show("Can't do that", reason, Tone.Warn); return; }
        foreach (VRRig rig in Game.Others()) Mark(rig, true);
        Toasts.Show("Tagged everyone", null, Tone.Done);
    }

    private static void UntagAll()
    {
        string reason = InfectionMaster();
        if (reason != null) { Toasts.Show("Can't do that", reason, Tone.Warn); return; }
        foreach (VRRig rig in Game.Others().Append(Game.Me)) Mark(rig, false);
        Toasts.Show("Untagged everyone", null, Tone.Done);
    }

    private static void Untag(VRRig rig)
    {
        if (InfectionMaster() == null && Game.IsTagged(rig)) Toasts.Show("Untagged " + (rig.isLocal ? "self" : rig.Creator.NickName), null, Tone.Done);
        Mark(rig, false);
    }

    public static void Mark(VRRig rig, bool tagged)
    {
        string reason = InfectionMaster();
        if (reason != null) { Toasts.Show("Can't do that", reason, Tone.Warn); return; }

        GorillaTagManager game = Game.Infection;
        NetPlayer player = rig.isLocal ? NetworkSystem.Instance.LocalPlayer : rig.Creator;
        if (game.isCurrentlyTag)
        {
            if (tagged) game.currentIt = player;
            else if (game.currentIt == player) game.currentIt = null;
        }
        else if (tagged)
        {
            if (!game.IsInfected(player)) game.AddInfectedPlayer(player);
        }
        else game.currentInfected.RemoveAll(p => p.UserId == player.UserId);
    }
}

internal sealed class MasterGun : Gun
{
    private readonly Action<VRRig> hit;

    public MasterGun(string name, string tip, Func<string> blocked, Action<VRRig> hit)
    {
        Name = name;
        Tip = tip;
        Blocked = blocked;
        this.hit = hit;
    }

    protected override void Fire(VRRig rig)
    {
        if (rig != null) hit(rig);
    }
}

internal sealed class FlickerTag : Mod
{
    private readonly Func<IEnumerable<VRRig>> who;
    private float next;

    public FlickerTag(string name, string tip, Func<IEnumerable<VRRig>> who)
    {
        Name = name;
        Tip = tip;
        Remembered = false;
        Blocked = MasterMods.InfectionMaster;
        this.who = who;
    }

    public override void Tick()
    {
        if (Time.time < next) return;
        List<VRRig> rigs = who().ToList();
        next = Time.time + Mathf.Max(0.07f, rigs.Count / 60f);
        foreach (VRRig rig in rigs)
        {
            NetPlayer player = rig.isLocal ? NetworkSystem.Instance.LocalPlayer : rig.Creator;
            MasterMods.Mark(rig, !Game.Infection.IsInfected(player));
        }
    }
}

internal sealed class AntiTag : Mod
{
    private static bool active;

    public AntiTag()
    {
        Name = "Anti Tag";
        Tip = "Stops you from getting tagged";
        Remembered = false;
        Blocked = MasterMods.InfectionMaster;
    }

    public override void Enable() => active = true;

    public override void Tick()
    {
        if (Game.Infection.IsInfected(NetworkSystem.Instance.LocalPlayer)) MasterMods.Mark(Game.Me, false);
    }

    public override void Disable() => active = false;

    [HarmonyPatch]
    private static class Tagged
    {
        private static IEnumerable<MethodBase> TargetMethods() => new[]
        {
            "GorillaTagManager:AddInfectedPlayer",
            "GorillaTagManager:ChangeCurrentIt",
            "GorillaTagScripts.GorillaFreezeTagManager:AddInfectedPlayer",
            "GorillaTagScripts.GorillaFreezeTagManager:AddFrozenPlayer"
        }.Select(name => (MethodBase)AccessTools.Method(name)).Where(method => method != null);

        private static bool Prefix(NetPlayer __0) => !active || __0 == null || !__0.IsLocal;
    }
}
