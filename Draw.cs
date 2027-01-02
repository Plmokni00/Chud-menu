using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Chud.UI;

internal static class Draw
{
    private static readonly Dictionary<(float, float, float, float), Mesh> Boxes = new();
    private static readonly Dictionary<int, Material> Flats = new();
    private static readonly Dictionary<(int, int), Material> Gradients = new();
    private static Shader flat, seeThrough;
    private static TMP_FontAsset newFont, oldFont;

    public static Color ToColor(this Rgb c, float alpha = 1f) =>
        new(((c.Hex >> 16) & 255) / 255f, ((c.Hex >> 8) & 255) / 255f, (c.Hex & 255) / 255f, alpha);

    private static Shader Flat => flat != null ? flat : flat = Find("Unlit/Color", "Universal Render Pipeline/Unlit", "GUI/Text Shader");

    public static Shader SeeThrough => seeThrough != null ? seeThrough : seeThrough = Find("GUI/Text Shader", "Unlit/Color");

    private static Shader Find(params string[] names)
    {
        foreach (string name in names)
        {
            Shader shader = Shader.Find(name);
            if (shader != null) return shader;
        }
        return null;
    }

    private static TMP_FontAsset Font => Layout.Style is not (Style.Slim or Style.Classic)
        ? newFont != null ? newFont : newFont = FirstFont("Bahnschrift", "Segoe UI", "Arial")
        : ComicSans;

    public static TMP_FontAsset ComicSans => oldFont != null ? oldFont : oldFont = FirstFont("Comic Sans MS", "Segoe UI", "Arial");

    private static TMP_FontAsset FirstFont(params string[] families)
    {
        if (Shader.Find("TextMeshPro/Mobile/Distance Field") != null)
        {
            foreach (string family in families)
            {
                TMP_FontAsset font = null;
                try { font = TMP_FontAsset.CreateFontAsset(family, family == "Bahnschrift" ? "SemiBold" : "Regular"); }
                catch (System.Exception) { }
                if (font != null) return font;
            }
        }

        return Core.Game.Me.playerText1 != null ? Core.Game.Me.playerText1.font : TMP_Settings.defaultFontAsset;
    }

    public static Material Material(Rgb color)
    {
        if (Flats.TryGetValue(color.Hex, out Material made) && made != null) return made;
        return Flats[color.Hex] = new Material(Flat) { color = color.ToColor() };
    }

    public static Material Picture(string name, Color color)
    {
        using var file = typeof(Draw).Assembly.GetManifestResourceStream(name);
        var bytes = new byte[file.Length];
        file.Read(bytes, 0, bytes.Length);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        texture.LoadImage(bytes);
        return new Material(SeeThrough) { mainTexture = texture, color = color };
    }

    public static Material Textured(Texture2D texture) => new(Find("Sprites/Default", "UI/Default", "GUI/Text Shader")) { mainTexture = texture };

    public static AssetBundle Bundle(string name)
    {
        using var file = typeof(Draw).Assembly.GetManifestResourceStream(name);
        var bytes = new byte[file.Length];
        file.Read(bytes, 0, bytes.Length);
        return AssetBundle.LoadFromMemory(bytes);
    }

    private static Material Gradient(Rgb from, Rgb to)
    {
        if (Gradients.TryGetValue((from.Hex, to.Hex), out Material made) && made != null) return made;
        Shader shader = Find("Unlit/Texture", "Universal Render Pipeline/Unlit");
        if (shader == null) return Material(from);
        const int height = 64;
        var texture = new Texture2D(1, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        for (int y = 0; y < height; y++) texture.SetPixel(0, y, Color.Lerp(to.ToColor(), from.ToColor(), 0.5f - 0.5f * Mathf.Cos(y * 2f * Mathf.PI / height)));
        texture.Apply();
        return Gradients[(from.Hex, to.Hex)] = new Material(shader) { mainTexture = texture, mainTextureScale = new Vector2(1f, 0.5f) };
    }

    public static void MoveGradients(float time)
    {
        foreach (Material gradient in Gradients.Values)
            if (gradient != null) gradient.mainTextureOffset = new Vector2(0f, time * 0.15f % 1f);
        Plate.Phase = time * 0.15f % 1f;
    }

    public static GameObject Part(Transform parent, Sheet sheet, Element e, bool solid = false)
    {
        Theme theme = Theme.Current;
        float front = solid ? Sheet.Front(e.Layer) : -0.8f * e.Layer;
        var center = new Vector3(e.X + e.W / 2f - sheet.Width / 2f, sheet.Height / 2f - e.Y - e.H / 2f, front);
        if (e.Text != null)
        {
            TextAlignmentOptions align = Side(e.Align);
            center += Vector3.back * 0.8f;
            if (e.Raised && solid)
            {
                Color side = theme.Letters(e.Color).ToColor();
                for (int i = 0; i < 5; i++, center += Vector3.back) Label(parent, center, e.W, e.H, e.Text, e.Size, side, align, e.Bold);
            }
            return Label(parent, center, e.W, e.H, e.Text, e.Size, theme[e.Color].ToColor(), align, e.Bold, e.Grow).gameObject;
        }

        Rgb color = theme[e.Color];
        var box = new GameObject("Box");
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localRotation = Quaternion.Euler(0f, 0f, -e.Turn);
        box.AddComponent<MeshFilter>().sharedMesh = RoundedBox(e.W, e.H, e.Radius, solid ? Sheet.Back(e.Layer) - front : 1f);
        box.AddComponent<MeshRenderer>().sharedMaterials = new[] { solid ? Gradient(color, theme.Fade(e.Color)) : Material(color), Material(theme.Side(e.Color)) };
        return box;
    }

    public static Transform Node(string name, Transform parent, bool flat)
    {
        if (flat) return Overlay.Node(name, parent).transform;
        Transform node = new GameObject(name).transform;
        node.SetParent(parent, false);
        return node;
    }

    public static void Fill(Transform face, Sheet sheet, Dictionary<int, Transform> buttons, bool flat, System.Action<Element, GameObject> made)
    {
        buttons.Clear();
        foreach (Element e in sheet.Elements.OrderBy(e => e.Layer))
        {
            if (e.Item > 0 && !buttons.ContainsKey(e.Item)) buttons[e.Item] = Node("Button", face, flat);
            Transform holder = e.Item > 0 ? buttons[e.Item] : face;
            made(e, flat ? Flat2D(holder, sheet, e, true) : Part(holder, sheet, e, true));
        }

        foreach (Transform button in buttons.Values)
        {
            Vector3 middle = button.GetChild(0).localPosition;
            middle.z = 0f;
            foreach (Transform part in button) part.localPosition -= middle;
            button.localPosition = middle;
        }

        foreach (Transform part in face.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
    }

    public static GameObject Flat2D(Transform parent, Sheet sheet, Element e, bool raised = false)
    {
        Theme theme = Theme.Current;
        var center = new Vector3(e.X + e.W / 2f - sheet.Width / 2f, sheet.Height / 2f - e.Y - e.H / 2f, 0f);
        if (e.Text == null)
        {
            GameObject box = Plate.Make(parent, e, raised);
            box.transform.localPosition = center;
            box.transform.localRotation = Quaternion.Euler(0f, 0f, -e.Turn);
            return box;
        }

        for (int i = e.Raised && raised ? 3 : 0; i > 0; i--)
            Text<TextMeshProUGUI>(parent, center + Vector3.down * i, e.W, e.H, e.Text, e.Size, theme.Letters(e.Color).ToColor(), Side(e.Align), e.Bold, e.Grow, 1f);
        return Text<TextMeshProUGUI>(parent, center, e.W, e.H, e.Text, e.Size, theme[e.Color].ToColor(), Side(e.Align), e.Bold, e.Grow, 1f).gameObject;
    }

    private static TextAlignmentOptions Side(Align align) =>
        align == Align.Left ? TextAlignmentOptions.MidlineLeft : align == Align.Right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Midline;

    public static TextMeshPro Label(Transform parent, Vector3 center, float width, float height, string text, float size, Color color, TextAlignmentOptions align, bool bold, bool grow = false) =>
        Text<TextMeshPro>(parent, center, width, height, text, size, color, align, bold, grow, 10f);

    public static float Measure(string text, float size, bool bold)
    {
        TextMeshPro label = Label(null, Vector3.zero, 2000f, 100f, "", size, Color.white, TextAlignmentOptions.MidlineLeft, bold);
        label.enableAutoSizing = false;
        label.fontSize = size * 10f;
        float width = label.GetPreferredValues(text).x;
        Remove(label);
        return Mathf.Clamp(width, text.Length * size * 0.3f, text.Length * size * 1.2f);
    }

    private static T Text<T>(Transform parent, Vector3 center, float width, float height, string text, float size, Color color, TextAlignmentOptions align, bool bold, bool grow, float point) where T : TMP_Text
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<T>();
        label.font = Font;
        label.rectTransform.sizeDelta = new Vector2(width, height);
        go.transform.localPosition = center;
        label.richText = false;
        label.enableAutoSizing = true;
        label.fontSizeMax = size * point * (grow ? Sheet.MaxText : 1f);
        label.fontSizeMin = size * point * Sheet.MinText;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = align;
        label.color = color;
        label.text = text;
        return label;
    }

    public static GameObject Ball(string name, float size)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = new Material(Flat);
        go.transform.localScale = Vector3.one * size;
        return go;
    }

    public static void Tint(GameObject go, Color color) => go.GetComponent<Renderer>().sharedMaterial.color = color;

    public static LineRenderer Line(string name, float width, bool throughWalls, int points = 2)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.sharedMaterial = new Material(throughWalls ? SeeThrough : Flat);
        line.startWidth = line.endWidth = width;
        line.positionCount = points;
        line.numCapVertices = 4;
        line.useWorldSpace = true;
        return line;
    }

    public static void Tint(LineRenderer line, Color color) => line.sharedMaterial.color = color;

    public static void Remove(Component part)
    {
        if (part == null) return;
        if (part.TryGetComponent(out Renderer renderer) && renderer is LineRenderer) Object.Destroy(renderer.sharedMaterial);
        Object.Destroy(part.gameObject);
    }

    private static Mesh RoundedBox(float width, float height, float radius, float depth)
    {
        if (Boxes.TryGetValue((width, height, radius, depth), out Mesh made) && made != null) return made;

        const int steps = 8;
        float w = width / 2f, h = height / 2f;
        radius = Mathf.Min(radius, Mathf.Min(w, h));
        var points = new List<Vector3> { Vector3.zero };
        for (int corner = 0; corner < 4; corner++)
        {
            var center = new Vector3(corner < 2 ? w - radius : radius - w, corner == 0 || corner == 3 ? h - radius : radius - h);
            for (int i = 0; i <= steps; i++)
            {
                float angle = (90f - corner * 90f - i * 90f / steps) * Mathf.Deg2Rad;
                points.Add(center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        int back = points.Count;
        var face = new List<int>();
        var sides = new List<int>();
        for (int i = 1; i < back; i++)
        {
            int next = i == back - 1 ? 1 : i + 1;
            face.AddRange(new[] { 0, i, next });
            sides.AddRange(new[] { i, back + i, next, next, back + i, back + next, back, back + next, back + i });
        }

        for (int i = 0; i < back; i++) points.Add(points[i] + Vector3.forward * depth);
        var mesh = new Mesh();
        mesh.SetVertices(points);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(face, 0);
        mesh.SetTriangles(sides, 1);
        mesh.SetUVs(0, points.ConvertAll(p => new Vector2(0f, 0.5f + 0.75f * p.y / height - 0.25f * p.x / width)));
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return Boxes[(width, height, radius, depth)] = mesh;
    }
}
