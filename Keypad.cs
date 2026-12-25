using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using TMPro;
using UnityEngine;

namespace Chud.UI;

internal static class Keypad
{
    private const float Millimetre = 0.001f, Tilt = 45f, MenuTilt = 10f, PushTime = 0.05f;
    private static readonly Vector3 Reach = new(0f, -0.36f, 0.36f);

    public static readonly KeyLayout Layout = new();

    private static readonly Follow Follow = new();
    private static readonly Dictionary<int, Transform> Keys = new();
    private static GameObject root;
    private static TMP_Text typed;
    private static Theme theme;
    private static Style style;
    private static int pushed;
    private static float pushedAt, size;

    private static Transform Space => Controls.Right.Controller.parent != null ? Controls.Right.Controller.parent : Game.Player.transform;

    public static Transform Root => root == null ? null : root.transform;

    public static void Start() => Follow.Start(Local(out Vector3 look), look);

    public static void Step() => Follow.Step(Local(out Vector3 look), look, Time.unscaledDeltaTime);

    private static Vector3 Local(out Vector3 look)
    {
        Quaternion back = Quaternion.Inverse(Space.rotation);
        look = back * Game.Head.forward;
        return back * (Game.Head.position - Space.position);
    }

    public static void MenuPose(float height, out Vector3 at, out Quaternion turn)
    {
        float half = Layout.Height / 2f * Millimetre * MenuHost.Size;
        float edge = Mathf.Sin(Tilt * Mathf.Deg2Rad) * half;
        float up = height / 2f * Millimetre * MenuHost.Size;
        Pose(Reach + new Vector3(0f, edge + 0.03f + up, edge + 0.03f), MenuTilt, out at, out turn);
    }

    private static void Pose(Vector3 offset, float tilt, out Vector3 at, out Quaternion turn)
    {
        Quaternion facing = Space.rotation * Quaternion.Euler(0f, Follow.Yaw, 0f);
        at = Space.position + Space.rotation * Follow.Spot + facing * offset * Game.Scale;
        turn = facing * Quaternion.Euler(tilt, 0f, 0f);
    }

    public static void Show(float grown, string query)
    {
        size = Mathf.Max(grown, 0.0001f) * Millimetre * MenuHost.Size;
        if (root == null || theme != Theme.Current || style != UI.Layout.Style) Build();
        typed.text = query == "" ? Catalog.Asking ? "Type a name" : "Type a mod name" : query + "|";
        typed.color = Theme.Current[query == "" ? Role.Muted : Role.Text].ToColor();

        foreach (KeyValuePair<int, Transform> key in Keys)
        {
            float push = key.Key == pushed ? Mathf.Clamp01(1f - Mathf.Abs((Time.unscaledTime - pushedAt) / PushTime - 1f)) : 0f;
            Vector3 at = key.Value.localPosition;
            key.Value.localPosition = new Vector3(at.x, at.y, push * 5f);
        }

        Place();
    }

    public static void Place()
    {
        if (root == null) return;
        Pose(Reach, Tilt, out Vector3 at, out Quaternion turn);
        root.transform.SetPositionAndRotation(at, turn);
        root.transform.localScale = Vector3.one * size * Game.Scale;
    }

    public static void Push(string id)
    {
        pushed = Layout.Targets.Find(t => t.Id == id).Item;
        pushedAt = Time.unscaledTime;
    }

    public static void Hide()
    {
        if (root != null) Object.Destroy(root);
        root = null;
    }

    private static void Build()
    {
        Hide();
        theme = Theme.Current;
        style = UI.Layout.Style;
        root = new GameObject("Chud keyboard");
        Draw.Fill(root.transform, Layout, Keys, false, (e, part) =>
        {
            if (e.Motion == KeyLayout.Typed) typed = part.GetComponent<TMP_Text>();
        });
    }
}
