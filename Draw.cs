using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Chud.UI;

/// <summary>Shapes, text and materials. Meshes and materials are made once and shared.</summary>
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

    /// <summary>Drawn over everything, walls included.</summary>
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

    /// <summary>The older layouts have always been in Comic Sans.</summary>
    private static TMP_FontAsset Font => Layout.Style is Style.Tiles or Style.Handheld
        ? newFont != null ? newFont : newFont = FirstFont("Bahnschrift", "Segoe UI", "Arial")
        : ComicSans;

    public static TMP_FontAsset ComicSans => oldFont != null ? oldFont : oldFont = FirstFont("Comic Sans MS", "Segoe UI", "Arial");

    /// <summary>The first of these the computer has, otherwise the game's own.</summary>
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

    /// <summary>Fades from one color to the other and back, and <see cref="MoveGradients"/> keeps it flowing.</summary>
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
    }

    /// <summary>Makes one piece of a sheet, with the middle of the sheet at the middle of the parent.</summary>
    /// <param name="solid">Thick, with gradients, like the menu. Otherwise thin and plain, like the notifications.</param>
    public static GameObject Part(Transform parent, Sheet sheet, Element e, bool solid = false)
    {
        Theme theme = Theme.Current;
        float front = solid ? Sheet.Front(e.Layer) : -0.8f * e.Layer;
        var center = new Vector3(e.X + e.W / 2f - sheet.Width / 2f, sheet.Height / 2f - e.Y - e.H / 2f, front);
        if (e.Text != null)
        {
            TextAlignmentOptions align = e.Align == Align.Left ? TextAlignmentOptions.MidlineLeft
                : e.Align == Align.Right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Midline;
            center += Vector3.back * 0.8f;
            if (e.Raised && solid)
            {
                // The same letters behind each other look like solid ones.
                Color side = theme.Letters(e.Color).ToColor();
                for (int i = 0; i < 5; i++, center += Vector3.back) Label(parent, center, e.W, e.H, e.Text, e.Size, side, align, e.Bold);
            }
            GameObject label = Label(parent, center, e.W, e.H, e.Text, e.Size, theme[e.Color].ToColor(), align, e.Bold, e.Grow).gameObject;
            label.transform.localRotation = Quaternion.Euler(0f, 0f, -e.Turn);
            return label;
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

    /// <param name="size">Letter height in the parent's units.</param>
    public static TextMeshPro Label(Transform parent, Vector3 center, float width, float height, string text, float size, Color color, TextAlignmentOptions align, bool bold, bool grow = false)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var label = go.AddComponent<TextMeshPro>();
        label.font = Font;
        label.rectTransform.sizeDelta = new Vector2(width, height);
        go.transform.localPosition = center;
        label.richText = false;
        label.enableAutoSizing = true;
        label.fontSizeMax = size * 10f * (grow ? Sheet.MaxText : 1f);
        label.fontSizeMin = size * 10f * Sheet.MinText;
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

    /// <summary>Removes an object together with the material that was made just for it.</summary>
    public static void Remove(Component part)
    {
        if (part == null) return;
        if (part.TryGetComponent(out Renderer renderer) && renderer is LineRenderer) Object.Destroy(renderer.sharedMaterial);
        Object.Destroy(part.gameObject);
    }

    /// <summary>A rounded slab facing -Z, wound clockwise as the viewer sees it. The face is one material, the sides and back another.</summary>
    private static Mesh RoundedBox(float width, float height, float radius, float depth)
    {
        if (Boxes.TryGetValue((width, height, radius, depth), out Mesh made) && made != null) return made;

        const int steps = 8;
        float w = width / 2f, h = height / 2f;
        radius = Mathf.Min(radius, Mathf.Min(w, h));
        var points = new List<Vector3> { Vector3.zero };
        for (int corner = 0; corner < 4; corner++)
        {
            // Corners in order: top right, bottom right, bottom left, top left.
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
        // Slanted a little, so the gradient runs from corner to corner.
        mesh.SetUVs(0, points.ConvertAll(p => new Vector2(0f, 0.5f + 0.75f * p.y / height - 0.25f * p.x / width)));
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return Boxes[(width, height, radius, depth)] = mesh;
    }
}
