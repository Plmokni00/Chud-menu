using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Mods;
using Chud.UI;
using UnityEngine;

namespace Chud.Menu;

internal static class Catalog
{
    private static readonly string[] Names =
    {
        "Settings", "Enabled Mods", "Movement Mods", "Visual Mods", "Fun Mods", "Misc Mods",
        "Rig Mods", "Infection Mods", "Room Mods", "Master Mods", "Soundboard", "Credits"
    };
    private const int ActiveTab = 1, SoundsTab = 10;

    private static readonly List<Item>[] Tabs = Names.Select(_ => new List<Item>()).ToArray();

    public static readonly List<Item> Items = new();

    private static int tab, page, line;
    private static bool home = true;

    public static string LiveText => string.Join("\n", Tabs[tab].OfType<Info>().Select(i => i.Text()));

    public static void Build()
    {
        Add("Settings", Options.Items());
        Add("Movement Mods", Movement.Items());
        Add("Visual Mods", Visuals.Items());
        Add("Fun Mods", Fun.Items());
        Add("Misc Mods", Safety.Items());
        Add("Rig Mods", BodyMods.Items());
        Add("Infection Mods", TagMods.Items());
        Add("Room Mods", RoomMods.Items());
        Add("Master Mods", MasterMods.Items());
        Add("Credits", Options.Credits());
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

    public static void Set(Mod mod, bool on, bool tell = true)
    {
        if (mod.On == on) return;
        if (on)
        {
            string reason = mod.Blocked?.Invoke();
            if (reason != null)
            {
                Toasts.Show(mod.Name, reason, Tone.Warn);
                return;
            }

            if (mod.Group != null)
                foreach (Mod other in Items.OfType<Mod>().Where(m => m.Group == mod.Group).ToList())
                {
                    other.Retry = false;
                    Set(other, false, false);
                }
        }

        mod.On = on;
        bool worked = Log.Try(mod.Name, on ? mod.Enable : mod.Disable);
        if (on && !worked) mod.On = false;
        mod.Retry = on && !worked && !tell;
        if (tell && !worked) Toasts.Show(mod.Name, "Something went wrong", Tone.Alert);
        else if (tell) Toasts.Show(mod.Name + (on ? " on" : " off"), mod.Tip, on ? Tone.Done : Tone.Off);
        Config.Changed();
        MenuHost.Redraw();
    }

    private static void Each(Action<Mod> step, bool checkBlocked = false)
    {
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
                mod.Retry = true;
                Toasts.Show(mod.Name + " switched off", "It hit an error", Tone.Alert);
            }
        }
    }

    public static void Tick() => Each(m => m.Tick(), true);

    public static void LateTick() => Each(m => m.LateTick());

    public static void RigTick(VRRig rig)
    {
        SpeedBoost.Apply();
        if (RigPose.Driven) RigPose.Apply(rig);
        else Each(m => m.RigTick(rig));
    }

    private static List<Item> Shown() =>
        tab == ActiveTab ? Items.Where(i => i is Mod { On: true, DefaultOn: false }).ToList() : Tabs[tab];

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
        int size = Layout.PageSize(home);
        int pages = Pages(rows.Count);
        page = Mathf.Clamp(page, 0, pages - 1);
        bool empty = !home && rows.All(r => r.Go != null);
        return new MenuView
        {
            Home = home,
            Title = Names[tab],
            Page = page,
            Pages = pages,
            Status = StatusLine(),
            Tip = empty ? "Nothing is on" : tip,
            Rows = rows.Skip(page * size).Take(size).ToList()
        };
    }

    public static MenuView ScreenView()
    {
        home = false;
        List<Item> all = Shown();
        int lines = (all.Count + Layout.ScreenColumns - 1) / Layout.ScreenColumns;
        line = Mathf.Clamp(line, 0, Mathf.Max(0, lines - Layout.ScreenLines));
        return new MenuView
        {
            Title = Names[tab], Tabs = Names, Tab = tab, Line = line, Lines = lines, Status = StatusLine(), Tip = ScreenTip,
            Rows = all.Skip(line * Layout.ScreenColumns).Take(Layout.ScreenLines * Layout.ScreenColumns).Select(Row).ToList()
        };
    }

    public const string ScreenTip = "Right mouse is grip, left mouse is trigger. G is A, F is B, T is X. Q closes this.";

    public static string TipOf(string id)
    {
        string name = id == null ? "" : id.Substring(id.IndexOf(':') + 1);
        string about = Shown().Find(i => i.Name == name)?.Tip;
        return string.IsNullOrEmpty(about) ? ScreenTip : about;
    }

    private static int Pages(int rows) => Mathf.Max(1, (rows + Layout.PageSize(home) - 1) / Layout.PageSize(home));

    private static List<RowView> Rows()
    {
        List<RowView> rows = home
            ? Names.Select((name, i) => new RowView { Label = name, Kind = RowKind.Command, Go = "tab:" + i }).ToList()
            : Shown().Select(Row).ToList();
        if (!Layout.HasHome)
            rows.Insert(0, new RowView { Label = home ? "Join Discord" : "Exit " + Names[tab], Kind = RowKind.Command, Go = home ? "discord" : "home" });
        return rows;
    }

    private static RowView Row(Item item) => new()
    {
        Id = item.Name,
        Label = item is Info info ? info.Text() : item.Name,
        Kind = item switch { Mod => RowKind.Switch, Choice => RowKind.Choice, Info => RowKind.Info, _ => RowKind.Command },
        On = item is Mod { On: true },
        Value = (item as Choice)?.Value
    };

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
                page = line = 0;
                tip = "";
                if (tab == SoundsTab) RefreshSounds();
                return;
            case "home":
                home = true;
                page = 0;
                tip = "";
                return;
            case "scroll":
                line += int.Parse(arg);
                return;
            case "page":
                int pages = Pages(Rows().Count);
                page = (page + int.Parse(arg) + pages) % pages;
                return;
            case "discord":
                Application.OpenURL("https://discord.gg/3kzkDTFbH7");
                return;
            case "leave":
                RoomMods.Leave();
                return;
        }

        Item item = Shown().Find(i => i.Name == arg);
        if (item == null) return;
        tip = item.Tip ?? "";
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
