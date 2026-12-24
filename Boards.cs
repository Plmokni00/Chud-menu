using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chud.UI;

internal static class Boards
{
    private const string Room = "Environment Objects/LocalObjects_Prefab/TreeRoom/";
    private const int MenuHeading = 2, MenuBody = 3;
    private const float Smallest = 0.6f, Largest = 8f;
    private const int MaxTries = 5;

    private static readonly (string Name, string Text)[] Signs =
    {
        ("motdHeadingText", "CHUD MENU USERS, LOOK HERE"),
        ("motdBodyText", "if u get banned with this, its on u, not me"),
        ("CodeOfConductHeadingText", "CHUD MENU"),
        ("COCBodyText_TitleData", "Monkeys can climb. Crickets can leap. Horses can race. Owls can seek. Cheetahs can run. Eagles can fly. People can try. But that's about it.")
    };

    private static readonly TMP_Text[] Found = new TMP_Text[Signs.Length];
    private static readonly string[] Original = new string[Signs.Length];
    private static readonly List<Graphic> Hidden = new();
    private static readonly Dictionary<TMP_Text, int> Tries = new();
    private static readonly Dictionary<MeshRenderer, Material[]> Painted = new();
    private static TMP_Text cleared;
    private static Vector3 climb;
    private static Theme painted;
    private static float next;

    public static bool On { get; private set; }

    public static void Set(bool enabled)
    {
        On = enabled;
        next = 0f;
        GorillaScoreboardTotalUpdater.SetScoreboardsDirty();
        if (On) return;
        Move(-climb);
        climb = Vector3.zero;
        for (int i = 0; i < Signs.Length; i++)
            if (Found[i] != null && Original[i] != null) Found[i].text = Original[i];
        foreach (Graphic text in Hidden)
            if (text != null) text.enabled = true;
        foreach (KeyValuePair<MeshRenderer, Material[]> board in Painted)
            if (board.Key != null) board.Key.sharedMaterials = board.Value;
        Hidden.Clear();
        Tries.Clear();
        Painted.Clear();
        cleared = null;
    }

    public static void Tick()
    {
        if (!On) return;
        if (painted != Theme.Current)
        {
            painted = Theme.Current;
            Recolor();
        }

        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1f;
        Log.Try("Board text", Write);
        Log.Try("Board colors", Paint);
    }

    private static void Write()
    {
        for (int i = 0; i < Signs.Length; i++)
        {
            if (Found[i] == null)
            {
                GameObject sign = GameObject.Find(Room + Signs[i].Name);
                if (sign == null || !sign.TryGetComponent(out Found[i])) continue;
            }

            if (Found[i].text == Signs[i].Text) continue;
            Original[i] = Found[i].text;
            Found[i].text = Signs[i].Text;
        }

        TMP_Text heading = Found[MenuHeading];
        if (heading != null && Found[MenuBody] != null && heading != cleared)
        {
            cleared = heading;
            Hidden.RemoveAll(text => text == null);
            Hidden.AddRange(Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(text => IsBeside(text, heading)));
            Vector3 up = heading.transform.up;
            float highest = Hidden.Where(text => text.gameObject.activeInHierarchy).Select(text => Top(text, up)).DefaultIfEmpty(float.MinValue).Max();
            climb = up * Mathf.Max(0f, highest - Top(heading, up));
            Move(climb);
            Log.Info($"Boards: hid {Hidden.Count} of the game's own texts and moved ours up {climb.magnitude:0.00} m");
        }

        foreach (Graphic text in Hidden)
            if (text != null) text.enabled = false;
    }

    private static void Move(Vector3 by)
    {
        foreach (int i in new[] { MenuHeading, MenuBody })
            if (Found[i] != null) Found[i].transform.position += by;
    }

    private static float Top(Graphic text, Vector3 up)
    {
        if (text is not TMP_Text label) return Vector3.Dot(Middle(text), up);
        label.ForceMeshUpdate();
        return Vector3.Dot(label.transform.TransformPoint(label.textBounds.max), up);
    }

    private static bool IsBeside(Graphic text, TMP_Text heading)
    {
        if (text is not (TMP_Text or Text) || !text.enabled || Signs.Any(sign => sign.Name == text.name)) return false;
        Vector3 facing = heading.transform.forward, apart = Middle(text) - Middle(heading);
        return Vector3.Angle(text.transform.forward, facing) < 3f && Mathf.Abs(Vector3.Dot(apart, facing)) < 0.05f && apart.magnitude < 1.5f;
    }

    private static Vector3 Middle(Component text) =>
        text.transform is RectTransform rect ? rect.TransformPoint(rect.rect.center) : text.transform.position;

    private static void Paint()
    {
        foreach (TMP_Text gone in Tries.Keys.Where(text => text == null).ToList()) Tries.Remove(gone);
        List<TMP_Text> texts = new[] { Found[0], Found[MenuHeading] }
            .Concat(GorillaScoreboardTotalUpdater.allScoreboards.Where(board => board != null).Select(board => (TMP_Text)board.boardText))
            .Where(text => text != null && text.gameObject.activeInHierarchy && (!Tries.TryGetValue(text, out int tries) || tries < MaxTries)).ToList();
        if (texts.Count == 0)
        {
            Recolor();
            return;
        }

        MeshRenderer[] all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        foreach (TMP_Text text in texts)
        {
            Vector3 middle = Middle(text);
            if (text == Found[MenuHeading]) middle -= climb;
            MeshRenderer board = null;
            foreach (MeshRenderer mesh in all)
            {
                Bounds space = mesh.bounds;
                float size = space.size.magnitude;
                if (!mesh.enabled || size < Smallest || size > Largest || board != null && size >= board.bounds.size.magnitude) continue;
                space.Expand(0.2f);
                if (space.Contains(middle) && !mesh.TryGetComponent(out TMP_Text _)) board = mesh;
            }

            Log.Info("Boards: " + text.name + " is on " + (board == null ? "nothing I could find" : board.name + ", " + string.Join(", ", board.sharedMaterials.Select(m => m == null ? "none" : m.name))));
            Tries.TryGetValue(text, out int before);
            Tries[text] = board == null ? before + 1 : MaxTries;
            if (board != null && !Painted.ContainsKey(board)) Painted[board] = board.sharedMaterials;
        }

        Recolor();
    }

    private static void Recolor()
    {
        Material color = Draw.Material(Theme.Current.Board);
        foreach (KeyValuePair<MeshRenderer, Material[]> board in Painted)
            if (board.Key != null && board.Key.sharedMaterial != color) board.Key.sharedMaterials = board.Value.Select(_ => color).ToArray();
    }
}
