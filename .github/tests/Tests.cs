using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Chud.UI;

// Run with: dotnet run --project .github/tests            checks the panel
//           dotnet run --project .github/tests out.html   also draws it, one panel per theme
//           dotnet run --project .github/tests out.json   writes the panels down for demo.mjs
void Check(bool ok, string what)
{
    if (ok) return;
    Console.Error.WriteLine("FAILED: " + what);
    Environment.Exit(1);
}

string[] tabs = { "Pinned", "Active", "Move", "Visual", "Fun", "Body", "Tag", "Master", "Room", "Safety", "Sounds", "Settings" };
RowView Switch(string name, bool on, bool pinned = false) => new() { Id = name, Label = name, Kind = RowKind.Switch, On = on, Pinned = pinned, CanPin = true };
RowView Choice(string name, string value) => new() { Id = name, Label = name, Kind = RowKind.Choice, Value = value, CanPin = true };
MenuView Move() => new()
{
    Tabs = tabs, Tab = 2, Page = 0, Pages = 4, Status = "90 fps   0:42:17", CanLeave = true, Tip = "Every push throws you further",
    Rows =
    {
        Switch("Fly", true, true), Switch("Stick fly", false), Switch("Keyboard fly", false), Choice("Fly speed", "12"),
        Switch("Speed boost", true), Choice("Boost amount", "1.25"), new RowView { Id = "stump", Label = "Go to stump", Kind = RowKind.Command, CanPin = true }
    }
};

MenuView Home() => new()
{
    Tabs = tabs, Pages = 2, Status = "90 fps   0:42:17", Rows = tabs.Take(7).Select((t, i) => new RowView { Label = t, Kind = RowKind.Command, Go = "tab:" + i }).ToList()
};
string[] presses = { "row:Fly", "pin:Fly", "prev:Fly speed", "next:Fly speed", "row:stump", "leave", "page:-1", "page:1" };

foreach (Style style in Enum.GetValues<Style>())
{
    Layout.Style = style;
    Verify(new Layout(Move()), style, style == Style.New ? presses.Append("tab:0").Append("tab:11") : presses);
    if (style != Style.New) Verify(new Layout(Home()), style, new[] { "tab:0", "tab:6" });
}

(string Title, string Detail, Tone Tone, string Tag)[] notes =
{
    ("Chud Menu 1.0.0", "Press Y to open", Tone.Info, null), ("Fly", "Hold A to fly where you look", Tone.Done, "ON"),
    ("Speed boost", "Every push throws you further", Tone.Off, "OFF"), ("MONKEBANANA joined", "7 players", Tone.Join, null),
    ("Tag gun", "You are not master of this room", Tone.Warn, null), ("GORILLA123", "Tried to report you, so you left", Tone.Alert, null),
    ("Checkpoint set", null, Tone.Done, null), ("COCOBEAN left", "6 players", Tone.Leave, null)
};
foreach (Style style in Enum.GetValues<Style>())
{
    Layout.Style = style;
    foreach (var note in notes)
    {
        var card = new ToastCard(note.Title, note.Detail, note.Tone, note.Tag);
        string about = style + " notification " + note.Title;
        Check(card.Elements.All(e => e.X >= 0 && e.Y >= 0 && e.W > 0 && e.H > 0 && e.X + e.W <= card.Width + 0.01f && e.Y + e.H <= card.Height + 0.01f), about + ": stays inside");
        Check(card.Elements.Count(e => e.Motion == ToastCard.Timer) == 1, about + ": has a timer");
        Element title = card.Elements.Single(e => e.Text == note.Title);
        // Text shrinks to 0.6 of its size before it is cut off.
        Check(note.Title.Length * title.Size * 0.62f * 0.6f <= title.W, about + ": the title fits");
        Check(note.Tag == null || card.Elements.Single(e => e.Text == note.Tag).X >= title.X + title.W, about + ": the badge is clear of the title");
    }
}

void Verify(Layout made, Style style, System.Collections.Generic.IEnumerable<string> needed)
{
    foreach (Element e in made.Elements)
        Check(e.X >= 0 && e.Y >= 0 && e.X + e.W <= made.Width + 0.01f && e.Y + e.H <= made.Height + 0.01f && e.W > 0 && e.H > 0, style + " keeps this inside: " + (e.Text ?? e.Color.ToString()));

    for (int a = 0; a < made.Targets.Count; a++)
        for (int b = a + 1; b < made.Targets.Count; b++)
        {
            Target p = made.Targets[a], q = made.Targets[b];
            bool apart = p.X + p.W <= q.X + 0.01f || q.X + q.W <= p.X + 0.01f || p.Y + p.H <= q.Y + 0.01f || q.Y + q.H <= p.Y + 0.01f;
            Check(apart, style + ": " + p.Id + " and " + q.Id + " overlap");
        }

    Element name = made.Elements.Single(e => e.Text == "Chud Menu");
    // Bold letters are at most about 0.62 of their size wide on average.
    Check(name.Text.Length * name.Size * 0.62f <= name.W, style + ": the name fits");
    foreach (string id in needed) Check(made.Targets.Any(t => t.Id == id), style + ": can press " + id);
}

Layout.Style = Style.New;
var layout = new Layout(Move());
Target fly = layout.Targets.First(t => t.Id == "row:Fly");
float x = fly.X + fly.W / 2, y = fly.Y + fly.H / 2;
var finger = new Fingertip();
Check(finger.Update(layout, x, y, 0) == null, "a finger already inside when the menu opens presses nothing");
Check(finger.Update(layout, x, y, 20) == null, "backing off presses nothing");
Check(finger.Update(layout, x, y, 2) == "row:Fly", "coming in presses");
Check(finger.Update(layout, x, y, 1) == null, "staying in does not press again");
Check(finger.Update(layout, x, y, 10) == null && finger.Update(layout, x, y, 2) == null, "a shaky finger does not press twice");
finger.Update(layout, x, y, 20);
Check(finger.Update(layout, x, y, 2) == "row:Fly", "backing off and coming in presses again");
finger.Update(layout, -20, y, 0);
Check(finger.Update(layout, x, y, 0) == null, "sliding in from the side presses nothing");

double Light(Rgb c)
{
    double Channel(int v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
    return 0.2126 * Channel((c.Hex >> 16) & 255) + 0.7152 * Channel((c.Hex >> 8) & 255) + 0.0722 * Channel(c.Hex & 255);
}
double Contrast(Rgb a, Rgb b) { double p = Light(a), q = Light(b); return (Math.Max(p, q) + 0.05) / (Math.Min(p, q) + 0.05); }
foreach (Theme t in Theme.All)
{
    Check(Contrast(t.Text, t.Row) >= 7, t.Name + ": row text");
    Check(Contrast(t.Muted, t.Panel) >= 4.5 && Contrast(t.Muted, t.Rail) >= 4.5, t.Name + ": quiet text");
    Check(Contrast(t.OnAccent, t.Accent) >= 4.5, t.Name + ": text on the accent");
    Check(Contrast(t.OnDanger, t.Danger) >= 4.5, t.Name + ": text on red");
    Check(Contrast(t.OnWarn, t.Warn) >= 4.5 && Contrast(t.Text, t.Track) >= 4.5, t.Name + ": notification icons");
    Check(Contrast(t.Accent, t.Row) >= 4, t.Name + ": a lit button stands out");
    Check(Light(t.Panel) < 0.05, t.Name + ": no light themes");
}
Console.WriteLine("All good");

if (args.Length > 0 && args[0].EndsWith(".json"))
{
    MenuView Other() => new()
    {
        Tabs = tabs, Tab = 8, Page = 1, Pages = 2, Tip = "",
        Rows = { new RowView { Id = "Room status", Label = "Not in a room", Kind = RowKind.Info }, Choice("Room code", "chud"), new RowView { Id = "home", Label = "Exit Room", Kind = RowKind.Command, Go = "home" } }
    };
    MenuView Empty() => new() { Tabs = tabs, Tab = 1, Pages = 1, CanLeave = true, Tip = "Nothing is on." };
    var styles = Enum.GetValues<Style>();
    var data = new
    {
        Menus = styles.SelectMany(style => (style == Style.New ? new[] { Move(), Other(), Empty() } : new[] { Move(), Home(), Other(), Empty() }).Select(view =>
        {
            Layout.Style = style;
            var made = new Layout(view);
            return new { style, view, layout = made, targets = made.Targets.Select(t => new { t.Id, t.X, t.Y, t.W, t.H }) };
        })).ToList(),
        Toasts = styles.SelectMany(style => notes.Select(n =>
        {
            Layout.Style = style;
            return new { style, n.Title, n.Detail, n.Tone, n.Tag, card = new ToastCard(n.Title, n.Detail, n.Tone, n.Tag) };
        })).ToList(),
        Themes = Theme.All.Select(t => Enum.GetValues<Role>().ToDictionary(r => r.ToString(), r => "#" + t[r].Hex.ToString("X6")))
    };
    File.WriteAllText(args[0], System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions
    {
        IncludeFields = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    }));
}
else if (args.Length > 0)
{
    var html = new StringBuilder("<body style='margin:20px;background:#6d8a72;display:flex;flex-wrap:wrap;gap:20px;width:1340px'>");
    string N(float v) => v.ToString(CultureInfo.InvariantCulture);
    foreach (Style style in Enum.GetValues<Style>())
    {
        Layout.Style = style;
        foreach (Theme t in Theme.All) Picture(new Layout(Move()), t);
        if (style != Style.New) Picture(new Layout(Home()), Theme.All[0]);
    }
    foreach (Style style in Enum.GetValues<Style>())
    {
        Layout.Style = style;
        foreach (Theme t in Theme.All)
            foreach (var note in notes) Picture(new ToastCard(note.Title, note.Detail, note.Tone, note.Tag), t, "toast " + style + t.Name);
    }
    File.WriteAllText(args[0], html.ToString());

    void Picture(Sheet made, Theme t, string kind = null)
    {
        html.Append($"<svg class='{kind ?? Layout.Style.ToString()}' width='{N(made.Width)}' height='{N(made.Height)}' font-family='Bahnschrift,\"Segoe UI\",Arial'>");
        foreach (Element e in made.Elements.OrderBy(e => e.Layer))
        {
            string color = "#" + t[e.Color].Hex.ToString("X6");
            string turn = e.Turn == 0 ? "" : $" transform='rotate({N(e.Turn)} {N(e.X + e.W / 2)} {N(e.Y + e.H / 2)})'";
            float width = e.Motion == ToastCard.Timer ? e.W * 0.65f : e.W;
            if (e.Text == null) html.Append($"<rect{turn} x='{N(e.X)}' y='{N(e.Y)}' width='{N(width)}' height='{N(e.H)}' rx='{N(e.Radius)}' fill='{color}'/>");
            else
            {
                float at = e.Align == Align.Left ? e.X : e.Align == Align.Right ? e.X + e.W : e.X + e.W / 2;
                string anchor = e.Align == Align.Left ? "start" : e.Align == Align.Right ? "end" : "middle";
                html.Append($"<text x='{N(at)}' y='{N(e.Y + e.H / 2)}' dominant-baseline='central' text-anchor='{anchor}' font-size='{N(e.Size)}' font-weight='{(e.Bold ? 700 : 400)}' fill='{color}'>{WebUtility.HtmlEncode(e.Text)}</text>");
            }
        }
        html.Append("</svg>");
    }
}
