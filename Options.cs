using System;
using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chud.Mods;

/// <summary>The settings and credits tabs.</summary>
internal static class Options
{
    private static int preset;

    public static IEnumerable<Item> Items()
    {
        yield return new Choice
        {
            Name = "Menu Colors", Tip = "Changes the colors of the menu", Options = Array.ConvertAll(Theme.All, t => t.Name),
            Changed = i => Theme.Current = Theme.All[i]
        };
        yield return new Choice
        {
            Name = "Menu Layout", Tip = "New has tabs. Modern and Normal are the older menus.", Options = new[] { "New layout", "Modern layout", "Normal layout" },
            Changed = i => Layout.Style = (Style)i
        };
        yield return Safety.Switch("Toggle Menu", "Press once to open and again to close, instead of holding", false, on => MenuHost.HoldToOpen = !on);
        yield return Safety.Switch("Right Hand", "Menu on your right hand. B then means Y and A means X.", false, on => Controls.MenuOnRight = on);
        yield return Switch("PC Guns", "Right mouse aims guns and left mouse fires, without a headset", on => Controls.MouseGuns = on);
        yield return new MouseButtons();
        yield return Movement.Numbers("Menu Size", "1 is normal", 2, v => MenuHost.Size = v, 0.8f, 0.9f, 1f, 1.15f, 1.3f);
        yield return Switch("Menu Animations", "Opening, and things that slide", on => MenuHost.Animate = on);
        yield return Switch("Haptics", "A small buzz when you press", on => MenuHost.Haptics = on);
        yield return new Choice { Name = "Button Click Sound", Tip = "What pressing sounds like", Options = Clicks.Names, Changed = Clicks.Select };
        yield return Movement.Numbers("Click Volume", "1 is loudest", 2, v => Clicks.Volume = v, 0.1f, 0.25f, 0.5f, 1f);
        yield return Switch("Toggle Notifications", "The messages at the lower left", on => { Toasts.Enabled = on; if (!on) Toasts.Clear(); });
        yield return Movement.Numbers("Notification Time", "How long each one stays", 4, v => Toasts.Seconds = v, 1f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f).In("s");
        yield return new Command { Name = "Clear Notifications", Tip = "Removes the ones on screen", Run = Toasts.Clear };
        yield return Switch("Show FPS", "At the top of the menu", on => Catalog.ShowFps = on);
        yield return Switch("Show Session Time", "How long you have been playing, at the top of the menu", on => Catalog.ShowTime = on);
        yield return Switch("Custom Boards", "Chud Menu text on the stump boards", Boards.Set);
        yield return Safety.Switch("see anti cheat reports", "Shows what the anti cheat reports and for who", false, ReportLog.Set);
        yield return new Command { Name = "Turn Everything Off", Tip = "Switches off every mod, keeps your settings", Run = Catalog.AllOff };
        yield return new Choice { Name = "Preset", Tip = "Pick a slot, then save or load it", Options = new[] { "1", "2", "3" }, Changed = i => preset = i };
        yield return new Command { Name = "Save Preset", Tip = "Keeps your mods, settings and pins in this slot", Run = SavePreset };
        yield return new Command { Name = "Load Preset", Tip = "Brings this slot back", Run = LoadPreset };
        yield return new Command { Name = "Reset Everything", Tip = "Back to how it was on day one. Presets are kept.", Run = Reset };
        yield return new Command { Name = "Join Discord", Tip = "Opens in your browser", Run = () => Application.OpenURL("https://discord.gg/3kzkDTFbH7") };
        yield return new Info { Name = "About", Text = () => "Chud Menu " + Plugin.Version };
    }

    public static IEnumerable<Item> Credits()
    {
        yield return new Command { Name = "Jolyne/Sayori", Tip = "The owner. Opens their GitHub.", Run = () => Application.OpenURL("https://github.com/Plmokni00") };
        yield return new Command { Name = "Claude", Tip = "The AI i use", Run = () => Toasts.Show("Claude", "The AI i use") };
        yield return new Command { Name = "Industry", Tip = "ARS system by Industry", Run = () => Toasts.Show("Industry", "ARS system by Industry") };
    }

    private static Toggle Switch(string name, string tip, Action<bool> changed) =>
        new() { Name = name, Tip = tip, DefaultOn = true, Changed = changed };

    private static void SavePreset()
    {
        bool saved = Config.SavePreset(preset);
        Toasts.Show(saved ? "Saved preset " + (preset + 1) : "Couldn't save the preset", null, saved ? Tone.Done : Tone.Alert);
    }

    private static void LoadPreset()
    {
        int slot = preset;
        bool loaded = Config.LoadPreset(slot);
        Toasts.Show(loaded ? "Loaded preset " + (slot + 1) : "Preset " + (slot + 1) + " is empty", null, loaded ? Tone.Done : Tone.Warn);
    }

    private static void Reset()
    {
        Config.Reset();
        Toasts.Show("Everything is reset", null, Tone.Done);
    }
}

/// <summary>Holds your right hand's button presser where you click, so the game's own buttons work with a mouse.</summary>
internal sealed class MouseButtons : Mod
{
    private Vector3? rest;

    public MouseButtons() { Name = "PC Button Click"; Tip = "Click the game's own buttons with your mouse"; }

    public override void Tick()
    {
        Mouse mouse = Mouse.current;
        // The menu gets the click while it is open.
        if (Controls.IsVr || MenuHost.IsOpen || Controls.FlatCamera == null || mouse == null || !mouse.leftButton.isPressed) { Disable(); return; }
        Ray ray = Controls.FlatCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, 512f, Controls.AimMask)) return;

        Transform presser = Presser;
        if (rest == null)
        {
            rest = presser.localPosition;
            Follow(presser, false);
        }
        presser.position = hit.point;
    }

    public override void Disable()
    {
        if (rest == null) return;
        Transform presser = Presser;
        presser.localPosition = rest.Value;
        Follow(presser, true);
        rest = null;
    }

    private static Transform Presser => Game.Tagger.rightHandTriggerCollider.transform;

    private static void Follow(Transform presser, bool on)
    {
        if (presser.TryGetComponent(out TransformFollow follow)) follow.enabled = on;
    }
}
