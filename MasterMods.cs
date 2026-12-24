using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

/// <summary>Only work while you are master of the room, because the master is who the game listens to.</summary>
internal static class MasterMods
{
    public static IEnumerable<Item> Items()
    {
        yield return new Info { Name = "Master Status", Text = () => !Game.InRoom ? "Not in a room" : Game.IsMaster ? "You are master" : "Master: " + RoomMods.MasterName() };
        yield return new FlickerTag("Spaz Self", "Tags and untags you over and over", () => new[] { Game.Me });
        yield return new Command { Name = "Untag Self", Tip = "Infection rooms", Run = () => Untag(Game.Me) };
        yield return new FlickerTag("Spaz All", "Tags and untags everyone over and over", () => Game.Others().Append(Game.Me));
        yield return new MasterGun("Untag Gun", "Untags whoever you shoot", InfectionMaster, Untag);
        yield return new Command { Name = "Paint Brawl Kill All", Tip = "Knocks out everyone in paintbrawl", Run = KillAll };
        yield return new MasterGun("Paint Brawl Kill Gun", "Knocks out whoever you shoot in paintbrawl",
            PaintbrawlMaster,
            rig => Game.Paintbrawl.HitPlayer(rig.Creator));
        yield return new Command { Name = "Tag Self", Tip = "Infection rooms", Run = () => Mark(Game.Me, true) };
        yield return new MasterGun("Master Tag Gun", "Tags whoever you shoot, from anywhere", InfectionMaster, rig => Mark(rig, true));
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
        // With few players the game has one "it" instead of a list of infected.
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
        // Every tag is sent to the whole room, and over 50 a second gets you reported.
        next = Time.time + Mathf.Max(0.07f, rigs.Count / 60f);
        foreach (VRRig rig in rigs)
        {
            NetPlayer player = rig.isLocal ? NetworkSystem.Instance.LocalPlayer : rig.Creator;
            MasterMods.Mark(rig, !Game.Infection.IsInfected(player));
        }
    }
}
