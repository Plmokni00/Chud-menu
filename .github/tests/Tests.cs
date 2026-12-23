using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Chud.UI;

// Run with: dotnet run --project .github/tests            checks the panel
//           dotnet run --project .github/tests out.html   also draws it, one panel per theme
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

var layout = new Layout(Move());

foreach (Element e in layout.Elements)
    Check(e.X >= 0 && e.Y >= 0 && e.X + e.W <= Layout.Width + 0.01f && e.Y + e.H <= Layout.Height + 0.01f && e.W > 0 && e.H > 0, "inside the panel: " + (e.Text ?? e.Color.ToString()));

for (int a = 0; a < layout.Targets.Count; a++)
    for (int b = a + 1; b < layout.Targets.Count; b++)
    {
        Target p = layout.Targets[a], q = layout.Targets[b];
        bool apart = p.X + p.W <= q.X + 0.01f || q.X + q.W <= p.X + 0.01f || p.Y + p.H <= q.Y + 0.01f || q.Y + q.H <= p.Y + 0.01f;
        Check(apart, p.Id + " and " + q.Id + " overlap");
    }

Element name = layout.Elements.Single(e => e.Text == "Chud Menu");
// Bold letters are at most about 0.62 of their size wide on average.
Check(name.Text.Length * name.Size * 0.62f <= name.W, "the name fits");

foreach (string id in new[] { "tab:0", "tab:11", "row:Fly", "pin:Fly", "prev:Fly speed", "next:Fly speed", "row:stump", "leave", "page:-1", "page:1" })
    Check(layout.Targets.Any(t => t.Id == id), "can press " + id);

Target fly = layout.Targets.First(t => t.Id == "row:Fly");
float x = fly.X + fly.W / 2, y = fly.Y + fly.H / 2;
var finger = new Fingertip();
Check(finger.Update(layout.Targets, x, y, 0) == null, "a finger already inside when the menu opens presses nothing");
Check(finger.Update(layout.Targets, x, y, 20) == null, "backing off presses nothing");
Check(finger.Update(layout.Targets, x, y, 2) == "row:Fly", "coming in presses");
Check(finger.Update(layout.Targets, x, y, 1) == null, "staying in does not press again");
Check(finger.Update(layout.Targets, x, y, 10) == null && finger.Update(layout.Targets, x, y, 2) == null, "a shaky finger does not press twice");
finger.Update(layout.Targets, x, y, 20);
Check(finger.Update(layout.Targets, x, y, 2) == "row:Fly", "backing off and coming in presses again");
finger.Update(layout.Targets, -20, y, 0);
Check(finger.Update(layout.Targets, x, y, 0) == null, "sliding in from the side presses nothing");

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
    Check(Contrast(t.Accent, t.Row) >= 4, t.Name + ": a lit button stands out");
    Check(Light(t.Panel) < 0.05, t.Name + ": no light themes");
}
Console.WriteLine("All good");

if (args.Length > 0)
{
    var html = new StringBuilder("<body style='margin:20px;background:#6d8a72;display:grid;grid-template-columns:repeat(4,310px);gap:20px'>");
    string N(float v) => v.ToString(CultureInfo.InvariantCulture);
    foreach (Theme t in Theme.All)
    {
        html.Append("<svg width='310' height='350' font-family='Bahnschrift,\"Segoe UI\",Arial'>");
        foreach (Element e in layout.Elements.OrderBy(e => e.Layer))
        {
            string color = "#" + t[e.Color].Hex.ToString("X6");
            if (e.Text == null) html.Append($"<rect x='{N(e.X)}' y='{N(e.Y)}' width='{N(e.W)}' height='{N(e.H)}' rx='{N(e.Radius)}' fill='{color}'/>");
            else
            {
                float at = e.Align == Align.Left ? e.X : e.Align == Align.Right ? e.X + e.W : e.X + e.W / 2;
                string anchor = e.Align == Align.Left ? "start" : e.Align == Align.Right ? "end" : "middle";
                html.Append($"<text x='{N(at)}' y='{N(e.Y + e.H / 2)}' dominant-baseline='central' text-anchor='{anchor}' font-size='{N(e.Size)}' font-weight='{(e.Bold ? 700 : 400)}' fill='{color}'>{WebUtility.HtmlEncode(e.Text)}</text>");
            }
        }
        html.Append("</svg>");
    }
    File.WriteAllText(args[0], html.ToString());
}
