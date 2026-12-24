using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
        yield return new TagLine("Cosmetic Name Tags", "Rare cosmetics above heads", 6, (rig, _) => string.Join(", ", RareCosmetics.Owned(rig)), red: true);
        yield return new TagLine("ID Name Tags", "Player IDs above heads", 5, (rig, _) => rig.Creator.UserId);
        yield return new TagLine("Platform Name Tags", "What everyone plays on", 4, (rig, _) => TagLine.Platform(rig));
        yield return new TagLine("Name Tags", "Names above heads", 2, (rig, _) => rig.Creator.NickName);
        yield return new TagLine("FPS Name Tags", "Everyone's FPS above their heads", 1, (rig, _) => TagLine.Fps(rig) + " FPS");
        yield return new TagLine("ARS Nametags", "Marks people who are on the ARS list", 0, (rig, _) => AutoReport.Has(rig.Creator.UserId) ? "ARS" : null, AutoReport.Load, true);
        yield return new Tracers();
        yield return new Boxes();
        yield return new Skeletons();
        yield return new ThirdPerson();
        yield return new RareAlert();
        yield return new Chams();
        yield return new TagLine("Distance Name Tags", "How far away everyone is", 3, (_, distance) => Mathf.RoundToInt(distance) + " m");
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
        Color color = Game.ColorOf(rig);
        color.a = 0.3f;
        Draw.Tint(line, color);
        line.SetPosition(0, Controls.Aim.Palm.position);
        line.SetPosition(1, rig.transform.position);
    }

    protected override void Remove(VRRig rig, LineRenderer line) => Draw.Remove(line);
}

/// <summary>Straight lines in one color that belong together.</summary>
internal sealed class Wires
{
    private readonly LineRenderer[] lines;
    private readonly float width;

    public Wires(string name, int count, float width)
    {
        this.width = width;
        lines = new LineRenderer[count];
        for (int i = 0; i < count; i++)
        {
            lines[i] = Draw.Line(name, width, true);
            // One material for all of them, so a full room stays cheap to draw.
            if (i == 0) continue;
            Object.Destroy(lines[i].sharedMaterial);
            lines[i].sharedMaterial = lines[0].sharedMaterial;
        }
    }

    public void Tint(Color color) => Draw.Tint(lines[0], color);

    public void Set(int index, Vector3 from, Vector3 to, float scale)
    {
        LineRenderer line = lines[index];
        line.startWidth = line.endWidth = width * scale;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
    }

    public void Remove()
    {
        foreach (LineRenderer line in lines) Draw.Remove(line);
    }
}

internal sealed class Boxes : PerPlayer<Wires>
{
    public Boxes() { Name = "2D Box ESP"; Tip = "A box around everyone, through walls"; }

    protected override Wires Make(VRRig rig) => new("Chud box", 4, 0.064f);

    protected override void Update(VRRig rig, Wires box)
    {
        box.Tint(Game.ColorOf(rig));
        float scale = rig.scaleFactor;
        Vector3 center = (rig.transform.position + Game.HeadOf(rig)) / 2f;
        Quaternion facing = Quaternion.LookRotation(center - Game.Head.position, Vector3.up);
        Vector3 right = facing * Vector3.right * 0.32f * scale, up = facing * Vector3.up * 0.36f * scale;
        box.Set(0, center - right - up, center + right - up, scale);
        box.Set(1, center + right - up, center + right + up, scale);
        box.Set(2, center + right + up, center - right + up, scale);
        box.Set(3, center - right + up, center - right - up, scale);
    }

    protected override void Remove(VRRig rig, Wires box) => box.Remove();
}

internal sealed class Skeletons : PerPlayer<Skeletons.Body>
{
    public sealed class Body
    {
        public List<(Transform From, Transform To)> Bones;
        public Wires Lines;
    }

    // Places in the game's own list of bones.
    private static readonly (int From, int To)[] Links =
    {
        (4, 3), (5, 4), (19, 18), (20, 19), (3, 18), (21, 20), (22, 21), (25, 21), (29, 21), (31, 29),
        (27, 25), (24, 22), (6, 5), (7, 6), (10, 6), (14, 6), (16, 14), (12, 10), (9, 7)
    };

    private static readonly string[] Fingers = { "thumb.03.", "f_index.02.", "f_middle.02." };

    public Skeletons() { Name = "Skeleton ESP"; Tip = "Everyone's bones, fingers included, through walls"; }

    protected override Body Make(VRRig rig)
    {
        Transform[] all = rig.mainSkin.bones;
        var bones = Links.Where(l => Mathf.Max(l.From, l.To) < all.Length).Select(l => (all[l.From], all[l.To])).ToList();
        foreach (string finger in Fingers)
        {
            bones.Add((rig.leftHand.rigTarget, Find(finger + "L")));
            bones.Add((rig.rightHand.rigTarget, Find(finger + "R")));
        }
        bones.RemoveAll(b => b.Item1 == null || b.Item2 == null);
        return new Body { Bones = bones, Lines = new Wires("Chud skeleton", bones.Count + 1, 0.025f) };

        Transform Find(string name) => Array.Find(all, b => b != null && b.name.StartsWith(name, StringComparison.OrdinalIgnoreCase));
    }

    protected override void Update(VRRig rig, Body body)
    {
        body.Lines.Tint(Game.ColorOf(rig));
        float scale = rig.scaleFactor;
        Vector3 head = Game.HeadOf(rig);
        body.Lines.Set(0, head + Vector3.up * 0.16f * scale, head + Vector3.down * 0.4f * scale, scale);
        for (int i = 0; i < body.Bones.Count; i++) body.Lines.Set(i + 1, body.Bones[i].From.position, body.Bones[i].To.position, scale);
    }

    protected override void Remove(VRRig rig, Body body) => body.Lines.Remove();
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
        // Letters 9 cm high and lines 15 cm apart, like the old tags. Nothing is ever cut off.
        TextMeshPro label = Draw.Label(null, Vector3.zero, 900f, 260f, "", 90f, Color.white, TextAlignmentOptions.Bottom, true);
        label.font = Draw.ComicSans;
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.enableAutoSizing = false;
        label.overflowMode = TextOverflowModes.Overflow;
        label.richText = true;
        label.fontSize = 900f;
        label.lineSpacing = 27f;
        return label;
    }

    protected override void Update(VRRig rig, TextMeshPro label)
    {
        Vector3 at = Game.HeadOf(rig) + rig.transform.up * 0.49f * rig.scaleFactor;
        // On a computer you look through the camera behind you, not through your head.
        Camera screen = Controls.IsVr ? null : Controls.FlatCamera;
        Vector3 away = at - (screen != null ? screen.transform.position : Game.Head.position);
        label.transform.position = at;
        label.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        // One size, until it would be too small to read.
        label.transform.localScale = Vector3.one * 0.001f * rig.scaleFactor * Mathf.Max(1f, away.magnitude / 12f);
        if (!refresh) return;
        // Their own color, tagged or not.
        label.color = Game.Visible(rig.playerColor);
        label.text = Text(rig, Vector3.Distance(at, Game.Head.position));
    }

    protected override void Remove(VRRig rig, TextMeshPro label) => Draw.Remove(label);

    private static string Text(VRRig rig, float distance) =>
        string.Join("\n", TagLine.Shown.Select(line => line.Show(rig, distance)).Where(text => text != null));
}

/// <summary>One line above everyone's head. Every line works by itself, and they stack on one label.</summary>
internal sealed class TagLine : Mod
{
    /// <summary>The lines that are on, top one first.</summary>
    public static readonly List<TagLine> Shown = new();

    public static readonly AccessTools.FieldRef<VRRig, int> Fps = AccessTools.FieldRefAccess<VRRig, int>("fps");
    private static readonly NameTags Labels = new();

    private readonly Func<VRRig, float, string> text;
    private readonly bool red;
    private readonly int place;
    private readonly Action begin;

    public TagLine(string name, string tip, int place, Func<VRRig, float, string> text, Action begin = null, bool red = false)
    {
        Name = name;
        Tip = tip;
        this.text = text;
        this.red = red;
        this.place = place;
        this.begin = begin;
    }

    /// <summary>Null when there is nothing to show. Colors in names work; other tags could hide or cover things.</summary>
    public string Show(VRRig rig, float distance)
    {
        string line = text(rig, distance);
        if (string.IsNullOrEmpty(line)) return null;
        if (red) return "<color=red>" + line + "</color>";
        return Regex.Replace(line, "<(?!/?color)", "<\u200B", RegexOptions.IgnoreCase) + "</color>";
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
        return properties != null && properties.TryGetValue("platform", out object value) && value != null ? "Platform: " + value : null;
    }
}

internal static class RareCosmetics
{
    private static readonly AccessTools.FieldRef<VRRig, HashSet<string>> OwnedBy =
        AccessTools.FieldRefAccess<VRRig, HashSet<string>>("_playerOwnedCosmetics");

    private static readonly Dictionary<string, string> Known = new()
    {
        ["LBAAK."] = "Dev stick", ["LBANI."] = "AA BADGE", ["LMAPY."] = "Forest guide", ["LBADE."] = "Finger painter",
        ["LBAGS."] = "illustrator", ["LMAYQ."] = "Golden gorilla ticket", ["LBARJ."] = "COMMUNITY RIBBON",
        ["LBASS."] = "PARTY ILLUSTRATOR BADGE", ["LMAJA."] = "GT MONKE PLUSH", ["LMAYT."] = "LAVA MONKE DOUGHBOI",
        ["LMBAO."] = "Gorillacon golden phone"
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

/// <summary>Names everyone who has something rare, once each.</summary>
internal sealed class RareAlert : Mod
{
    private readonly HashSet<string> told = new();
    private float next;

    public RareAlert() { Name = "Cosmetic Notifier"; Tip = "Says when someone has a rare cosmetic"; }

    public override void Tick()
    {
        // The game asks its server who owns what, so an answer can come long after someone joined.
        if (Time.time < next) return;
        next = Time.time + 1f;
        foreach (VRRig rig in Game.Others())
        {
            string rares = string.Join(", ", RareCosmetics.Owned(rig));
            if (rares.Length > 0 && told.Add(rig.Creator.UserId)) Toasts.Show(rig.Creator.NickName, rares);
        }
    }

    public override void Disable() => told.Clear();
}
