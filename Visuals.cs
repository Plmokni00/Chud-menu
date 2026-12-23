using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Mods;

internal static class Visuals
{
    public static IEnumerable<Item> Items()
    {
        yield return new Tracers();
        yield return new Boxes();
        yield return new Skeletons();
        yield return new Chams();
        yield return new TagLine("Name Tags", "Names above heads", 6, (rig, _) => rig.Creator.NickName);
        yield return new TagLine("Distance Name Tags", "How far away everyone is", 5, (_, distance) => Mathf.RoundToInt(distance) + " m");
        yield return new TagLine("FPS Name Tags", "Everyone's FPS above their heads", 4, (rig, _) => TagLine.Fps(rig) + " fps");
        yield return new TagLine("Platform Name Tags", "What everyone plays on", 3, (rig, _) => TagLine.Platform(rig));
        yield return new TagLine("Cosmetic Name Tags", "Rare cosmetics above heads", 2, (rig, _) => string.Join(", ", RareCosmetics.Owned(rig)));
        yield return new TagLine("ID Name Tags", "Player IDs above heads", 1, (rig, _) => rig.Creator.UserId);
        yield return new TagLine("ARS Nametags", "Marks people who are on the ARS list", 0, (rig, _) => AutoReport.Has(rig.Creator.UserId) ? "ON ARS" : null, AutoReport.Load);
        yield return new ThirdPerson();
        yield return new Choice
        {
            Name = "Time of Day", Tip = "Only changes for you",
            Options = new[] { "Real", "Night", "Dawn", "Morning", "Day", "Evening" }, Changed = SetTime
        };
        yield return new Choice
        {
            Name = "Weather", Tip = "Only changes for you", Options = new[] { "Real", "Clear", "Rain" }, Changed = SetWeather
        };
    }

    private static void SetTime(int index)
    {
        BetterDayNightManager sky = BetterDayNightManager.instance;
        if (sky == null) return;
        if (index == 0) { sky.ClearTimeOfDay(true); return; }
        int slot = index switch { 1 => 0, 2 => 1, 3 => 2, 4 => 3, _ => 7 };
        sky.SetTimeOfDay(Mathf.Min(slot, sky.timeOfDayRange.Length - 1), true);
    }

    private static void SetWeather(int index)
    {
        BetterDayNightManager sky = BetterDayNightManager.instance;
        if (sky == null) return;
        if (index == 0) sky.ClearFixedWeather(true);
        else sky.SetFixedWeather(index == 1 ? BetterDayNightManager.WeatherType.None : BetterDayNightManager.WeatherType.Raining, true);
    }
}

/// <summary>Keeps one thing per other player, made when they arrive and removed when they go.</summary>
internal abstract class PerPlayer<T> : Mod
{
    private readonly Dictionary<VRRig, T> made = new();

    protected abstract T Make(VRRig rig);

    protected abstract void Update(VRRig rig, T thing);

    protected abstract void Remove(VRRig rig, T thing);

    public override void LateTick()
    {
        List<VRRig> here = Game.Others();
        foreach (VRRig gone in made.Keys.Where(r => !here.Contains(r)).ToList())
        {
            Remove(gone, made[gone]);
            made.Remove(gone);
        }

        foreach (VRRig rig in here)
        {
            if (!made.TryGetValue(rig, out T thing)) made[rig] = thing = Make(rig);
            Update(rig, thing);
        }
    }

    public override void Disable()
    {
        foreach (KeyValuePair<VRRig, T> pair in made) Remove(pair.Key, pair.Value);
        made.Clear();
    }
}

internal sealed class Tracers : PerPlayer<LineRenderer>
{
    public Tracers() { Name = "Tracers"; Tip = "Lines from your hand to everyone"; }

    protected override LineRenderer Make(VRRig rig) => Draw.Line("Chud tracer", 0.01f, true);

    protected override void Update(VRRig rig, LineRenderer line)
    {
        Draw.Tint(line, Game.ColorOf(rig));
        line.SetPosition(0, Controls.Aim.Palm.position);
        line.SetPosition(1, rig.transform.position);
    }

    protected override void Remove(VRRig rig, LineRenderer line) => Draw.Remove(line);
}

internal sealed class Boxes : PerPlayer<LineRenderer>
{
    public Boxes() { Name = "2D Box ESP"; Tip = "A box around everyone, through walls"; }

    protected override LineRenderer Make(VRRig rig)
    {
        LineRenderer line = Draw.Line("Chud box", 0.015f, true, 4);
        line.loop = true;
        return line;
    }

    protected override void Update(VRRig rig, LineRenderer line)
    {
        Draw.Tint(line, Game.ColorOf(rig));
        Vector3 center = rig.transform.position;
        Quaternion facing = Quaternion.LookRotation(center - Game.Head.position, Vector3.up);
        Vector3 right = facing * Vector3.right * 0.38f * rig.scaleFactor, up = facing * Vector3.up * 0.5f * rig.scaleFactor;
        line.SetPosition(0, center - right - up);
        line.SetPosition(1, center + right - up);
        line.SetPosition(2, center + right + up);
        line.SetPosition(3, center - right + up);
    }

    protected override void Remove(VRRig rig, LineRenderer line) => Draw.Remove(line);
}

internal sealed class Skeletons : PerPlayer<LineRenderer>
{
    public Skeletons() { Name = "Skeleton ESP"; Tip = "Everyone's bones, through walls"; }

    // One line drawn hand to hand by way of the head.
    protected override LineRenderer Make(VRRig rig) => Draw.Line("Chud skeleton", 0.02f, true, 10);

    protected override void Update(VRRig rig, LineRenderer line)
    {
        GorillaIK ik = rig.GetComponent<GorillaIK>();
        line.enabled = ik != null;
        if (ik == null) return;
        Draw.Tint(line, Game.ColorOf(rig));
        int i = 0;
        foreach (Transform bone in new[]
                 {
                     ik.leftHand, ik.leftLowerArm, ik.leftUpperArm, ik.headBone, ik.bodyBone, ik.bodyBone, ik.headBone,
                     ik.rightUpperArm, ik.rightLowerArm, ik.rightHand
                 })
            line.SetPosition(i++, bone.position);
    }

    protected override void Remove(VRRig rig, LineRenderer line) => Draw.Remove(line);
}

internal sealed class Chams : PerPlayer<Chams.Look>
{
    public sealed class Look
    {
        public Shader Original;
        public Material On;
        public Color Color;
    }

    public Chams() { Name = "Chams"; Tip = "Paints every gorilla on top of the map"; }

    protected override Look Make(VRRig rig) => new();

    protected override void Update(VRRig rig, Look look)
    {
        // The game swaps the material when someone is tagged, so check that it is still the painted one.
        Material material = rig.mainSkin.material;
        if (material != look.On)
        {
            Restore(look);
            look.On = material;
            look.Original = material.shader;
            look.Color = material.HasProperty("_Color") ? material.color : Color.white;
            material.shader = Draw.SeeThrough;
        }
        material.color = Game.ColorOf(rig);
    }

    protected override void Remove(VRRig rig, Look look) => Restore(look);

    private static void Restore(Look look)
    {
        if (look.On == null) return;
        look.On.shader = look.Original;
        if (look.On.HasProperty("_Color")) look.On.color = look.Color;
        look.On = null;
    }
}

internal sealed class NameTags : PerPlayer<TextMeshPro>
{
    private float next;
    private bool refresh;

    public override void LateTick()
    {
        refresh = Time.time >= next;
        if (refresh) next = Time.time + 0.25f;
        base.LateTick();
    }

    protected override TextMeshPro Make(VRRig rig)
    {
        refresh = true;
        TextMeshPro label = Draw.Label(null, Vector3.zero, 900f, 260f, "", 46f, Color.white, TextAlignmentOptions.Bottom, true);
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.enableAutoSizing = false;
        label.fontSize = 460f;
        return label;
    }

    protected override void Update(VRRig rig, TextMeshPro label)
    {
        Vector3 at = Game.HeadOf(rig) + Vector3.up * 0.35f * rig.scaleFactor;
        float distance = Vector3.Distance(at, Game.Head.position);
        label.transform.position = at;
        label.transform.rotation = Quaternion.LookRotation(at - Game.Head.position, Vector3.up);
        // Grows with distance past three metres, so it stays readable across the map.
        label.transform.localScale = Vector3.one * 0.001f * Mathf.Max(1f, distance / 3f);
        if (!refresh) return;
        label.color = Game.ColorOf(rig);
        label.text = Text(rig, distance);
    }

    protected override void Remove(VRRig rig, TextMeshPro label) => Draw.Remove(label);

    private static string Text(VRRig rig, float distance) =>
        string.Join("\n", TagLine.Shown.Select(line => line.Text(rig, distance)).Where(text => !string.IsNullOrEmpty(text)));
}

/// <summary>One line above everyone's head. Every line works by itself, and they stack on one label.</summary>
internal sealed class TagLine : Mod
{
    /// <summary>The lines that are on, top one first.</summary>
    public static readonly List<TagLine> Shown = new();

    public static readonly AccessTools.FieldRef<VRRig, int> Fps = AccessTools.FieldRefAccess<VRRig, int>("fps");
    private static readonly NameTags Labels = new();

    public readonly Func<VRRig, float, string> Text;
    private readonly int place;
    private readonly Action begin;

    public TagLine(string name, string tip, int place, Func<VRRig, float, string> text, Action begin = null)
    {
        Name = name;
        Tip = tip;
        Text = text;
        this.place = place;
        this.begin = begin;
    }

    public override void Enable()
    {
        begin?.Invoke();
        Shown.Add(this);
        Shown.Sort((a, b) => a.place.CompareTo(b.place));
    }

    public override void LateTick()
    {
        if (Shown[0] == this) Labels.LateTick();
    }

    public override void Disable()
    {
        Shown.Remove(this);
        if (Shown.Count == 0) Labels.Disable();
    }

    public static string Platform(VRRig rig)
    {
        var properties = rig.Creator.GetPlayerRef()?.CustomProperties;
        return properties != null && properties.TryGetValue("platform", out object value) ? value?.ToString() : null;
    }
}

internal static class RareCosmetics
{
    private static readonly AccessTools.FieldRef<VRRig, HashSet<string>> OwnedBy =
        AccessTools.FieldRefAccess<VRRig, HashSet<string>>("_playerOwnedCosmetics");

    private static readonly Dictionary<string, string> Known = new()
    {
        ["LBAAK."] = "Stick", ["LBANI."] = "AA creator badge", ["LMAPY."] = "Forest guide", ["LBADE."] = "Finger painter",
        ["LBAGS."] = "Illustrator", ["LMAYQ."] = "Golden ticket", ["LBARJ."] = "Community ribbon",
        ["LBASS."] = "Party illustrator", ["LMAJA."] = "GT Monke plush", ["LMAYT."] = "Lava Monke doughboi",
        ["LMBAO."] = "Golden phone"
    };

    public static IEnumerable<string> Owned(VRRig rig)
    {
        HashSet<string> owned = OwnedBy(rig);
        return owned == null ? Enumerable.Empty<string>() : Known.Where(k => owned.Contains(k.Key)).Select(k => k.Value);
    }
}

internal sealed class ThirdPerson : Mod
{
    private Camera camera;
    private bool behind;

    public ThirdPerson() { Name = "3rd Person"; Tip = "Press X to switch between views"; Remembered = false; }

    public override void Enable() => behind = true;

    public override void LateTick()
    {
        if (Controls.Off.PrimaryDown) behind = !behind;
        if (camera == null)
        {
            camera = new GameObject("Chud camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.01f;
        }
        camera.enabled = behind;
        Transform body = Game.Player.bodyCollider.transform;
        camera.transform.SetPositionAndRotation(body.TransformPoint(new Vector3(0f, 0.5f, -1.5f)), Game.Head.rotation);
    }

    public override void Disable()
    {
        if (camera != null) Object.Destroy(camera.gameObject);
        camera = null;
    }
}
