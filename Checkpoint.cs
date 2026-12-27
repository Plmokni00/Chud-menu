using Chud.Core;
using Chud.UI;
using TMPro;
using UnityEngine;

namespace Chud.Mods;

internal static class Checkpoint
{
    private const int Points = 49;
    private const float Radius = 0.35f, Tall = 12f, Beat = 1.6f, Drop = 3f;

    private static bool placed;
    private static Vector3 spot, ground;
    private static float size;

    private static LineRenderer ring, wave, beam;
    private static TextMeshPro label;

    public static void Set()
    {
        spot = Game.Player.bodyCollider.transform.position;
        size = Game.Scale;
        Vector3 head = Game.Head.position;
        ground = Physics.Raycast(head, Vector3.down, out RaycastHit floor, Drop * size, Game.Player.locomotionEnabledLayers.value, QueryTriggerInteraction.Ignore)
            ? floor.point : head + Vector3.down * 0.8f * size;
        placed = true;
        Toasts.Show("Checkpoint set", null, Tone.Done);
    }

    public static void Go()
    {
        if (!placed) Toasts.Show("No checkpoint yet", "Set one first", Tone.Warn);
        else Game.TeleportTo(spot);
    }

    public static void Clear()
    {
        Toasts.Show(placed ? "Checkpoint removed" : "No checkpoint yet", null, placed ? Tone.Off : Tone.Warn);
        placed = false;
    }

    public static void LateTick()
    {
        if (!placed)
        {
            Hide();
            return;
        }

        if (beam == null) Make();
        Color color = Theme.Current.Accent.ToColor();
        float away = Vector3.Distance(Game.Head.position, ground), beat = Time.time % Beat / Beat;

        Draw.Tint(ring, color);
        Circle(ring, Radius);
        color.a = 1f - beat;
        Draw.Tint(wave, color);
        Circle(wave, Radius * (1f + beat));

        color.a = 0.5f * Mathf.Clamp01((away - 1f) / 2f);
        Draw.Tint(beam, color);
        beam.startWidth = beam.endWidth = Mathf.Max(0.06f * size, away * 0.008f);
        beam.SetPosition(0, ground);
        beam.SetPosition(1, ground + Vector3.up * Tall * size);

        label.gameObject.SetActive(away > 1.5f);
        label.color = Theme.Current[Role.Text].ToColor();
        string text = "Checkpoint\n" + Mathf.RoundToInt(away) + "m";
        if (label.text != text) label.text = text;
        NameTags.Face(label, ground + Vector3.up * 1.3f * size, size);
    }

    private static void Make()
    {
        ring = Draw.Line("Chud checkpoint", 0.03f, false, Points);
        wave = Draw.Line("Chud checkpoint wave", 0.02f, true, Points);
        beam = Draw.Line("Chud checkpoint beam", 0.06f, true);
        beam.endColor = new Color(1f, 1f, 1f, 0f);
        label = Draw.Label(null, Vector3.zero, 900f, 260f, "", 90f, Color.white, TextAlignmentOptions.Bottom, true);
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
    }

    private static void Circle(LineRenderer line, float radius)
    {
        for (int i = 0; i < Points; i++)
        {
            float angle = i * Mathf.PI * 2f / (Points - 1);
            line.SetPosition(i, ground + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius + Vector3.up * 0.02f) * size);
        }
    }

    private static void Hide()
    {
        if (beam == null) return;
        Draw.Remove(ring);
        Draw.Remove(wave);
        Draw.Remove(beam);
        Draw.Remove(label);
        beam = null;
    }
}
