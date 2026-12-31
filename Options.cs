using System;
using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chud.Mods;

internal static class Options
{
    public static IEnumerable<Item> Items()
    {
        yield return new Choice
        {
            Name = "Menu Colors", Tip = "Changes the menu's colors", Options = Array.ConvertAll(Theme.All, t => t.Name),
            Changed = i => Theme.Current = Theme.All[i]
        };
        yield return Movement.Numbers("Fly Speed", "Changes how fast you fly", 6, v => Movement.FlySpeed = v, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f, 17f, 18f, 19f, 20f);
        yield return Movement.Numbers("WASD Sense", "Changes your mouse speed in WASD Fly", 4, v => KeyboardFly.Sense = v, 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f);
        yield return new Choice
        {
            Name = "Speed Boost Settings", Tip = "Changes how strong Speed Boost is", Default = 1,
            Options = new[] { "Normal", "Slightly Fast", "Fast", "Faster", "Much Faster", "Very Fast", "Extremely Fast", "Incredibly Fast", "Unbelievably Fast", "Maximum" },
            Changed = i => SpeedBoost.Level = i
        };
        yield return Movement.Named("Pull Power", "Changes how much you pull", 2, v => Pull.Amount = v,
            ("Slightly Weak", 0.15f), ("Normal", 0.25f), ("Slightly Strong", 0.4f), ("Strong", 0.5f), ("Stronger", 0.75f),
            ("Much Stronger", 1f), ("Very Strong", 1.5f), ("Extremely Strong", 2f), ("Maximum", 2.5f));
        yield return Movement.Numbers("Notification Time", "Changes how long notifications stay up", 4, v => Toasts.Seconds = v, 1f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f).In("s");
        yield return Movement.Named("Tag Aura Range", "Changes how far Tag Aura reaches", 4, v => TagMods.AuraRange = v,
            ("Off", 0f), ("0.5m", 0.5f), ("1m", 1f), ("1.5m", 1.5f), ("2m", 2f), ("2.5m", 2.5f), ("3m", 3f), ("4m", 4f));
        yield return Movement.Numbers("Anti Report Range", "Changes how far Anti Report reaches", 3, v => Safety.ReportRange = v, 0.25f, 0.35f, 0.5f, 0.7f, 1f, 1.25f, 1.5f, 2f).In("m");
        yield return Movement.Numbers("Water Splash Speed", "Changes how fast you splash", 4, v => Fun.SplashDelay = v, 0.05f, 0.1f, 0.15f, 0.2f, 0.25f, 0.3f, 0.4f, 0.5f, 0.75f, 1f).In("s");
        yield return Movement.Named("Controller Predictions Settings", "Changes how strong Controller Predictions is", 0, v => HandLead.Amount = v,
            ("Low", 0.00625f), ("Normal", 0.0125f), ("High", 0.025f), ("Extreme", 0.05f));
        yield return Movement.Numbers("FPS Spoofer Settings", "Changes the FPS that FPS Spoofer shows", 3, v => FpsSpoof.Value = (int)v, 0f, 20f, 45f, 60f, 67f, 72f, 80f, 85f, 120f, 200f, 225f);
        yield return Safety.Switch("Random FPS", "Makes FPS Spoofer show random numbers", false, on => FpsSpoof.Random = on);
        yield return new Choice { Name = "Button Click Sound", Tip = "Changes the button sound", Options = Clicks.Names, Changed = Clicks.Select };
        yield return new Choice
        {
            Name = "Menu Layout", Tip = "Changes how the menu on your hand looks", Options = new[] { "Tiles", "Slim", "Classic", "Frame" },
            Changed = i => Layout.Style = (Style)i
        };
        yield return Switch("Menu Animations", "Turns the menu's animations on or off", on => MenuHost.Animate = on);
        yield return Safety.Switch("Toggle Menu", "Press once to open the menu and again to close it", false, on => MenuHost.HoldToOpen = !on);
        yield return Safety.Switch("Right Hand", "Puts the menu on your right hand", false, on => Controls.MenuOnRight = on);
        yield return Switch("Show FPS", "Shows your FPS on the menu", on => Catalog.ShowFps = on);
        yield return Switch("Show Session Time", "Shows how long you have been playing", on => Catalog.ShowTime = on);
        yield return Safety.Switch("No Mouse Lock", "Keeps your mouse free in WASD Fly", false, on => KeyboardFly.FreeMouse = on);
        yield return Switch("PC Guns", "Lets you use guns with your mouse", on => Controls.MouseGuns = on);
        yield return new MouseButtons();
        yield return Switch("Toggle Notifications", "Turns notifications on or off", on => { Toasts.Enabled = on; if (!on) Toasts.Clear(); });
        yield return new Command { Name = "Clear Notifications", Tip = "Clears the notifications on screen", Run = Toasts.Clear };
        yield return Switch("Custom Boards", "Puts Chud Menu text on the stump boards", Boards.Set);
        yield return Safety.Switch("see anti cheat reports", "Shows you anti cheat reports", false, ReportLog.Set);
        yield return Movement.Named("Menu Size", "Changes how big the menu is", 1, v => MenuHost.Size = v, ("0.9", 0.8f), ("1", 0.9f), ("1.1", 1f), ("1.25", 1.15f), ("1.4", 1.3f));
        yield return Switch("Haptics", "Vibrates when you press a button", on => MenuHost.Haptics = on);
        yield return Movement.Numbers("Click Volume", "Changes how loud the button sound is", 2, v => Clicks.Volume = v, 0.1f, 0.25f, 0.5f, 1f);
        yield return new Info { Name = "About", Text = () => "Chud Menu " + Plugin.Version };
        string build = BuildSettings();
        yield return new Info { Name = "Build Settings", Text = () => build };
    }

    private static string BuildSettings()
    {
        using var file = new System.IO.StreamReader(typeof(Options).Assembly.GetManifestResourceStream("build settings.txt"));
        return file.ReadToEnd().Trim().Replace("\r", "").Replace("\n", ", ");
    }

    public static IEnumerable<Item> Credits()
    {
        yield return new Command { Name = "Jolyne/Sayori", Tip = "The owner. Opens their GitHub.", Run = () => Application.OpenURL("https://github.com/Plmokni00") };
        yield return new Command { Name = "Claude", Tip = "The AI i use", Run = () => Toasts.Show("Claude", "The AI i use") };
        yield return new Command { Name = "Industry", Tip = "ARS system by Industry", Run = () => Toasts.Show("Industry", "ARS system by Industry") };
    }

    private static Toggle Switch(string name, string tip, Action<bool> changed) =>
        new() { Name = name, Tip = tip, DefaultOn = true, Changed = changed };
}

internal sealed class MouseButtons : Mod
{
    private Vector3? rest;

    public MouseButtons() { Name = "PC Button Click"; Tip = "Lets you click the game's buttons with your mouse"; }

    public override void Tick()
    {
        Mouse mouse = Mouse.current;
        if (Controls.IsVr || MenuHost.IsOpen || Controls.FlatCamera == null || mouse == null || !mouse.leftButton.isPressed) { Disable(); return; }
        Ray ray = Controls.MouseRay;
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
