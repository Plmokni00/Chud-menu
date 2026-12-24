namespace Chud.UI;

/// <summary>A colour as 0xRRGGBB. Free of Unity types so the layout can be tested and previewed outside the game.</summary>
internal readonly struct Rgb
{
    public readonly int Hex;

    public Rgb(int hex) => Hex = hex;

    public static implicit operator Rgb(int hex) => new(hex);
}

internal enum Role { Panel, Rail, Row, Track, Text, Muted, Accent, OnAccent, Danger, OnDanger, Warn, OnWarn, Case, OnCase }

/// <summary>Colour sets named after places in the game.</summary>
internal sealed class Theme
{
    public string Name;
    public Rgb Panel, Rail, Row, Track, Text, Muted, Accent, OnAccent;
    public Rgb Danger = 0xB3362B, OnDanger = 0xFFFFFF, Warn = 0xFF9F45, OnWarn = 0x2B1300;

    /// <summary>The top and the edge of Tiles, for themes whose accent is too light for that much of it.</summary>
    public Rgb? Case, OnCase;

    public Rgb this[Role role] => role switch
    {
        Role.Panel => Panel,
        Role.Rail => Rail,
        Role.Row => Row,
        Role.Track => Track,
        Role.Text => Text,
        Role.Muted => Muted,
        Role.Accent => Accent,
        Role.OnAccent => OnAccent,
        Role.Danger => Danger,
        Role.Warn => Warn,
        Role.OnWarn => OnWarn,
        Role.Case => Case ?? Accent,
        Role.OnCase => OnCase ?? OnAccent,
        _ => OnDanger
    };

    public static readonly Theme[] All =
    {
        new() { Name = "Arcade", Panel = 0x1D1729, Rail = 0x130F1C, Row = 0x2D2440, Track = 0x4F4269, Text = 0xF4F0FC, Muted = 0xAEA2C6, Accent = 0xA98BFF, OnAccent = 0x180B38 },
        new() { Name = "Forest", Panel = 0x13221B, Rail = 0x0C1712, Row = 0x1E3329, Track = 0x3A5548, Text = 0xE8F4EB, Muted = 0x93B09F, Accent = 0x86DB6C, OnAccent = 0x0E2010 },
        new() { Name = "Caves", Panel = 0x171C26, Rail = 0x0F131B, Row = 0x252D3B, Track = 0x424D61, Text = 0xE9EFF8, Muted = 0x98A5BA, Accent = 0x4ED7DE, OnAccent = 0x06232A },
        new() { Name = "Canyon", Panel = 0x2C1A13, Rail = 0x1F110B, Row = 0x3F281C, Track = 0x654634, Text = 0xFBEBDE, Muted = 0xC5A28D, Accent = 0xFF8748, OnAccent = 0x2C1003 },
        new() { Name = "City", Panel = 0x1E1E20, Rail = 0x131314, Row = 0x2E2E31, Track = 0x525257, Text = 0xF5F5F6, Muted = 0xA9A9AF, Accent = 0xE3E3E8, OnAccent = 0x18181A, Case = 0x525257, OnCase = 0xF5F5F6 },
        new() { Name = "Mountain", Panel = 0x1B222B, Rail = 0x12171E, Row = 0x2A3440, Track = 0x4B5A6B, Text = 0xF2F7FB, Muted = 0xA3B3C2, Accent = 0xB9DDF7, OnAccent = 0x0E2233, Case = 0x3F6485, OnCase = 0xF2F7FB },
        new() { Name = "Clouds", Panel = 0x2A1A24, Rail = 0x1D1119, Row = 0x3D2835, Track = 0x634557, Text = 0xFCEFF4, Muted = 0xC7A3B3, Accent = 0xFF9DBB, OnAccent = 0x35101F },
        new() { Name = "Basement", Panel = 0x161616, Rail = 0x0B0B0B, Row = 0x262626, Track = 0x4A4A4A, Text = 0xF1F1F1, Muted = 0xA0A0A0, Accent = 0xF25546, OnAccent = 0x200402 }
    };

    public static Theme Current = All[0];
}
