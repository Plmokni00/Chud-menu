using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaGameModes;
using UnityEngine;

namespace Chud.Mods;

internal static class TagMods
{
    public static float AuraRange = 2f;

    public static IEnumerable<Item> Items()
    {
        yield return new TagGun();
        yield return new TagEveryone();
        yield return new TagAura();
        yield return Movement.Named("Tag Aura Range", "5m and up can get you reported", 4, v => AuraRange = v,
            ("Off", 0f), ("0.5m", 0.5f), ("1m", 1f), ("1.5m", 1.5f), ("2m", 2f), ("2.5m", 2.5f), ("3m", 3f), ("4m", 4f), ("5m", 5f), ("6m", 6f));
        yield return new AuraRing();
        yield return new TagAlarm();
        yield return new NoFreeze();
    }

    /// <summary>People you could tag right now.</summary>
    public static bool CanTag(VRRig rig) =>
        Game.Infection != null && Game.IsTagged(Game.Me) && rig != null && rig.Creator != null && !Game.IsTagged(rig);

    public static string WhyNot() =>
        !Game.InRoom ? "Join a room first" : Game.Infection == null ? "This room is not playing infection" : null;
}

/// <summary>Takes your gorilla to a player, waits until the room has seen it there, and then tags.</summary>
internal sealed class Reach
{
    private VRRig target;
    private float tagAt;

    /// <returns>True while busy with this player.</returns>
    public bool Go(VRRig rig)
    {
        if (!TagMods.CanTag(rig)) { Stop(); return false; }
        if (target != rig)
        {
            target = rig;
            tagAt = Time.time + 0.2f;
            RigPose.Claim(this, me => me.transform.position = rig.transform.position);
        }

        if (Time.time < tagAt) return true;
        tagAt = Time.time + 0.25f;
        GameMode.ReportTag(rig.Creator);
        return true;
    }

    public void Stop()
    {
        target = null;
        RigPose.Release(this);
    }
}

internal sealed class TagGun : Gun
{
    private readonly Reach reach = new();

    public TagGun() { Name = "Tag Gun"; Tip = "While you are tagged: grip to aim, trigger to tag"; Locks = true; }

    protected override void Fire(VRRig rig)
    {
        if (TagMods.CanTag(rig)) return;
        string reason = TagMods.WhyNot() ?? (!Game.IsTagged(Game.Me) ? "You have to be tagged yourself" : null);
        if (reason != null) Toasts.Show(Name, reason, Tone.Warn);
    }

    public override void Tick()
    {
        base.Tick();
        if (Locked != null && !reach.Go(Locked)) Locked = null;
    }

    protected override void Unlock() => reach.Stop();
}

internal sealed class TagEveryone : Mod
{
    private readonly Reach reach = new();
    private VRRig current;
    private float giveUp;

    public TagEveryone()
    {
        Name = "Tag All";
        Tip = "While you are tagged, goes round the room one by one";
        Remembered = false;
        Blocked = () => TagMods.WhyNot() ?? (Game.IsTagged(Game.Me) ? null : "You have to be tagged yourself");
    }

    public override void Tick()
    {
        if (current != null && Time.time < giveUp && reach.Go(current)) return;
        List<VRRig> left = Game.Others().Where(TagMods.CanTag).ToList();
        if (left.Count == 0)
        {
            Catalog.Set(this, false, false);
            Toasts.Show(Name, "Everyone is tagged", Tone.Done);
            return;
        }

        // Someone who will not be tagged goes to the back of the line instead of holding it up.
        int next = left.IndexOf(current) + 1;
        current = left[next % left.Count];
        giveUp = Time.time + 1.5f;
        reach.Stop();
    }

    public override void Disable()
    {
        current = null;
        reach.Stop();
    }
}

internal sealed class TagAura : Mod
{
    private float next;

    public TagAura() { Name = "Tag Aura"; Tip = "While you are tagged, tags anyone who comes close"; }

    public override void Tick()
    {
        if (Time.time < next) return;
        next = Time.time + 0.1f;
        VRRig near = Game.Others().Find(r => TagMods.CanTag(r) && Vector3.Distance(r.transform.position, Game.Me.transform.position) < TagMods.AuraRange);
        if (near != null) GameMode.ReportTag(near.Creator);
    }
}

internal sealed class AuraRing : Mod
{
    private const int Points = 49;
    private LineRenderer ring;

    public AuraRing() { Name = "Tag Aura Visual"; Tip = "Draws a ring as wide as Tag Aura reaches"; }

    public override void LateTick()
    {
        if (ring == null) ring = Draw.Line("Chud aura", 0.02f, false, Points);
        Draw.Tint(ring, Theme.Current.Accent.ToColor());
        Vector3 center = Game.Me.transform.position + Vector3.down * 0.3f * Game.Scale;
        for (int i = 0; i < Points; i++)
        {
            float angle = i * Mathf.PI * 2f / (Points - 1);
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * TagMods.AuraRange);
        }
    }

    public override void Disable() => Draw.Remove(ring);
}

internal sealed class TagAlarm : Mod
{
    private float next;

    public TagAlarm() { Name = "Tagger Alarm"; Tip = "Your hands buzz faster the closer a tagger gets"; }

    public override void Tick()
    {
        if (Time.time < next || Game.Infection == null || Game.IsTagged(Game.Me)) return;
        float nearest = float.MaxValue;
        foreach (VRRig rig in Game.Others())
            if (Game.IsTagged(rig)) nearest = Mathf.Min(nearest, Vector3.Distance(rig.transform.position, Game.Me.transform.position));
        if (nearest > 12f) return;
        next = Time.time + Mathf.Lerp(0.12f, 0.9f, nearest / 12f);
        Game.Tagger.StartVibration(true, 0.3f, 0.05f);
        Game.Tagger.StartVibration(false, 0.3f, 0.05f);
    }
}

internal sealed class NoFreeze : Mod
{
    public NoFreeze() { Name = "No Tag Freeze"; Tip = "Keep moving right after you get tagged"; }

    public override void Tick() => Game.Player.disableMovement = false;
}

internal sealed class SlingshotAim : Mod
{
    public static bool Active { get; private set; }

    public SlingshotAim() { Name = "Paintbrawl Aimbot"; Tip = "Your slingshot leads whoever you look at"; }

    public override void Enable() => Active = true;

    public override void Disable() => Active = false;

    /// <summary>Always at full strength, however far you pull. Null when there is nobody to hit.</summary>
    public static Vector3? Aim(Vector3 from)
    {
        VRRig target = null;
        float best = float.MaxValue;
        foreach (VRRig rig in Game.Others())
        {
            Vector3 away = rig.transform.position - Game.Head.position;
            float score = Vector3.Angle(Game.Head.forward, away) + away.magnitude * 0.1f;
            if (score >= best) continue;
            best = score;
            target = rig;
        }
        if (target == null) return null;

        Vector3 to = Game.HeadOf(target) - from;
        Vector3 moving = target.LatestVelocity();
        // Jumps mostly cancel out before the shot lands.
        moving.y /= 3f;
        const float roughSpeed = 20f;
        to += moving * (new Vector2(to.x, to.z).magnitude / roughSpeed);

        float gravity = -Physics.gravity.y;
        float speed = Mathf.Max(Mathf.Sqrt(gravity * (to.y + to.magnitude)) * 2.5f, 5f);
        return Ballistics.Throw(to, speed, gravity, out Vector3 velocity) ? velocity : to.normalized * speed;
    }
}

internal static class Ballistics
{
    /// <summary>The flatter of the two throws that hit <paramref name="to"/>; false when it is out of range.</summary>
    public static bool Throw(Vector3 to, float speed, float gravity, out Vector3 velocity)
    {
        var flat = new Vector3(to.x, 0f, to.z);
        float x = flat.magnitude, s = speed * speed;
        float inside = s * s - gravity * (gravity * x * x + 2f * to.y * s);
        velocity = Vector3.zero;
        if (inside < 0f || x < 0.01f) return false;
        float angle = Mathf.Atan((s - Mathf.Sqrt(inside)) / (gravity * x));
        velocity = flat / x * Mathf.Cos(angle) * speed + Vector3.up * Mathf.Sin(angle) * speed;
        return true;
    }
}
