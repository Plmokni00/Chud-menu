namespace Chud.UI;

/// <summary>A colour as 0xRRGGBB. Free of Unity types so the layout can be tested and previewed outside the game.</summary>
internal readonly struct Rgb
{
    public readonly int Hex;

    public Rgb(int hex) => Hex = hex;

    public static implicit operator Rgb(int hex) => new(hex);
}

internal enum Role { Panel, Rail, Row, Track, Text, Muted, Accent, OnAccent, Danger, OnDanger, Warn, OnWarn, Case, OnCase }

/// <summary>A color set. Text is only ever white, gray or black, whichever reads best on what is behind it.</summary>
internal sealed class Theme
{
    public string Name;
    private const int White = 0xFFFFFF, Gray = 0xB4B4B4, Black = 0x000000;

    public Rgb Panel, Rail, Row, Track, Accent;
    public Rgb Danger = 0xB3362B, Warn = 0xFF9F45;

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
        Role.OnAccent => Black,
        Role.Danger => Danger,
        Role.Warn => Warn,
        Role.OnWarn => Black,
        Role.Case => Case ?? Accent,
        Role.OnCase => Case == null ? Black : White,
        _ => White
    };

    public static readonly Theme[] All =
    {
        new() { Name = "Purple", Panel = 0x1D1729, Rail = 0x130F1C, Row = 0x2D2440, Track = 0x4F4269, Accent = 0xA98BFF },
        new() { Name = "Green", Panel = 0x13221B, Rail = 0x0C1712, Row = 0x1E3329, Track = 0x3A5548, Accent = 0x86DB6C },
        new() { Name = "Cyan", Panel = 0x171C26, Rail = 0x0F131B, Row = 0x252D3B, Track = 0x424D61, Accent = 0x4ED7DE },
        new() { Name = "Orange", Panel = 0x2C1A13, Rail = 0x1F110B, Row = 0x3F281C, Track = 0x654634, Accent = 0xFF8748 },
        new() { Name = "Gray", Panel = 0x1E1E20, Rail = 0x131314, Row = 0x2E2E31, Track = 0x525257, Accent = 0xE3E3E8, Case = 0x525257 },
        new() { Name = "Blue", Panel = 0x1B222B, Rail = 0x12171E, Row = 0x2A3440, Track = 0x4B5A6B, Accent = 0xB9DDF7, Case = 0x3F6485 },
        new() { Name = "Pink", Panel = 0x2A1A24, Rail = 0x1D1119, Row = 0x3D2835, Track = 0x634557, Accent = 0xFF9DBB },
        new() { Name = "Red", Panel = 0x161616, Rail = 0x0B0B0B, Row = 0x262626, Track = 0x4A4A4A, Accent = 0xF25546 }
    };

    public static Theme Current = All[0];
}
