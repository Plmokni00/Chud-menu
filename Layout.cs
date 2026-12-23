using System.Collections.Generic;

namespace Chud.UI;

internal enum RowKind { Command, Switch, Choice, Info }

internal sealed class RowView
{
    public string Id, Label, Value;
    /// <summary>What pressing it does, when that is not simply "row:" and the id.</summary>
    public string Go;
    public RowKind Kind;
    public bool On, Pinned, CanPin;
}

/// <summary>Everything the menu shows at one moment.</summary>
internal sealed class MenuView
{
    public string[] Tabs;
    public int Tab, Page, Pages;
    public string Status, Tip;
    public bool CanLeave;
    public List<RowView> Rows = new();
}

/// <summary>New has tabs down the side. The other two are the older menus, where a home page leads to the rest.</summary>
internal enum Style { New, Modern, Normal }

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
}

internal readonly struct Target
{
    public readonly string Id;
    public readonly float X, Y, W, H;

    public Target(string id, float x, float y, float w, float h) { Id = id; X = x; Y = y; W = w; H = h; }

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

    public readonly List<Element> Elements = new();

    protected void Box(float x, float y, float w, float h, float radius, float layer, Role color, string motion = null) =>
        Elements.Add(new Element { X = x, Y = y, W = w, H = h, Radius = radius, Layer = layer, Color = color, Motion = motion });

    protected void Label(string text, float x, float y, float w, float h, float size, Role color, Align align = Align.Left, bool bold = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        Elements.Add(new Element { Text = text, X = x, Y = y, W = w, H = h, Size = size, Layer = 4, Color = color, Align = align, Bold = bold });
    }
}

/// <summary>
/// Places the menu. Units are millimetres from the top-left corner of the panel; no Unity types, so the tests
/// and the preview use exactly what the game draws.
/// </summary>
internal sealed class Layout : Sheet
{
    public const int RowsPerPage = 7;
    public static Style Style;

    private const float NewWidth = 356f, NewHeight = 350f, RailWidth = 100f, Pad = 10f;
    private const float RowHeight = 32f, RowPitch = 35f, RowsTop = 50f, HeaderHeight = 42f;
    private const float Left = RailWidth + Pad, Inner = NewWidth - RailWidth - Pad * 2f;
    private const float FootTop = NewHeight - Pad - 28f;

    public readonly List<Target> Targets = new();

    public Layout(MenuView view)
    {
        if (Style == Style.Modern) Modern(view);
        else if (Style == Style.Normal) Normal(view);
        else New(view);
    }

    private void New(MenuView view)
    {
        Width = NewWidth;
        Height = NewHeight;
        Box(0, 0, Width, Height, 14, 0, Role.Panel);
        Box(0, 0, RailWidth, Height, 14, 1, Role.Rail);
        // One dark band across the top and down the side, with the name running over both.
        Box(0, 0, Width, HeaderHeight, 14, 1, Role.Rail);
        Label("Chud Menu", Pad + 4, 0, 180, HeaderHeight, 22, Role.Accent, bold: true);
        Label(view.Status, Width - Pad - 104, 0, 100, HeaderHeight, 9, Role.Muted, Align.Right);
        Rail(view);
        for (int i = 0; i < view.Rows.Count; i++) Row(view.Rows[i], RowsTop + i * RowPitch);
        if (view.Rows.Count == 0) Label(view.Tip, Left + 2, RowsTop, Inner - 4, 40, 10, Role.Muted);
        else Label(view.Tip, Left + 2, RowsTop + RowsPerPage * RowPitch - 3, Inner - 4, 17, 8.5f, Role.Muted);
        Foot(view);
    }

    /// <summary>One column with a frame round every button and the page buttons at the bottom.</summary>
    private void Modern(MenuView view)
    {
        Width = 256;
        Height = 415;
        Solid("Disconnect", "leave", 20, 0, 216, 28, Role.Danger, Role.OnDanger, 12);
        Box(0, 35, Width, 380, 16, 0, Role.Panel);
        Label(view.Status, 20, 43, 216, 14, 9, Role.Muted, Align.Center);
        Label("Chud Menu", 14, 58, 228, 38, 28, Role.Accent, Align.Center, true);
        for (int i = 0; i < view.Rows.Count; i++) OldRow(view.Rows[i], 20, 107 + i * 33.4f, 216, 27.4f, true);
        Framed("<", "page:-1", 20, 349, 104, 36);
        Framed(">", "page:1", 132, 349, 104, 36);
        Label(view.Tip, 14, 390, 228, 18, 9, Role.Muted, Align.Center);
    }

    /// <summary>The first menu: page buttons down both sides and Disconnect on top.</summary>
    private void Normal(MenuView view)
    {
        Width = 360;
        Height = 365;
        Solid("Disconnect", "leave", 72, 0, 216, 26, Role.Danger, Role.OnDanger, 12);
        Solid("<", "page:-1", 0, 61, 48, 288, Role.Row, Role.Text, 22);
        Solid(">", "page:1", 312, 61, 48, 288, Role.Row, Role.Text, 22);
        Box(60, 45, 240, 320, 16, 0, Role.Panel);
        Label("Chud Menu", 70, 51, 220, 32, 26, Role.Accent, Align.Center, true);
        Label(view.Status, 70, 83, 220, 14, 9, Role.Muted, Align.Center);
        for (int i = 0; i < view.Rows.Count; i++) OldRow(view.Rows[i], 72, 101 + i * 35.6f, 216, 28, false);
        Label(view.Tip, 70, 346, 220, 16, 9, Role.Muted, Align.Center);
    }

    private void OldRow(RowView row, float x, float y, float w, float h, bool frame)
    {
        Role ink = row.Kind == RowKind.Info ? Role.Muted : row.On ? Role.OnAccent : Role.Text;
        if (frame && !row.On) Box(x - 1.5f, y - 1.5f, w + 3, h + 3, 10, 1, Role.Track);
        Box(x, y, w, h, 9, 2, row.On ? Role.Accent : Role.Row);
        // The label stays in the middle of the button, so both sides give up the same space.
        float side = row.CanPin ? 24 : 6;
        if (row.CanPin) Pin(row, x, y, h, 3);

        if (row.Kind == RowKind.Choice)
        {
            Label("<", x + side, y, 18, h, 14, Role.Accent, Align.Center, true);
            Label(">", x + w - 24, y, 18, h, 14, Role.Accent, Align.Center, true);
            Label(row.Label + ": " + row.Value, x + side + 18, y, w - side - 42, h, 12, ink, Align.Center, true);
            Targets.Add(new Target("prev:" + row.Id, x + 25, y, w / 2 - 25, h));
            Targets.Add(new Target("next:" + row.Id, x + w / 2, y, w / 2, h));
            return;
        }

        Label(row.Label, x + side, y, w - side * 2, h, 13, ink, Align.Center, true);
        if (row.Kind == RowKind.Info) return;
        float from = row.CanPin ? 25 : 0;
        Targets.Add(new Target(row.Go ?? "row:" + row.Id, x + from, y, w - from, h));
    }

    private void Framed(string text, string id, float x, float y, float w, float h)
    {
        Box(x - 1.5f, y - 1.5f, w + 3, h + 3, 11, 1, Role.Track);
        Box(x, y, w, h, 10, 2, Role.Row);
        Label(text, x, y, w, h, 18, Role.Text, Align.Center, true);
        Targets.Add(new Target(id, x, y, w, h));
    }

    /// <summary>A button that floats beside the panel.</summary>
    private void Solid(string text, string id, float x, float y, float w, float h, Role color, Role ink, float size)
    {
        Box(x, y, w, h, 10, 0, color);
        Label(text, x, y, w, h, size, ink, Align.Center, true);
        Targets.Add(new Target(id, x, y, w, h));
    }

    private void Pin(RowView row, float x, float y, float h, int layer)
    {
        float mid = y + h / 2f;
        Box(x + 9, mid - 4, 8, 8, 4, layer, row.On ? Role.OnAccent : row.Pinned ? Role.Accent : Role.Track);
        if (!row.Pinned) Box(x + 11, mid - 2, 4, 4, 2, layer + 0.5f, row.On ? Role.Accent : Role.Row);
        Targets.Add(new Target("pin:" + row.Id, x, y, 25, h));
    }

    private void Rail(MenuView view)
    {
        float pitch = (Height - RowsTop - Pad + 3) / view.Tabs.Length;
        for (int i = 0; i < view.Tabs.Length; i++)
        {
            float y = RowsTop + i * pitch;
            bool here = i == view.Tab;
            if (here) Box(5, y, RailWidth - 10, pitch - 3, 7, 2, Role.Accent, "tab");
            Label(view.Tabs[i], Pad, y, RailWidth - Pad * 2, pitch - 3, 10, here ? Role.OnAccent : Role.Muted, bold: here);
            Targets.Add(new Target("tab:" + i, 3, y - 1.5f, RailWidth - 6, pitch));
        }
    }

    private void Row(RowView row, float y)
    {
        float right = Left + Inner;
        float textX = Left + 10;
        // The whole button lights up while the mod is on.
        Role ink = row.On ? Role.OnAccent : Role.Text;
        Box(Left, y, Inner, RowHeight, 9, 1, row.On ? Role.Accent : Role.Row);

        if (row.CanPin)
        {
            Pin(row, Left, y, RowHeight, 2);
            textX = Left + 26;
        }

        float control = right - 8;
        switch (row.Kind)
        {
            case RowKind.Choice:
                control = right - 106;
                Label("<", control, y, 20, RowHeight, 14, Role.Accent, Align.Center, true);
                Label(row.Value, control + 20, y, 64, RowHeight, 9.5f, Role.Text, Align.Center, true);
                Label(">", control + 84, y, 20, RowHeight, 14, Role.Accent, Align.Center, true);
                Targets.Add(new Target("prev:" + row.Id, control - 1, y, 53, RowHeight));
                Targets.Add(new Target("next:" + row.Id, control + 52, y, 54, RowHeight));
                break;
            case RowKind.Command:
                control = right - 24;
                Label(">", control, y, 16, RowHeight, 14, Role.Muted, Align.Center, true);
                break;
        }

        if (row.Kind is RowKind.Switch or RowKind.Command)
            Targets.Add(new Target("row:" + row.Id, textX - 1, y, right - textX + 1, RowHeight));
        Label(row.Label, textX, y, control - textX - 4, RowHeight, 11.5f, row.Kind == RowKind.Info ? Role.Muted : ink, bold: row.On);
    }

    private void Foot(MenuView view)
    {
        if (view.CanLeave)
        {
            Box(Left, FootTop, 92, 28, 9, 1, Role.Danger);
            Label("Leave room", Left, FootTop, 92, 28, 10.5f, Role.OnDanger, Align.Center, true);
            Targets.Add(new Target("leave", Left, FootTop, 92, 28));
        }

        if (view.Pages < 2) return;
        float right = Left + Inner;
        Step("<", "page:-1", right - 104);
        Label(view.Page + 1 + " / " + view.Pages, right - 70, FootTop, 36, 28, 9.5f, Role.Muted, Align.Center);
        Step(">", "page:1", right - 34);
    }

    private void Step(string glyph, string id, float x)
    {
        Box(x, FootTop, 34, 28, 9, 1, Role.Row);
        Label(glyph, x, FootTop, 34, 28, 14, Role.Accent, Align.Center, true);
        Targets.Add(new Target(id, x, FootTop, 34, 28));
    }
}

/// <summary>
/// Turns a fingertip's position into presses. A press needs the finger to come in from the front, and the finger
/// has to back off before it can press again, so opening a page never presses what appears under it.
/// </summary>
internal sealed class Fingertip
{
    public const float PressDepth = 6f, ArmDepth = 14f, MaxDepth = -50f;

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
