using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class Zipper
{
    private const float Widest = 0.31f, Tooth = 0.03f, Rim = 0.026f, Lift = 0.012f;
    private const float Snap = 0.85f, Glide = 2.4f, Grow = 4f, Near = 0.2f;

    private static readonly List<Vector3> Left = new(), Right = new();
    private static Mesh body, tab;

    private readonly Collider surface;
    private readonly Vector3 place;
    private readonly Quaternion turn;
    private readonly Transform root, slider, pull;
    private readonly Vector3[,] points, ups;
    private readonly float[] widths;
    private readonly int rows;
    private readonly float size, length;
    private readonly Mesh trim = new();
    private readonly ZipperView view;
    private readonly Zipper front;
    private readonly Renderer[] skins;
    private readonly Sculpt sculpt = new();
    private readonly Shade shade = new();
    private readonly List<Vector3> corners = new();
    private readonly List<int> faces = new();
    private readonly AudioSource noise;

    private Hand hand;
    private Vector3 hang, slip;
    private float drawn, open, goal = -1f, closeAt, before, buzzed, loud;
    private bool dirty = true;

    public bool Gone => front != null ? front.Gone : surface == null;

    public bool Loaded => surface != null && surface.enabled && surface.gameObject.activeInHierarchy;

    public bool Held => hand != null;

    public bool Busy => goal >= 0f;

    public bool Wide => open > 0.5f && closeAt == 0f && goal != 0f;

    public bool Passable => open > 0.3f;

    public bool Shut => open < 0.02f && goal <= 0f;

    public ZipperView View => view;

    public Vector3 Way => root.up;

    public Vector3 Middle => World(0.5f, 0f, 0f);

    public Vector3 Out => root.TransformDirection(Up(0.5f, 0f));

    public static Zipper Cut(RaycastHit hit, Vector3 look, float size)
    {
        List<Spot> path = ZipperPath.Trace(hit, look, size);
        return path.Count * ZipperPath.Stride < ZipperPath.Shortest ? null : new Zipper(hit.collider, path, size);
    }

    private Zipper(Collider surface, List<Spot> path, float size)
    {
        this.surface = surface;
        this.size = size;
        rows = path.Count;
        length = (rows - 1) * ZipperPath.Stride * size;

        root = new GameObject("Chud zipper").transform;
        Spot middle = path[rows / 2];
        root.SetPositionAndRotation(middle.At, Quaternion.LookRotation(middle.Up, middle.Way));
        place = surface.transform.InverseTransformPoint(root.position);
        turn = Quaternion.Inverse(surface.transform.rotation) * root.rotation;

        points = new Vector3[rows, ZipperPath.Lanes * 2 + 1];
        ups = new Vector3[rows, ZipperPath.Lanes * 2 + 1];
        widths = new float[rows];
        for (int row = 0; row < rows; row++) Spread(path[row], row);
        Soften();

        view = new ZipperView(root, false, corners);
        Dress(out slider, out pull, out noise, out skins);
    }

    public Zipper(Zipper front, Vector3 at, Quaternion turn)
    {
        this.front = front;
        size = front.size;
        rows = front.rows;
        length = front.length;
        widths = front.widths;
        root = new GameObject("Chud zipper back").transform;
        root.SetPositionAndRotation(at, turn * front.root.rotation);

        int lanes = ZipperPath.Lanes * 2;
        points = new Vector3[rows, lanes + 1];
        ups = new Vector3[rows, lanes + 1];
        for (int row = 0; row < rows; row++)
        {
            for (int lane = 0; lane <= lanes; lane++)
            {
                points[row, lane] = front.points[row, lanes - lane];
                ups[row, lane] = -front.ups[row, lanes - lane];
            }
        }
        view = new ZipperView(root, true, corners);
        Dress(out slider, out pull, out noise, out skins);
    }

    private void Dress(out Transform slider, out Transform pull, out AudioSource noise, out Renderer[] skins)
    {
        GameObject lips = Part("Chud zipper trim", root, trim, shade.Paint);
        if (body == null || tab == null) Shape();
        slider = Part("Chud zipper slider", root, body, shade.Paint).transform;
        slider.localScale = Vector3.one * size;
        pull = Part("Chud zipper pull", root, tab, shade.Paint).transform;
        pull.localScale = Vector3.one * size;

        skins = new Renderer[] { lips.GetComponent<MeshRenderer>(), slider.GetComponent<MeshRenderer>(), pull.GetComponent<MeshRenderer>() };
        noise = slider.gameObject.AddComponent<AudioSource>();
        noise.clip = ZipperSound.Pull;
        noise.loop = true;
        noise.spatialBlend = 1f;
        hang = Vector3.down;
        Follow();
        Rebuild();
    }

    private void Spread(Spot spot, int row)
    {
        points[row, ZipperPath.Lanes] = root.InverseTransformPoint(spot.At);
        ups[row, ZipperPath.Lanes] = root.InverseTransformDirection(spot.Up);
        var across = new Spot { At = spot.At, Up = spot.Up, Way = spot.Side };
        float room = Widest * size;
        foreach (int sign in new[] { -1, 1 })
        {
            List<Spot> lane = ZipperPath.Walk(across, sign, ZipperPath.Lane * size, ZipperPath.Lanes, surface);
            lane.Insert(0, across);
            int next = 0;
            float passed = 0f;
            for (int i = 1; i <= ZipperPath.Lanes; i++)
            {
                float left = i * ZipperPath.Lane * size - passed;
                while (next < lane.Count - 1 && left > Vector3.Distance(lane[next].At, lane[next + 1].At))
                {
                    float gap = Vector3.Distance(lane[next].At, lane[++next].At);
                    left -= gap;
                    passed += gap;
                }
                Vector3 way = next < lane.Count - 1 ? (lane[next + 1].At - lane[next].At).normalized : lane[next].Way * sign;
                points[row, ZipperPath.Lanes + sign * i] = root.InverseTransformPoint(lane[next].At + way * left);
                ups[row, ZipperPath.Lanes + sign * i] = root.InverseTransformDirection(lane[next].Up);
            }
            room = Mathf.Min(room, Mathf.Max(0.02f, (lane.Count - 1) * ZipperPath.Lane - Tooth - Rim) * size);
        }
        widths[row] = room;
    }

    private void Soften()
    {
        int lanes = ups.GetLength(1);
        var sharp = (Vector3[,])ups.Clone();
        for (int row = 0; row < rows; row++)
        {
            for (int lane = 0; lane < lanes; lane++)
            {
                Vector3 sum = Vector3.zero;
                for (int r = Mathf.Max(0, row - 2); r <= Mathf.Min(rows - 1, row + 2); r++)
                    for (int l = Mathf.Max(0, lane - 1); l <= Mathf.Min(lanes - 1, lane + 1); l++) sum += sharp[r, l];
                ups[row, lane] = sum.normalized;
            }
        }

        for (int pass = 0; pass < 6; pass++)
            for (int row = 1; row < rows - 1; row++) widths[row] = Mathf.Min(widths[row], (widths[row - 1] + widths[row + 1]) / 2f + 0.01f * size);
    }

    private Vector3 Blend(Vector3[,] grid, float along, float across)
    {
        float row = Mathf.Clamp01(along) * (rows - 1), lane = Mathf.Clamp(across / (ZipperPath.Lane * size) + ZipperPath.Lanes, 0f, ZipperPath.Lanes * 2f);
        int r = Mathf.Min((int)row, rows - 2), l = Mathf.Min((int)lane, ZipperPath.Lanes * 2 - 1);
        return Vector3.LerpUnclamped(Vector3.LerpUnclamped(grid[r, l], grid[r, l + 1], lane - l), Vector3.LerpUnclamped(grid[r + 1, l], grid[r + 1, l + 1], lane - l), row - r);
    }

    private Vector3 Up(float along, float across) => Blend(ups, along, across).normalized;

    private Vector3 At(float along, float across, float lift) => Blend(points, along, across) + Up(along, across) * (lift * size);

    private Vector3 World(float along, float across, float lift) => root.TransformPoint(At(along, across, lift));

    private float Half(float along) => Half(along, open);

    private float Half(float along, float open)
    {
        if (along >= open || open < 0.02f) return 0f;
        float t = along / open, row = along * (rows - 1);
        int r = Mathf.Min((int)row, rows - 2);
        return Mathf.Lerp(widths[r], widths[r + 1], row - r) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.9f)), 0.75f) * Mathf.Min(1f, open * 1.7f);
    }

    public void Slide(float to) => goal = to;

    public void Match(Zipper other)
    {
        drawn = 1f;
        open = other.open;
    }

    public void See(bool seen)
    {
        foreach (Renderer skin in skins) skin.enabled = seen;
        view.See(seen);
    }

    public void Open()
    {
        drawn = open = before = 1f;
        goal = -1f;
        closeAt = 0f;
        dirty = true;
    }

    public void CloseIn(float seconds) => closeAt = Time.time + seconds;

    public float TabDistance(Vector3 point)
    {
        Vector3 from = pull.position, way = pull.rotation * Vector3.down * (0.26f * size);
        return Vector3.Distance(point, from + way * Mathf.Clamp01(Vector3.Dot(point - from, way) / way.sqrMagnitude));
    }

    public float TabDistance(Ray ray)
    {
        Vector3 middle = pull.position + pull.rotation * Vector3.down * (0.15f * size);
        return Vector3.Distance(middle, ray.GetPoint(Mathf.Max(0f, Vector3.Dot(middle - ray.origin, ray.direction))));
    }

    public bool Grab(Hand by)
    {
        if (drawn < 1f || closeAt > 0f || goal >= 0f) return false;
        bool close = Controls.UsesScreen
            ? TabDistance(Controls.Sight) < 0.14f * size && Vector3.Distance(pull.position, Game.Head.position) < 4f * size
            : TabDistance(by.Palm.position) < Near * size;
        if (!close) return false;
        hand = by;
        slip = Controls.UsesScreen ? Vector3.zero : slider.position - by.Palm.position;
        return true;
    }

    public void Tick()
    {
        if (drawn < 1f)
        {
            if (drawn == 0f) noise.PlayOneShot(ZipperSound.Zip);
            drawn = Mathf.MoveTowards(drawn, 1f, Grow * Time.deltaTime);
            dirty = true;
        }

        if (closeAt > 0f && Time.time > closeAt) goal = 0f;
        if (hand != null)
        {
            Drag();
            if (!hand.Grip) Release();
        }
        else if (goal >= 0f)
        {
            open = Mathf.MoveTowards(open, goal, Glide * Time.deltaTime);
            if (open == goal)
            {
                if (goal == 0f) closeAt = 0f;
                goal = -1f;
            }
        }

        float speed = Mathf.Abs(open - before) * length / size / Mathf.Max(Time.deltaTime, 0.001f);
        if (open != before) dirty = true;
        before = open;
        Zip(speed);
    }

    private void Drag()
    {
        float best = float.MaxValue, goalAt = open;
        Ray sight = Controls.UsesScreen ? Controls.Sight : default;
        Vector3 want = hand.Palm.position + slip;
        for (int i = -40; i <= 40; i++)
        {
            float along = open + i * 0.0075f;
            if (along < 0f || along > 1f) continue;
            Vector3 at = World(along, 0f, 0f);
            float far = Controls.UsesScreen ? Vector3.Cross(sight.direction, at - sight.origin).magnitude : Vector3.Distance(at, want);
            if (far >= best) continue;
            best = far;
            goalAt = along;
        }

        open = Mathf.Lerp(open, goalAt, 1f - Mathf.Exp(-25f * Time.deltaTime));
        if (Mathf.Abs(open - buzzed) < 0.03f) return;
        buzzed = open;
        Game.Tagger.StartVibration(hand.IsLeft, 0.35f, 0.02f);
    }

    private void Release()
    {
        hand = null;
        if (open > Snap) goal = 1f;
        else if (open < 0.06f) goal = 0f;
    }

    private void Zip(float speed)
    {
        loud = Mathf.Lerp(loud, Mathf.Clamp01(speed / 1.2f), 1f - Mathf.Exp(-20f * Time.deltaTime));
        if (loud < 0.02f)
        {
            if (noise.isPlaying) noise.Stop();
            return;
        }

        noise.volume = loud * 0.8f;
        noise.pitch = Mathf.Clamp(0.6f + speed * 0.25f, 0.6f, 1.5f);
        if (!noise.isPlaying) noise.Play();
    }

    public void Show()
    {
        Follow();
        if (front == null && !Gone) shade.Follow(Middle + Out * (0.15f * size), -Out, 0.4f * size);
        if (dirty) Rebuild();

        float along = Mathf.Clamp(open, 0.02f, 0.98f);
        Vector3 up = Up(along, 0f), way = (At(along - 0.02f, 0f, 0f) - At(along + 0.02f, 0f, 0f)).normalized;
        slider.localPosition = At(along, 0f, Lift + 0.012f);
        slider.localRotation = Quaternion.LookRotation(up, way);
        pull.position = root.TransformPoint(At(along, 0f, Lift + 0.045f));

        Vector3 to = Rest();
        if (hand != null && !Controls.UsesScreen) to = (hand.Palm.position - pull.position).normalized;
        else if (hand != null) to = (root.TransformDirection(-way) + Out).normalized;
        hang = Vector3.Slerp(hang, to, 1f - Mathf.Exp(-14f * Time.deltaTime));
        Vector3 face = Vector3.ProjectOnPlane(root.TransformDirection(up), hang);
        pull.rotation = Quaternion.LookRotation(face.magnitude > 0.05f ? face : root.TransformDirection(way), -hang);
        slider.gameObject.SetActive(drawn >= 1f);
        pull.gameObject.SetActive(drawn >= 1f);
    }

    private Vector3 Rest()
    {
        float along = Mathf.Clamp(open, 0.02f, 0.98f);
        Vector3 up = root.TransformDirection(Up(along, 0f)), down = Vector3.ProjectOnPlane(Vector3.down, up);
        if (down.magnitude > 0.5f) return (down.normalized + up * 0.12f).normalized;
        if (up.y < 0f) return Vector3.down;
        return ((World(along - 0.02f, 0f, 0f) - World(along + 0.02f, 0f, 0f)).normalized + up * 0.45f).normalized;
    }

    private void Follow()
    {
        if (front != null || Gone) return;
        root.SetPositionAndRotation(surface.transform.TransformPoint(place), surface.transform.rotation * turn);
    }

    public float Beside(Vector3 point, out float away, bool full = false)
    {
        float best = float.MaxValue, along = 0f;
        for (int i = 0; i <= 40; i++)
        {
            float far = Vector3.Distance(World(i / 40f, 0f, 0f), point);
            if (far >= best) continue;
            best = far;
            along = i / 40f;
        }

        Vector3 off = root.InverseTransformPoint(point) - At(along, 0f, 0f), up = Up(along, 0f);
        away = Vector3.Dot(off, up);
        return (off - up * away).magnitude - Half(along, full ? 1f : open);
    }

    public Bounds Span(Quaternion turn)
    {
        var span = new Bounds(Vector3.zero, Vector3.zero);
        for (int i = 0; i <= 40; i++)
            for (int side = -1; side <= 1; side++) span.Encapsulate(turn * (World(i / 40f, side * Half(i / 40f, 1f), 0f) - Middle));
        return span;
    }

    private void Rebuild()
    {
        dirty = false;
        sculpt.Clear();
        int last = Mathf.Max(1, Mathf.RoundToInt((rows - 1) * drawn));
        foreach (int side in new[] { -1, 1 })
        {
            Band(Paint.Brown, side, last, -0.004f, 0.004f, Tooth, 0.004f);
            Band(Paint.White, side, last, Tooth - 0.006f, 0f, Tooth + 0.004f, 0.017f);
            Band(Paint.White, side, last, Tooth + 0.004f, 0.017f, Tooth + Rim * 0.6f, 0.016f);
            Band(Paint.White, side, last, Tooth + Rim * 0.6f, 0.016f, Tooth + Rim, -0.012f);
        }

        int teeth = Mathf.RoundToInt(length * drawn / (0.017f * size));
        for (int i = 1; i < teeth; i++)
        {
            float along = i * 0.017f * size / length;
            int side = i % 2 == 0 ? 1 : -1;
            foreach (int which in Half(along) < 0.004f * size ? new[] { side } : new[] { -1, 1 })
            {
                float across = which * (Half(along) + 0.009f * size);
                Vector3 up = Up(along, across), way = (At(along - 0.01f, across, 0f) - At(along + 0.01f, across, 0f)).normalized, right = Vector3.Cross(way, up).normalized;
                sculpt.Box(Paint.Gold, At(along, across, Lift + 0.007f), right * (0.0135f * size), way * (0.0066f * size), up * (0.007f * size));
            }
        }

        foreach (float along in drawn < 1f ? new[] { 0f } : new[] { 0f, 1f })
        {
            Vector3 way = (At(along - 0.05f, 0f, 0f) - At(along + 0.05f, 0f, 0f)).normalized, up = Up(along, 0f);
            sculpt.Box(Paint.Gold, At(along, 0f, Lift + 0.008f), Vector3.Cross(way, up).normalized * (0.03f * size), way * (0.012f * size), up * (0.012f * size));
        }
        sculpt.Fill(trim, 0f);
        Gap();
    }

    private void Band(Paint color, int side, int last, float inner, float low, float outer, float high)
    {
        Left.Clear();
        Right.Clear();
        for (int row = last; row >= 0; row--)
        {
            float along = row / (rows - 1f), half = Half(along);
            Vector3 near = At(along, side * (half + inner * size), Lift + low), far = At(along, side * (half + outer * size), Lift + high);
            Left.Add(side < 0 ? far : near);
            Right.Add(side < 0 ? near : far);
        }
        sculpt.Strip(color, Left, Right);
    }

    private void Gap()
    {
        const int columns = 18;
        corners.Clear();
        faces.Clear();
        if (open < 0.02f)
        {
            view.Shape(faces, false);
            return;
        }

        int last = Mathf.Min(rows - 1, Mathf.CeilToInt(open * (rows - 1)));
        for (int row = 0; row <= last; row++)
        {
            float along = Mathf.Min(open, row / (rows - 1f)), half = Half(along);
            for (int i = 0; i <= columns; i++) corners.Add(At(along, half * (i * 2f / columns - 1f), Lift));
        }
        for (int row = 0; row < last; row++)
        {
            for (int i = 0; i < columns; i++)
            {
                int a = row * (columns + 1) + i, b = a + columns + 1;
                faces.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }
        view.Shape(faces, true);
    }

    public void Remove()
    {
        Object.Destroy(root.gameObject);
        shade.Remove();
        Object.Destroy(trim);
        view.Remove();
    }

    private static void Shape()
    {
        var sculpt = new Sculpt();
        sculpt.Box(Paint.Gold, Vector3.zero, Vector3.right * 0.034f, Vector3.up * 0.042f, Vector3.forward * 0.013f);
        sculpt.Box(Paint.Brown, Vector3.forward * 0.004f, Vector3.right * 0.012f, Vector3.up * 0.046f, Vector3.forward * 0.011f);
        sculpt.Box(Paint.Gold, Vector3.forward * 0.02f, Vector3.right * 0.01f, Vector3.up * 0.022f, Vector3.forward * 0.012f);
        sculpt.Fill(body = new Mesh(), 0f);
        sculpt.Clear();
        sculpt.Pull(Vector3.zero, Vector3.down, Vector3.forward, 0.26f);
        sculpt.Fill(tab = new Mesh(), 0f);
    }

    public static GameObject Part(string name, Transform parent, Mesh mesh, params Material[] materials)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return part;
    }
}
