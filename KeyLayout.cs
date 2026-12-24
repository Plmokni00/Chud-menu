namespace Chud.UI;

internal sealed class KeyLayout : Sheet
{
    public const string Typed = "typed";
    private const float Left = 16, Key = 30, Gap = 6, Step = Key + Gap, Inner = Step * 10 - Gap;

    public KeyLayout()
    {
        Width = Left * 2 + Inner;
        Height = 252;
        Box(0, 0, Width, Height, 18, 0, Role.Case);
        Box(4, 4, Width - 8, Height - 8, 14, 1, Role.Panel);
        Box(Left, 16, Inner, 34, 10, 1.5f, Role.Rail);
        Label("Type a mod name", Left + 12, 16, Inner - 24, 34, 17, Role.Text, Align.Left, true);
        Elements[Elements.Count - 1].Motion = Typed;

        const float top = 58;
        Row("1234567890", Left, top);
        Row("QWERTYUIOP", Left, top + Step);
        Row("ASDFGHJKL", Left + Step / 2, top + Step * 2);
        Row("ZXCVBNM", Left + Step * 1.5f, top + Step * 3);
        Add("Clear", "wipe", Left, top + Step * 3, Step * 1.5f - Gap, Role.Row, Role.Text);
        Add("", "erase", Left + Step * 8.5f, top + Step * 3, Step * 1.5f - Gap, Role.Row, Role.Text);
        Arrow(-1, Left + Step * 9.25f - Gap / 2, top + Step * 3 + Key / 2, 12);
        Add("Close", "done", Left, top + Step * 4, Step * 2.5f - Gap, Role.Danger, Role.OnDanger);
        Add("Space", "type: ", Left + Step * 2.5f, top + Step * 4, Step * 7.5f - Gap, Role.Row, Role.Text);
    }

    private void Row(string letters, float x, float y)
    {
        for (int i = 0; i < letters.Length; i++) Add(letters[i].ToString(), "type:" + char.ToLowerInvariant(letters[i]), x + i * Step, y, Key, Role.Row, Role.Text);
    }

    private void Add(string text, string id, float x, float y, float w, Role color, Role ink)
    {
        Item++;
        Box(x, y, w, Key, 8, 2, color);
        Label(text, x + 3, y, w - 6, Key, 15, ink, Align.Center, true);
        Hit(id, x, y, w, Key);
    }
}
