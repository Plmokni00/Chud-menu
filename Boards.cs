using System.Collections;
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
    private const int MenuHeading = 2, MaxTries = 5;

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
    private static readonly Dictionary<TMP_Text, GameObject> Panels = new();
    private static readonly Dictionary<TMP_Text, int> Tries = new();
    private static TMP_Text cleared;
    private static Theme painted;
    private static bool measuring;
    private static float next;

    public static bool On { get; private set; }

    public static void Set(bool enabled)
    {
        On = enabled;
        next = 0f;
        GorillaScoreboardTotalUpdater.SetScoreboardsDirty();
        if (On) return;
        for (int i = 0; i < Signs.Length; i++)
            if (Found[i] != null && Original[i] != null) Found[i].text = Original[i];
        foreach (Graphic text in Hidden)
            if (text != null) text.enabled = true;
        foreach (GameObject panel in Panels.Values)
            if (panel != null) Object.Destroy(panel);
        Hidden.Clear();
        Panels.Clear();
        Tries.Clear();
        cleared = null;
    }

    public static void Tick()
    {
        if (!On) return;
        if (painted != Theme.Current)
        {
            painted = Theme.Current;
            Draw.PaintBoards();
        }

        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1f;
        Log.Try("Board text", Write);
        Log.Try("Board colors", Cover);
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
        if (heading != null && heading != cleared)
        {
            cleared = heading;
            Hidden.RemoveAll(text => text == null);
            Hidden.AddRange(Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(text => IsBeside(text, heading)));
            Log.Info("Boards: hid " + Hidden.Count + " of the game's own texts");
        }

        foreach (Graphic text in Hidden)
            if (text != null) text.enabled = false;
    }

    private static bool IsBeside(Graphic text, TMP_Text heading)
    {
        if (text is not (TMP_Text or Text) || !text.enabled || Signs.Any(sign => sign.Name == text.name)) return false;
        Vector3 facing = heading.transform.forward, apart = Middle(text) - Middle(heading);
        return Vector3.Angle(text.transform.forward, facing) < 3f && Mathf.Abs(Vector3.Dot(apart, facing)) < 0.05f && apart.magnitude < 1.5f;
    }

    private static Vector3 Middle(Component text) =>
        text.transform is RectTransform rect ? rect.TransformPoint(rect.rect.center) : text.transform.position;

    private static void Cover()
    {
        if (measuring) return;
        foreach (TMP_Text gone in Tries.Keys.Where(text => text == null).ToList())
        {
            Tries.Remove(gone);
            Panels.Remove(gone);
        }

        IEnumerable<(TMP_Text, Transform)> boards = new[] { 0, MenuHeading }.Where(i => Found[i] != null).Select(i => (Found[i], Found[i].transform.parent))
            .Concat(GorillaScoreboardTotalUpdater.allScoreboards.Where(board => board != null && board.boardText != null).Select(board => ((TMP_Text)board.boardText, board.transform)));
        foreach ((TMP_Text text, Transform parent) in boards)
        {
            Tries.TryGetValue(text, out int tries);
            if (tries >= MaxTries || Panels.ContainsKey(text) || !text.gameObject.activeInHierarchy) continue;
            Tries[text] = tries + 1;
            Runner.Instance.StartCoroutine(Measure(text, parent));
            return;
        }
    }

    private static IEnumerator Measure(TMP_Text text, Transform parent)
    {
        const float half = 3f, before = 0.3f, nearest = 0.02f, margin = 0.05f;
        measuring = true;
        Vector3 middle = Middle(text);
        Quaternion turn = text.transform.rotation;
        var picture = new RenderTexture(BoardScan.Size, BoardScan.Size, 24);
        var pixels = new Texture2D(BoardScan.Size, BoardScan.Size, TextureFormat.RGBA32, false);
        var eye = new GameObject("Chud Menu board camera").AddComponent<Camera>();
        try
        {
            eye.enabled = false;
            eye.stereoTargetEye = StereoTargetEyeMask.None;
            eye.orthographic = true;
            eye.orthographicSize = half;
            eye.nearClipPlane = 0.01f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.magenta;
            eye.cullingMask = ~(1 << 2);
            eye.useOcclusionCulling = false;
            eye.targetTexture = picture;
            eye.transform.SetPositionAndRotation(middle - turn * Vector3.forward * before, turn);

            float far = 0.7f, near = nearest;
            BoardScan board = BoardScan.Find(Picture(eye, far, picture, pixels));
            if (board == null)
            {
                Log.Info("Boards: could not measure " + text.name);
                yield break;
            }

            for (int i = 0; i < 9; i++)
            {
                yield return null;
                float cut = (near + far) / 2f;
                if (board.StillThere(Picture(eye, cut, picture, pixels))) far = cut;
                else near = cut;
            }

            if (!On || text == null || parent == null) yield break;
            const float size = half * 2f / BoardScan.Size;
            float width = (board.Right - board.Left) * size, height = (board.Top - board.Bottom) * size;
            var center = new Vector3((board.Left + board.Right) * size / 2f - half, (board.Bottom + board.Top) * size / 2f - half, near - 0.003f - before);
            GameObject panel = Draw.Board(width + margin, height + margin);
            panel.transform.SetPositionAndRotation(middle + turn * center, turn);
            panel.transform.SetParent(parent, true);
            Panels[text] = panel;
            Log.Info($"Boards: colored {text.name}, {width:0.00} by {height:0.00} m");
        }
        finally
        {
            measuring = false;
            eye.targetTexture = null;
            Object.Destroy(eye.gameObject);
            Object.Destroy(picture);
            Object.Destroy(pixels);
        }
    }

    private static byte[] Picture(Camera eye, float far, RenderTexture picture, Texture2D pixels)
    {
        eye.farClipPlane = far;
        eye.Render();
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = picture;
        pixels.ReadPixels(new Rect(0f, 0f, BoardScan.Size, BoardScan.Size), 0, 0);
        RenderTexture.active = before;
        return pixels.GetRawTextureData();
    }
}
