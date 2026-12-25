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
    public string Query;
    public bool Typing;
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
    public readonly List<Target> Targets = new();

    protected int Item;

    public const float Thick = 17, Raise = 6;

    public static float Front(float layer) => layer >= 2 ? -Raise - 0.8f * (layer - 2) : -layer;
    public static float Back(float layer) => layer == 0 ? Thick : layer >= 2 ? 0 : 1;

    protected void Box(float x, float y, float w, float h, float radius, float layer, Role color, string motion = null) =>
        Elements.Add(new Element { X = x, Y = y, W = w, H = h, Radius = radius, Layer = layer, Color = color, Motion = motion, Item = Item });

    protected void Bar(float x, float y, float length, float turn, Role color, float layer = 3)
    {
        Box(x - length / 2, y - 1.5f, length, 3, 1.5f, layer, color);
        Elements[Elements.Count - 1].Turn = turn;
    }

    protected void Label(string text, float x, float y, float w, float h, float size, Role color, Align align = Align.Left, bool bold = false, bool grow = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        float layer = 0;
        foreach (Element e in Elements)
            if (e.Text == null && e.Layer > layer && x + w / 2 >= e.X && x + w / 2 < e.X + e.W && y + h / 2 >= e.Y && y + h / 2 < e.Y + e.H) layer = e.Layer;
        Elements.Add(new Element { Text = text, X = x, Y = y, W = w, H = h, Size = size, Layer = layer, Color = color, Align = align, Bold = bold, Grow = grow, Item = Item });
    }

    protected void Hit(string id, float x, float y, float w, float h) => Targets.Add(new Target(id, x, y, w, h, Item));

    protected void Solid(string text, string id, float x, float y, float w, float h, Role color, Role ink, float size, float layer = 0, bool grow = true)
    {
        Box(x, y, w, h, 10, layer, color);
        Label(text, x + 9, y, w - 18, h, size, ink, Align.Center, true, grow);
        Hit(id, x, y, w, h);
    }

    protected void Arrow(int way, float x, float y, float length, float layer = 3)
    {
        float up = (length - 3) * 0.3536f;
        Bar(x, y - up, length, 45 * way, Role.Text, layer);
        Bar(x, y + up, length, -45 * way, Role.Text, layer);
    }
}

internal sealed class Layout : Sheet
{
    public static Style Style;

    public static bool HasHome => Style is not (Style.Slim or Style.Classic);

    public static int PageSize(bool home) => home && HasHome ? 14 : Style == Style.Tiles ? 8 : 7;

    public const int LastItem = 100;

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
        const float edge = 4, header = 68, side = 168, left = edge + 8 + side + 12, top = header + 12, line = 40, gap = 8, foot = 32;
        Width = 792;
        Height = 532;
        Box(0, 0, Width, Height, 20, 0, Role.Case);
        Box(edge, header, Width - edge * 2, Height - header - edge, 16, 1, Role.Panel);
        Box(edge + 8, header + 8, side, Height - header - edge - 16, 12, 1.5f, Role.Rail);
        Name(20, 4, 268, 60, 46, Role.OnCase);
        Elements[Elements.Count - 1].Align = Align.Left;
        Label(view.Title, Width - 236, 10, 220, 28, 20, Role.OnCase, Align.Right, true);
        Label(view.Status, Width - 236, 40, 220, 16, 12, Role.OnCase, Align.Right);
        SearchBox(view, 300, 16, 240, 36);

        for (int i = 0; i < view.Tabs.Length; i++)
        {
            Item = i + 1;
            float y = header + 17 + i * 33;
            bool here = i == view.Tab;
            Box(edge + 16, y, side - 16, 28, 8, 2, here ? Role.Accent : Role.Row);
            Label(view.Tabs[i], edge + 24, y, side - 32, 28, 14, here ? Role.OnAccent : Role.Text, Align.Center, true);
            Hit("tab:" + i, edge + 16, y, side - 16, 28);
        }

        float inner = Width - left - edge - 12, bar = view.Lines > ScreenLines ? 20 : 0;
        float width = (inner - bar - gap) / ScreenColumns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = 21 + i;
            ScreenRow(view.Rows[i], left + i % ScreenColumns * (width + gap), top + i / ScreenColumns * (line + gap), width, line);
        }

        Item = 0;
        float tall = ScreenLines * (line + gap) - gap;
        if (view.Rows.Count == 0) Label(string.IsNullOrEmpty(view.Query) ? "Nothing is on" : "No mods match that", left, top, inner, tall, 18, Role.Muted, Align.Center);
        if (bar > 0)
        {
            float thumb = tall * ScreenLines / view.Lines, x = left + inner - 8;
            Box(x, top, 8, tall, 4, 1.5f, Role.Rail);
            Box(x, top + (tall - thumb) * view.Line / (view.Lines - ScreenLines), 8, thumb, 4, 2, Role.Track);
            Hit("scroll:-" + ScreenLines, x - 8, top, 20, tall / 2);
            Hit("scroll:" + ScreenLines, x - 8, top + tall / 2, 20, tall / 2);
        }

        float footTop = Height - edge - 12 - foot;
        Label(view.Tip, left, top + tall + 4, inner, 20, 12, Role.Muted, Align.Center);
        Elements[Elements.Count - 1].Motion = TipLine;
        Item = 50;
        Solid("Join Discord", "discord", left, footTop, (inner - gap) / 2, foot, Role.Row, Role.Text, 15, 2, false);
        Item = LastItem;
        Solid("Disconnect", "leave", left + (inner + gap) / 2, footTop, (inner - gap) / 2, foot, Role.Danger, Role.OnDanger, 15, 2, false);
        Item = 0;
    }

    private void SearchBox(MenuView view, float x, float y, float w, float h)
    {
        Item = 51;
        if (view.Typing) Box(x - 2, y - 2, w + 4, h + 4, 12, 1, Role.Text);
        Box(x, y, w, h, 10, 2, Role.Panel);
        bool empty = string.IsNullOrEmpty(view.Query);
        float close = view.Query != null ? 36 : 0;
        Label(empty && !view.Typing ? "Search" : view.Query + (view.Typing ? "|" : ""), x + 12, y, w - 24 - close, h, 15, empty && !view.Typing ? Role.Muted : Role.Text, Align.Left, true);
        Hit("search", x, y, w - close, h);
        if (close > 0)
        {
            Bar(x + w - 18, y + h / 2, 14, 45, Role.Text);
            Bar(x + w - 18, y + h / 2, 14, -45, Role.Text);
            Hit("done", x + w - close, y, close, h);
        }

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

        Label(row.Label, x + 30, y + 3, w - 60, 16, 11, Role.Muted, Align.Center, true);
        Label(row.Value, x + 30, y + 16, w - 60, 22, 15, Role.Text, Align.Center, true);
        Arrow(-1, x + 16, y + h / 2, 10);
        Arrow(1, x + w - 16, y + h / 2, 10);
        Hit("prev:" + row.Id, x, y, 36, h);
        Hit("next:" + row.Id, x + 36, y, w - 36, h);
    }

    private void Name(float x, float y, float w, float h, float size, Role color)
    {
        Label("Chud Menu", x, y, w, h, size, color, Align.Center, true);
        Elements[Elements.Count - 1].Raised = true;
    }

    private void Tiles(MenuView view)
    {
        const float edge = 4, header = 76, left = 16, inner = 316, gap = 8, tile = 44, top = header + 12, foot = 32;
        Width = left * 2 + inner;
        Height = 356;
        Box(0, 0, Width, Height, 18, 0, Role.Case);
        Box(edge, header, Width - edge * 2, Height - header - edge, 14, 1, Role.Panel);
        Name(left, 1, inner, 54, 44, Role.OnCase);
        if (!view.Home) Label(view.Title, left, 54, 160, 18, 13, Role.OnCase, bold: true);
        Label(view.Status, view.Home ? left : left + inner - 144, 54, view.Home ? inner : 144, 18, 11, Role.OnCase, view.Home ? Align.Center : Align.Right);

        int columns = view.Home ? 3 : 2;
        float width = (inner - gap * (columns - 1)) / columns, tall = view.Home ? 34 : tile;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            Tile(view.Rows[i], left + i % columns * (width + gap), top + i / columns * (tall + gap), Wide(view, i, columns) ? inner : width, tall);
        }

        Item = 0;
        Label(view.Tip, left, top + 4 * (tile + gap) - 6, inner, 16, 10, Role.Muted, Align.Center);
        float footTop = Height - edge - 12 - foot;
        Solid(view.Home ? "Join Discord" : "Home", view.Home ? "discord" : "home", left, footTop, 100, foot, Role.Row, Role.Text, 12, 2);
        if (view.Home) Solid("Search", "search", left + 216, footTop, 100, foot, Role.Row, Role.Text, 12, 2);
        Item = LastItem;
        Solid("Disconnect", "leave", left + 108, footTop, 100, foot, Role.Danger, Role.OnDanger, 12, 2);
        Item = 0;
        if (view.Pages < 2) return;
        Turn(-1, left + inner - 100, footTop, 32, foot);
        Label(view.Page + 1 + "/" + view.Pages, left + inner - 68, footTop, 36, foot, 11, Role.Muted, Align.Center);
        Turn(1, left + inner - 32, footTop, 32, foot);
    }

    private static bool Wide(MenuView view, int i, int columns) => view.Home && i == view.Rows.Count - 1 && i % columns == 0;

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

        Label(row.Label, x + 8, y + 3, w - 16, 16, 11, Role.Muted, Align.Center, true);
        Label(row.Value, x + 28, y + 18, w - 56, 22, 13, Role.Text, Align.Center, true, true);
        Arrow(-1, x + 16, y + 29, 9);
        Arrow(1, x + w - 16, y + 29, 9);
        Hit("prev:" + row.Id, x, y, w / 2, h);
        Hit("next:" + row.Id, x + w / 2, y, w / 2, h);
    }

    private void Slim(MenuView view)
    {
        Width = 256;
        Height = 424;
        Item = LastItem;
        Solid("Disconnect", "leave", 20, 0, 216, 28, Role.Danger, Role.OnDanger, 12);
        Item = 0;
        Box(0, 36, Width, 388, 16, 0, Role.Panel);
        Label(view.Status, 20, 44, 216, 14, 9, Role.Muted, Align.Center);
        Name(10, 56, 236, 56, 41, Role.Accent);
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], 20, 116 + i * 34, 216, 28, true);
        }

        Item = 0;
        Turn(-1, 20, 360, 104, 36, 2, true);
        Turn(1, 132, 360, 104, 36, 2, true);
        Label(view.Tip, 20, 402, 216, 16, 9, Role.Muted, Align.Center);
    }

    private void Classic(MenuView view)
    {
        Width = 360;
        Height = 372;
        Item = LastItem;
        Solid("Disconnect", "leave", 72, 0, 216, 28, Role.Danger, Role.OnDanger, 12);
        Item = 0;
        Turn(-1, 0, 60, 48, 296, 0);
        Turn(1, 312, 60, 48, 296, 0);
        Box(60, 44, 240, 328, 16, 0, Role.Panel);
        Name(66, 44, 228, 52, 39, Role.Accent);
        Label(view.Status, 72, 94, 216, 14, 9, Role.Muted, Align.Center);
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], 72, 112 + i * 34, 216, 28, false);
        }

        Item = 0;
        Label(view.Tip, 72, 350, 216, 16, 9, Role.Muted, Align.Center);
    }

    private void Frame(MenuView view)
    {
        const float left = 20, inner = 230, top = 72;
        Width = 270;
        Height = 392;
        Box(0, 28, Width, 352, 24, 0, Role.Case);
        Box(8, 36, Width - 16, 336, 16, 1, Role.Panel);
        Box(10, 0, Width - 20, 52, 16, 2, Role.Case);
        Name(20, 0, Width - 40, 52, 40, Role.OnCase);
        if (!view.Home) Label(view.Title + "  " + (view.Page + 1) + "/" + view.Pages, left, 54, 126, 16, 11, Role.Text, bold: true);
        Label(view.Status, view.Home ? left : left + 130, 54, view.Home ? inner : 100, 16, 9.5f, Role.Muted, view.Home ? Align.Center : Align.Right);

        int columns = view.Home ? 2 : 1;
        float row = 28, gap = 6, width = (inner - gap * (columns - 1)) / columns;
        for (int i = 0; i < view.Rows.Count; i++)
        {
            Item = i + 1;
            OldRow(view.Rows[i], left + i % columns * (width + gap), top + i / columns * (row + gap), Wide(view, i, columns) ? inner : width, row, false);
        }

        Item = 0;
        Label(view.Tip, left, 306, inner, 16, 9.5f, Role.Muted, Align.Center);
        if (view.Home)
        {
            Solid("Join Discord", "discord", left, 324, width, 28, Role.Row, Role.Text, 12, 2);
            Solid("Search", "search", left + width + gap, 324, width, 28, Role.Row, Role.Text, 12, 2);
        }
        else
        {
            Turn(-1, left, 324, 52, 28);
            Solid("Home", "home", left + 60, 324, inner - 120, 28, Role.Row, Role.Text, 12, 2);
            Turn(1, left + inner - 52, 324, 52, 28);
        }

        Item = LastItem;
        Solid("Disconnect", "leave", 56, 360, Width - 112, 32, Role.Danger, Role.OnDanger, 13, 2);
        Item = 0;
    }

    private void OldRow(RowView row, float x, float y, float w, float h, bool frame)
    {
        Role ink = row.Kind == RowKind.Info ? Role.Muted : row.On ? Role.OnAccent : Role.Text;
        if (frame && !row.On) Outline(x, y, w, h);
        Box(x, y, w, h, 10, 2, row.On ? Role.Accent : Role.Row);

        if (row.Kind == RowKind.Choice)
        {
            Label(row.Label, x + 24, y, w - 48, 13, 10, Role.Muted, Align.Center, true);
            Label(row.Value, x + 24, y + 12, w - 48, 16, 13, Role.Text, Align.Center, true);
            Arrow(-1, x + 14, y + h / 2, 8);
            Arrow(1, x + w - 14, y + h / 2, 8);
            Hit("prev:" + row.Id, x, y, w / 2, h);
            Hit("next:" + row.Id, x + w / 2, y, w / 2, h);
            return;
        }

        Label(row.Label, x + 9, y, w - 18, h, 13, ink, Align.Center, true, true);
        if (row.Kind != RowKind.Info) Hit(row.Go ?? "row:" + row.Id, x, y, w, h);
    }

    private void Outline(float x, float y, float w, float h) => Box(x - 1.5f, y - 1.5f, w + 3, h + 3, 11.5f, 1, Role.Track);

    private void Turn(int way, float x, float y, float w, float h, float layer = 2, bool frame = false)
    {
        if (frame) Outline(x, y, w, h);
        Box(x, y, w, h, 10, layer, Role.Row);
        Arrow(way, x + w / 2, y + h / 2, 12, layer + 1);
        Hit("page:" + way, x, y, w, h);
    }
}

internal sealed class Fingertip
{
    public const float PressDepth = 10f, ArmDepth = 18f, MaxDepth = -50f;

    private bool armed;

    public void Disarm() => armed = false;

    public string Update(Sheet layout, float x, float y, float depth)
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
