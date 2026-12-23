using System.Collections.Generic;
using Chud.Core;
using TMPro;
using UnityEngine;

namespace Chud.UI;

/// <summary>Short messages at the lower left of your view.</summary>
internal static class Toasts
{
    private sealed class Toast
    {
        public string Title, Detail;
        public float Until;
        public GameObject Card;
    }

    private const float CardWidth = 200f, CardHeight = 34f;

    public static bool Enabled = true;
    public static float Seconds = 3f;

    private static readonly List<Toast> Live = new();
    private static GameObject root;
    private static GUIStyle style;

    public static void Show(string title, string detail = null)
    {
        if (!Enabled) return;
        Drop(Live.Find(t => t.Title == title));
        if (Live.Count >= 4) Drop(Live[0]);
        Live.Add(new Toast { Title = title, Detail = detail, Until = Time.unscaledTime + Seconds });
    }

    public static void Clear()
    {
        while (Live.Count > 0) Drop(Live[0]);
    }

    private static void Drop(Toast toast)
    {
        if (toast == null) return;
        if (toast.Card != null) Object.Destroy(toast.Card);
        Live.Remove(toast);
    }

    public static void LateTick()
    {
        for (int i = Live.Count - 1; i >= 0; i--)
            if (Time.unscaledTime > Live[i].Until) Drop(Live[i]);
        if (!Controls.IsVr) return;

        if (root == null)
        {
            if (Live.Count == 0) return;
            root = new GameObject("Chud toasts");
        }

        Transform head = Game.Head;
        root.transform.position = head.position + head.rotation * new Vector3(-0.2f, -0.2f, 0.75f) * Game.Scale;
        root.transform.rotation = head.rotation;
        root.transform.localScale = Vector3.one * 0.001f * Game.Scale;

        for (int i = 0; i < Live.Count; i++)
        {
            Toast toast = Live[i];
            if (toast.Card == null) toast.Card = Card(toast);
            var target = new Vector3(0f, (Live.Count - 1 - i) * (CardHeight + 5f), 0f);
            toast.Card.transform.localPosition = Vector3.Lerp(toast.Card.transform.localPosition, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }
    }

    private static GameObject Card(Toast toast)
    {
        var card = new GameObject("Toast");
        card.transform.SetParent(root.transform, false);
        card.transform.localPosition = new Vector3(0f, -20f, 0f);
        Theme theme = Theme.Current;
        Draw.Box(card.transform, Vector3.zero, CardWidth, CardHeight, 9f, theme.Panel);
        bool two = !string.IsNullOrEmpty(toast.Detail);
        Draw.Label(card.transform, new Vector3(0f, two ? 6f : 0f, -1f), CardWidth - 22f, 16f, toast.Title, 11f, theme.Text.ToColor(), TextAlignmentOptions.MidlineLeft, true);
        if (two) Draw.Label(card.transform, new Vector3(0f, -7f, -1f), CardWidth - 22f, 13f, toast.Detail, 9f, theme.Muted.ToColor(), TextAlignmentOptions.MidlineLeft, false);
        return card;
    }

    /// <summary>The same messages for flat-screen play.</summary>
    public static void DrawFlat()
    {
        if (Controls.IsVr || Live.Count == 0) return;
        style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 16, richText = false, padding = new RectOffset(12, 12, 6, 6) };
        style.normal.textColor = Theme.Current.Text.ToColor();
        for (int i = 0; i < Live.Count; i++)
        {
            string text = Live[i].Title + (string.IsNullOrEmpty(Live[i].Detail) ? "" : "  " + Live[i].Detail);
            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(16f, Screen.height - 50f - (Live.Count - 1 - i) * 42f, size.x, 36f), text, style);
        }
    }
}
