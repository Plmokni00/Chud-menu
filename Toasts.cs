using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal static class Toasts
{
    private sealed class Toast
    {
        public string Title, Detail, Tag;
        public Tone Tone;
        public float Until, Life, Shown, Slot, Width, Height;
        public GameObject Card;
        public Transform Timer;
        public Vector3 TimerRest;
        public float TimerWidth;
    }

    private const int Most = 4;
    private const float Gap = 6f, SlideTime = 0.22f, Corner = 9f;

    public static bool Enabled = true;
    public static float Seconds = 3f;

    private static readonly List<Toast> Live = new();
    private static GameObject root;
    private static bool flat;

    public static void Show(string title, string detail = null, Tone tone = Tone.Info, string tag = null, float least = 0f)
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
            toast.Shown = Mathf.Min(toast.Shown, 0.7f);
        }

        toast.Detail = detail;
        toast.Tone = tone;
        toast.Tag = tag;
        toast.Life = Mathf.Max(Seconds, least);
        toast.Until = Time.unscaledTime + toast.Life;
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

        Place();
        float down = 0f;
        for (int i = 0; i < Live.Count; i++)
        {
            Move(Live[i], flat ? down : Live.Count - 1 - i);
            down += Live[i].Height + Gap;
        }
    }

    private static void Place()
    {
        if (root != null && flat == Controls.IsVr)
        {
            Object.Destroy(root);
            root = null;
            foreach (Toast toast in Live) toast.Card = null;
        }

        flat = !Controls.IsVr;
        bool made = root == null;
        if (!flat)
        {
            if (made) root = new GameObject("Notifications");
            Transform head = Game.Head;
            Quaternion turn = made ? head.rotation : Quaternion.Slerp(root.transform.rotation, head.rotation, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            root.transform.SetPositionAndRotation(head.position + turn * new Vector3(-0.2f, -0.2f, 0.75f) * Game.Scale, turn);
            root.transform.localScale = Vector3.one * 0.001f * Game.Scale;
            return;
        }

        if (made) root = Overlay.Node("Notifications", Overlay.Root);
        root.transform.localPosition = new Vector3(Corner * Overlay.Unit - Screen.width / 2f, Screen.height / 2f - Corner * Overlay.Unit, 0f);
        root.transform.localScale = Vector3.one * Overlay.Unit;
    }

    private static void Move(Toast toast, float slot)
    {
        if (toast.Card == null)
        {
            Build(toast);
            if (flat) toast.Slot = slot;
        }
        else if (toast.Slot != slot) toast.Slot = Mathf.Lerp(toast.Slot, slot, MenuHost.Animate ? 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime) : 1f);

        float eased = 1f - (1f - toast.Shown) * (1f - toast.Shown);
        Transform card = toast.Card.transform;
        float slide = -70f * (1f - eased);
        card.localPosition = flat ? new Vector3(toast.Width / 2f + slide, -toast.Height / 2f - toast.Slot, 0f) : new Vector3(slide, toast.Slot * (48f + Gap), 0f);
        card.localScale = Vector3.one * Mathf.Max(0.001f, 0.6f + 0.4f * eased) * (toast.Shown > 0f ? 1f : 0f);

        float left = Mathf.Clamp01((toast.Until - Time.unscaledTime) / toast.Life);
        toast.Timer.localScale = new Vector3(Mathf.Max(left, 0.001f), 1f, 1f);
        toast.Timer.localPosition = toast.TimerRest + Vector3.left * toast.TimerWidth * (1f - left) / 2f;
    }

    private static void Build(Toast toast)
    {
        toast.Card = flat ? Overlay.Node("Notification", root.transform) : new GameObject("Notification");
        if (!flat) toast.Card.transform.SetParent(root.transform, false);
        Sheet card = flat ? new ScreenCard(toast.Title, toast.Detail, toast.Tone, toast.Tag, Draw.Measure) : new ToastCard(toast.Title, toast.Detail, toast.Tone, toast.Tag);
        toast.Width = card.Width;
        toast.Height = card.Height;
        foreach (Element e in card.Elements.OrderBy(e => e.Layer))
        {
            GameObject part = flat ? Draw.Flat2D(toast.Card.transform, card, e, e.Color != Role.Warn) : Draw.Part(toast.Card.transform, card, e);
            if (e.Motion != ToastCard.Timer) continue;
            toast.Timer = part.transform;
            toast.TimerRest = part.transform.localPosition;
            toast.TimerWidth = e.W;
        }
    }
}
