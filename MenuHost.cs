using System.Collections.Generic;
using System.Linq;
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
    private const float ScreenPopEvery = 0.006f, TapTime = 0.35f, LiftTime = 0.3f;

    public static bool HoldToOpen = true, Animate = true, Haptics = true;
    public static float Size = 1f;

    public static bool IsOpen { get; private set; }

    private static readonly Finger[] Fingers = { new(Controls.Left), new(Controls.Right) };
    private static GameObject root;
    private static Transform face;
    private static Layout layout;
    private static TMP_Text status, about;
    private static bool keyWas, handWas, stale;
    private static bool onScreen, dragging, floating, typing;
    private static float lift, nextErase;
    private static Keyboard typed;
    private static float keyAt;
    private static string live;
    private static Vector2 shift = new(20f, 0f), grab;
    private static Target under;
    private static float nextPress, nextRefresh;

    private static float clock;
    private static float closeFrom;
    private static readonly Dictionary<int, Transform> Buttons = new();
    private static readonly Dictionary<string, TMP_Text> Infos = new();
    private static int pressed;
    private static float pressedAt;

    public static void Redraw() => stale = true;

    public static bool Typing => typing && IsOpen && onScreen;

    static MenuHost() => Application.onBeforeRender += () =>
    {
        if (root == null || lift <= 0f || !Game.Ready) return;
        Place();
        Keypad.Place();
    };

    public static void Tick()
    {
        bool key = Controls.ScreenButton, hand = Controls.HandButton;
        if (Typing)
        {
            keyWas = key;
            handWas = hand;
            return;
        }

        if (key && !keyWas)
        {
            keyAt = Time.unscaledTime;
            SetOpen(!IsOpen, true);
        }
        else if (!key && keyWas && onScreen && HoldToOpen && Time.unscaledTime - keyAt > TapTime) SetOpen(false);

        if (!IsOpen || !onScreen)
        {
            if (IsOpen && Catalog.Searching)
            {
                if (hand && !handWas)
                {
                    if (HoldToOpen) Run("done");
                    else SetOpen(false);
                }
            }
            else if (HoldToOpen) SetOpen(hand);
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
            foreach (Finger finger in Fingers) finger.Rest();
            SetTyping(false);
            Catalog.Press("done");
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
        floating = false;
        lift = 0f;
        stale = true;
    }

    public static void LateTick()
    {
        clock += Time.unscaledDeltaTime;
        if (!IsOpen && (!Animate || clock >= CloseTime))
        {
            if (root != null) { Object.Destroy(root); root = null; }
            Keypad.Hide();
            return;
        }

        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            List<RowView> rows = Catalog.Live;
            string now = string.Join("\n", rows.Select(r => r.Id));
            stale |= now != live;
            live = now;
            foreach (RowView row in rows)
                if (Infos.TryGetValue(row.Id, out TMP_Text text) && text != null && text.text != row.Label) text.text = row.Label;
            if (status != null) status.text = Catalog.StatusLine();
        }

        if ((stale || root == null) && IsOpen) Build();
        if (root == null) return;
        Lift();
        Place();
        Draw.MoveGradients(Animate ? Time.time : 0f);
        if (!IsOpen) return;
        foreach (KeyValuePair<int, Transform> button in Buttons) button.Value.localScale = Vector3.one * Mathf.Max(ButtonSize(button.Key), 0.0001f);
        if (Unfolded < 1f) return;
        if (onScreen)
        {
            UseMouse();
            UseKeys();
        }
        else if (lift == (floating ? 1f : 0f))
            foreach (Finger finger in Fingers) finger.Poke();
        else
            foreach (Finger finger in Fingers) finger.Rest();
    }

    private static float Lifted => lift * lift * (3f - 2f * lift);

    private static void Lift()
    {
        bool up = IsOpen ? !onScreen && Catalog.Searching : floating;
        if (up && !floating) Keypad.Start();
        floating = up;
        lift = Animate ? Mathf.MoveTowards(lift, up ? 1f : 0f, Time.unscaledDeltaTime / LiftTime) : up ? 1f : 0f;
        if (lift <= 0f)
        {
            Keypad.Hide();
            return;
        }

        Keypad.Step();
        Keypad.Show(IsOpen ? Lifted : Lifted * Mathf.Clamp01(1f - clock / CloseTime), Catalog.Query);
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
            t.localPosition = shift * Overlay.Unit;
            t.localScale = scale * (Overlay.Unit / Millimetre);
            return;
        }

        Transform hand = Controls.Off.Controller;
        Quaternion turn = hand.rotation * (Controls.MenuOnRight ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity);
        t.rotation = turn * Quaternion.LookRotation(Vector3.left, Vector3.forward);
        t.position = hand.position + (t.right * (Controls.MenuOnRight ? -0.02f : 0.02f) - t.forward * (0.03f + Layout.Thick * Millimetre * Size)) * Game.Scale;
        t.localScale = scale * Game.Scale;
        if (lift <= 0f) return;
        Keypad.MenuPose(layout.Height, out Vector3 at, out Quaternion front);
        t.SetPositionAndRotation(Vector3.Lerp(t.position, at, Lifted), Quaternion.Slerp(t.rotation, front, Lifted));
    }

    private static void UseMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 pointer = mouse.position.ReadValue();
        Vector3 spot = root.transform.InverseTransformPoint(pointer);
        var at = new Vector2(spot.x + layout.Width / 2f, layout.Height / 2f - spot.y);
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
        if (left && under.Id == null && at.x >= 0f && at.x <= layout.Width && at.y >= 0f && at.y <= layout.Height)
        {
            dragging = true;
            grab = pointer / Overlay.Unit - shift;
        }

        if (!mouse.leftButton.isPressed) dragging = false;
        if (dragging)
        {
            Vector2 to = pointer / Overlay.Unit - grab, most = new Vector2(Screen.width, Screen.height) / Overlay.Unit / 2f;
            shift = new Vector2(Mathf.Clamp(to.x, -most.x, most.x), Mathf.Clamp(to.y, -most.y, most.y));
        }

        if (left)
        {
            if (under.Id == "search") SetTyping(true);
            else if (under.Id == null || under.Id == "done" || under.Id.StartsWith("tab:")) SetTyping(false);
            Press(under.Id, Controls.Aim);
        }
        else if (mouse.rightButton.wasPressedThisFrame && under.Id != null && under.Id.StartsWith("next:")) Press("prev:" + under.Id.Substring(5), Controls.Aim);
    }

    private static void Press(string id, Hand hand)
    {
        if (id == null || !onScreen && Time.unscaledTime < nextPress) return;
        nextPress = Time.unscaledTime + 0.15f;
        Buzz(hand);
        pressed = onScreen ? under.Item : id.StartsWith("row:") || id.StartsWith("prev:") || id.StartsWith("next:") || id == "leave" ? layout.Targets.Find(t => t.Id == id).Item : 0;
        pressedAt = Time.unscaledTime;
        Run(id);
    }

    private static void Buzz(Hand hand)
    {
        if (Haptics) Game.Tagger.StartVibration(hand.IsLeft, 0.35f, 0.04f);
    }

    private static void Run(string id)
    {
        Log.Try("Pressing " + id, () => Catalog.Press(id));
        Clicks.Play();
        stale = true;
    }

    private sealed class Finger
    {
        private readonly Hand hand;
        private readonly Fingertip onMenu = new(), onKeys = new();
        private GameObject ball;

        public Finger(Hand hand) => this.hand = hand;

        public void Rest()
        {
            onMenu.Disarm();
            onKeys.Disarm();
            if (ball != null) ball.SetActive(false);
        }

        public void Poke()
        {
            if (!floating && hand != Controls.Aim)
            {
                Rest();
                return;
            }

            if (ball == null) ball = Draw.Ball("Chud fingertip", 0.012f);
            ball.SetActive(true);
            Draw.Tint(ball, Theme.Current.Accent.ToColor());
            ball.transform.position = hand.Controller.TransformPoint(new Vector3(0f, -0.1f, 0f));
            ball.transform.localScale = Vector3.one * 0.012f * Game.Scale;

            string key = floating && Keypad.Root != null ? Touch(onKeys, Keypad.Root, Keypad.Layout) : null;
            if (key != null)
            {
                Keypad.Push(key);
                Buzz(hand);
                Run(key);
            }

            string button = Touch(onMenu, root.transform, layout);
            if (button != null) Press(button, hand);
        }

        private string Touch(Fingertip tip, Transform on, Sheet sheet)
        {
            Vector3 at = on.InverseTransformPoint(ball.transform.position);
            return tip.Update(sheet, at.x + sheet.Width / 2f, sheet.Height / 2f - at.y, -at.z);
        }
    }

    public static void StartTyping()
    {
        if (onScreen) SetTyping(true);
    }

    private static void SetTyping(bool on)
    {
        if (typing == on) return;
        typing = on;
        stale = true;
        if (on)
        {
            typed = Keyboard.current;
            if (typed != null) typed.onTextInput += Type;
            return;
        }

        if (typed != null) typed.onTextInput -= Type;
        if (Catalog.Query == "" || Catalog.Asking) Catalog.Press("done");
    }

    private static void Type(char letter)
    {
        if (char.IsControl(letter)) return;
        Catalog.Press("type:" + letter);
        stale = true;
    }

    private static void UseKeys()
    {
        Keyboard keys = Keyboard.current;
        if (!Typing || keys == null) return;
        if (keys.backspaceKey.wasPressedThisFrame) nextErase = Time.unscaledTime + 0.4f;
        if (keys.backspaceKey.wasPressedThisFrame || keys.backspaceKey.isPressed && Time.unscaledTime >= nextErase)
        {
            nextErase = Mathf.Max(nextErase, Time.unscaledTime + 0.04f);
            Catalog.Press("erase");
            stale = true;
        }

        if (keys.escapeKey.wasPressedThisFrame) Catalog.Press("wipe");
        if (keys.escapeKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) SetTyping(false);
    }

    private static void Build()
    {
        stale = false;
        if (root == null) root = Draw.Node("Chud panel", onScreen ? Overlay.Root : null, onScreen).gameObject;
        if (face != null) Object.Destroy(face.gameObject);
        face = Draw.Node("Face", root.transform, onScreen);
        status = about = null;
        Infos.Clear();
        MenuView view = onScreen ? Catalog.ScreenView() : Catalog.View();
        layout = onScreen ? Layout.Screen(view) : new Layout(view);

        Draw.Fill(face, layout, Buttons, onScreen, (e, part) =>
        {
            RowView info = e.Text == null ? null : view.Rows.Find(r => r.Kind == RowKind.Info && r.Label == e.Text);
            if (info != null) Infos[info.Id] = part.GetComponent<TMP_Text>();
            else if (e.Motion == Layout.TipLine) about = part.GetComponent<TMP_Text>();
            else if (e.Text != null && e.Text == view.Status) status = part.GetComponent<TMP_Text>();
        });
    }
}
