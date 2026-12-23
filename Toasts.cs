using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

/// <summary>Notifications at the lower left of your view, in VR and on a flat screen.</summary>
internal static class Toasts
{
    private sealed class Toast
    {
        public string Title, Detail, Tag;
        public Tone Tone;
        public float Until, Life, Shown, Slot;
        public GameObject Card;
        public Transform Timer;
        public Vector3 TimerRest;
        public float TimerWidth;
    }

    private const int Most = 4;
    private const float Gap = 6f, SlideTime = 0.22f;

    public static bool Enabled = true;
    public static float Seconds = 3f;

    // Oldest first. The newest sits at the bottom.
    private static readonly List<Toast> Live = new();
    private static GameObject root;

    /// <summary>A message with the title of one still on screen takes its place.</summary>
    public static void Show(string title, string detail = null, Tone tone = Tone.Info, string tag = null)
    {
        if (!Enabled) return;
        Toast toast = Live.Find(t => t.Title == title);
        if (toast == null)
        {
            if (Live.Count >= Most) Drop(Live[0]);
            Live.Add(toast = new Toast { Title = title });
        }
        else if (toast.Card != null)
        {
            Object.Destroy(toast.Card);
            toast.Card = null;
            // A small bump, so you notice that it changed.
            toast.Shown = Mathf.Min(toast.Shown, 0.7f);
        }

        toast.Detail = detail;
        toast.Tone = tone;
        toast.Tag = tag;
        toast.Life = Seconds;
        toast.Until = Time.unscaledTime + Seconds;
    }

    public static void Clear()
    {
        while (Live.Count > 0) Drop(Live[0]);
    }

    private static void Drop(Toast toast)
    {
        if (toast.Card != null) Object.Destroy(toast.Card);
        Live.Remove(toast);
    }

    public static void LateTick()
    {
        float step = MenuHost.Animate ? Time.unscaledDeltaTime / SlideTime : 1f;
        for (int i = Live.Count - 1; i >= 0; i--)
        {
            Toast toast = Live[i];
            bool over = Time.unscaledTime > toast.Until;
            toast.Shown = Mathf.Clamp01(toast.Shown + (over ? -step : step));
            if (over && toast.Shown <= 0f) Drop(toast);
        }

        if (Live.Count == 0)
        {
            if (root != null) Object.Destroy(root);
            root = null;
            return;
        }

        if (!Place()) return;
        for (int i = 0; i < Live.Count; i++) Move(Live[i], Live.Count - 1 - i);
    }

    private static bool Place()
    {
        bool made = root == null;
        if (Controls.IsVr)
        {
            if (made) root = new GameObject("Chud notifications");
            Transform head = Game.Head;
            // Trails your head a little, which is easier on the eyes than being stuck to it.
            Quaternion turn = made ? head.rotation : Quaternion.Slerp(root.transform.rotation, head.rotation, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            root.transform.SetPositionAndRotation(head.position + turn * new Vector3(-0.2f, -0.2f, 0.75f) * Game.Scale, turn);
            root.transform.localScale = Vector3.one * 0.001f * Game.Scale;
            return true;
        }

        Camera view = Controls.FlatCamera;
        if (view == null) return false;
        if (made) root = new GameObject("Chud notifications");
        const float away = 0.5f;
        Vector3 corner = view.ViewportToWorldPoint(new Vector3(0f, 0f, away));
        // Sized by the height of the screen, whatever the field of view is.
        float size = Vector3.Distance(corner, view.ViewportToWorldPoint(new Vector3(0f, 1f, away))) / 720f;
        Transform t = view.transform;
        root.transform.SetPositionAndRotation(corner + (t.right * 138f + t.up * 44f) * size, t.rotation);
        root.transform.localScale = Vector3.one * size;
        return true;
    }

    private static void Move(Toast toast, int slot)
    {
        if (toast.Card == null) Build(toast);
        else if (toast.Slot != slot) toast.Slot = Mathf.Lerp(toast.Slot, slot, MenuHost.Animate ? 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime) : 1f);

        float eased = 1f - (1f - toast.Shown) * (1f - toast.Shown);
        Transform card = toast.Card.transform;
        card.localPosition = new Vector3(-70f * (1f - eased), toast.Slot * (48f + Gap), 0f);
        card.localScale = Vector3.one * Mathf.Max(0.001f, 0.6f + 0.4f * eased) * (toast.Shown > 0f ? 1f : 0f);

        // Runs out towards the left.
        float left = Mathf.Clamp01((toast.Until - Time.unscaledTime) / toast.Life);
        toast.Timer.localScale = new Vector3(Mathf.Max(left, 0.001f), 1f, 1f);
        toast.Timer.localPosition = toast.TimerRest + Vector3.left * toast.TimerWidth * (1f - left) / 2f;
    }

    private static void Build(Toast toast)
    {
        toast.Card = new GameObject("Notification");
        toast.Card.transform.SetParent(root.transform, false);
        var card = new ToastCard(toast.Title, toast.Detail, toast.Tone, toast.Tag);
        foreach (Element e in card.Elements)
        {
            GameObject part = Draw.Part(toast.Card.transform, card, e);
            if (e.Motion != ToastCard.Timer) continue;
            toast.Timer = part.transform;
            toast.TimerRest = part.transform.localPosition;
            toast.TimerWidth = e.W;
        }
    }
}
