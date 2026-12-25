using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class ZipperGate
{
    public readonly Zipper Front, Back;
    public readonly float Turn;
    public Bounds Span;
    public int Axis;
    public float Side;
    public bool Led;

    private readonly Vector3 at;
    private readonly Quaternion turn;
    private GameObject shell;
    private GameObject plug;
    private Mesh skin, cork;

    public bool Mapped => shell != null;

    public ZipperGate(Zipper front, Vector3 at, float turn)
    {
        Front = front;
        Turn = turn;
        this.at = at;
        this.turn = Quaternion.AngleAxis(turn, Vector3.up);
        Back = new Zipper(front, at, this.turn);
    }

    public Vector3 In(Vector3 world) => at + turn * (world - Front.Middle);

    public Vector3 Out(Vector3 room) => Front.Middle + Quaternion.Inverse(turn) * (room - at);

    public Quaternion Spin(bool into) => into ? turn : Quaternion.Inverse(turn);

    public void Map(Transform walls, Vector3 home, float size)
    {
        const int rings = 40, around = 80;
        Vector3 middle = Front.Middle, ahead = Front.Out, from = middle + ahead * (0.9f * size);
        if (Physics.Raycast(middle + ahead * 0.05f, ahead, out RaycastHit wall, size, ZipperPath.Solid, QueryTriggerInteraction.Ignore)) from = middle + ahead * (wall.distance * 0.6f);

        var points = new List<Vector3>();
        bool[] solid = new bool[(rings + 1) * around], open = new bool[solid.Length];
        for (int i = 0; i < solid.Length; i++)
        {
            Vector3 way = Quaternion.Euler(i / around * 180f / rings - 90f, i % around * 360f / around, 0f) * Vector3.forward;
            bool hit = Physics.Raycast(from, way, out wall, 4f * size, ZipperPath.Solid, QueryTriggerInteraction.Ignore);
            solid[i] = hit && Vector3.Dot(wall.point - middle, ahead) > -0.35f * size;
            open[i] = solid[i] && Front.Beside(wall.point, out float away, true) < 0.02f * size && Mathf.Abs(away) < 0.15f * size;
            points.Add(hit ? In(wall.point) - home : Vector3.zero);
        }

        List<int> faces = new(), inner = new();
        for (int i = 0; i < rings * around; i++)
        {
            int next = i / around * around + (i + 1) % around, below = i + around, beyond = next + around;
            if (solid[i] && solid[next] && solid[below]) (open[i] || open[next] || open[below] ? inner : faces).AddRange(new[] { i, next, below, i, below, next });
            if (solid[next] && solid[below] && solid[beyond]) (open[next] || open[below] || open[beyond] ? inner : faces).AddRange(new[] { next, beyond, below, next, below, beyond });
        }

        shell = Shell(walls, points, faces, out skin);
        plug = Shell(walls, points, inner, out cork);
        plug.SetActive(false);
    }

    private static GameObject Shell(Transform walls, List<Vector3> points, List<int> faces, out Mesh mesh)
    {
        mesh = new Mesh();
        mesh.SetVertices(points);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
        return ZipperRoom.Solid("Chud zipper shell", walls, mesh);
    }

    public void Plug()
    {
        if (plug != null && plug.activeSelf == Front.Passable) plug.SetActive(!Front.Passable);
    }

    public void Forget()
    {
        Object.Destroy(shell);
        Object.Destroy(plug);
        Object.Destroy(skin);
        Object.Destroy(cork);
        shell = plug = null;
    }

    public void Remove()
    {
        Forget();
        Back.Remove();
    }
}

internal sealed class ZipperRoom
{
    public const float Tile = 1.8f;

    private const float Wide = 4f, Long = 7f, High = 700f, Sees = 25f;

    private static readonly Rgb[] Colors = { 0x1E1410, 0x3A2A1E, 0x5D4A36, 0x857457, 0xA97C2F, 0xD9B65C, 0xF1DFA0, 0xFFF6CF };
    private static Material streaks;

    private readonly GameObject root;
    private readonly Transform walls;
    private readonly Vector3 home;
    private readonly float size, tall;
    private readonly Mesh look = new(), hard = new();

    public readonly List<ZipperGate> Gates = new();

    public ZipperRoom(List<Zipper> zippers, float size)
    {
        this.size = size;
        Vector3 over = zippers[0].Middle;
        home = new Vector3(Mathf.Clamp(over.x, -900f, 900f), High, Mathf.Clamp(over.z, -900f, 900f));
        tall = zippers.Exists(z => z.Out.y > 0.6f) ? 1.8f : 3f;
        root = new GameObject("Chud zipper room");
        root.transform.position = home;
        foreach (Zipper zipper in zippers) Gates.Add(Hang(zipper, Gates.Count == 0 ? -1f : 1f));

        Build(look, false);
        Build(hard, true);
        Zipper.Part("Chud zipper room walls", root.transform, look, streaks != null ? streaks : streaks = Paint());
        walls = new GameObject("Chud zipper walls").transform;
        walls.position = home;
        Solid("Chud zipper wall", walls, hard);
    }

    public static GameObject Solid(string name, Transform on, Mesh mesh)
    {
        var solid = new GameObject(name) { layer = Walls.Layer };
        solid.transform.SetParent(on, false);
        solid.AddComponent<MeshCollider>().sharedMesh = mesh;
        solid.AddComponent<GorillaSurfaceOverride>().overrideIndex = 0;
        return solid;
    }

    private ZipperGate Hang(Zipper zipper, float end)
    {
        Vector3 ahead = zipper.Out, way = Vector3.ProjectOnPlane(Mathf.Abs(ahead.y) < 0.6f ? -ahead : zipper.Way, Vector3.up);
        float turn = Vector3.SignedAngle(way, Vector3.forward * -end, Vector3.up);
        Bounds span = zipper.Span(Quaternion.AngleAxis(turn, Vector3.up));
        Vector3 at = new(0f, 0.12f * size - span.min.y, end * (Long / 2f - 1.3f) * size);
        if (ahead.y > 0.6f) at.y = (tall - 0.02f) * size - span.max.y;
        else if (ahead.y < -0.6f) at.y = 0.02f * size - span.min.y;
        else at.z = end * (Long / 2f - 0.05f) * size - (end > 0f ? span.max.z : span.min.z);
        return new ZipperGate(zipper, home + at, turn)
        {
            Span = new Bounds(at + span.center, span.size),
            Axis = Mathf.Abs(ahead.y) > 0.6f ? 1 : 2,
            Side = Mathf.Abs(ahead.y) > 0.6f ? Mathf.Sign(ahead.y) : end,
        };
    }

    private void Build(Mesh mesh, bool cut)
    {
        var corners = new List<Vector3>();
        var spots = new List<Vector2>();
        var faces = new List<int>();
        Vector3 middle = new Vector3(0f, tall / 2f, 0f) * size, full = new Vector3(Wide, tall, Long) * size;
        for (int axis = 0; axis < 3; axis++)
        {
            foreach (float sign in new[] { -1f, 1f })
            {
                int flow = axis == 2 ? 0 : 2, rise = 3 - axis - flow;
                float wall = middle[axis] + sign * full[axis] / 2f;
                var plain = new Rect(middle[flow] - full[flow] / 2f, middle[rise] - full[rise] / 2f, full[flow], full[rise]);
                foreach (Rect part in cut ? Around(plain, axis, sign, flow, rise) : new List<Rect> { plain })
                {
                    int start = corners.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 corner = Vector3.zero;
                        corner[axis] = wall;
                        corner[flow] = i % 2 == 0 ? part.xMin : part.xMax;
                        corner[rise] = i / 2 == 0 ? part.yMin : part.yMax;
                        corners.Add(corner);
                        spots.Add(new Vector2(corner[flow] / (Tile * 2f * size), corner[rise] / (Tile * size) + axis * 0.31f + sign * 0.12f));
                    }
                    Vector3 facing = Vector3.Cross(corners[start + 2] - corners[start], corners[start + 1] - corners[start]);
                    faces.AddRange(facing[axis] * sign < 0f
                        ? new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 }
                        : new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
                }
            }
        }

        mesh.SetVertices(corners);
        mesh.SetUVs(0, spots);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
    }

    private List<Rect> Around(Rect plain, int axis, float sign, int flow, int rise)
    {
        foreach (ZipperGate gate in Gates)
        {
            Vector3 low = gate.Span.min, high = gate.Span.max;
            if (gate.Axis != axis || gate.Side != sign) continue;
            return new List<Rect>
            {
                Rect.MinMaxRect(plain.xMin, plain.yMin, low[flow], plain.yMax),
                Rect.MinMaxRect(high[flow], plain.yMin, plain.xMax, plain.yMax),
                Rect.MinMaxRect(low[flow], plain.yMin, high[flow], low[rise]),
                Rect.MinMaxRect(low[flow], high[rise], high[flow], plain.yMax),
            };
        }
        return new List<Rect> { plain };
    }

    public void Place(ZipperGate at)
    {
        foreach (ZipperGate gate in Gates)
            if (!gate.Mapped) gate.Map(walls, home, size);
        walls.SetPositionAndRotation(at == null ? home : at.Out(home), at == null ? Quaternion.identity : at.Spin(false));
        Physics.SyncTransforms();
    }

    public bool Holds(Vector3 point) => Vector3.Distance(point, home + Vector3.up * (tall / 2f * size)) < Long * size;

    public void Show(Camera by, bool inside)
    {
        streaks.mainTextureOffset = new Vector2(Time.time * 0.07f % 1f, 0f);
        ZipperSight.Look(by);
        bool vr = by.stereoEnabled;
        float up = Mathf.Tan(by.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
        Vector2 view = vr ? new Vector2(1.9f, 1.9f) : new Vector2(up * by.aspect, up);
        Vector3 head = by.transform.position;
        foreach (ZipperGate gate in Gates)
        {
            Zipper face = inside ? gate.Back : gate.Front, behind = inside ? gate.Front : gate.Back;
            behind.View.See(true);
            face.View.Watch(ZipperSight.Eyes);
            Vector3 to = face.Middle - head;
            if (!face.View.Shown || to.magnitude > Sees * size || to.magnitude > 1.5f * size && Vector3.Angle(by.transform.forward, to) > 80f) continue;

            ZipperGate far = inside ? null : Gates.Find(g => g != gate);
            if (far != null && far.Back.View.Shown && face.View.Faces(head) && to.magnitude < 9f * size)
            {
                Vector3 deep = gate.In(head);
                far.Front.See(false);
                far.Back.View.Shoot(0, by, deep, far.Out(deep), far.Spin(false), by.farClipPlane, Vector2.one * 50f);
                far.Front.See(true);
            }

            behind.See(false);
            for (int i = 0; i < ZipperSight.Eyes.Count; i++)
            {
                Vector3 eye = ZipperSight.Eyes[i];
                face.View.Shoot(i, by, eye, inside ? gate.Out(eye) : gate.In(eye), gate.Spin(!inside), inside ? by.farClipPlane : 60f * size, view);
            }
            behind.See(true);
            face.View.Watch(ZipperSight.Eyes);
        }
    }

    public void Remove()
    {
        foreach (ZipperGate gate in Gates) gate.Remove();
        Object.Destroy(root);
        Object.Destroy(walls.gameObject);
        Object.Destroy(look);
        Object.Destroy(hard);
    }

    private static Material Paint()
    {
        const int width = 128, height = 256;
        var random = new System.Random(11);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        int row = 0, last = 0;
        while (row < height)
        {
            int thick = Mathf.Min(height - row, random.Next(4) == 0 ? random.Next(12, 26) : random.Next(2, 9)), color = random.Next(random.Next(3) == 0 ? Colors.Length : 6);
            if (color == last) color = (color + 3) % Colors.Length;
            last = color;
            Color main = Colors[color].ToColor(), edge = Colors[Mathf.Max(0, color - 1)].ToColor();
            float shift = (float)random.NextDouble() * 6.28f, swing = 0.25f + 0.35f * (float)random.NextDouble();
            for (int y = 0; y < thick; y++)
            {
                float side = Mathf.Abs((y + 0.5f) / thick - 0.5f) * 2f;
                for (int x = 0; x < width; x++)
                {
                    float glow = 0.5f + 0.5f * Mathf.Sin(x * 2f * Mathf.PI / width + shift);
                    texture.SetPixel(x, row + y, Color.Lerp(main, edge, Mathf.Clamp01(side * side * 0.8f + glow * swing)));
                }
            }
            row += thick;
        }
        texture.Apply();
        return Draw.Textured(texture, Colors[4]);
    }
}
