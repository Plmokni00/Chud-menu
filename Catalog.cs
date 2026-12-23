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

    /// <summary>Rows on the noticeable tabs that are only about you.</summary>
    private static readonly HashSet<string> Unnoticed = new()
    {
        "No mouse lock", "Set checkpoint", "Draw in the air", "Clear drawing", "Hand trails", "Random FPS", "Bitcrunch mic",
        "Copy my ID", "ID gun", "Show aura range", "Tagger alarm"
    };

    /// <summary>Switched off for a public room, and back on after it.</summary>
    private static readonly List<Mod> Paused = new();

    public static bool AllowInPublic;

    /// <summary>True in a public room, where noticeable mods stay off unless allowed.</summary>
    public static bool Guarding { get; private set; }

    private static int tab = 2, page;
    private static bool home = true;

    /// <summary>The older layouts have a page that leads to the tabs, because they have no room for them.</summary>
    private static bool HasHome => Layout.Style != Style.New;

    /// <summary>True while the open tab shows values that change by themselves.</summary>
    public static bool IsLive => !(HasHome && home) && Tabs[tab].Any(i => i is Info);

    public static void Build()
    {
        Add("Move", Movement.Items(), true);
        Add("Visual", Visuals.Items());
        Add("Fun", Fun.Items(), true);
        Add("Body", BodyMods.Items(), true);
        Add("Tag", TagMods.Items(), true);
        Add("Master", MasterMods.Items(), true);
        Add("Room", RoomMods.Items());
        Add("Safety", Safety.Items());
        Add("Settings", Options.Items());
        RefreshSounds();
    }

    private static void Add(string name, IEnumerable<Item> items, bool noticeable = false)
    {
        foreach (Item item in items)
        {
            if (Items.Any(i => i.Name == item.Name)) throw new InvalidOperationException("Two rows are called " + item.Name);
            item.Noticeable = noticeable && !Unnoticed.Contains(item.Name);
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
        if (!on) Paused.Remove(mod);
        if (mod.On == on) return;
        if (on)
        {
            if (Guarding && mod.Noticeable)
            {
                if (tell) TellGuarded(mod);
                else Pause(mod);
                return;
            }

            string reason = mod.Blocked?.Invoke();
            if (reason != null)
            {
                Toasts.Show(mod.Name, reason, Tone.Warn);
                return;
            }

            if (mod.Group != null)
                foreach (Mod other in Items.OfType<Mod>().Where(m => m.On && m.Group == mod.Group).ToList()) Set(other, false, false);
        }

        mod.On = on;
        bool worked = Log.Try(mod.Name, on ? mod.Enable : mod.Disable);
        if (on && !worked) mod.On = false;
        if (tell && !worked) Toasts.Show(mod.Name, "Something went wrong", Tone.Alert);
        else if (tell) Toasts.Show(mod.Name, mod.Tip, on ? Tone.Done : Tone.Off, on ? "ON" : "OFF");
        Config.Changed();
        MenuHost.Redraw();
    }

    private static void TellGuarded(Item item) => Toasts.Show(item.Name, "Off in public rooms. Safety tab to change it.", Tone.Warn);

    private static void Pause(Mod mod)
    {
        if (mod.Remembered && !Paused.Contains(mod)) Paused.Add(mod);
    }

    /// <summary>On, or only off until you leave this public room.</summary>
    public static bool IsWanted(Mod mod) => mod.On || Paused.Contains(mod);

    private static void Guard()
    {
        bool guard = !AllowInPublic && Game.InPublicRoom;
        if (guard == Guarding) return;
        Guarding = guard;
        if (guard)
        {
            List<Mod> noticeable = Items.OfType<Mod>().Where(m => m.On && m.Noticeable).ToList();
            foreach (Mod mod in noticeable)
            {
                Set(mod, false, false);
                Pause(mod);
            }
            if (noticeable.Count > 0) Toasts.Show("Public room", "Your mods are paused until you leave", Tone.Warn);
            return;
        }

        List<Mod> back = Paused.ToList();
        Paused.Clear();
        foreach (Mod mod in back) Set(mod, true, false);
        if (back.Count > 0) Toasts.Show("Your mods are back on", null, Tone.Done);
    }

    public static void AllOff()
    {
        Paused.Clear();
        foreach (Mod mod in Items.OfType<Mod>().Where(m => m.On && !m.DefaultOn).ToList()) Set(mod, false, false);
        Toasts.Show("Everything is off", null, Tone.Off);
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
                Toasts.Show(mod.Name + " switched off", reason, Tone.Warn);
            }
            else if (!Log.Try(mod.Name, () => step(mod)))
            {
                Set(mod, false, false);
                Toasts.Show(mod.Name + " switched off", "It hit an error", Tone.Alert);
            }
        }
    }

    public static void Tick()
    {
        Log.Try("Public room check", Guard);
        Each(m => m.Tick(), true);
    }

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
        List<RowView> rows = Rows();
        const int size = Layout.RowsPerPage;
        int pages = Pages(rows.Count);
        page = Mathf.Clamp(page, 0, pages - 1);
        bool empty = rows.All(r => r.Go != null) && !(HasHome && home);
        return new MenuView
        {
            Tabs = Names,
            Tab = tab,
            Page = page,
            Pages = pages,
            Status = StatusLine(),
            CanLeave = Game.InRoom,
            Tip = !empty ? tip : tab == PinnedTab ? "Press the dot left of any mod to keep it here." : "Nothing is on.",
            Rows = rows.Skip(page * size).Take(size).ToList()
        };
    }

    private static int Pages(int rows) => Mathf.Max(1, (rows + Layout.RowsPerPage - 1) / Layout.RowsPerPage);

    private static List<RowView> Rows()
    {
        if (HasHome && home) return Names.Select((name, i) => new RowView { Label = name, Kind = RowKind.Command, Go = "tab:" + i }).ToList();
        List<RowView> rows = Shown().Select(Row).ToList();
        if (HasHome) rows.Insert(0, new RowView { Label = "Exit " + Names[tab], Kind = RowKind.Command, Go = "home" });
        return rows;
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
                home = false;
                page = 0;
                tip = "";
                if (tab == SoundsTab) RefreshSounds();
                return;
            case "home":
                home = true;
                page = 0;
                tip = "";
                return;
            case "page":
                int pages = Pages(Rows().Count);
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
                if (Guarding && command.Noticeable) TellGuarded(command);
                else command.Run();
                break;
        }
    }
}
