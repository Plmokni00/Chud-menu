using System.Collections.Generic;
using UnityEngine;

namespace Chud.UI;

internal enum Paint { White, Skin, Blue, Navy, Gold, Pale, Brown, Black }

internal sealed class Sculpt
{
    private const int Around = 18, Shades = 64;

    private static readonly Rgb[] Colors = { 0xF1F3F7, 0xDDE1EA, 0x2F6FD0, 0x1B2F7A, 0xE8AE3A, 0xF3DF9C, 0x7A4A1C, 0x0A0A10 };
    private static readonly Rgb[] Shadows = { 0x9BA3B8, 0x9198B0, 0x173C8C, 0x0D173F, 0xA66A18, 0xB99A52, 0x472808, 0x0A0A10 };
    private static readonly Rgb[] Shines = { 0xFFFFFF, 0xF4F6FA, 0x86BCF7, 0x4766BE, 0xFFE9A0, 0xFFF9DC, 0x9B6530, 0x0A0A10 };
    private static readonly Vector3 Light = new Vector3(-0.35f, 0.75f, 0.55f).normalized;

    private static Material paint;

    private readonly List<Vector3> points = new(), normals = new();
    private readonly List<Vector2> spots = new();
    private readonly List<int> faces = new(), lines = new();

    public static Material[] Materials => new[] { paint != null ? paint : paint = Mix(), Draw.Material(Colors[(int)Paint.Black]) };

    private static Material Mix()
    {
        var texture = new Texture2D(Shades, Colors.Length, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int row = 0; row < Colors.Length; row++)
        {
            for (int x = 0; x < Shades; x++)
            {
                float light = x / (Shades - 1f);
                texture.SetPixel(x, row, (light < 0.42f ? Shadows[row] : light < 0.93f ? Colors[row] : Shines[row]).ToColor());
            }
        }
        texture.Apply();
        return Draw.Textured(texture, Colors[(int)Paint.Blue]);
    }

    public void Clear()
    {
        points.Clear();
        normals.Clear();
        spots.Clear();
        faces.Clear();
        lines.Clear();
    }

    public void Fill(Mesh mesh, float outline)
    {
        int solid = points.Count;
        if (outline > 0f)
        {
            for (int i = 0; i < solid; i++)
            {
                points.Add(points[i] + normals[i] * outline);
                normals.Add(-normals[i]);
                spots.Add(spots[i]);
            }
        }

        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, spots);
        mesh.subMeshCount = outline > 0f ? 2 : 1;
        mesh.SetTriangles(faces, 0);
        if (outline > 0f) mesh.SetTriangles(lines.ConvertAll(i => i + solid), 1);
        mesh.RecalculateBounds();
    }

    public void Tube(Paint color, Vector3 side, Vector3 front, (Vector3 At, float Wide, float Deep)[] rings, float from = 0f, float to = 360f)
    {
        int start = points.Count, first = faces.Count, count = rings.Length;
        bool whole = to - from >= 360f;
        int across = whole ? Around : Around + 1;
        foreach ((Vector3 at, float wide, float deep) in rings)
        {
            for (int i = 0; i < across; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)Around) * Mathf.Deg2Rad;
                points.Add(at + side * (Mathf.Sin(angle) * wide) + front * (Mathf.Cos(angle) * deep));
            }
        }

        bool flip = Vector3.Dot(Vector3.Cross(front, side), rings[count - 1].At - rings[0].At) < 0f;
        for (int ring = 0; ring < count - 1; ring++)
        {
            for (int i = 0; i < Around; i++)
            {
                int a = start + ring * across + i, b = start + ring * across + (i + 1) % across;
                Quad(a, b, b + across, a + across, flip);
            }
        }

        if (whole)
        {
            foreach (int ring in new[] { 0, count - 1 })
            {
                points.Add(rings[ring].At);
                for (int i = 0; i < Around; i++)
                {
                    int a = start + ring * across + i, b = start + ring * across + (i + 1) % across;
                    Triangle(points.Count - 1, a, b, flip ^ ring == 0);
                }
            }
        }

        for (int i = first; i < faces.Count; i += 3) lines.AddRange(new[] { faces[i + 1], faces[i], faces[i + 2] });
        Finish(color, start, first);
    }

    public void Box(Paint color, Vector3 middle, Vector3 side, Vector3 up, Vector3 front)
    {
        Face(color, middle + front, side, up);
        Face(color, middle + side, -front, up);
        Face(color, middle - side, front, up);
        Face(color, middle + up, side, -front);
        Face(color, middle - up, side, front);
        Face(color, middle - front, -side, up);
    }

    public void Face(Paint color, Vector3 middle, Vector3 side, Vector3 up)
    {
        int start = points.Count, first = faces.Count;
        points.Add(middle - side - up);
        points.Add(middle + side - up);
        points.Add(middle + side + up);
        points.Add(middle - side + up);
        Quad(start, start + 1, start + 2, start + 3, false);
        Finish(color, start, first);
    }

    public void Strip(Paint color, IReadOnlyList<Vector3> left, IReadOnlyList<Vector3> right)
    {
        int start = points.Count, first = faces.Count;
        for (int i = 0; i < left.Count; i++)
        {
            points.Add(left[i]);
            points.Add(right[i]);
        }
        for (int i = 0; i < left.Count - 1; i++) Quad(start + i * 2, start + i * 2 + 1, start + i * 2 + 3, start + i * 2 + 2, false);
        Finish(color, start, first);
    }

    public void Pull(Vector3 top, Vector3 down, Vector3 front, float length)
    {
        const int steps = 28;
        Vector3 side = Vector3.Cross(front, down).normalized;
        float round = length * 0.2f, slim = length * 0.085f, thick = length * 0.035f, reach = length - round - slim;
        Vector3 middle = top + down * (length - round);
        var outer = new Vector3[steps + 1];
        var inner = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float angle = i * 2f * Mathf.PI / steps, x = Mathf.Sin(angle), y = Mathf.Cos(angle), far = length;
            while (far > round && !Within(x * far, y * far, reach, round, slim)) far -= length * 0.004f;
            outer[i] = middle + side * (x * far) - down * (y * far);
            inner[i] = middle + (side * x - down * y) * (round * 0.52f);
        }

        Vector3 lift = front * thick;
        Strip(Paint.Gold, System.Array.ConvertAll(outer, p => p + lift), System.Array.ConvertAll(inner, p => p + lift));
        Strip(Paint.Gold, System.Array.ConvertAll(inner, p => p - lift), System.Array.ConvertAll(outer, p => p - lift));
        Strip(Paint.Gold, System.Array.ConvertAll(outer, p => p - lift), System.Array.ConvertAll(outer, p => p + lift));
        Strip(Paint.Brown, System.Array.ConvertAll(inner, p => p + lift), System.Array.ConvertAll(inner, p => p - lift));
        foreach (float face in new[] { 1f, -1f })
            Face(Paint.Brown, top + down * (length * 0.36f) + front * (thick * 1.1f * face), side * (slim * 0.42f * face), -down * (length * 0.17f));
    }

    private static bool Within(float x, float y, float reach, float round, float slim)
    {
        for (float along = 0f; along <= 1f; along += 0.05f)
        {
            float size = Mathf.Lerp(round, slim, along), up = y - reach * along;
            if (x * x + up * up <= size * size) return true;
        }
        return false;
    }

    private void Quad(int a, int b, int c, int d, bool flip)
    {
        Triangle(a, b, c, flip);
        Triangle(a, c, d, flip);
    }

    private void Triangle(int a, int b, int c, bool flip)
    {
        faces.Add(a);
        faces.Add(flip ? c : b);
        faces.Add(flip ? b : c);
    }

    private void Finish(Paint color, int start, int first)
    {
        for (int i = start; i < points.Count; i++) normals.Add(Vector3.zero);
        for (int i = first; i < faces.Count; i += 3)
        {
            Vector3 a = points[faces[i]], away = Vector3.Cross(points[faces[i + 1]] - a, points[faces[i + 2]] - a);
            for (int k = 0; k < 3; k++) normals[faces[i + k]] += away;
        }

        for (int i = start; i < points.Count; i++)
        {
            normals[i] = normals[i].normalized;
            spots.Add(new Vector2(0.5f + 0.5f * Vector3.Dot(normals[i], Light), ((int)color + 0.5f) / Colors.Length));
        }
    }
}
