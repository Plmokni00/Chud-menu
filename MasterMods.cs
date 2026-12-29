using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using HarmonyLib;
using TMPro;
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
        yield return new AntiTagGun();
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
        if (tagged && AntiTagGun.Keeps(player)) return;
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

        private static bool Prefix(NetPlayer __0) => __0 == null || !(active && __0.IsLocal) && !AntiTagGun.Keeps(__0);
    }
}

internal sealed class AntiTagGun : Gun
{
    private const int Points = 33;
    private static VRRig kept;
    private static string id;

    private LineRenderer halo;
    private TextMeshPro label;

    public AntiTagGun()
    {
        Name = "Anti Tag Gun";
        Tip = "Stops whoever you shoot from getting tagged";
        Blocked = MasterMods.InfectionMaster;
    }

    public static bool Keeps(NetPlayer player) => id != null && player != null && player.UserId == id;

    protected override void Fire(VRRig rig)
    {
        if (rig == null) return;
        bool same = Keeps(rig.Creator);
        kept = same ? null : rig;
        id = same ? null : rig.Creator.UserId;
        Toasts.Show((same ? "Stopped protecting " : "Protecting ") + rig.Creator.NickName, null, same ? Tone.Off : Tone.Done);
    }

    public override void Tick()
    {
        base.Tick();
        if (id == null) return;
        if (kept == null || !kept.isActiveAndEnabled || !Keeps(kept.Creator)) Clear();
        else if (Game.IsTagged(kept)) MasterMods.Mark(kept, false);
    }

    public override void LateTick()
    {
        base.LateTick();
        if (id == null || kept == null)
        {
            Hide();
            return;
        }

        if (halo == null)
        {
            halo = Draw.Line("Chud protected", 0.02f, true, Points);
            label = Draw.Label(null, Vector3.zero, 900f, 120f, "Protected", 90f, Color.white, TextAlignmentOptions.Bottom, true);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
        }

        float size = kept.scaleFactor;
        Vector3 up = kept.transform.up, top = Game.HeadOf(kept) + up * 0.28f * size;
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, up);
        Draw.Tint(halo, Theme.Current.Accent.ToColor());
        halo.startWidth = halo.endWidth = 0.02f * size;
        for (int i = 0; i < Points; i++)
        {
            float angle = i * Mathf.PI * 2f / (Points - 1);
            halo.SetPosition(i, top + turn * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.16f * size);
        }
        label.color = Theme.Current[Role.Text].ToColor();
        NameTags.Face(label, top + up * 0.05f * size, size);
    }

    public override void Disable()
    {
        base.Disable();
        Clear();
    }

    private void Clear()
    {
        kept = null;
        id = null;
        Hide();
    }

    private void Hide()
    {
        Draw.Remove(halo);
        Draw.Remove(label);
        halo = null;
        label = null;
    }
}
