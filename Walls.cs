using UnityEngine;

namespace Chud.Core;

internal static class Walls
{
    public const int Layer = 31;

    private static LayerMask solid, excluded, included;
    private static bool changed, through, pocket;

    public static int Solid => changed ? solid.value : Game.Player.locomotionEnabledLayers.value;

    public static void Ghost(bool on)
    {
        through = on;
        Apply();
    }

    public static void Pocket(bool on)
    {
        if (on == pocket) return;
        pocket = on;
        Apply();
    }

    private static void Apply()
    {
        bool change = through || pocket;
        if (!change && !changed) return;
        if (!changed)
        {
            solid = Game.Player.locomotionEnabledLayers;
            excluded = Game.Body.excludeLayers;
            included = Game.Body.includeLayers;
        }
        changed = change;
        Game.Player.locomotionEnabledLayers = !change ? solid : through ? 0 : 1 << Layer;
        Game.Body.excludeLayers = change ? excluded | solid : excluded;
        Game.Body.includeLayers = pocket && !through ? included | (1 << Layer) : included;
    }
}
