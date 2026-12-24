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
    private const float Millimetre = 0.001f;
    // The panel unfolds, its buttons pop up one after another, and Disconnect comes last.
    private const float UnfoldTime = 0.18f, PopTime = 0.08f, PopEvery = 0.03f, LastPopTime = 0.04f, CloseTime = 0.3f, PressTime = 0.05f;

    public static bool HoldToOpen = true, Animate = true, Haptics = true;
    public static float Size = 1f;

    public static bool IsOpen { get; private set; }

    private static readonly Fingertip Finger = new();
    private static GameObject root, tip;
    private static Transform face;
    private static Layout layout;
    private static TextMeshPro status;
    private static bool buttonWas, stale;
    /// <summary>In front of the computer's screen instead of on the wrist.</summary>
    private static bool onScreen;
    private static float nextPress, nextRefresh;

    /// <summary>Seconds since it started opening or closing.</summary>
    private static float clock;
    private static float closeFrom;
    private static readonly Dictionary<int, Transform> Buttons = new();
    private static int pressed;
    private static float pressedAt;

    public static void Redraw() => stale = true;

    public static void Tick()
    {
        bool button = Controls.MenuButton;
        if (HoldToOpen) SetOpen(button);
        else if (button && !buttonWas) SetOpen(!IsOpen);
        buttonWas = button;
    }

    private static void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        if (!open)
        {
            closeFrom = Unfolded;
            if (tip != null) tip.SetActive(false);
        }

        IsOpen = open;
        clock = 0f;
        if (!open) return;
        onScreen = Controls.ScreenButton;
        pressed = 0;
        Finger.Disarm();
        stale = true;
    }

    public static void LateTick()
    {
        clock += Time.unscaledDeltaTime;
        if (!IsOpen && (!Animate || clock >= CloseTime))
        {
            if (root != null) { Object.Destroy(root); root = null; }
            return;
        }

        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            if (Catalog.IsLive) stale = true;
            else if (status != null) status.text = Catalog.StatusLine();
        }

        if ((stale || root == null) && IsOpen) Build();
        if (root == null) return;
        Place();
        Draw.MoveGradients(Animate ? Time.time : 0f);
        if (!IsOpen) return;
        foreach (KeyValuePair<int, Transform> button in Buttons) button.Value.localScale = Vector3.one * Mathf.Max(ButtonSize(button.Key), 0.0001f);
        if (Unfolded >= 1f) Press();
    }

    private static float Unfolded
    {
        get
        {
            float t = Animate ? Mathf.Clamp01(clock / UnfoldTime) : 1f;
            return t * t * (3f - 2f * t);
        }
    }

    private static float ButtonSize(int item)
    {
        if (!Animate) return 1f;
        bool last = item == Layout.LastItem;
        // Disconnect is in the list too, and waits for the others to finish.
        float start = UnfoldTime + (last ? (Buttons.Count - 1) * PopEvery + PopTime : (item - 1) * PopEvery);
        float t = Mathf.Clamp01((clock - start) / (last ? LastPopTime : PopTime));
        float size = 1f - (1f - t) * (1f - t);
        if (item != pressed) return size;
        // In by 15% and back out.
        float push = Mathf.Clamp01(1f - Mathf.Abs((Time.unscaledTime - pressedAt) / PressTime - 1f));
        return size * (1f - 0.15f * push);
    }

    private static void Place()
    {
        Vector3 scale = Millimetre * Size * new Vector3(1f, Mathf.Max(Unfolded, 0.0001f), 1f);
        if (!IsOpen)
        {
            // Swells a little, then drops to nothing.
            float done = clock / CloseTime;
            float gone = done * done * (2.70158f * done - 1.70158f);
            scale = Millimetre * Size * Mathf.Max(1f - gone, 0.0001f) * new Vector3(1f, Mathf.Max(closeFrom, 0.0001f), 1f);
        }

        Transform t = root.transform;
        if (onScreen)
        {
            Camera view = Controls.FlatCamera;
            if (view == null) return;
            // Held by the camera, which moves after this runs.
            if (t.parent != view.transform) t.SetParent(view.transform, false);
            t.localPosition = new Vector3(0f, -0.02f, 0.5f);
            t.localRotation = Quaternion.identity;
            t.localScale = scale;
            return;
        }

        if (t.parent != null) t.SetParent(null, false);
        // The panel stands off the inner side of the wrist, facing away from the palm.
        Transform hand = Controls.Off.Controller;
        Quaternion turn = hand.rotation * (Controls.MenuOnRight ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity);
        // Its back stays this far from the hand, however thick or big it is.
        t.rotation = turn * Quaternion.LookRotation(Vector3.left, Vector3.forward);
        t.position = hand.position + (t.right * 0.02f - t.forward * (0.03f + Layout.Thick * Millimetre * Size)) * Game.Scale;
        t.localScale = scale * Game.Scale;
    }

    private static void Press()
    {
        string id = onScreen ? MousePress() : FingerPress();
        if (id == null || Time.unscaledTime < nextPress) return;
        nextPress = Time.unscaledTime + 0.15f;
        if (Haptics) Game.Tagger.StartVibration(Controls.Aim.IsLeft, 0.35f, 0.04f);
        Clicks.Play();
        // A button that opens another page is gone by then.
        pressed = id.StartsWith("row:") || id.StartsWith("prev:") || id.StartsWith("next:") || id == "leave" ? layout.Targets.Find(t => t.Id == id).Item : 0;
        pressedAt = Time.unscaledTime;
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
        status = null;
        Buttons.Clear();

        MenuView view = Catalog.View();
        layout = new Layout(view);

        foreach (Element e in layout.Elements)
        {
            if (e.Item > 0 && !Buttons.ContainsKey(e.Item))
            {
                Buttons[e.Item] = new GameObject("Button").transform;
                Buttons[e.Item].SetParent(face, false);
            }

            GameObject part = Draw.Part(e.Item > 0 ? Buttons[e.Item] : face, layout, e, true);
            if (e.Text != null && e.Text == view.Status) status = part.GetComponent<TextMeshPro>();
        }

        // Each button grows from its own middle, which its first piece, the box, shares.
        foreach (Transform button in Buttons.Values)
        {
            Vector3 middle = button.GetChild(0).localPosition;
            middle.z = 0f;
            foreach (Transform part in button) part.localPosition -= middle;
            button.localPosition = middle;
        }

        // The layer the old menu used, which the screen's camera is known to show.
        foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
    }
}
