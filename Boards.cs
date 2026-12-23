using TMPro;
using UnityEngine;

namespace Chud.UI;

/// <summary>Swaps the text on the two notice boards in the stump, and puts it back.</summary>
internal static class Boards
{
    private const string Room = "Environment Objects/LocalObjects_Prefab/TreeRoom/";

    private static readonly (string Path, string Text)[] Signs =
    {
        ("motdHeadingText", "CHUD MENU"),
        ("motdBodyText", "VERSION " + Plugin.Version + "\n\nPIN A MOD WITH THE DOT ON ITS LEFT AND IT SHOWS UP UNDER PINNED MODS.\n\nCHANGE THE COLORS IN SETTINGS."),
        ("CodeOfConductHeadingText", "HEADS UP"),
        ("COCBodyText_TitleData", "MODDING CAN GET YOUR ACCOUNT BANNED. THAT IS ON YOU.\n\nBE DECENT TO PEOPLE.")
    };

    private static readonly TMP_Text[] Found = new TMP_Text[Signs.Length];
    private static readonly string[] Original = new string[Signs.Length];
    private static bool on;
    private static float next;

    public static void Set(bool enabled)
    {
        on = enabled;
        next = 0f;
        if (on) return;
        for (int i = 0; i < Signs.Length; i++)
            if (Found[i] != null && Original[i] != null) Found[i].text = Original[i];
    }

    public static void Tick()
    {
        if (!on || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 3f;
        for (int i = 0; i < Signs.Length; i++)
        {
            if (Found[i] == null)
            {
                GameObject sign = GameObject.Find(Room + Signs[i].Path);
                if (sign == null || !sign.TryGetComponent(out Found[i])) continue;
            }

            // The game fills these in late, so remember whatever it last wrote.
            if (Found[i].text == Signs[i].Text) continue;
            Original[i] = Found[i].text;
            Found[i].text = Signs[i].Text;
        }
    }
}
