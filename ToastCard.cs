namespace Chud.UI;

/// <summary>What a notification is about. Decides its icon and colour.</summary>
internal enum Tone { Info, Done, Off, Warn, Alert, Join, Leave }

/// <summary>One notification, drawn to match the menu layout. Millimetres from its top-left corner.</summary>
internal sealed class ToastCard : Sheet
{
    /// <summary>The bar that runs out has this <see cref="Element.Motion"/>.</summary>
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
            case Style.Modern:
                // Framed like its buttons, in the colour of the message.
                Box(0, 0, Width, Height, 14, 0, fill);
                Box(1.8f, 1.8f, Width - 3.6f, Height - 3.6f, 12.4f, 1, Role.Panel);
                Box(11, 11, 26, 26, 13, 2, fill);
                Icon(tone, 24, 24, ink);
                left = 47;
                break;
            case Style.Normal:
                // The icon floats beside the panel, like its page buttons.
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

    // Icons are made of bars, because not every font has the signs for them.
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

    private void Bar(float x, float y, float length, float turn, Role ink)
    {
        Box(x - length / 2, y - 1.5f, length, 3, 1.5f, 3, ink);
        Elements[Elements.Count - 1].Turn = turn;
    }
}
