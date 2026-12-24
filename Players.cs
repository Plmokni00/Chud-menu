using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal static class Players
{
    public static void Open() => Catalog.Open("Players", Everyone);

    private static List<Item> Everyone()
    {
        var items = new List<Item>();
        foreach (VRRig rig in Game.Others().OrderBy(r => r.Creator.ActorNumber))
        {
            int number = rig.Creator.ActorNumber;
            string name = string.IsNullOrWhiteSpace(rig.Creator.NickName) ? "Player " + number : rig.Creator.NickName;
            if (items.Any(i => i.Name == name)) name += " (" + number + ")";
            items.Add(new Command { Name = name, Tip = "Teleport, mute, copy their ID and more", Run = () => Catalog.Open(name, () => About(number)) });
        }

        if (items.Count == 0) items.Add(Line("Nobody", () => Game.InRoom ? "Nobody else is here" : "You are not in a room"));
        return items;
    }

    private static List<Item> About(int number)
    {
        VRRig rig = Game.Others().Find(r => r.Creator.ActorNumber == number);
        var back = new Command { Name = "Back to Players", Tip = "Shows everyone again", Run = Open };
        if (rig == null) return new List<Item> { back, Line("Gone", () => "They left the room") };

        string rares = string.Join(", ", RareCosmetics.Owned(rig));
        bool muted = Game.LinesFor(rig).Any(l => l.muteButton.isOn);
        return new List<Item>
        {
            back,
            new Command { Name = "Teleport to Them", Tip = "Takes you to where they are", Run = () => Game.TeleportTo(rig.transform.position + Vector3.up * 0.6f * Game.Scale) },
            new Command { Name = muted ? "Unmute" : "Mute", Tip = "Only for you", Run = () => MuteGun.Toggle(rig) },
            new Command { Name = "Copy ID", Tip = "Puts their player ID on the clipboard", Run = () => Fun.Copy(rig.Creator.NickName + "'s ID", rig.Creator.UserId) },
            Line("Platform", () => TagLine.Platform(rig) ?? "Platform: unknown"),
            Line("FPS", () => TagLine.Fps(rig) + " FPS"),
            Line("Cosmetics", () => rares == "" ? "No rare cosmetics" : rares)
        };
    }

    private static Info Line(string name, System.Func<string> text) => new() { Name = name, Text = text };
}
