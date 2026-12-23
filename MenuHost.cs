using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chud.UI;

/// <summary>Shows the panel on your hand (or in front of the camera), and turns finger and mouse into presses.</summary>
internal static class MenuHost
{
    private const float Millimetre = 0.001f, OpenTime = 0.16f, SlideTime = 0.12f;

    public static bool HoldToOpen = true, Animate = true, Haptics = true;
    public static float Size = 1f;

    public static bool IsOpen { get; private set; }

    private static readonly Fingertip Finger = new();
    private static GameObject root, tip;
    private static Transform face;
    private static Layout layout;
    private static TextMeshPro status;
    private static bool buttonWas, stale;
    private static float shown, nextPress, nextRefresh;

    // Moving parts slide from where they were on the last draw.
    private static readonly Dictionary<string, Vector3> Rest = new();
    private static readonly List<(Transform Part, Vector3 From, Vector3 To)> Sliding = new();
    private static float slide = 1f;

    public static void Redraw() => stale = true;

    public static void Tick()
    {
        bool button = Controls.MenuButton;
        if (HoldToOpen && Controls.IsVr) SetOpen(button);
        else if (button && !buttonWas) SetOpen(!IsOpen);
        buttonWas = button;
    }

    private static void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        IsOpen = open;
        if (!open) return;
        Finger.Disarm();
        Rest.Clear();
        stale = true;
    }

    public static void LateTick()
    {
        float step = Animate ? Time.unscaledDeltaTime / OpenTime : 1f;
        shown = Mathf.Clamp01(shown + (IsOpen ? step : -step));

        if (shown <= 0f)
        {
            if (root != null) { Object.Destroy(root); root = null; }
            if (tip != null) tip.SetActive(false);
            return;
        }

        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            if (Catalog.IsLive) stale = true;
            else if (status != null) status.text = Catalog.StatusLine();
        }

        if (stale && IsOpen) Build();
        if (root == null) return;
        Place();
        Slide();
        if (IsOpen && shown >= 1f) Press();
    }

    private static void Place()
    {
        float scale = Millimetre * Size * (1f - (1f - shown) * (1f - shown));
        Transform t = root.transform;
        if (Controls.IsVr)
        {
            // The panel stands off the inner side of the wrist, facing away from the palm.
            Transform hand = Controls.Off.Controller;
            Quaternion turn = hand.rotation * (Controls.MenuOnRight ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity);
            t.position = hand.position + (turn * Vector3.right * 0.053f + Vector3.up * 0.02f) * Game.Scale;
            t.rotation = turn * Quaternion.LookRotation(Vector3.left, Vector3.forward);
            t.localScale = Vector3.one * Mathf.Max(scale, 1e-6f) * Game.Scale;
        }
        else if (Controls.FlatCamera != null)
        {
            Transform view = Controls.FlatCamera.transform;
            t.SetPositionAndRotation(view.position + view.forward * 0.5f, view.rotation);
            t.localScale = Vector3.one * Mathf.Max(scale, 1e-6f);
        }
    }

    private static void Press()
    {
        string id = Controls.IsVr ? FingerPress() : MousePress();
        if (id == null || Time.unscaledTime < nextPress) return;
        nextPress = Time.unscaledTime + 0.15f;
        if (Haptics) Game.Tagger.StartVibration(Controls.Aim.IsLeft, 0.35f, 0.04f);
        Clicks.Play();
        Log.Try("Pressing " + id, () => Catalog.Press(id));
        stale = true;
    }

    private static string FingerPress()
    {
        if (tip == null) tip = Draw.Ball("Chud fingertip", 0.012f);
        tip.SetActive(true);
        Draw.Tint(tip, Theme.Current.Accent.ToColor());
        Transform hand = Controls.Aim.Controller;
        tip.transform.position = hand.TransformPoint(new Vector3(0f, -0.1f, 0f));
        tip.transform.localScale = Vector3.one * 0.012f * Game.Scale;
        Vector3 at = root.transform.InverseTransformPoint(tip.transform.position);
        return Finger.Update(layout, at.x + layout.Width / 2f, layout.Height / 2f - at.y, -at.z);
    }

    private static string MousePress()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || Controls.FlatCamera == null || !mouse.leftButton.wasPressedThisFrame) return null;
        Ray ray = Controls.FlatCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!new Plane(-root.transform.forward, root.transform.position).Raycast(ray, out float distance)) return null;
        Vector3 at = root.transform.InverseTransformPoint(ray.GetPoint(distance));
        return Fingertip.Find(layout.Targets, at.x + layout.Width / 2f, layout.Height / 2f - at.y);
    }

    private static void Build()
    {
        stale = false;
        if (root == null) root = new GameObject("Chud panel");
        if (face != null) Object.Destroy(face.gameObject);
        face = new GameObject("Face").transform;
        face.SetParent(root.transform, false);
        Sliding.Clear();
        status = null;

        MenuView view = Catalog.View();
        layout = new Layout(view);
        Theme theme = Theme.Current;

        foreach (Element e in layout.Elements)
        {
            var center = new Vector3(e.X + e.W / 2f - layout.Width / 2f, layout.Height / 2f - e.Y - e.H / 2f, -0.8f * e.Layer);
            if (e.Text != null)
            {
                TextAlignmentOptions align = e.Align == Align.Left ? TextAlignmentOptions.MidlineLeft
                    : e.Align == Align.Right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Midline;
                TextMeshPro label = Draw.Label(face, center, e.W, e.H, e.Text, e.Size, theme[e.Color].ToColor(), align, e.Bold);
                if (e.Text == view.Status) status = label;
                continue;
            }

            GameObject box = Draw.Box(face, center, e.W, e.H, e.Radius, theme[e.Color]);
            // The same box turned round, so the menu is not invisible from behind.
            if (e.Layer == 0) Draw.Box(face, center + Vector3.forward, e.W, e.H, e.Radius, theme.Rail).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (e.Motion == null) continue;
            if (Animate && Rest.TryGetValue(e.Motion, out Vector3 from) && from != center)
            {
                Sliding.Add((box.transform, from, center));
                slide = 0f;
            }
            Rest[e.Motion] = center;
        }
    }

    private static void Slide()
    {
        if (slide >= 1f) return;
        slide = Mathf.Min(1f, slide + Time.unscaledDeltaTime / SlideTime);
        float eased = 1f - (1f - slide) * (1f - slide);
        foreach ((Transform part, Vector3 from, Vector3 to) in Sliding)
            if (part != null) part.localPosition = Vector3.Lerp(from, to, eased);
    }
}
