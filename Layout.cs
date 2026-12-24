using System.Collections.Generic;

namespace Chud.UI;

internal enum RowKind { Command, Switch, Choice, Info }

internal sealed class RowView
{
    public string Id, Label, Value;
    public string Go;
    public RowKind Kind;
    public bool On;
}

internal sealed class MenuView
{
    public bool Home;
    public string Title;
    public int Page, Pages;
    public string Status, Tip;
    public string[] Tabs;
    public int Tab, Line, Lines;
    public List<RowView> Rows = new();
}

internal enum Style { Tiles, Slim, Classic, Frame }

internal enum Align { Left, Center, Right }

internal sealed class Element
{
    public float X, Y, W, H, Radius, Size;
    public float Turn;
    public float Layer;
    public Role Color;
    public string Text, Motion;
    public Align Align;
    public bool Bold;
    public bool Grow;
    public bool Raised;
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

internal abstract class Sheet
{
    public float Width { get; protected set; }
    public float Height { get; protected set; }
    public const float MinText = 0.5f;
    public const float MaxText = 1.8f;

    public readonly List<Element> Elements = new();

    protected int Item;

    public const float Thick = 17, Raise = 6;

    public static float Front(float layer) => layer >= 2 ? -Raise : -layer;
    public static float Back(float layer) => layer == 0 ? Thick : layer >= 2 ? 0 : 1;

    protected void Box(float x, float y, float w, float h, float radius, float layer, Role color, string motion = null) =>
        Elements.Add(new Element { X = x, Y = y, W = w, H = h, Radius = radius, Layer = layer, Color = color, Motion = motion, Item = Item });

    protected void Label(string text, float x, float y, float w, float h, float size, Role color, Align align = Align.Left, bool bold = false, bool grow = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        float layer = 0;
        foreach (Element e in Elements)
            if (e.Text == null && e.Layer > layer && x + w / 2 >= e.X && x + w / 2 < e.X + e.W && y + h / 2 >= e.Y && y + h / 2 < e.Y + e.H) layer = e.Layer;
        Elements.Add(new Element { Text = text, X = x, Y = y, W = w, H = h, Size = size, Layer = layer, Color = color, Align = align, Bold = bold, Grow = grow, Item = Item });
    }
}

internal sealed class Layout : Sheet
{
    public static Style Style;

    public static bool HasHome => Style is not (Style.Slim or Style.Classic);

    public static int PageSize(bool home) => home && HasHome ? 12 : Style == Style.Tiles ? 8 : 7;

    public const int LastItem = 100;

    public readonly List<Target> Targets = new();

    private void Hit(string id, float x, float y, float w, float h) => Targets.Add(new Target(id, x, y, w, h, Item));

    public Layout(MenuView view)
    {
        if (Style == Style.Slim) Slim(view);
        else if (Style == Style.Classic) Classic(view);
        else if (Style == Style.Frame) Frame(view);
        else Tiles(view);
    }

    public const int ScreenLines = 8, ScreenColumns = 2;
    public const string TipLine = "tip";

    private Layout() { }

    public static Layout Screen(MenuView view)
    {
        var made = new Layout();
        made.Window(view);
        return made;
    }

    private void Window(MenuView view)
    {
        const float edge = 5, header = 66, side = 166, left = edge + 7 + side + 12, top = header + 12, line = 40, gap = 6, foot = 32;
        Width = 790;
        Height = 520;
        Box(0, 0, Width, Height, 20, 0, Role.Case);
        Box(edge, header, Width - edge * 2, Height - header - edge, 15, 1, Role.Panel);
        Box(edge + 7, header + 7, side, Height - header - edge - 14, 11, 1.5f, Role.Rail);
        Name(16, 4, 262, 58, 46, Role.OnCase);
        Label(view.Title, Width - 320, 9, 300, 28, 20, Role.OnCase, Align.Right, true);
        Label(view.Status, Width - 320, 38, 300, 18, 12, Role.OnCase, Align.Right);

        for (int i = 0; i < view.Tabs.Length; i++)
        {
            Item = i + 1;
            float y = top + 2 + i * 35;
            bool here = i == view.Tab;
            Box(edge + 13, y, side - 12, 30, 9, 2, here ? Role.Accent : Role.Row);
            Label(view.Tabs[i], edge + 21, y, side - 28, 30, 14, here ? Role.OnAccent : Role.Text, Align.Center, true);
            Hit("tab:" + i, edge + 13, y, side - 12, 30);
        }

        float inner = Width - left - 17, bar = view.Lines > ScreenLines ? 18 : 0;
        float width = (inner - bar - gap) / ScreenColumns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = 21 + i;
            ScreenRow(view.Rows[i], left + i % ScreenColumns * (width + gap), top + i / ScreenColumns * (line + gap), width, line);
        }

        Item = 0;
        float tall = ScreenLines * (line + gap) - gap;
        if (view.Rows.Count == 0) Label("Nothing is on.", left, top, inner, tall, 18, Role.Muted, Align.Center);
        if (bar > 0)
        {
            float thumb = tall * ScreenLines / view.Lines, x = left + inner - 10;
            Box(x, top, 10, tall, 5, 1.5f, Role.Rail);
            Box(x, top + (tall - thumb) * view.Line / (view.Lines - ScreenLines), 10, thumb, 5, 2, Role.Accent);
            Hit("scroll:-" + ScreenLines, x - 4, top, 18, tall / 2);
            Hit("scroll:" + ScreenLines, x - 4, top + tall / 2, 18, tall / 2);
        }

        float footTop = Height - edge - 9 - foot;
        Label(view.Tip, left, footTop - 26, inner, 20, 12, Role.Muted, Align.Center);
        Elements[Elements.Count - 1].Motion = TipLine;
        Item = 50;
        Solid("Join Discord", "discord", left, footTop, (inner - gap) / 2, foot, Role.Row, Role.Text, 13, 2);
        Item = LastItem;
        Solid("Disconnect", "leave", left + (inner + gap) / 2, footTop, (inner - gap) / 2, foot, Role.Danger, Role.OnDanger, 13, 2);
        Item = 0;
    }

    private void ScreenRow(RowView row, float x, float y, float w, float h)
    {
        if (row.Kind == RowKind.Info)
        {
            Label(row.Label, x + 8, y, w - 16, h, 13, Role.Muted, Align.Center);
            return;
        }

        Box(x, y, w, h, 10, 2, row.On ? Role.Accent : Role.Row);
        if (row.Kind != RowKind.Choice)
        {
            Label(row.Label, x + 10, y, w - 20, h, 11, row.On ? Role.OnAccent : Role.Text, Align.Center, true, true);
            Hit("row:" + row.Id, x, y, w, h);
            return;
        }

        float half = w * 0.54f;
        Label(row.Label, x + 11, y, half - 13, h, 14, Role.Text, Align.Left, true);
        Label("<", x + half, y, 24, h, 18, Role.Accent, Align.Center, true);
        Label(row.Value, x + half + 24, y, w - half - 50, h, 14, Role.Text, Align.Center, true);
        Label(">", x + w - 26, y, 24, h, 18, Role.Accent, Align.Center, true);
        Hit("next:" + row.Id, x, y, half, h);
        Hit("prev:" + row.Id, x + half, y, 26, h);
        Hit("next:" + row.Id, x + half + 26, y, w - half - 26, h);
    }

    private void Name(float x, float y, float w, float h, float size, Role color)
    {
        Label("Chud Menu", x, y, w, h, size, color, Align.Center, true);
        Elements[Elements.Count - 1].Raised = true;
    }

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

    private void Frame(MenuView view)
    {
        const float left = 20, inner = 230, top = 75;
        Width = 270;
        Height = 394;
        Box(0, 27, Width, 354, 24, 0, Role.Case);
        Box(8, 35, Width - 16, 338, 16, 1, Role.Panel);
        Box(18, 0, Width - 36, 55, 16, 2, Role.Case);
        Name(21, 1, Width - 42, 53, 40, Role.OnCase);
        if (!view.Home) Label(view.Title + "  " + (view.Page + 1) + "/" + view.Pages, left + 2, 58, 124, 15, 11, Role.Accent, bold: true);
        Label(view.Status, view.Home ? left : left + 130, 58, view.Home ? inner : 100, 15, 9.5f, Role.Muted, view.Home ? Align.Center : Align.Right);

        int columns = view.Home ? 2 : 1;
        float pitch = view.Home ? 39 : 33.5f, width = (inner - 6 * (columns - 1)) / columns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], left + i % columns * (width + 6), top + i / columns * pitch, width, pitch - 5, false);
        }

        Item = 0;
        Label(view.Tip, left, 306, inner, 15, 9.5f, Role.Muted, Align.Center);
        Solid("<", "page:-1", left, 323, 54, 30, Role.Row, Role.Accent, 18, 2);
        Solid(view.Home ? "Join Discord" : "Home", view.Home ? "discord" : "home", left + 60, 323, inner - 120, 30, Role.Row, Role.Text, 12, 2);
        Solid(">", "page:1", left + inner - 54, 323, 54, 30, Role.Row, Role.Accent, 18, 2);
        Item = LastItem;
        Solid("Disconnect", "leave", 54, 360, Width - 108, 34, Role.Danger, Role.OnDanger, 13, 2);
        Item = 0;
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

    private void Solid(string text, string id, float x, float y, float w, float h, Role color, Role ink, float size, float layer = 0)
    {
        Box(x, y, w, h, 10, layer, color);
        bool word = text.Length > 1;
        float edge = word ? 9 : 0;
        Label(text, x + edge, y, w - edge * 2, h, size, ink, Align.Center, true, word);
        Hit(id, x, y, w, h);
    }
}

internal sealed class Fingertip
{
    public const float PressDepth = 10f, ArmDepth = 18f, MaxDepth = -50f;

    private bool armed;

    public void Disarm() => armed = false;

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
