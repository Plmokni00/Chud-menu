using System;

namespace Chud.UI;

internal enum Tone { Info, Done, Off, Warn, Alert, Join, Leave }

internal sealed class ToastCard : Sheet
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

    private void Icon(Tone tone, float x, float y, Role ink)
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

internal sealed class NotiLine : Sheet
{
    private const float Badge = 50, Edge = 2, Most = 520, Big = 14, Small = 11.5f;

    public NotiLine(string title, string detail, Tone tone, string tag, Func<string, float, bool, float> measure)
    {
        (Role fill, Role ink) = tone switch
        {
            Tone.Off or Tone.Leave => (Role.Track, Role.Text),
            Tone.Warn => (Role.Warn, Role.OnWarn),
            Tone.Alert => (Role.Danger, Role.OnDanger),
            _ => (Role.Case, Role.OnCase)
        };

        bool two = !string.IsNullOrEmpty(detail), tagged = !string.IsNullOrEmpty(tag);
        float left = Badge + 10, end = tagged ? 50 : 14;
        float name = Math.Min(measure(title, Big, true) + 2, 260);
        float rest = two ? Math.Min(measure(detail, Small, false) + 2, Most - left - name - 8 - end) : 0;
        Height = 32;
        Width = left + name + (two ? 8 + rest : 0) + end;

        Box(0, 0, Width, Height, 11, 0, fill);
        Box(Badge, Edge, Width - Badge - Edge, Height - Edge * 2, 9, 1, Role.Panel);
        Label("Noti", 6, 0, Badge - 12, Height, Big, ink, Align.Center, true);
        Label(title, left, 3, name, 21, Big, Role.Text, bold: true);
        if (two) Label(detail, left + name + 8, 3, rest, 21, Small, Role.Muted);
        if (tagged)
        {
            Box(Width - 42, 6, 32, 16, 8, 2, fill);
            Label(tag, Width - 41, 6, 30, 16, 9.5f, ink, Align.Center, true);
        }

        float line = Width - left - 12;
        Box(left, 25, line, 2, 1, 2, Role.Row);
        Box(left, 25, line, 2, 1, 3, fill == Role.Case ? Role.Accent : fill, ToastCard.Timer);
    }
}
