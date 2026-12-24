namespace Chud.UI;

/// <summary>A colour as 0xRRGGBB. Free of Unity types so the layout can be tested and previewed outside the game.</summary>
internal readonly struct Rgb
{
    public readonly int Hex;

    public Rgb(int hex) => Hex = hex;

    public Rgb Darker(float keep) => (int)(((Hex >> 16) & 255) * keep) << 16 | (int)(((Hex >> 8) & 255) * keep) << 8 | (int)((Hex & 255) * keep);

    public static implicit operator Rgb(int hex) => new(hex);
}

internal enum Role { Panel, Rail, Row, Track, Text, Muted, Accent, OnAccent, Danger, OnDanger, Warn, OnWarn, Case, OnCase }

/// <summary>A color set. Text is only ever white, gray or black, whichever reads best on what is behind it.</summary>
internal sealed class Theme
{
    public string Name;
    private const int White = 0xFFFFFF, Gray = 0xB4B4B4, Black = 0x000000;

    public Rgb Panel, Rail, Row, Track, Accent;
    public Rgb Danger = 0xA33127, Warn = 0xE88F3C;

    /// <summary>What the accent fades to.</summary>
    public Rgb Deep;

    /// <summary>For accents dark enough to need it.</summary>
    public bool WhiteOnAccent;

    /// <summary>The top and the edge of Tiles, for themes whose accent is too light for that much of it.</summary>
    public Rgb? Case;

    public Rgb this[Role role] => role switch
    {
        Role.Panel => Panel,
        Role.Rail => Rail,
        Role.Row => Row,
        Role.Track => Track,
        Role.Muted => Gray,
        Role.Accent => Accent,
        Role.OnAccent => WhiteOnAccent ? White : Black,
        Role.Danger => Danger,
        Role.Warn => Warn,
        Role.OnWarn => Black,
        Role.Case => Case ?? Accent,
        Role.OnCase => Case == null ? this[Role.OnAccent] : White,
        _ => White
    };

    /// <summary>The other end of a color's gradient.</summary>
    public Rgb Fade(Role role) => role == Role.Accent || role == Role.Case && Case == null ? Deep : this[role].Darker(role == Role.Row ? 0.75f : 0.55f);

    /// <summary>The sides of a thick piece. Lighter than a dark face, or you could not see how thick it is.</summary>
    public Rgb Side(Role role) => role is Role.Panel or Role.Row ? Track : this[role].Darker(0.5f);

    /// <summary>The sides of thick letters.</summary>
    public Rgb Letters(Role role) => role == Role.Accent ? Deep.Darker(0.65f) : Fade(Role.Case).Darker(0.5f);

    public static readonly Theme[] All =
    {
        new() { Name = "Purple", Panel = 0x191423, Rail = 0x100D18, Row = 0x29213B, Track = 0x433859, Accent = 0x7D5BD3, Deep = 0x4F34A0, WhiteOnAccent = true },
        new() { Name = "Green", Panel = 0x101D17, Rail = 0x0A140F, Row = 0x1C2F26, Track = 0x31483D, Accent = 0x74C25D, Deep = 0x3F9C68 },
        new() { Name = "Cyan", Panel = 0x141820, Rail = 0x0D1017, Row = 0x222936, Track = 0x384152, Accent = 0x45BFC8, Deep = 0x3690BD },
        new() { Name = "Orange", Panel = 0x251610, Rail = 0x1A0E09, Row = 0x3A251A, Track = 0x563C2C, Accent = 0xE87A3C, Deep = 0xCC5C2A },
        new() { Name = "Gray", Panel = 0x1A1A1B, Rail = 0x101011, Row = 0x2A2A2D, Track = 0x46464A, Accent = 0xC9C9CF, Deep = 0x8E8E96, Case = 0x46464A },
        new() { Name = "Blue", Panel = 0x171D25, Rail = 0x0F141A, Row = 0x27303B, Track = 0x404C5B, Accent = 0x9FC4DE, Deep = 0x6594B8, Case = 0x365571 },
        new() { Name = "Pink", Panel = 0x24161F, Rail = 0x190E15, Row = 0x382531, Track = 0x543B4A, Accent = 0xE88BA9, Deep = 0xC2689F },
        new() { Name = "Red", Panel = 0x131313, Rail = 0x090909, Row = 0x232323, Track = 0x3F3F3F, Accent = 0xC6402F, Deep = 0x8A1F2B, WhiteOnAccent = true }
    };

    public static Theme Current = All[0];
}
