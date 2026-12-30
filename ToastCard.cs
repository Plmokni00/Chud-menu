using System;

namespace Chud.UI;

internal enum Tone { Info, Done, Off, Warn, Alert, Join, Leave }

internal sealed class ToastCard : Note
{
    public const string Timer = "timer";

    public ToastCard(string title, string detail, Tone tone, string tag)
    {
        Width = 236;
        Height = 48;
        (Role fill, Role ink) = tone switch
        {
            Tone.Off or Tone.Leave => (Role.Track, Role.Text),
            Tone.Warn => (Role.Warn, Role.OnWarn),
            Tone.Alert => (Role.Danger, Role.OnDanger),
            _ => (Role.Accent, Role.OnAccent)
        };

        float left;
        switch (Layout.Style)
        {
            case Style.Slim:
                Box(0, 0, Width, Height, 14, 0, fill);
                Box(1.8f, 1.8f, Width - 3.6f, Height - 3.6f, 12.4f, 1, Role.Panel);
                Box(11, 11, 26, 26, 13, 2, fill);
                Icon(tone, 24, 24, ink);
                left = 47;
                break;
            case Style.Classic:
                Box(0, 0, 40, Height, 10, 0, fill);
                Icon(tone, 20, 24, ink);
                Box(46, 0, Width - 46, Height, 12, 0, Role.Panel);
                left = 58;
                break;
            default:
                Box(0, 0, Width, Height, 13, 0, Role.Panel);
                Box(0, 0, 46, Height, 13, 1, Role.Rail);
                Box(30, 0, 16, Height, 0, 1, Role.Rail);
                Box(9, 10, 28, 28, 14, 2, fill);
                Icon(tone, 23, 24, ink);
                left = 57;
                break;
        }

        float right = Width - 13;
        float textEnd = right;
        if (!string.IsNullOrEmpty(tag))
        {
            Box(right - 32, 9, 32, 17, 8.5f, 2, fill);
            Label(tag, right - 31, 9, 30, 17, 9.5f, ink, Align.Center, true);
            textEnd = right - 38;
        }

        bool two = !string.IsNullOrEmpty(detail);
        Label(title, left, two ? 7 : 11, textEnd - left, 19, 14, Role.Text, bold: true);
        if (two) Label(detail, left, 25, right - left, 13, 9.5f, Role.Muted);

        Box(left, 40, right - left, 2.6f, 1.3f, 2, Role.Row);
        Box(left, 40, right - left, 2.6f, 1.3f, 3, fill, Timer);
    }
}

internal abstract class Note : Sheet
{
    protected void Icon(Tone tone, float x, float y, Role ink)
    {
        switch (tone)
        {
            case Tone.Done:
                Bar(x - 3.7f, y + 2.3f, 8.5f, 45, ink);
                Bar(x + 1.9f, y - 0.2f, 14.5f, -50, ink);
                break;
            case Tone.Off:
                Bar(x, y, 15, 45, ink);
                Bar(x, y, 15, -45, ink);
                break;
            case Tone.Join:
                Bar(x, y, 14, 0, ink);
                Bar(x, y, 14, 90, ink);
                break;
            case Tone.Leave:
                Bar(x, y, 14, 0, ink);
                break;
            case Tone.Info:
                Bar(x, y - 6, 3, 0, ink);
                Bar(x, y + 2.5f, 10, 90, ink);
                break;
            default:
                Bar(x, y - 2.5f, 10, 90, ink);
                Bar(x, y + 6, 3, 0, ink);
                break;
        }
    }
}

internal sealed class ScreenCard : Note
{
    private const float Left = 50, Big = 16, Small = 11, BigLine = 19, SmallLine = 14;

    public ScreenCard(string title, string detail, Tone tone, string tag, Func<string, float, bool, float> measure)
    {
        bool dark = tone is Tone.Off or Tone.Leave or Tone.Join or Tone.Info;
        Role fill = tone switch { Tone.Done => Role.Accent, Tone.Warn => Role.Warn, Tone.Alert => Role.Danger, _ => Role.Panel };
        Role ink = tone switch { Tone.Done => Role.OnAccent, Tone.Warn => Role.OnWarn, Tone.Alert => Role.OnDanger, _ => Role.Text };
        bool quiet = tone is Tone.Off or Tone.Leave, tagged = !string.IsNullOrEmpty(tag);

        Width = 226;
        float room = Width - Left - 14, first = tagged ? room - 36 : room;
        string[] titles = Lines(title, Big, true, first, measure), details = Lines(detail, Small, false, room, measure);
        Height = 23 + titles.Length * BigLine + details.Length * SmallLine;

        Box(0, 0, Width, Height, 14, 0, fill);
        Box(11, Height / 2 - 14, 28, 28, 14, 2, !dark ? Role.Panel : quiet ? Role.Track : Role.Accent);
        Icon(tone, 25, Height / 2, tone == Tone.Alert ? Role.Text : !dark ? fill : quiet ? Role.Text : Role.OnAccent);

        float y = 9;
        foreach (string line in titles)
        {
            Label(line, Left, y, first, BigLine, Big, ink, bold: true);
            y += BigLine;
        }
        foreach (string line in details)
        {
            Label(line, Left, y, room, SmallLine, Small, dark ? Role.Muted : ink);
            y += SmallLine;
        }

        if (tagged)
        {
            Box(Width - 44, 10, 32, 17, 8.5f, 2, dark ? Role.Track : Role.Panel);
            Label(tag, Width - 43, 10, 30, 17, 10, Role.Text, Align.Center, true);
        }
        Box(Left, Height - 9, room, 3, 1.5f, 2, dark ? quiet ? Role.Muted : Role.Accent : ink, ToastCard.Timer);
    }

    private static string[] Lines(string text, float size, bool bold, float room, Func<string, float, bool, float> measure)
    {
        if (string.IsNullOrEmpty(text)) return Array.Empty<string>();
        if (measure(text, size, bold) <= room) return new[] { text };
        int cut = -1;
        for (int i = 0; i < text.Length; i++)
            if (text[i] == ' ' && (cut < 0 || Math.Abs(i - text.Length / 2) < Math.Abs(cut - text.Length / 2))) cut = i;
        return cut < 1 ? new[] { text } : new[] { text.Substring(0, cut), text.Substring(cut + 1) };
    }
}
