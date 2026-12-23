using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Mods;
using Chud.UI;
using UnityEngine;

namespace Chud.Menu;

/// <summary>Every row in the menu, which tab it lives on, and what is switched on.</summary>
internal static class Catalog
{
    private static readonly string[] Names = { "Pinned", "Active", "Move", "Visual", "Fun", "Body", "Tag", "Master", "Room", "Safety", "Sounds", "Settings" };
    private const int PinnedTab = 0, ActiveTab = 1, SoundsTab = 10;

    private static readonly List<Item>[] Tabs = Names.Select(_ => new List<Item>()).ToArray();

    /// <summary>Everything that can be saved. Sound files are left out: they come and go with the folder.</summary>
    public static readonly List<Item> Items = new();

    public static readonly HashSet<string> Pins = new();

    private static int tab = 2, page;

    /// <summary>True while the open tab shows values that change by themselves.</summary>
    public static bool IsLive => Tabs[tab].Any(i => i is Info);

    public static void Build()
    {
        Add("Move", Movement.Items());
        Add("Visual", Visuals.Items());
        Add("Fun", Fun.Items());
        Add("Body", BodyMods.Items());
        Add("Tag", TagMods.Items());
        Add("Master", MasterMods.Items());
        Add("Room", RoomMods.Items());
        Add("Safety", Safety.Items());
        Add("Settings", Options.Items());
        RefreshSounds();
    }

    private static void Add(string name, IEnumerable<Item> items)
    {
        foreach (Item item in items)
        {
            if (Items.Any(i => i.Name == item.Name)) throw new InvalidOperationException("Two rows are called " + item.Name);
            Tabs[Array.IndexOf(Names, name)].Add(item);
            Items.Add(item);
        }
    }

    public static void RefreshSounds()
    {
        Tabs[SoundsTab].Clear();
        Tabs[SoundsTab].AddRange(Soundboard.Items());
    }

    // ---- switching ----

    public static void Set(Mod mod, bool on, bool tell = true)
    {
        if (mod.On == on) return;
        if (on)
        {
            string reason = mod.Blocked?.Invoke();
            if (reason != null)
            {
                Toasts.Show(mod.Name, reason);
                return;
            }

            if (mod.Group != null)
                foreach (Mod other in Items.OfType<Mod>().Where(m => m.On && m.Group == mod.Group).ToList()) Set(other, false, false);
        }

        mod.On = on;
        bool worked = Log.Try(mod.Name, on ? mod.Enable : mod.Disable);
        if (on && !worked) mod.On = false;
        if (tell) Toasts.Show(mod.Name, !worked ? "Something went wrong" : on ? "On" : "Off");
        Config.Changed();
        MenuHost.Redraw();
    }

    public static void AllOff()
    {
        foreach (Mod mod in Items.OfType<Mod>().Where(m => m.On && !m.DefaultOn).ToList()) Set(mod, false, false);
        Toasts.Show("Everything is off");
    }

    private static void Each(Action<Mod> step, bool checkBlocked = false)
    {
        // By index: a mod may switch itself or others off while this runs.
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i] is not Mod mod || !mod.On) continue;
            string reason = checkBlocked ? mod.Blocked?.Invoke() : null;
            if (reason != null)
            {
                Set(mod, false, false);
                Toasts.Show(mod.Name + " switched off", reason);
            }
            else if (!Log.Try(mod.Name, () => step(mod)))
            {
                Set(mod, false, false);
                Toasts.Show(mod.Name + " switched off", "It hit an error");
            }
        }
    }

    public static void Tick() => Each(m => m.Tick(), true);

    public static void LateTick() => Each(m => m.LateTick());

    /// <summary>Runs after the game has posed your gorilla.</summary>
    public static void RigTick(VRRig rig)
    {
        SpeedBoost.Apply();
        if (RigPose.Driven) RigPose.Apply(rig);
        else Each(m => m.RigTick(rig));
    }

    // ---- what the menu shows ----

    private static List<Item> Shown() => tab switch
    {
        PinnedTab => Items.Where(i => Pins.Contains(i.Name)).ToList(),
        ActiveTab => Items.Where(i => i is Mod { On: true, DefaultOn: false }).ToList(),
        _ => Tabs[tab]
    };

    public static bool ShowFps, ShowTime;

    public static string StatusLine()
    {
        string fps = ShowFps ? Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.001f)) + " fps" : "";
        string time = ShowTime ? TimeSpan.FromSeconds(Time.realtimeSinceStartup).ToString(@"h\:mm\:ss") : "";
        return (fps + "   " + time).Trim();
    }

    public static MenuView View()
    {
        List<Item> items = Shown();
        const int size = Layout.RowsPerPage;
        int pages = Mathf.Max(1, (items.Count + size - 1) / size);
        page = Mathf.Clamp(page, 0, pages - 1);
        return new MenuView
        {
            Tabs = Names,
            Tab = tab,
            Page = page,
            Pages = pages,
            Status = StatusLine(),
            CanLeave = Game.InRoom,
            Tip = items.Count > 0 ? tip : tab == PinnedTab ? "Press the dot left of any mod to keep it here." : "Nothing is on.",
            Rows = items.Skip(page * size).Take(size).Select(Row).ToList()
        };
    }

    private static RowView Row(Item item) => new()
    {
        Id = item.Name,
        Label = item is Info info ? info.Text() : item.Name,
        Kind = item switch { Mod => RowKind.Switch, Choice => RowKind.Choice, Info => RowKind.Info, _ => RowKind.Command },
        On = item is Mod { On: true },
        Value = (item as Choice)?.Value,
        Pinned = Pins.Contains(item.Name),
        CanPin = item is not Info && Items.Contains(item)
    };

    // ---- presses ----

    private static string tip = "";

    public static void Press(string id)
    {
        int colon = id.IndexOf(':');
        string verb = colon < 0 ? id : id.Substring(0, colon);
        string arg = colon < 0 ? "" : id.Substring(colon + 1);
        switch (verb)
        {
            case "tab":
                tab = int.Parse(arg);
                page = 0;
                tip = "";
                if (tab == SoundsTab) RefreshSounds();
                return;
            case "page":
                const int size = Layout.RowsPerPage;
                int pages = Mathf.Max(1, (Shown().Count + size - 1) / size);
                page = (page + int.Parse(arg) + pages) % pages;
                return;
            case "leave":
                RoomMods.Leave();
                return;
        }

        Item item = Shown().Find(i => i.Name == arg);
        if (item == null) return;
        tip = item.Tip ?? "";
        if (verb == "pin")
        {
            if (!Pins.Remove(arg)) Pins.Add(arg);
            Config.Changed();
            return;
        }

        switch (item)
        {
            case Mod mod:
                Set(mod, !mod.On);
                break;
            case Choice choice:
                choice.Select(choice.Index + (verb == "prev" ? -1 : 1));
                Config.Changed();
                break;
            case Command command:
                command.Run();
                break;
        }
    }
}
