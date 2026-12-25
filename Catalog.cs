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
        "Settings", "Enabled Mods", "Movement Mods", "Macros", "Visual Mods", "Fun Mods", "Misc Mods",
        "Rig Mods", "Infection Mods", "Room Mods", "Master Mods", "Soundboard", "Credits"
    };
    private const int ActiveTab = 1, MacrosTab = 3, SoundsTab = 11;

    private static readonly List<Item>[] Tabs = Names.Select(_ => new List<Item>()).ToArray();

    public static readonly List<Item> Items = new();

    private static int tab, page, line;
    private static bool home = true;

    public static bool Searching { get; private set; }
    public static string Query { get; private set; } = "";
    private static List<Item> found = new();

    private static Func<List<Item>> inside;
    private static string insideName;

    private static Action<string> answer;
    public static bool Asking => answer != null;

    private static bool AtHome => home && Query == "" && inside == null;
    private static string Title => inside != null ? insideName : Query != "" ? "Search" : Names[tab];

    public static List<RowView> Live => (inside == null ? Tabs[tab].Where(i => i is Info) : inside()).Select(Row).ToList();

    public static void Open(string name, Func<List<Item>> items)
    {
        insideName = name;
        inside = items;
        page = line = 0;
        tip = "";
        MenuHost.Redraw();
    }

    public static void Ask(string question, string text, Action<string> done)
    {
        Open(question, () => new List<Item> { new Info { Name = "Question", Text = () => MenuHost.Typing ? "Enter saves the name" : "Close saves the name" } });
        answer = done;
        Query = text;
        Searching = true;
        MenuHost.StartTyping();
    }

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
        RefreshMacros();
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

    public static void RefreshMacros()
    {
        Macros.Load();
        List<Item> old = Tabs[MacrosTab].ToList();
        List<Item> now = Macros.Items().GroupBy(i => i.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .Where(i => Items.Except(old).All(other => !string.Equals(other.Name, i.Name, StringComparison.OrdinalIgnoreCase))).ToList();
        foreach (Mod gone in old.Except(now).OfType<Mod>()) Set(gone, false, false);
        Items.RemoveAll(old.Contains);
        Items.AddRange(now);
        Tabs[MacrosTab].Clear();
        Tabs[MacrosTab].AddRange(now);
        MenuHost.Redraw();
    }

    public static void GoTo(string name) => Press("tab:" + Array.IndexOf(Names, name));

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

    private static string Plain(string text) => new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static void Type(string query)
    {
        Query = query.TrimStart();
        if (Asking) return;
        inside = null;
        page = line = 0;
        tip = "";
        string[] words = Query.Split(' ').Select(Plain).Where(w => w != "").ToArray();
        found = words.Length == 0 ? new List<Item>() : Tabs.SelectMany(t => t)
            .Where(i => i is not Info && words.All(Plain(i.Name).Contains))
            .OrderBy(i => Plain(i.Name) == Plain(Query) ? 0 : Plain(i.Name).StartsWith(words[0]) ? 1 : 2).ToList();
    }

    private static List<Item> Shown() =>
        inside != null ? inside() : Query != "" ? found : tab == ActiveTab ? Items.Where(i => i is Mod { On: true, DefaultOn: false }).ToList() : Tabs[tab];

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
        int size = Layout.PageSize(AtHome);
        int pages = Pages(rows.Count);
        page = Mathf.Clamp(page, 0, pages - 1);
        bool empty = !AtHome && rows.All(r => r.Go != null);
        return new MenuView
        {
            Home = AtHome,
            Title = Title,
            Page = page,
            Pages = pages,
            Status = StatusLine(),
            Tip = !empty ? tip : Query != "" ? "No mods match that" : "Nothing is on",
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
            Title = Title, Tabs = Names, Tab = Title == Names[tab] ? tab : -1, Query = Query == "" && !MenuHost.Typing ? null : Query, Typing = MenuHost.Typing, Line = line, Lines = lines, Status = StatusLine(), Tip = ScreenTip,
            Rows = all.Skip(line * Layout.ScreenColumns).Take(Layout.ScreenLines * Layout.ScreenColumns).Select(Row).ToList()
        };
    }

    public static string ScreenTip => Asking ? "Type the name. Enter saves it, Esc cancels." : MenuHost.Typing
        ? "Type to search. Enter keeps the results, Esc clears them."
        : "Right mouse is grip, left mouse is trigger. G is A, F is B, T is X. Q closes this.";

    public static string TipOf(string id)
    {
        string name = id == null ? "" : id.Substring(id.IndexOf(':') + 1);
        string about = Shown().Find(i => i.Name == name)?.Tip;
        return string.IsNullOrEmpty(about) ? ScreenTip : about;
    }

    private static int Pages(int rows) => Mathf.Max(1, (rows + Layout.PageSize(AtHome) - 1) / Layout.PageSize(AtHome));

    private static List<RowView> Rows()
    {
        List<RowView> rows = AtHome
            ? Names.Select((name, i) => new RowView { Label = name, Kind = RowKind.Command, Go = "tab:" + i }).ToList()
            : Shown().Select(Row).ToList();
        if (!Layout.HasHome)
            rows.Insert(0, new RowView { Label = AtHome ? "Join Discord" : "Exit " + Title, Kind = RowKind.Command, Go = AtHome ? "discord" : "home" });
        if (!Layout.HasHome && AtHome) rows.Insert(1, new RowView { Label = "Search", Kind = RowKind.Command, Go = "search" });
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
            case "search":
                if (Searching) return;
                RefreshSounds();
                Searching = true;
                return;
            case "done":
                Searching = false;
                if (Asking)
                {
                    string text = Query.Trim();
                    Action<string> say = answer;
                    answer = null;
                    Query = "";
                    say(text);
                    return;
                }
                if (Query != "") Type("");
                return;
            case "type":
                if (Query.Length < 24) Type(Query + arg);
                return;
            case "erase":
                if (Query != "") Type(Query.Substring(0, Query.Length - 1));
                return;
            case "wipe":
                Type("");
                return;
            case "tab":
                answer = null;
                Type("");
                tab = int.Parse(arg);
                home = false;
                if (tab == SoundsTab) RefreshSounds();
                if (tab == MacrosTab) RefreshMacros();
                return;
            case "home":
                answer = null;
                Type("");
                home = true;
                return;
            case "scroll":
                line += int.Parse(arg);
                return;
            case "page":
                int pages = Pages(Rows().Count);
                page = (page + int.Parse(arg) + pages) % pages;
                return;
            case "discord":
                Application.OpenURL("https://discord.gg/u8ApSm2H3U");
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
