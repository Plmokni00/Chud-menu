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
        yield return Movement.Numbers("Fly Speed", "For every kind of flying", 6, v => Movement.FlySpeed = v, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f, 17f, 18f, 19f, 20f);
        yield return Movement.Numbers("WASD Sense", "Mouse speed for WASD Fly", 4, v => KeyboardFly.Sense = v, 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f);
        yield return new Choice
        {
            Name = "Speed Boost Settings", Tip = "Even Maximum stays under what the game reports", Default = 1,
            Options = new[] { "Normal", "Slightly Fast", "Fast", "Faster", "Much Faster", "Very Fast", "Extremely Fast", "Incredibly Fast", "Unbelievably Fast", "Maximum" },
            Changed = i => SpeedBoost.Level = i
        };
        yield return Movement.Named("Pull Power", "How far each Pull Mod step goes", 2, v => Pull.Amount = v,
            ("Slightly Weak", 0.15f), ("Normal", 0.25f), ("Slightly Strong", 0.4f), ("Strong", 0.5f), ("Stronger", 0.75f),
            ("Much Stronger", 1f), ("Very Strong", 1.5f), ("Extremely Strong", 2f), ("Maximum", 2.5f));
        yield return Movement.Numbers("Notification Time", "How long each one stays", 4, v => Toasts.Seconds = v, 1f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f).In("s");
        yield return Movement.Named("Tag Aura Range", "The game reports tags from over 6m, so this stops at 4m", 4, v => TagMods.AuraRange = v,
            ("Off", 0f), ("0.5m", 0.5f), ("1m", 1f), ("1.5m", 1.5f), ("2m", 2f), ("2.5m", 2.5f), ("3m", 3f), ("4m", 4f));
        yield return Movement.Numbers("Anti Report Range", "How close a hand has to get", 3, v => Safety.ReportRange = v, 0.25f, 0.35f, 0.5f, 0.7f, 1f, 1.25f, 1.5f, 2f).In("m");
        yield return Movement.Numbers("Water Splash Speed", "Time between splashes", 4, v => Fun.SplashDelay = v, 0.05f, 0.1f, 0.15f, 0.2f, 0.25f, 0.3f, 0.4f, 0.5f, 0.75f, 1f).In("s");
        yield return Movement.Named("Controller Predictions Settings", "How far ahead your hands go", 0, v => HandLead.Amount = v,
            ("Low", 0.00625f), ("Normal", 0.0125f), ("High", 0.025f), ("Extreme", 0.05f));
        yield return Movement.Numbers("FPS Spoofer Settings", "What FPS Spoofer shows", 3, v => FpsSpoof.Value = (int)v, 0f, 20f, 45f, 60f, 67f, 72f, 80f, 85f, 120f, 200f, 225f);
        yield return Safety.Switch("Random FPS", "FPS Spoofer picks a new number every 3 seconds", false, on => FpsSpoof.Random = on);
        yield return new Choice { Name = "Button Click Sound", Tip = "What pressing sounds like", Options = Clicks.Names, Changed = Clicks.Select };
        yield return new Choice
        {
            Name = "Menu Layout", Tip = "Handheld is the newest. Slim and Classic are the older menus.", Options = new[] { "Tiles", "Slim", "Classic", "Handheld" },
            Changed = i => Layout.Style = (Style)i
        };
        yield return Switch("Menu Animations", "Unfolding, buttons popping up, the moving gradient, and notifications sliding in", on => MenuHost.Animate = on);
        yield return Safety.Switch("Toggle Menu", "Press once to open and again to close, instead of holding", false, on => MenuHost.HoldToOpen = !on);
        yield return Safety.Switch("Right Hand", "Menu on your right hand. B then means Y and A means X.", false, on => Controls.MenuOnRight = on);
        yield return Switch("Show FPS", "At the top of the menu", on => Catalog.ShowFps = on);
        yield return Switch("Show Session Time", "How long you have been playing, at the top of the menu", on => Catalog.ShowTime = on);
        yield return Safety.Switch("No Mouse Lock", "WASD Fly leaves your mouse free while you look around", false, on => KeyboardFly.FreeMouse = on);
        yield return Switch("PC Guns", "Right mouse aims guns and left mouse fires, without a headset", on => Controls.MouseGuns = on);
        yield return new MouseButtons();
        yield return Switch("Toggle Notifications", "The messages at the lower left", on => { Toasts.Enabled = on; if (!on) Toasts.Clear(); });
        yield return new Command { Name = "Clear Notifications", Tip = "Removes the ones on screen", Run = Toasts.Clear };
        yield return Switch("Custom Boards", "Chud Menu text on the stump boards", Boards.Set);
        yield return Safety.Switch("see anti cheat reports", "Shows what the anti cheat reports and for who", false, ReportLog.Set);
        yield return Movement.Numbers("Menu Size", "1 is normal", 2, v => MenuHost.Size = v, 0.8f, 0.9f, 1f, 1.15f, 1.3f);
        yield return Switch("Haptics", "A small buzz when you press", on => MenuHost.Haptics = on);
        yield return Movement.Numbers("Click Volume", "1 is loudest", 2, v => Clicks.Volume = v, 0.1f, 0.25f, 0.5f, 1f);
        yield return new Command { Name = "Turn Everything Off", Tip = "Switches off every mod, keeps your settings", Run = Catalog.AllOff };
        yield return new Choice { Name = "Preset", Tip = "Pick a slot, then save or load it", Options = new[] { "1", "2", "3" }, Changed = i => preset = i };
        yield return new Command { Name = "Save Preset", Tip = "Keeps your mods and settings in this slot", Run = SavePreset };
        yield return new Command { Name = "Load Preset", Tip = "Brings this slot back", Run = LoadPreset };
        yield return new Command { Name = "Reset Everything", Tip = "Back to how it was on day one. Presets are kept.", Run = Reset };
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
