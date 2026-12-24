using System.Collections.Generic;

namespace Chud.UI;

internal enum RowKind { Command, Switch, Choice, Info }

internal sealed class RowView
{
    public string Id, Label, Value;
    /// <summary>What pressing it does, when that is not simply "row:" and the id.</summary>
    public string Go;
    public RowKind Kind;
    public bool On;
}

/// <summary>Everything the menu shows at one moment.</summary>
internal sealed class MenuView
{
    /// <summary>The page that leads to every category.</summary>
    public bool Home;
    /// <summary>The open category.</summary>
    public string Title;
    public int Page, Pages;
    public string Status, Tip;
    public List<RowView> Rows = new();
}

/// <summary>Handheld is the newest. Slim and Classic are the older menus.</summary>
internal enum Style { Tiles, Slim, Classic, Handheld }

internal enum Align { Left, Center, Right }

/// <summary>A filled rounded box, or a line of text when <see cref="Text"/> is set.</summary>
internal sealed class Element
{
    public float X, Y, W, H, Radius, Size;
    /// <summary>Degrees clockwise.</summary>
    public float Turn;
    public float Layer;
    public Role Color;
    public string Text, Motion;
    public Align Align;
    public bool Bold;
    /// <summary>Gets bigger than <see cref="Size"/> when its button has room for it.</summary>
    public bool Grow;
    /// <summary>Thick letters, for the name of the menu.</summary>
    public bool Raised;
    /// <summary>The button it belongs to, counted from 1 in the order they pop up. 0 opens with the panel.</summary>
    public int Item;
}

internal readonly struct Target
{
    public readonly string Id;
    public readonly float X, Y, W, H;
    public readonly int Item;

    public Target(string id, float x, float y, float w, float h, int item) { Id = id; X = x; Y = y; W = w; H = h; Item = item; }

    public bool Contains(float x, float y) => x >= X && x < X + W && y >= Y && y < Y + H;
}

/// <summary>Boxes and text on a flat surface, for the menu and the notifications.</summary>
internal abstract class Sheet
{
    /// <summary>The space it takes, buttons beside the panel included.</summary>
    public float Width { get; protected set; }
    public float Height { get; protected set; }
    /// <summary>Text shrinks to fit its button, down to this much of its size. After that it is cut off.</summary>
    public const float MinText = 0.5f;
    /// <summary>How much bigger than its size text on a button gets.</summary>
    public const float MaxText = 1.8f;

    public readonly List<Element> Elements = new();

    protected int Item;

    /// <summary>How thick the menu is, and how far its buttons stand out.</summary>
    public const float Thick = 17, Raise = 6;

    /// <summary>Where a layer starts and ends, counted away from you.</summary>
    public static float Front(float layer) => layer >= 2 ? -Raise : -layer;
    public static float Back(float layer) => layer == 0 ? Thick : layer >= 2 ? 0 : 1;

    protected void Box(float x, float y, float w, float h, float radius, float layer, Role color, string motion = null) =>
        Elements.Add(new Element { X = x, Y = y, W = w, H = h, Radius = radius, Layer = layer, Color = color, Motion = motion, Item = Item });

    protected void Label(string text, float x, float y, float w, float h, float size, Role color, Align align = Align.Left, bool bold = false, bool grow = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        // On whatever it is written on.
        float layer = 0;
        foreach (Element e in Elements)
            if (e.Text == null && e.Layer > layer && x + w / 2 >= e.X && x + w / 2 < e.X + e.W && y + h / 2 >= e.Y && y + h / 2 < e.Y + e.H) layer = e.Layer;
        Elements.Add(new Element { Text = text, X = x, Y = y, W = w, H = h, Size = size, Layer = layer, Color = color, Align = align, Bold = bold, Grow = grow, Item = Item });
    }
}

/// <summary>
/// Places the menu. Units are millimetres from the top-left corner of the panel; no Unity types, so the tests
/// and the preview use exactly what the game draws.
/// </summary>
internal sealed class Layout : Sheet
{
    public static Style Style;

    /// <summary>Has its own Home and Discord buttons, and shows every category at once.</summary>
    public static bool HasHome => Style is Style.Tiles or Style.Handheld;

    /// <summary>How many rows fit.</summary>
    public static int PageSize(bool home) => home && HasHome ? 12 : Style == Style.Tiles ? 8 : 7;

    /// <summary>Disconnect pops up after everything else.</summary>
    public const int LastItem = 100;

    public readonly List<Target> Targets = new();

    private void Hit(string id, float x, float y, float w, float h) => Targets.Add(new Target(id, x, y, w, h, Item));

    public Layout(MenuView view)
    {
        if (Style == Style.Slim) Slim(view);
        else if (Style == Style.Classic) Classic(view);
        else if (Style == Style.Handheld) Handheld(view);
        else Tiles(view);
    }

    /// <summary>The name of the menu, as big as it goes.</summary>
    private void Name(float x, float y, float w, float h, float size, Role color)
    {
        Label("Chud Menu", x, y, w, h, size, color, Align.Center, true);
        Elements[Elements.Count - 1].Raised = true;
    }

    /// <summary>A colored case with a dark screen in it, and big buttons side by side.</summary>
    private void Tiles(MenuView view)
    {
        const float edge = 4, header = 76, left = 14, inner = 318, gap = 7, tile = 45, top = header + 10;
        Width = left * 2 + inner;
        Height = 354;
        Box(0, 0, Width, Height, 18, 0, Role.Case);
        Box(edge, header, Width - edge * 2, Height - header - edge, 14, 1, Role.Panel);
        Name(left, 1, inner, 54, 44, Role.OnCase);
        if (!view.Home) Label(view.Title, left + 4, 53, 160, 19, 13, Role.OnCase, bold: true);
        Label(view.Status, view.Home ? left : Width - left - 144, 53, view.Home ? inner : 140, 19, 11, Role.OnCase, view.Home ? Align.Center : Align.Right);

        int columns = view.Home ? 3 : 2;
        float width = (inner - gap * (columns - 1)) / columns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            Tile(view.Rows[i], left + i % columns * (width + gap), top + i / columns * (tile + gap), width, tile);
        }

        Item = 0;

        float tipTop = top + 4 * (tile + gap) - 3;
        Label(view.Tip, left + 2, tipTop, inner - 4, 17, 10, Role.Muted, Align.Center);
        const float foot = 32;
        float footTop = Height - edge - 9 - foot;
        float button = view.Home ? (inner - gap) / 2 : 100;
        Solid(view.Home ? "Join Discord" : "Home", view.Home ? "discord" : "home", left, footTop, button, foot, Role.Row, Role.Text, 12, 2);
        Item = LastItem;
        Solid("Disconnect", "leave", left + button + gap, footTop, button, foot, Role.Danger, Role.OnDanger, 12, 2);
        Item = 0;
        if (view.Pages < 2) return;
        Solid("<", "page:-1", left + inner - 104, footTop, 34, foot, Role.Row, Role.Accent, 17, 2);
        Label(view.Page + 1 + "/" + view.Pages, left + inner - 70, footTop, 36, foot, 11, Role.Muted, Align.Center);
        Solid(">", "page:1", left + inner - 34, footTop, 34, foot, Role.Row, Role.Accent, 17, 2);
    }

    private void Tile(RowView row, float x, float y, float w, float h)
    {
        if (row.Kind == RowKind.Info)
        {
            Label(row.Label, x + 6, y, w - 12, h, 12, Role.Muted, Align.Center);
            return;
        }

        Box(x, y, w, h, 10, 2, row.On ? Role.Accent : Role.Row);
        if (row.Kind != RowKind.Choice)
        {
            Label(row.Label, x + 9, y, w - 18, h, row.Go != null ? 11 : 13, row.On ? Role.OnAccent : Role.Text, Align.Center, true, true);
            Hit(row.Go ?? "row:" + row.Id, x, y, w, h);
            return;
        }

        Label(row.Label, x + 7, y + 3, w - 14, 18, 11, Role.Muted, Align.Center, true, true);
        Label("<", x + 6, y + 19, 22, 23, 17, Role.Accent, Align.Center, true);
        Label(row.Value, x + 30, y + 19, w - 60, 23, 13, Role.Text, Align.Center, true, true);
        Label(">", x + w - 28, y + 19, 22, 23, 17, Role.Accent, Align.Center, true);
        Hit("prev:" + row.Id, x, y, w / 2, h);
        Hit("next:" + row.Id, x + w / 2, y, w / 2, h);
    }

    /// <summary>One column with a frame round every button and the page buttons at the bottom.</summary>
    private void Slim(MenuView view)
    {
        Width = 256;
        Height = 425;
        Item = LastItem;
        Solid("Disconnect", "leave", 20, 0, 216, 28, Role.Danger, Role.OnDanger, 12);
        Item = 0;
        Box(0, 35, Width, 390, 16, 0, Role.Panel);
        Label(view.Status, 20, 43, 216, 14, 9, Role.Muted, Align.Center);
        Name(10, 55, 236, 58, 41, Role.Accent);
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], 20, 117 + i * 33.4f, 216, 27.4f, true);
        }

        Item = 0;
        Framed("<", "page:-1", 20, 359, 104, 36);
        Framed(">", "page:1", 132, 359, 104, 36);
        Label(view.Tip, 14, 400, 228, 18, 9, Role.Muted, Align.Center);
    }

    /// <summary>The first menu: page buttons down both sides and Disconnect on top.</summary>
    private void Classic(MenuView view)
    {
        Width = 360;
        Height = 375;
        Item = LastItem;
        Solid("Disconnect", "leave", 72, 0, 216, 26, Role.Danger, Role.OnDanger, 12);
        Item = 0;
        Solid("<", "page:-1", 0, 61, 48, 298, Role.Row, Role.Text, 22);
        Solid(">", "page:1", 312, 61, 48, 298, Role.Row, Role.Text, 22);
        Box(60, 45, 240, 330, 16, 0, Role.Panel);
        Name(66, 44, 228, 56, 39, Role.Accent);
        Label(view.Status, 70, 93, 220, 14, 9, Role.Muted, Align.Center);
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], 72, 111 + i * 35.6f, 216, 28, false);
        }

        Item = 0;
        Label(view.Tip, 70, 356, 220, 16, 9, Role.Muted, Align.Center);
    }

    /// <summary>A games console: a screen in the middle, a pad for pages and categories, and round buttons.</summary>
    private void Handheld(MenuView view)
    {
        const float grip = 98, screen = 254, header = 62, left = grip + 8, inner = screen - 16, top = header + 27;
        Width = grip * 2 + screen;
        Height = 344;
        Box(0, 0, Width, Height, 46, 0, Role.Case);
        Name(30, 2, Width - 60, 58, 50, Role.OnCase);
        Box(grip, header, screen, Height - header - 12, 14, 1, Role.Panel);
        if (!view.Home) Label(view.Title, left + 2, header + 6, 128, 18, 13, Role.Accent, bold: true);
        Label(view.Status, view.Home ? left : left + 134, header + 6, view.Home ? inner : inner - 136, 18, 10, Role.Muted, view.Home ? Align.Center : Align.Right);

        int columns = view.Home ? 2 : 1;
        float pitch = view.Home ? 37 : 32, width = (inner - 6 * (columns - 1)) / columns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], left + i % columns * (width + 6), top + i / columns * pitch, width, pitch - 5, false);
        }

        Item = 0;
        Label(view.Tip, left, top + 7 * 32 - 3, inner, 17, 10, Role.Muted, Align.Center);

        const float padX = grip / 2, padY = 190;
        Label("Category", 8, padY - 68, grip - 16, 16, 11, Role.OnCase, Align.Center, true);
        Box(padX - 46, padY - 46, 92, 92, 46, 1, Role.Panel);
        Pad("turn:-1", padX, padY - 29, 270);
        Pad("turn:1", padX, padY + 29, 90);
        Pad("page:-1", padX - 29, padY, 180);
        Pad("page:1", padX + 29, padY, 0);
        Label("Page " + (view.Page + 1) + "/" + view.Pages, 8, padY + 52, grip - 16, 16, 11, Role.OnCase, Align.Center, true);

        const float right = grip + screen;
        Round(view.Home ? "Join Discord" : "Home", view.Home ? "discord" : "home", right + 7, padY + 7, Role.Row, Role.Text);
        Item = LastItem;
        Round("Disconnect", "leave", right + 15, padY - 83, Role.Danger, Role.OnDanger);
        Item = 0;
    }

    /// <param name="turn">Which way the arrow points, clockwise from right.</param>
    private void Pad(string id, float x, float y, float turn)
    {
        const float size = 28;
        Box(x - size / 2, y - size / 2, size, size, 8, 2, Role.Row);
        Label(">", x - size / 2, y - size / 2, size, size, 19, Role.Accent, Align.Center, true);
        Elements[Elements.Count - 1].Turn = turn;
        Hit(id, x - size / 2, y - size / 2, size, size);
    }

    private void Round(string text, string id, float x, float y, Role color, Role ink)
    {
        const float size = 76;
        Box(x, y, size, size, size / 2, 2, color);
        Label(text, x + 5, y, size - 10, size, 12, ink, Align.Center, true, true);
        Hit(id, x, y, size, size);
    }

    private void OldRow(RowView row, float x, float y, float w, float h, bool frame)
    {
        Role ink = row.Kind == RowKind.Info ? Role.Muted : row.On ? Role.OnAccent : Role.Text;
        if (frame && !row.On) Box(x - 1.5f, y - 1.5f, w + 3, h + 3, 10, 1, Role.Track);
        Box(x, y, w, h, 9, 2, row.On ? Role.Accent : Role.Row);

        if (row.Kind == RowKind.Choice)
        {
            Label("<", x + 6, y, 18, h, 14, Role.Accent, Align.Center, true);
            Label(">", x + w - 24, y, 18, h, 14, Role.Accent, Align.Center, true);
            Label(row.Label + ": " + row.Value, x + 24, y, w - 48, h, 12, ink, Align.Center, true, true);
            Hit("prev:" + row.Id, x, y, w / 2, h);
            Hit("next:" + row.Id, x + w / 2, y, w / 2, h);
            return;
        }

        Label(row.Label, x + 9, y, w - 18, h, 13, ink, Align.Center, true, true);
        if (row.Kind != RowKind.Info) Hit(row.Go ?? "row:" + row.Id, x, y, w, h);
    }

    private void Framed(string text, string id, float x, float y, float w, float h)
    {
        Box(x - 1.5f, y - 1.5f, w + 3, h + 3, 11, 1, Role.Track);
        Box(x, y, w, h, 10, 2, Role.Row);
        Label(text, x, y, w, h, 18, Role.Text, Align.Center, true);
        Hit(id, x, y, w, h);
    }

    /// <summary>A plain button. On layer 0 it floats beside the panel and can be seen from behind.</summary>
    private void Solid(string text, string id, float x, float y, float w, float h, Role color, Role ink, float size, float layer = 0)
    {
        Box(x, y, w, h, 10, layer, color);
        // The page arrows are as big as they should be.
        bool word = text.Length > 1;
        float edge = word ? 9 : 0;
        Label(text, x + edge, y, w - edge * 2, h, size, ink, Align.Center, true, word);
        Hit(id, x, y, w, h);
    }
}

/// <summary>
/// Turns a fingertip's position into presses. A press needs the finger to come in from the front, and the finger
/// has to back off before it can press again, so opening a page never presses what appears under it.
/// </summary>
internal sealed class Fingertip
{
    public const float PressDepth = 10f, ArmDepth = 18f, MaxDepth = -50f;

    private bool armed;

    public void Disarm() => armed = false;

    /// <param name="depth">Millimetres in front of the panel; negative is behind it.</param>
    public string Update(Layout layout, float x, float y, float depth)
    {
        if (depth > ArmDepth) { armed = true; return null; }
        bool overPanel = x >= 0 && x <= layout.Width && y >= 0 && y <= layout.Height;
        if (!overPanel || depth < MaxDepth) { armed = false; return null; }
        if (!armed || depth > PressDepth) return null;
        armed = false;
        return Find(layout.Targets, x, y);
    }

    public static string Find(IReadOnlyList<Target> targets, float x, float y)
    {
        foreach (Target target in targets)
            if (target.Contains(x, y)) return target.Id;
        return null;
    }
}
