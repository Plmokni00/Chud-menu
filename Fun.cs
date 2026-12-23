using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using HarmonyLib;
using Photon.Pun;
using Photon.Voice.Unity;
using POpusCodec.Enums;
using UnityEngine;

namespace Chud.Mods;

internal static class Fun
{
    public static float SplashDelay = 0.25f;

    public static IEnumerable<Item> Items()
    {
        foreach (Item item in Cosmetics.Items()) yield return item;
        yield return new Boop();
        yield return new Splash();
        yield return Movement.Numbers("Splash delay", "Seconds between splashes", 4, v => SplashDelay = v, 0.05f, 0.1f, 0.15f, 0.2f, 0.25f, 0.3f, 0.4f, 0.5f, 0.75f, 1f);
        yield return new Bugs("Grab all bugs", "Hold grip and they come to your hand. Grab them once first.", null);
        yield return new Bugs("Grab green bug", "Hold grip to bring green Doug. Grab him once first.", "PlumpBeetle2");
        yield return new Bugs("Grab Doug", "Hold grip to bring Doug. Grab him once first.", "PlumpBeetle");
        yield return new Bugs("Spaz bugs", "They fly back and forth between your hands", null, true);
        yield return new AirDrawing();
        yield return new Command { Name = "Clear drawing", Tip = "Wipes what you drew in the air", Run = AirDrawing.Clear };
        yield return new HandTrails();
        yield return new RainbowMonke("Rainbow monke", "Fades through every color. Others see it while you are at the stump.", () => Color.HSVToRGB(Time.time * 0.25f % 1f, 1f, 1f));
        yield return new RainbowMonke("Random color spaz", "Changes color fast. Others see it while you are at the stump.", () => UnityEngine.Random.ColorHSV(0f, 1f, 1f, 1f, 1f, 1f));
        yield return new FpsSpoof();
        yield return Movement.Numbers("Spoofed FPS", "What FPS spoofer shows", 3, v => FpsSpoof.Value = (int)v, 0f, 20f, 45f, 60f, 67f, 72f, 80f, 85f, 120f, 200f, 225f);
        yield return Safety.Switch("Random FPS", "FPS spoofer picks a new number every 3 seconds", false, on => FpsSpoof.Random = on);
        yield return new CrunchyMic();
        yield return new Command { Name = "Lowercase name", Tip = "Until you restart the game", Run = () => Rename(n => n.ToLowerInvariant()) };
        yield return new Command
        {
            Name = "AlTeRnAtInG name", Tip = "Until you restart the game",
            Run = () => Rename(n => string.Concat(n.Select((c, i) => i % 2 == 0 ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c))))
        };
        yield return new Command { Name = "Copy my ID", Tip = "Puts your player ID on the clipboard", Run = () => Copy("Your ID", PhotonNetwork.LocalPlayer?.UserId) };
        yield return new IdGun();
    }

    public static void Copy(string what, string text)
    {
        if (string.IsNullOrEmpty(text)) { Toasts.Show("Nothing to copy", null, Tone.Warn); return; }
        GUIUtility.systemCopyBuffer = text;
        Toasts.Show(what + " copied", text, Tone.Done);
    }

    private static void Rename(System.Func<string, string> change)
    {
        if (string.IsNullOrEmpty(PhotonNetwork.LocalPlayer?.NickName)) return;
        PhotonNetwork.LocalPlayer.NickName = change(PhotonNetwork.LocalPlayer.NickName);
        Game.Me.UpdateName();
        Toasts.Show("You are now", PhotonNetwork.LocalPlayer.NickName, Tone.Done);
    }
}

internal sealed class Boop : Mod
{
    private const int Sound = 84;
    private const float Volume = 0.5f;
    private bool leftNear, rightNear;

    public Boop() { Name = "Boop"; Tip = "Makes a noise when you touch someone's face"; }

    public override void Tick()
    {
        Check(Controls.Left, ref leftNear);
        Check(Controls.Right, ref rightNear);
    }

    private static void Check(Hand hand, ref bool wasNear)
    {
        Vector3 palm = hand.Palm.position;
        bool near = Game.Others().Any(r => Vector3.Distance(Game.HeadOf(r), palm) < 0.275f * r.scaleFactor);
        if (near && !wasNear)
        {
            Game.Me.PlayHandTapLocal(Sound, hand.IsLeft, Volume);
            if (Game.InRoom && Game.Tagger.myVRRig != null)
                Game.Tagger.myVRRig.SendRPC("RPC_PlayHandTap", RpcTarget.Others, Sound, hand.IsLeft, Volume);
        }
        wasNear = near;
    }
}

internal sealed class Splash : Mod
{
    private float next;

    public Splash() { Name = "Water splash"; Tip = "Hold grip to splash from that hand"; }

    public override void Tick()
    {
        Hand hand = Controls.Aim.Grip ? Controls.Aim : Controls.Off.Grip ? Controls.Off : null;
        if (hand == null || Time.time < next) return;
        next = Time.time + Fun.SplashDelay;
        const float size = 0.6f;
        Vector3 at = hand.Palm.position;
        Quaternion turn = hand.Palm.rotation;
        GameObject splash = ObjectPools.instance.Instantiate(Game.Player.waterParams.splashEffect, at, turn, size);
        if (splash != null) splash.GetComponent<WaterSplashEffect>().PlayEffect(true, false, size);
        if (Game.InRoom && Game.Tagger.myVRRig != null)
            Game.Tagger.myVRRig.SendRPC("RPC_PlaySplashEffect", RpcTarget.Others, at, turn, size, 0.5f, true, false);
    }
}

internal sealed class Bugs : Mod
{
    private readonly bool juggle;
    private readonly string skin;
    private readonly List<ThrowableBug> found = new();
    private float nextScan;

    /// <param name="skin">Which bug, by the name of its material; null for all of them.</param>
    public Bugs(string name, string tip, string skin, bool juggle = false)
    {
        Name = name;
        Tip = tip;
        Group = "bugs";
        this.skin = skin;
        this.juggle = juggle;
    }

    public override void Tick()
    {
        Hand hand = Controls.Aim.Grip ? Controls.Aim : Controls.Off.Grip ? Controls.Off : null;
        if (!juggle && hand == null) return;
        if (Time.time > nextScan)
        {
            nextScan = Time.time + 5f;
            found.Clear();
            found.AddRange(Object.FindObjectsByType<ThrowableBug>(FindObjectsSortMode.None).Where(Wanted));
        }

        for (int i = 0; i < found.Count; i++)
        {
            ThrowableBug bug = found[i];
            if (bug == null) continue;
            if (!bug.IsMyItem()) bug.WorldShareableRequestOwnership();
            // Otherwise it goes home as soon as it is far from where it lives.
            bug.maxDistanceFromOriginBeforeRespawn = bug.maxDistanceFromTargetPlayerBeforeRespawn = float.MaxValue;
            bug.transform.position = juggle
                ? Vector3.Lerp(Controls.Left.Palm.position, Controls.Right.Palm.position, (Mathf.Sin(Time.time * 6f + i * 2f) + 1f) / 2f)
                : hand.Palm.position;
        }
    }

    private bool Wanted(ThrowableBug bug)
    {
        if (bug.name != "Floating Bug Holdable") return false;
        if (skin == null) return true;
        Transform model = bug.transform.Find("model/PlumpBeetle");
        if (model == null || !model.TryGetComponent(out Renderer renderer) || renderer.sharedMaterial == null) return false;
        // The green one's name starts with the other one's, so compare the number too.
        bool green = renderer.sharedMaterial.name.Contains("PlumpBeetle2");
        return green == (skin == "PlumpBeetle2");
    }
}

internal sealed class AirDrawing : Mod
{
    private const int MaxLines = 200;
    private static readonly List<LineRenderer> Lines = new();
    private LineRenderer current;

    public AirDrawing() { Name = "Draw in the air"; Tip = "Hold trigger to draw. Only you see it."; }

    public static void Clear()
    {
        foreach (LineRenderer line in Lines) Draw.Remove(line);
        Lines.Clear();
    }

    public override void Tick()
    {
        if (!Controls.Aim.Trigger || MenuHost.IsOpen) { current = null; return; }
        Vector3 at = Controls.Aim.Palm.position;
        if (current == null)
        {
            if (Lines.Count >= MaxLines) { Draw.Remove(Lines[0]); Lines.RemoveAt(0); }
            current = Draw.Line("Chud drawing", 0.02f * Game.Scale, false, 1);
            Draw.Tint(current, Theme.Current.Accent.ToColor());
            current.SetPosition(0, at);
            Lines.Add(current);
        }
        else if (Vector3.Distance(current.GetPosition(current.positionCount - 1), at) > 0.015f * Game.Scale)
        {
            current.positionCount++;
            current.SetPosition(current.positionCount - 1, at);
        }
    }

    public override void Disable()
    {
        current = null;
        Clear();
    }
}

internal sealed class HandTrails : Mod
{
    private TrailRenderer left, right;

    public HandTrails() { Name = "Hand trails"; Tip = "Ribbons behind your hands. Only you see them."; }

    public override void LateTick()
    {
        Follow(ref left, Controls.Left);
        Follow(ref right, Controls.Right);
    }

    private static void Follow(ref TrailRenderer trail, Hand hand)
    {
        if (trail == null)
        {
            trail = new GameObject("Chud trail").AddComponent<TrailRenderer>();
            trail.transform.position = hand.Palm.position;
            trail.time = 0.5f;
            trail.startWidth = 0.05f;
            trail.endWidth = 0f;
        }
        trail.sharedMaterial = Draw.Material(Theme.Current.Accent);
        trail.transform.position = hand.Palm.position;
    }

    public override void Disable()
    {
        if (left != null) Object.Destroy(left.gameObject);
        if (right != null) Object.Destroy(right.gameObject);
    }
}

internal sealed class RainbowMonke : Mod
{
    private readonly System.Func<Color> pick;
    private float next;
    private Color original;

    public RainbowMonke(string name, string tip, System.Func<Color> pick)
    {
        Name = name;
        Tip = tip;
        Group = "color";
        this.pick = pick;
    }

    public override void Enable() => original = Game.Me.playerColor;

    public override void Tick()
    {
        if (Time.time < next) return;
        next = Time.time + 0.2f;
        Paint(pick());
    }

    public override void Disable() => Paint(original);

    private static void Paint(Color color)
    {
        Game.Me.InitializeNoobMaterialLocal(color.r, color.g, color.b);
        if (Game.InRoom && Game.Tagger.myVRRig != null)
            Game.Tagger.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.Others, color.r, color.g, color.b);
    }
}

/// <summary>Shows other players an FPS number of your choice.</summary>
internal sealed class FpsSpoof : Mod
{
    private const int SteadyBelow = 67;

    public static int Value = 60;
    public static bool Random;

    private static bool active;
    private static int shown;
    private float peak, reroll;

    public FpsSpoof() { Name = "FPS spoofer"; Tip = "Others see the number below as your FPS"; }

    public override void Enable()
    {
        active = true;
        peak = reroll = 0f;
        shown = Value;
    }

    public override void Disable() => active = false;

    public override void Tick()
    {
        if (Random)
        {
            if (Time.unscaledTime < reroll) return;
            reroll = Time.unscaledTime + 3f;
            shown = UnityEngine.Random.Range(0, 256);
            return;
        }

        // High numbers dip along with your real FPS, so they do not sit suspiciously still.
        float real = 1f / Mathf.Max(Time.smoothDeltaTime, 0.001f);
        peak = Mathf.Max(real, peak - Time.unscaledDeltaTime);
        shown = Value <= SteadyBelow ? Value : Mathf.Clamp(Mathf.RoundToInt(Value - (peak - real)), 0, Value);
    }

    [HarmonyPatch(typeof(VRRig), "PackCompetitiveData")]
    private static class Tag
    {
        private static void Postfix(VRRig __instance, ref short __result)
        {
            if (active && __instance.isLocal) __result = (short)((__result & 0xFF00) | (shown & 0xFF));
        }
    }

    [HarmonyPatch(typeof(GTPlayerStats), "GetPackedValues")]
    private static class Stats
    {
        private static void Postfix(ref long __result)
        {
            if (active) __result = (__result & ~(0xFFFFL << 16)) | ((long)shown << 16);
        }
    }
}

internal sealed class CrunchyMic : Mod
{
    private SamplingRate rate;
    private int bitrate;
    private Recorder changed;

    public CrunchyMic() { Name = "Bitcrunch mic"; Tip = "Makes you sound like a drive-through"; }

    public override void Tick()
    {
        // The recorder is replaced when you change rooms, so keep an eye on it.
        Recorder mic = Game.Tagger.myRecorder;
        if (mic == null || mic == changed) return;
        rate = mic.SamplingRate;
        bitrate = mic.Bitrate;
        changed = mic;
        Set(SamplingRate.Sampling08000, 8000);
    }

    public override void Disable()
    {
        if (changed != null) Set(rate, bitrate);
        changed = null;
    }

    private void Set(SamplingRate newRate, int newBitrate)
    {
        changed.SamplingRate = newRate;
        changed.Bitrate = newBitrate;
        changed.RestartRecording(true);
    }
}

internal sealed class IdGun : Gun
{
    public IdGun() { Name = "ID gun"; Tip = "Shoot someone to copy their player ID"; }

    protected override void Fire(VRRig rig)
    {
        if (rig != null) Fun.Copy(rig.Creator.NickName + "'s ID", rig.Creator.UserId);
    }
}
