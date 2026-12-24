using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chud.UI;

internal static class MenuHost
{
    private const float Millimetre = 0.001f;
    private const float UnfoldTime = 0.18f, PopTime = 0.08f, PopEvery = 0.03f, LastPopTime = 0.04f, CloseTime = 0.3f, PressTime = 0.05f;
    private const float ScreenPopEvery = 0.006f, TapTime = 0.35f, ScreenTall = 720f, Away = 0.5f;

    public static bool HoldToOpen = true, Animate = true, Haptics = true;
    public static float Size = 1f;

    public static bool IsOpen { get; private set; }

    private static readonly Fingertip Finger = new();
    private static GameObject root, tip;
    private static Transform face;
    private static Layout layout;
    private static TextMeshPro status, about;
    private static bool keyWas, handWas, stale;
    private static bool onScreen, dragging;
    private static float keyAt;
    private static string live;
    private static Vector2 shift = new(20f, 0f);
    private static Target under;
    private static float nextPress, nextRefresh;

    private static float clock;
    private static float closeFrom;
    private static readonly Dictionary<int, Transform> Buttons = new();
    private static int pressed;
    private static float pressedAt;

    public static void Redraw() => stale = true;

    public static void Tick()
    {
        bool key = Controls.ScreenButton, hand = Controls.HandButton;
        if (key && !keyWas)
        {
            keyAt = Time.unscaledTime;
            SetOpen(!IsOpen, true);
        }
        else if (!key && keyWas && onScreen && HoldToOpen && Time.unscaledTime - keyAt > TapTime) SetOpen(false);

        if (!IsOpen || !onScreen)
        {
            if (HoldToOpen) SetOpen(hand);
            else if (hand && !handWas) SetOpen(!IsOpen);
        }

        keyWas = key;
        handWas = hand;
    }

    private static void SetOpen(bool open, bool screen = false)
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
        if (root != null && onScreen != screen)
        {
            Object.Destroy(root);
            root = null;
        }

        onScreen = screen;
        dragging = false;
        under = default;
        if (screen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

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
            string now = Catalog.LiveText;
            stale |= now != live;
            live = now;
            if (status != null) status.text = Catalog.StatusLine();
        }

        if ((stale || root == null) && IsOpen) Build();
        if (root == null) return;
        Place();
        Draw.MoveGradients(Animate ? Time.time : 0f);
        if (!IsOpen) return;
        foreach (KeyValuePair<int, Transform> button in Buttons) button.Value.localScale = Vector3.one * Mathf.Max(ButtonSize(button.Key), 0.0001f);
        if (Unfolded < 1f) return;
        if (onScreen) UseMouse();
        else Press(FingerPress());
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
        float hover = onScreen && item == under.Item ? 1.025f : 1f;
        if (!Animate) return hover;
        bool last = item == Layout.LastItem;
        float every = onScreen ? ScreenPopEvery : PopEvery;
        float start = UnfoldTime + (last ? (Buttons.Count - 1) * every + PopTime : (item - 1) * every);
        float t = Mathf.Clamp01((clock - start) / (last ? LastPopTime : PopTime));
        float size = (1f - (1f - t) * (1f - t)) * hover;
        if (item != pressed) return size;
        float push = Mathf.Clamp01(1f - Mathf.Abs((Time.unscaledTime - pressedAt) / PressTime - 1f));
        return size * (1f - 0.15f * push);
    }

    private static void Place()
    {
        Vector3 scale = Millimetre * Size * new Vector3(1f, Mathf.Max(Unfolded, 0.0001f), 1f);
        if (!IsOpen)
        {
            float done = clock / CloseTime;
            float gone = done * done * (2.70158f * done - 1.70158f);
            scale = Millimetre * Size * Mathf.Max(1f - gone, 0.0001f) * new Vector3(1f, Mathf.Max(closeFrom, 0.0001f), 1f);
        }

        Transform t = root.transform;
        if (onScreen)
        {
            Camera view = Controls.FlatCamera;
            if (view == null) return;
            if (t.parent != view.transform) t.SetParent(view.transform, false);
            float unit = Vector3.Distance(view.ViewportToWorldPoint(new Vector3(0f, 0f, Away)), view.ViewportToWorldPoint(new Vector3(0f, 1f, Away))) / ScreenTall / view.transform.lossyScale.x;
            t.localPosition = new Vector3(shift.x * unit, shift.y * unit, Away / view.transform.lossyScale.x);
            t.localRotation = Quaternion.identity;
            t.localScale = scale * (unit / Millimetre);
            return;
        }

        if (t.parent != null) t.SetParent(null, false);
        Transform hand = Controls.Off.Controller;
        Quaternion turn = hand.rotation * (Controls.MenuOnRight ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity);
        t.rotation = turn * Quaternion.LookRotation(Vector3.left, Vector3.forward);
        t.position = hand.position + (t.right * 0.02f - t.forward * (0.03f + Layout.Thick * Millimetre * Size)) * Game.Scale;
        t.localScale = scale * Game.Scale;
    }

    private static void UseMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || Controls.FlatCamera == null) return;
        Vector2 at = UnderMouse(mouse);
        under = layout.Targets.Find(t => t.Contains(at.x, at.y));
        if (about != null)
        {
            string tip = Catalog.TipOf(under.Id);
            if (about.text != tip) about.text = tip;
        }

        float wheel = mouse.scroll.ReadValue().y;
        if (wheel != 0f)
        {
            Catalog.Press(wheel > 0f ? "scroll:-1" : "scroll:1");
            stale = true;
        }

        bool left = mouse.leftButton.wasPressedThisFrame;
        if (left && under.Id == null && at.x >= 0f && at.x <= layout.Width && at.y >= 0f && at.y <= layout.Height) dragging = true;
        if (!mouse.leftButton.isPressed) dragging = false;
        if (dragging)
        {
            Vector2 move = mouse.delta.ReadValue() * (ScreenTall / Screen.height);
            float wide = ScreenTall * Screen.width / Screen.height / 2f;
            shift = new Vector2(Mathf.Clamp(shift.x + move.x, -wide, wide), Mathf.Clamp(shift.y + move.y, -ScreenTall / 2f, ScreenTall / 2f));
        }

        if (left) Press(under.Id);
        else if (mouse.rightButton.wasPressedThisFrame && under.Id != null && under.Id.StartsWith("next:")) Press("prev:" + under.Id.Substring(5));
    }

    private static void Press(string id)
    {
        if (id == null || !onScreen && Time.unscaledTime < nextPress) return;
        nextPress = Time.unscaledTime + 0.15f;
        if (Haptics) Game.Tagger.StartVibration(Controls.Aim.IsLeft, 0.35f, 0.04f);
        pressed = onScreen ? under.Item : id.StartsWith("row:") || id.StartsWith("prev:") || id.StartsWith("next:") || id == "leave" ? layout.Targets.Find(t => t.Id == id).Item : 0;
        pressedAt = Time.unscaledTime;
        Log.Try("Pressing " + id, () => Catalog.Press(id));
        Clicks.Play();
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

    private static Vector2 UnderMouse(Mouse mouse)
    {
        Ray ray = Controls.FlatCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!new Plane(-root.transform.forward, root.transform.position).Raycast(ray, out float distance)) return -Vector2.one;
        Vector3 at = root.transform.InverseTransformPoint(ray.GetPoint(distance));
        return new Vector2(at.x + layout.Width / 2f, layout.Height / 2f - at.y);
    }

    private static void Build()
    {
        stale = false;
        if (root == null) root = new GameObject("Chud panel");
        if (face != null) Object.Destroy(face.gameObject);
        face = new GameObject("Face").transform;
        face.SetParent(root.transform, false);
        status = about = null;
        Buttons.Clear();

        MenuView view = onScreen ? Catalog.ScreenView() : Catalog.View();
        layout = onScreen ? Layout.Screen(view) : new Layout(view);

        foreach (Element e in layout.Elements)
        {
            if (e.Item > 0 && !Buttons.ContainsKey(e.Item))
            {
                Buttons[e.Item] = new GameObject("Button").transform;
                Buttons[e.Item].SetParent(face, false);
            }

            GameObject part = Draw.Part(e.Item > 0 ? Buttons[e.Item] : face, layout, e, true);
            if (e.Motion == Layout.TipLine) about = part.GetComponent<TextMeshPro>();
            else if (e.Text != null && e.Text == view.Status) status = part.GetComponent<TextMeshPro>();
        }

        foreach (Transform button in Buttons.Values)
        {
            Vector3 middle = button.GetChild(0).localPosition;
            middle.z = 0f;
            foreach (Transform part in button) part.localPosition -= middle;
            button.localPosition = middle;
        }

        foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
    }
}
