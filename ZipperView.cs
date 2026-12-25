using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class ZipperView
{
    private const int Wide = 1024, High = 1280;
    private const float Most = 40f;

    private readonly Transform root;
    private readonly bool back;
    private readonly GameObject[] panes;
    private readonly Mesh[] shapes;
    private readonly RenderTexture[] pictures;
    private readonly Material[] paints;
    private readonly List<Vector3> corners;
    private Vector2[] spots = new Vector2[0];
    private Vector2[] flat = new Vector2[0];
    private float edge;

    public bool Shown { get; private set; }

    public ZipperView(Transform root, bool back, List<Vector3> corners)
    {
        this.root = root;
        this.back = back;
        this.corners = corners;
        int count = ZipperSight.HasGlass ? 2 : 1;
        panes = new GameObject[count];
        shapes = new Mesh[count];
        pictures = new RenderTexture[count];
        paints = new Material[count];
        for (int i = 0; i < count; i++)
        {
            pictures[i] = new RenderTexture(Wide, High, 24, RenderTextureFormat.RGB111110Float) { antiAliasing = 2 };
            paints[i] = ZipperSight.HasGlass ? ZipperSight.Pane(pictures[i], i == 1) : Draw.Textured(pictures[i], new Rgb(0x1E1410));
            shapes[i] = new Mesh();
            panes[i] = Zipper.Part("Chud zipper hole", root, shapes[i], paints[i]);
        }
    }

    public void Shape(List<int> faces, bool shown)
    {
        Shown = shown;
        foreach (GameObject pane in panes) pane.SetActive(shown);
        if (!shown) return;

        edge = float.MinValue;
        foreach (Vector3 corner in corners) edge = Mathf.Max(edge, corner.z);
        if (back) edge += 0.03f * Game.Scale;
        if (spots.Length != corners.Count)
        {
            spots = new Vector2[corners.Count];
            flat = new Vector2[corners.Count];
        }
        foreach (Mesh shape in shapes)
        {
            shape.Clear();
            shape.SetVertices(corners);
            shape.SetUVs(0, spots);
            shape.SetTriangles(faces, 0);
            shape.RecalculateBounds();
        }
    }

    public void See(bool seen)
    {
        foreach (GameObject pane in panes) pane.SetActive(seen && Shown);
    }

    public void Watch(List<Vector3> eyes)
    {
        for (int i = 0; i < panes.Length; i++) panes[i].SetActive(Shown && i < eyes.Count && Faces(eyes[i]));
    }

    public bool Faces(Vector3 eye) => Ahead(root.InverseTransformPoint(eye)) > 0.002f;

    private float Ahead(Vector3 eye) => back ? edge - eye.z : eye.z - edge;

    public void Shoot(int which, Camera by, Vector3 from, Vector3 to, Quaternion turn, float sees, Vector2 view)
    {
        Vector3 eye = root.InverseTransformPoint(from);
        float ahead = Ahead(eye), side = back ? 1f : -1f;
        if (ahead <= 0.002f || which >= panes.Length) return;

        Vector2 low = Vector2.one * float.MaxValue, high = Vector2.one * float.MinValue;
        for (int i = 0; i < flat.Length; i++)
        {
            Vector3 way = corners[i] - eye;
            float grow = ahead / Mathf.Max(way.z * side, 0.01f);
            flat[i] = new Vector2(Mathf.Clamp(way.x * side * grow, -Most, Most), Mathf.Clamp(way.y * grow, -Most, Most));
            low = Vector2.Min(low, flat[i]);
            high = Vector2.Max(high, flat[i]);
        }

        Vector2 least = Vector2.one * float.MaxValue, most = Vector2.one * float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 way = root.InverseTransformDirection(by.transform.rotation * new Vector3((i % 2 * 2 - 1) * view.x, (i / 2 * 2 - 1) * view.y, 1f));
            float into = way.z * side;
            Vector2 meets = into > 0.05f ? new Vector2(way.x * side, way.y) * (ahead / into) : new Vector2(Mathf.Sign(way.x * side), Mathf.Sign(way.y)) * Most;
            least = Vector2.Min(least, meets);
            most = Vector2.Max(most, meets);
        }
        low = Vector2.Max(low, least);
        high = Vector2.Min(high, most);
        if (high.x <= low.x || high.y <= low.y) return;

        var window = new Rect(low.x, low.y, Mathf.Max(0.01f, high.x - low.x), Mathf.Max(0.01f, high.y - low.y));
        for (int i = 0; i < flat.Length; i++) spots[i] = new Vector2((flat[i].x - window.x) / window.width, (flat[i].y - window.y) / window.height);
        shapes[which].SetUVs(0, spots);
        ZipperSight.Shoot(by, pictures[which], to, turn * root.rotation * Quaternion.LookRotation(back ? Vector3.forward : Vector3.back, Vector3.up), window, ahead, sees);
    }

    public void Remove()
    {
        for (int i = 0; i < panes.Length; i++)
        {
            Object.Destroy(shapes[i]);
            pictures[i].Release();
            Object.Destroy(pictures[i]);
            if (paints[i].mainTexture == pictures[i]) Object.Destroy(paints[i]);
        }
    }
}
