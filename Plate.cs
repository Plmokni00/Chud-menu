using System.Collections.Generic;
using UnityEngine;

namespace Chud.UI;

internal static class Overlay
{
    private const float Tall = 720f;
    private static Transform root;

    public static float Unit => Screen.height / Tall;

    public static Transform Root
    {
        get
        {
            if (root != null) return root;
            var canvas = new GameObject("Chud screen").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            Object.DontDestroyOnLoad(canvas.gameObject);
            return root = canvas.transform;
        }
    }

    public static GameObject Node(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.transform.SetParent(parent, false);
        return node;
    }
}

internal sealed class Plate : MonoBehaviour
{
    private const float Lip = 2.5f;

    public static float Phase;

    private readonly List<Vector3> points = new();
    private readonly List<float> solid = new();
    private readonly List<Color32> colors = new();
    private Mesh mesh;
    private CanvasRenderer view;
    private Color from, to, side;
    private float width, height, shown;
    private int face;
    private bool moves;

    public static GameObject Make(Transform parent, Element e, bool raised)
    {
        Theme theme = Theme.Current;
        var plate = Overlay.Node("Box", parent).AddComponent<Plate>();
        plate.width = e.W;
        plate.height = e.H;
        plate.from = theme[e.Color].ToColor();
        plate.to = raised ? theme.Fade(e.Color).ToColor() : plate.from;
        plate.side = theme.Side(e.Color).ToColor();
        plate.moves = raised && e.Color is Role.Accent or Role.Case;
        plate.Build(e.Radius, raised && e.Layer == 2);
        return plate.gameObject;
    }

    private void Build(float radius, bool lip)
    {
        var faces = new List<int>();
        if (lip) PlateShape.Add(points, solid, faces, width, height, radius, Lip);
        face = points.Count;
        PlateShape.Add(points, solid, faces, width, height, radius, 0f);
        mesh = new Mesh();
        mesh.SetVertices(points);
        mesh.SetUVs(0, points.ConvertAll(_ => Vector2.zero));
        mesh.SetTriangles(faces, 0);
        view = gameObject.AddComponent<CanvasRenderer>();
        view.materialCount = 1;
        view.SetMaterial(Canvas.GetDefaultCanvasMaterial(), 0);
        view.SetTexture(Texture2D.whiteTexture);
        Paint();
    }

    private void LateUpdate()
    {
        if (moves && shown != Phase) Paint();
    }

    private void Paint()
    {
        shown = moves ? Phase : 0f;
        colors.Clear();
        for (int i = 0; i < points.Count; i++)
        {
            float at = 0.25f + 0.375f * points[i].y / height - 0.125f * points[i].x / width + shown;
            Color color = i < face ? side : Color.Lerp(to, from, 0.5f - 0.5f * Mathf.Cos(at * 2f * Mathf.PI));
            color.a = solid[i];
            colors.Add(color);
        }

        mesh.SetColors(colors);
        view.SetMesh(mesh);
    }

    private void OnDestroy() => Destroy(mesh);
}
