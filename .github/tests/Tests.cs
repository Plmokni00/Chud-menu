using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Chud.UI;

void Check(bool ok, string what)
{
    if (ok) return;
    Console.Error.WriteLine("FAILED: " + what);
    Environment.Exit(1);
}

string[] tabs = { "Settings", "Enabled Mods", "Movement Mods", "Visual Mods", "Fun Mods", "Misc Mods", "Rig Mods", "Infection Mods", "Room Mods", "Master Mods", "Soundboard", "Credits" };
RowView Switch(string name, bool on) => new() { Id = name, Label = name, Kind = RowKind.Switch, On = on };
RowView Choice(string name, string value) => new() { Id = name, Label = name, Kind = RowKind.Choice, Value = value };
RowView[] sample =
{
    Switch("Fly", true), Switch("Joystick Fly", false), Switch("SS tryon all cosmetics (Mirror)", false), Choice("Speed Boost Settings", "Unbelievably Fast"),
    Switch("Speed Boost", true), Choice("Controller Predictions Settings", "Extreme"), new RowView { Id = "stump", Label = "Teleport to Stump", Kind = RowKind.Command }, Switch("Spider monke", false)
};
MenuView Move() => new()
{
    Title = "Movement Mods", Page = 1, Pages = 3, Status = "90 fps   0:42:17", Tip = "Every push throws you further", Rows = sample.Take(Layout.PageSize(false)).ToList()
};
MenuView Home() => new()
{
    Home = true, Title = tabs[0], Status = "90 fps   0:42:17", Pages = Layout.HasHome ? 1 : 2,
    Rows = tabs.Select((t, i) => new RowView { Label = t, Kind = RowKind.Command, Go = "tab:" + i })
        .Prepend(new RowView { Label = "Join Discord", Kind = RowKind.Command, Go = "discord" }).Skip(Layout.HasHome ? 1 : 0).Take(Layout.PageSize(true)).ToList()
};
string[] presses = { "row:Fly", "prev:Speed Boost Settings", "next:Speed Boost Settings", "row:stump", "leave", "page:-1", "page:1" };

foreach (Style style in Enum.GetValues<Style>())
{
    Layout.Style = style;
    Verify(new Layout(Move()), style, style switch
    {
        Style.Tiles => presses.Append("home").Append("row:Spider monke"), Style.Frame => presses.Append("home"), _ => presses
    });
    Verify(new Layout(Home()), style, Layout.HasHome ? new[] { "tab:0", "tab:11", "discord" } : new[] { "discord", "tab:0", "tab:5" });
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
        Check(note.Title.Length * title.Size * 0.62f * Sheet.MinText <= title.W, about + ": the title fits");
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
    Check(name.Raised && name.Size >= made.Elements.Where(e => e.Text != null && e != name).Max(e => e.Size) * 1.7f, style + ": the name is the biggest thing on it");
    Check(name.Text.Length * name.Size * 0.62f <= name.W, style + ": the name fits");
    foreach (Element e in made.Elements.Where(e => e.Text != null))
        Check(e.Text.Length * e.Size * (e.Bold ? 0.58f : 0.52f) * Sheet.MinText <= e.W, style + ": shrinks to fit: " + e.Text);
    foreach (Target button in made.Targets.Where(t => t.Id.StartsWith("row:") || t.Id == "leave"))
        Check(made.Elements.Any(e => e.Grow && button.Contains(e.X + e.W / 2, e.Y + e.H / 2)), style + ": fills its button: " + button.Id);
    foreach (string id in needed) Check(made.Targets.Any(t => t.Id == id), style + ": can press " + id);
}

Layout.Style = Style.Tiles;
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
double Worst(Theme t, Role ink, Role back) => Math.Min(Contrast(t[ink], t[back]), Contrast(t[ink], t.Fade(back)));
foreach (Theme t in Theme.All)
{
    Check(Worst(t, Role.Text, Role.Row) >= 7, t.Name + ": row text");
    Check(Worst(t, Role.Muted, Role.Panel) >= 4.5 && Worst(t, Role.Muted, Role.Row) >= 4.5, t.Name + ": quiet text");
    Check(Worst(t, Role.OnAccent, Role.Accent) >= 4.5, t.Name + ": text on the accent");
    Check(Worst(t, Role.OnCase, Role.Case) >= 4.5 && Light(t[Role.Case]) < 0.7, t.Name + ": the top of Tiles");
    Check(Worst(t, Role.OnDanger, Role.Danger) >= 4.5, t.Name + ": text on red");
    Check(Contrast(t[Role.OnWarn], t[Role.Warn]) >= 4.5 && Contrast(t[Role.Text], t[Role.Track]) >= 4.5, t.Name + ": notification icons");
    Check(Worst(t, Role.Accent, Role.Row) >= 3 && Worst(t, Role.Accent, Role.Panel) >= 3, t.Name + ": arrows, the name and lit buttons stand out");
    Check(Math.Min(Contrast(0xFFFFFF, t.BoardTop), Contrast(0xFFFFFF, t.BoardBottom)) >= 6, t.Name + ": white text on the boards");
    Check(Light(t[Role.Panel]) < 0.05, t.Name + ": no light themes");
}
const int board = BoardScan.Size;
byte[] Photo(int left, int bottom, int right, int top, bool shown = true)
{
    var pixels = new byte[board * board * 4];
    for (int i = 0; i < board * board; i++)
    {
        int px = i % board, py = i / board;
        bool on = shown && px >= left && px < right && py >= bottom && py < top;
        bool letter = on && py % 12 < 5 && px % 7 < 4 && px > left + 9 && px < right - 9 && py > bottom + 9 && py < top - 9;
        int c = letter ? 0xFFFFFF : on ? 0x004400 + px % 3 : px < left - 8 || px > right + 8 ? 0xFF00FF : 0x7A5533;
        (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) = ((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    }
    return pixels;
}
BoardScan found = BoardScan.Find(Photo(200, 150, 300, 290));
Check(found != null && (found.Left, found.Bottom, found.Right, found.Top) == (200, 150, 300, 290), "finds the edges of a board with text on it");
Check(found.StillThere(Photo(200, 150, 300, 290)) && !found.StillThere(Photo(200, 150, 300, 290, false)), "sees when a board is cut out of the picture");
Check(BoardScan.Find(Photo(-1, 150, 300, 290)) == null, "does not color something that runs out of the picture");
Check(BoardScan.Find(new byte[board * board * 4]) == null, "does not color an empty picture");
Console.WriteLine("All good");

if (args.Length > 0)
{
    var html = new StringBuilder("<body style='margin:20px;background:#6d8a72;display:flex;flex-wrap:wrap;gap:20px;width:1340px'>");
    string N(float v) => v.ToString(CultureInfo.InvariantCulture);
    foreach (Style style in Enum.GetValues<Style>())
    {
        Layout.Style = style;
        foreach (Theme t in Theme.All) Picture(new Layout(Move()), t);
        Picture(new Layout(Home()), Theme.All[0]);
    }
    foreach (Style style in Enum.GetValues<Style>())
    {
        Layout.Style = style;
        foreach (Theme t in Theme.All)
            foreach (var note in notes) Picture(new ToastCard(note.Title, note.Detail, note.Tone, note.Tag), t, "toast " + style + t.Name);
    }
    html.Append("<script>for (const t of document.querySelectorAll('text')) { const size = +t.getAttribute('font-size'); t.setAttribute('font-size', Math.min(size * t.dataset.max, size * t.dataset.w / t.getComputedTextLength(), Math.max(size, t.dataset.h / 1.3))); }</script>");
    File.WriteAllText(args[0], html.ToString());

    void Picture(Sheet made, Theme t, string kind = null)
    {
        html.Append($"<svg class='{kind ?? Layout.Style.ToString()}' width='{N(made.Width)}' height='{N(made.Height)}' font-family='Bahnschrift,\"Segoe UI\",Arial'>");
        foreach (Element e in made.Elements.OrderBy(e => e.Layer))
        {
            string color = "#" + t[e.Color].Hex.ToString("X6"), fade = "#" + t.Fade(e.Color).Hex.ToString("X6");
            string fill = color;
            if (kind == null && e.Text == null)
            {
                html.Append($"<linearGradient id='{color[1..]}{fade[1..]}' x1='0' y1='0' x2='0.3' y2='1'><stop stop-color='{color}'/><stop offset='1' stop-color='{fade}'/></linearGradient>");
                fill = $"url(#{color[1..]}{fade[1..]})";
            }
            string turn = e.Turn == 0 ? "" : $" transform='rotate({N(e.Turn)} {N(e.X + e.W / 2)} {N(e.Y + e.H / 2)})'";
            float width = e.Motion == ToastCard.Timer ? e.W * 0.65f : e.W;
            if (e.Text == null) html.Append($"<rect data-layer='{N(e.Layer)}' data-side='#{t.Side(e.Color).Hex:X6}'{turn} x='{N(e.X)}' y='{N(e.Y)}' width='{N(width)}' height='{N(e.H)}' rx='{N(e.Radius)}' fill='{fill}'/>");
            else
            {
                float at = e.Align == Align.Left ? e.X : e.Align == Align.Right ? e.X + e.W : e.X + e.W / 2;
                string anchor = e.Align == Align.Left ? "start" : e.Align == Align.Right ? "end" : "middle";
                html.Append($"<text data-letters='{(e.Raised ? "#" + t.Letters(e.Color).Hex.ToString("X6") : "")}' data-layer='{N(e.Layer)}' data-w='{N(e.W)}' data-h='{N(e.H)}' data-max='{N(e.Grow ? Sheet.MaxText : 1)}' x='{N(at)}' y='{N(e.Y + e.H / 2)}' dominant-baseline='central' text-anchor='{anchor}' font-size='{N(e.Size)}' font-weight='{(e.Bold ? 700 : 400)}' fill='{color}'>{WebUtility.HtmlEncode(e.Text)}</text>");
            }
        }
        html.Append("</svg>");
    }
}
