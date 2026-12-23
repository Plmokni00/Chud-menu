using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaNetworking;
using GorillaTagScripts;
using HarmonyLib;
using PlayFab.CloudScriptModels;
using PlayFab.Json;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Mods;

internal static class Safety
{
    public static float ReportRange = 0.7f;

    public static IEnumerable<Item> Items()
    {
        yield return Switch("Allow mods in public", "Risky. When off, mods others can notice pause in public rooms.", false, on => Catalog.AllowInPublic = on);
        yield return new AntiReport();
        yield return Movement.Numbers("Anti report range", "How close a hand has to get, in metres", 3, v => ReportRange = v, 0.25f, 0.35f, 0.5f, 0.7f, 1f, 1.25f, 1.5f, 2f);
        yield return Switch("Anti name ban", "Skips the name check. Other players' games still report bad names.", false, on => NameBan.Off = on);
        yield return Switch("See anti cheat reports", "Shows what the anti cheat reports and for who", false, ReportLog.Set);
        yield return new AutoReport();
        yield return Switch("Anti AFK", "Stay in the room while you are away", false, on => PhotonNetworkController.Instance.disableAFKKick = on);
        yield return Switch("Anti guardian grab", "Guardians cannot grab or throw you", false, on => Patches.Shove.Off = on);
        yield return Switch("Disable quit box", "Falling out of the map does not close the game", false, on => Patches.QuitBoxHook.Off = on);
        yield return Switch("Block jman sounds", "Silences them for you", false, on => Patches.HandTapHook.Off = on);
        yield return new HideBlocks();
    }

    public static Toggle Switch(string name, string tip, bool on, Action<bool> changed) =>
        new() { Name = name, Tip = tip, DefaultOn = on, Changed = changed };
}

/// <summary>Leaves the room when a hand gets near your report button.</summary>
internal sealed class AntiReport : Mod
{
    private GameObject zone;
    private float next;

    public AntiReport() { Name = "Anti report"; Tip = "Leaves when someone reaches for your report button"; DefaultOn = true; }

    public override void LateTick()
    {
        GorillaPlayerScoreboardLine mine = !Game.InRoom ? null : GorillaScoreboardTotalUpdater.allScoreboardLines
            .Find(l => l != null && l.linePlayer != null && l.linePlayer.IsLocal && l.reportButton != null);
        if (zone == null)
        {
            zone = Draw.Ball("Chud report zone", 1f);
            zone.GetComponent<Renderer>().sharedMaterial = new Material(Draw.SeeThrough) { color = new Color(1f, 0f, 0f, 0.25f) };
        }

        zone.SetActive(mine != null);
        if (mine == null) return;
        zone.transform.position = mine.reportButton.transform.position;
        zone.transform.localScale = Vector3.one * Safety.ReportRange * 2f;
        if (Time.time < next) return;

        // There can be a scoreboard in every map, so all of your lines count.
        foreach (GorillaPlayerScoreboardLine line in GorillaScoreboardTotalUpdater.allScoreboardLines)
        {
            if (line == null || line.linePlayer == null || !line.linePlayer.IsLocal || line.reportButton == null) continue;
            Vector3 button = line.reportButton.transform.position;
            VRRig near = Game.Others().Find(r =>
                Vector3.Distance(r.rightHandTransform.position, button) < Safety.ReportRange ||
                Vector3.Distance(r.leftHandTransform.position, button) < Safety.ReportRange);
            if (near == null) continue;
            next = Time.time + 1f;
            Toasts.Show(near.Creator.NickName, "Tried to report you, so you left", Tone.Alert);
            RoomMods.Leave();
            return;
        }
    }

    public override void Disable()
    {
        if (zone != null) Object.Destroy(zone);
        zone = null;
    }
}

internal static class NameBan
{
    public static bool Off;

    [HarmonyPatch(typeof(GorillaComputer), "CheckAutoBanListForName")]
    private static class List
    {
        private static bool Prefix(ref bool __result)
        {
            if (Off) __result = true;
            return !Off;
        }
    }

    [HarmonyPatch(typeof(GorillaServer), "CheckForBadName")]
    private static class Server
    {
        private static bool Prefix(Action<ExecuteFunctionResult> successCallback)
        {
            if (!Off) return true;
            var answer = new JsonObject();
            answer.Add("result", 0);
            Log.Try("Name check", () => successCallback?.Invoke(new ExecuteFunctionResult { FunctionResult = answer }));
            return false;
        }
    }
}

internal static class ReportLog
{
    private static readonly Dictionary<string, int> Counts = new();
    private static bool on;

    public static void Set(bool show)
    {
        on = show;
        Counts.Clear();
    }

    [HarmonyPatch(typeof(MonkeAgent), "SendReport")]
    private static class Hook
    {
        private static void Postfix(string susReason, string susNick)
        {
            if (!on || string.IsNullOrEmpty(susReason) || string.IsNullOrEmpty(susNick)) return;
            string key = susNick + ": " + susReason;
            Counts.TryGetValue(key, out int count);
            Counts[key] = ++count;
            Toasts.Show(key, "Anti cheat report", Tone.Alert, count > 1 ? "x" + count : null);
        }
    }
}

/// <summary>ARS: reports players who are on the shared list by Industry.</summary>
internal sealed class AutoReport : Mod
{
    private const string Url = "https://raw.githubusercontent.com/AutoReportSystem/ARSPlayerIDs/refs/heads/main/Player%20Ids.txt";

    private static HashSet<string> listed;
    private static bool loading;

    private readonly Dictionary<string, float> due = new();

    public AutoReport() { Name = "ARS"; Tip = "Auto-report system"; }

    public static bool Has(string id) => listed != null && id != null && listed.Contains(id);

    public static void Load()
    {
        if (listed != null || loading) return;
        loading = true;
        Soundboard.LoadText(Url, text =>
        {
            loading = false;
            if (text == null) { Toasts.Show("ARS", "Couldn't load the player list", Tone.Alert); return; }
            listed = new HashSet<string>(text.Split(',').Select(id => id.Trim()).Where(id => id.Length > 0));
        });
    }

    public override void Enable()
    {
        due.Clear();
        Load();
    }

    public override void Tick()
    {
        if (!Game.InRoom) { due.Clear(); return; }
        foreach (VRRig rig in Game.Others())
        {
            string id = rig.Creator.UserId;
            if (!Has(id)) continue;
            if (!due.TryGetValue(id, out float when)) { due[id] = Time.time + UnityEngine.Random.Range(2.5f, 10f); continue; }
            if (Time.time < when) continue;
            due[id] = float.MaxValue;
            Toasts.Show(rig.Creator.NickName + " is on ARS", "On the auto-report list", Tone.Alert);
            Game.LinesFor(rig).FirstOrDefault()?.PressButton(true, GorillaPlayerLineButton.ButtonType.Toxicity);
        }
    }
}

/// <summary>Stops drawing Monke Blocks builds, which can be big enough to freeze the game.</summary>
internal sealed class HideBlocks : Mod
{
    private readonly List<GameObject> hidden = new();
    private float next;

    public HideBlocks() { Name = "Hide block builds"; Tip = "For builds that lag or crash your game"; }

    public override void Tick()
    {
        if (Time.time < next) return;
        next = Time.time + 1f;
        if (!BuilderTable.TryGetBuilderTableForZone(BuilderTable.BUILDER_ZONE, out BuilderTable table) || table.pieces == null) return;
        if (table.builderRenderer != null) table.builderRenderer.Show(false);
        foreach (BuilderPiece piece in table.pieces.ToArray())
        {
            if (piece == null || piece.isBuiltIntoTable || !piece.gameObject.activeSelf) continue;
            piece.gameObject.SetActive(false);
            hidden.Add(piece.gameObject);
        }
    }

    public override void Disable()
    {
        foreach (GameObject piece in hidden)
            if (piece != null) piece.SetActive(true);
        hidden.Clear();
        if (BuilderTable.TryGetBuilderTableForZone(BuilderTable.BUILDER_ZONE, out BuilderTable table) && table.builderRenderer != null)
            table.builderRenderer.Show(true);
    }
}
