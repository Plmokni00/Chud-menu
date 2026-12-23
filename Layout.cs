using System.Collections.Generic;

namespace Chud.UI;

internal enum RowKind { Command, Switch, Choice, Info }

internal sealed class RowView
{
    public string Id, Label, Value;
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

internal enum Align { Left, Center, Right }

/// <summary>A filled rounded box, or a line of text when <see cref="Text"/> is set.</summary>
internal sealed class Element
{
    public float X, Y, W, H, Radius, Size;
    public int Layer;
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

/// <summary>
/// Places the menu. Units are millimetres from the top-left corner of the panel; no Unity types, so the tests
/// and the preview use exactly what the game draws.
/// </summary>
internal sealed class Layout
{
    public const float Width = 310f, Height = 350f;
    public const int RowsPerPage = 7;
    public const float RailWidth = 82f, Pad = 10f;
    private const float RowHeight = 32f, RowPitch = 35f, RowsTop = 50f, HeaderHeight = 42f;
    private const float Left = RailWidth + Pad, Inner = Width - RailWidth - Pad * 2f;
    private const float FootTop = Height - Pad - 28f;

    public readonly List<Element> Elements = new();
    public readonly List<Target> Targets = new();

    public Layout(MenuView view)
    {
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

    private void Rail(MenuView view)
    {
        float pitch = (Height - RowsTop - Pad + 3) / view.Tabs.Length;
        for (int i = 0; i < view.Tabs.Length; i++)
        {
            float y = RowsTop + i * pitch;
            bool here = i == view.Tab;
            if (here) Box(5, y, RailWidth - 10, pitch - 3, 7, 2, Role.Accent, "tab");
            Label(view.Tabs[i], Pad + 2, y, RailWidth - Pad * 2 - 2, pitch - 3, 10.5f, here ? Role.OnAccent : Role.Muted, bold: here);
            Targets.Add(new Target("tab:" + i, 3, y - 1.5f, RailWidth - 6, pitch));
        }
    }

    private void Row(RowView row, float y)
    {
        float mid = y + RowHeight / 2f;
        float right = Left + Inner;
        float textX = Left + 10;
        // The whole button lights up while the mod is on.
        Role ink = row.On ? Role.OnAccent : Role.Text;
        Box(Left, y, Inner, RowHeight, 9, 1, row.On ? Role.Accent : Role.Row);

        if (row.CanPin)
        {
            Box(Left + 9, mid - 4, 8, 8, 4, 2, row.On ? Role.OnAccent : row.Pinned ? Role.Accent : Role.Track);
            if (!row.Pinned) Box(Left + 11, mid - 2, 4, 4, 2, 3, row.On ? Role.Accent : Role.Row);
            Targets.Add(new Target("pin:" + row.Id, Left, y, 25, RowHeight));
            textX = Left + 26;
        }

        float control = right - 8;
        switch (row.Kind)
        {
            case RowKind.Choice:
                control = right - 108;
                Label("<", control, y, 26, RowHeight, 14, Role.Accent, Align.Center, true);
                Label(row.Value, control + 26, y, 54, RowHeight, 9.5f, Role.Text, Align.Center, true);
                Label(">", control + 80, y, 26, RowHeight, 14, Role.Accent, Align.Center, true);
                Targets.Add(new Target("prev:" + row.Id, control - 1, y, 53, RowHeight));
                Targets.Add(new Target("next:" + row.Id, control + 52, y, 56, RowHeight));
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

    private void Box(float x, float y, float w, float h, float radius, int layer, Role color, string motion = null) =>
        Elements.Add(new Element { X = x, Y = y, W = w, H = h, Radius = radius, Layer = layer, Color = color, Motion = motion });

    private void Label(string text, float x, float y, float w, float h, float size, Role color, Align align = Align.Left, bool bold = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        Elements.Add(new Element { Text = text, X = x, Y = y, W = w, H = h, Size = size, Layer = 4, Color = color, Align = align, Bold = bold });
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
    public string Update(IReadOnlyList<Target> targets, float x, float y, float depth)
    {
        if (depth > ArmDepth) { armed = true; return null; }
        bool overPanel = x >= 0 && x <= Layout.Width && y >= 0 && y <= Layout.Height;
        if (!overPanel || depth < MaxDepth) { armed = false; return null; }
        if (!armed || depth > PressDepth) return null;
        armed = false;
        return Find(targets, x, y);
    }

    public static string Find(IReadOnlyList<Target> targets, float x, float y)
    {
        foreach (Target target in targets)
            if (target.Contains(x, y)) return target.Id;
        return null;
    }
}
