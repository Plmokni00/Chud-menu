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
        yield return new TagLine("Cosmetic Name Tags", "Shows rare cosmetics above players", 5, rig => string.Join(", ", RareCosmetics.Owned(rig)), red: true);
        yield return new TagLine("ID Name Tags", "Shows player IDs above players", 4, rig => rig.Creator.UserId);
        yield return new TagLine("Platform Name Tags", "Shows what players play on", 3, rig => TagLine.Platform(rig));
        yield return new TagLine("Name Tags", "Shows names above players", 2, rig => rig.Creator.NickName);
        yield return new TagLine("FPS Name Tags", "Shows players' FPS above them", 1, rig => TagLine.Fps(rig) + " FPS");
        yield return new TagLine("ARS Nametags", "Shows who is on the ARS list", 0, rig => AutoReport.Has(rig.Creator.UserId) ? "ARS" : null, AutoReport.Load, true);
        yield return new Tracers();
        yield return new Boxes();
        yield return new Skeletons();
        yield return new Voices();
        yield return new ThirdPerson();
        yield return new RareAlert();
        yield return new Chams();
        yield return new Choice
        {
            Name = "Time of Day", Tip = "Changes the time of day",
            Options = new[] { "Normal", "Night", "Dawn", "Day", "Evening" }, Changed = Sky.SetTime
        };
        yield return new Choice
        {
            Name = "Weather", Tip = "Changes the weather", Options = new[] { "Normal", "Clear", "Rain" }, Changed = Sky.SetWeather
        };
    }
}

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
    public Tracers() { Name = "Tracers"; Tip = "Draws lines to every player"; }

    protected override LineRenderer Make(VRRig rig) => Draw.Line("Tracer", 0.01f, true);

    protected override void Update(VRRig rig, LineRenderer line)
    {
        Color color = Game.ColorOf(rig);
        color.a = 0.3f;
        Draw.Tint(line, color);
        Vector3 from = Controls.Aim.Palm.position, to = rig.transform.position;
        line.startWidth = 0.01f * Game.Scale;
        line.endWidth = Mathf.Max(0.01f * Game.Scale, Mathf.Min(0.01f, Vector3.Distance(from, to) * 0.001f));
        line.SetPosition(0, from);
        line.SetPosition(1, to);
    }

    protected override void Remove(VRRig rig, LineRenderer line) => Draw.Remove(line);
}

internal sealed class Voices : PerPlayer<Voices.Bubble>
{
    public sealed class Bubble
    {
        public GameObject Root;
        public GorillaSpeakerLoudness Voice;
        public float Until, Loud;
    }

    private static Material bubble, icon;

    public Voices() { Name = "Voice ESP"; Tip = "Shows who is talking"; }

    protected override Bubble Make(VRRig rig)
    {
        if (bubble == null) bubble = Draw.Picture("voice bubble.png", new Color(0f, 0f, 0f, 0.72f));
        if (icon == null) icon = Draw.Picture("voice icon.png", Color.white);
        bubble.renderQueue = 4000;
        icon.renderQueue = 4001;
        var root = new GameObject("Voice");
        Sheet(root, bubble);
        Sheet(root, icon);
        return new Bubble { Root = root, Voice = rig.GetComponent<GorillaSpeakerLoudness>() };
    }

    private static void Sheet(GameObject root, Material material)
    {
        GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(sheet.GetComponent<Collider>());
        sheet.GetComponent<Renderer>().sharedMaterial = material;
        sheet.transform.SetParent(root.transform, false);
        sheet.transform.localPosition = Vector3.up * 0.5f;
    }

    protected override void Update(VRRig rig, Bubble made)
    {
        if (made.Voice != null && made.Voice.IsSpeaking) made.Until = Time.time + 0.25f;
        bool talking = Time.time < made.Until;
        made.Root.SetActive(talking);
        if (!talking) return;
        made.Loud = Mathf.Lerp(made.Loud, made.Voice.LoudnessNormalized, 1f - Mathf.Exp(-14f * Time.deltaTime));
        Camera screen = Controls.IsVr ? null : Controls.FlatCamera;
        Vector3 at = Game.HeadOf(rig) + rig.transform.up * 0.28f * rig.scaleFactor;
        Vector3 away = at - (screen != null ? screen.transform.position : Game.Head.position);
        made.Root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(away, Vector3.up));
        made.Root.transform.localScale = Vector3.one * 0.17f * (1f + 0.35f * made.Loud) * rig.scaleFactor * Mathf.Max(1f, away.magnitude / 20f);
    }

    protected override void Remove(VRRig rig, Bubble made) => Object.Destroy(made.Root);
}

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
    public Boxes() { Name = "2D Box ESP"; Tip = "Draws a box around every player"; }

    protected override Wires Make(VRRig rig) => new("Box", 4, 0.064f);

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

    private static readonly (int From, int To)[] Links =
    {
        (4, 3), (5, 4), (19, 18), (20, 19), (3, 18), (21, 20), (22, 21), (25, 21), (29, 21), (31, 29),
        (27, 25), (24, 22), (6, 5), (7, 6), (10, 6), (14, 6), (16, 14), (12, 10), (9, 7)
    };

    private static readonly string[] Fingers = { "thumb.03.", "f_index.02.", "f_middle.02." };

    public Skeletons() { Name = "Skeleton ESP"; Tip = "Shows every player's skeleton"; }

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
        return new Body { Bones = bones, Lines = new Wires("Skeleton", bones.Count + 1, 0.025f) };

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

    public Chams() { Name = "Chams"; Tip = "Lets you see players through walls"; }

    protected override Look Make(VRRig rig) => new();

    protected override void Update(VRRig rig, Look look)
    {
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
        Face(label, Game.HeadOf(rig) + rig.transform.up * 0.49f * rig.scaleFactor, rig.scaleFactor);
        if (!refresh) return;
        label.color = Game.Visible(rig.playerColor);
        label.text = Text(rig);
    }

    public static void Face(TextMeshPro label, Vector3 at, float size)
    {
        Camera screen = Controls.IsVr ? null : Controls.FlatCamera;
        Vector3 away = at - (screen != null ? screen.transform.position : Game.Head.position);
        label.transform.position = at;
        label.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        label.transform.localScale = Vector3.one * 0.001f * size * Mathf.Max(1f, away.magnitude / 12f);
    }

    protected override void Remove(VRRig rig, TextMeshPro label) => Draw.Remove(label);

    private static string Text(VRRig rig) =>
        string.Join("\n", TagLine.Shown.Select(line => line.Show(rig)).Where(text => text != null));
}

internal sealed class TagLine : Mod
{
    public static readonly List<TagLine> Shown = new();

    public static readonly AccessTools.FieldRef<VRRig, int> Fps = AccessTools.FieldRefAccess<VRRig, int>("fps");
    private static readonly NameTags Labels = new();

    private readonly Func<VRRig, string> text;
    private readonly bool red;
    private readonly int place;
    private readonly Action begin;

    public TagLine(string name, string tip, int place, Func<VRRig, string> text, Action begin = null, bool red = false)
    {
        Name = name;
        Tip = tip;
        this.text = text;
        this.red = red;
        this.place = place;
        this.begin = begin;
    }

    public string Show(VRRig rig)
    {
        string line = text(rig);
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

    public ThirdPerson() { Name = "3rd Person"; Tip = "Press X to switch to third person"; Remembered = false; }

    public override void Enable() => behind = true;

    public override void LateTick()
    {
        if (Controls.Off.PrimaryDown) behind = !behind;
        if (camera == null)
        {
            camera = new GameObject("Camera").AddComponent<Camera>();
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

internal sealed class RareAlert : Mod
{
    private readonly HashSet<string> told = new();
    private float next;

    public RareAlert() { Name = "Cosmetic Notifier"; Tip = "Tells you when someone has a rare cosmetic"; }

    public override void Tick()
    {
        if (Time.time < next) return;
        next = Time.time + 1f;
        List<VRRig> others = Game.Others();
        told.RemoveWhere(id => others.All(r => r.Creator.UserId != id));
        foreach (VRRig rig in others)
        {
            string rares = string.Join(", ", RareCosmetics.Owned(rig));
            if (rares.Length > 0 && told.Add(rig.Creator.UserId)) Toasts.Show(rig.Creator.NickName, rares);
        }
    }

    public override void Disable() => told.Clear();
}
