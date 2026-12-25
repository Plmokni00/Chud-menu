using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class ZipperRoom
{
    public const float Tile = 1.8f;

    private const float Wide = 4f, Tall = 3f, Long = 7f, Wall = 0.5f, High = 700f;

    private static readonly Rgb[] Colors = { 0x1E1410, 0x3A2A1E, 0x5D4A36, 0x857457, 0xA97C2F, 0xD9B65C, 0xF1DFA0, 0xFFF6CF };
    private static Material streaks;

    private readonly GameObject root;
    private readonly float size;
    private readonly Mesh mesh;

    public readonly Zipper Entrance, Exit;

    public Vector3 Start => At(0f, 0.7f, -Long / 2f + 1f);

    public Vector3 Forward => Vector3.forward;

    public static Material Streaks => streaks != null ? streaks : streaks = Paint();

    public ZipperRoom(Vector3 over, float size)
    {
        this.size = size;
        root = new GameObject("Chud zipper room");
        root.transform.position = new Vector3(Mathf.Clamp(over.x, -900f, 900f), High, Mathf.Clamp(over.z, -900f, 900f));

        var corners = new List<Vector3>();
        var spots = new List<Vector2>();
        var faces = new List<int>();
        for (int axis = 0; axis < 3; axis++)
        {
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 middle = new(0f, Tall / 2f, 0f), full = new(Wide, Tall, Long), at = middle, thick = full + Vector3.one * (Wall * 2f);
                at[axis] += sign * (full[axis] + Wall) / 2f;
                thick[axis] = Wall;
                Slab(at * size, thick * size);

                int flow = axis == 2 ? 0 : 2, rise = 3 - axis - flow, start = corners.Count;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 corner = middle;
                    corner[axis] += sign * full[axis] / 2f;
                    corner[flow] += (i % 2 - 0.5f) * full[flow];
                    corner[rise] += (i / 2 - 0.5f) * full[rise];
                    corners.Add(corner * size);
                    spots.Add(new Vector2(corner[flow] / (Tile * 2f), corner[rise] / Tile + axis * 0.31f + sign * 0.12f));
                }
                Vector3 look = Vector3.Cross(corners[start + 2] - corners[start], corners[start + 1] - corners[start]);
                faces.AddRange(look[axis] * sign < 0f
                    ? new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 }
                    : new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
            }
        }

        mesh = new Mesh();
        mesh.SetVertices(corners);
        mesh.SetUVs(0, spots);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
        Zipper.Part("Chud zipper room walls", root.transform, mesh, Streaks);

        Physics.SyncTransforms();
        Entrance = Door(-1f);
        Exit = Door(1f);
        Entrance.Open();
        Exit.Open();
    }

    private Vector3 At(float x, float y, float z) => root.transform.position + new Vector3(x, y, z) * size;

    private Zipper Door(float end)
    {
        Physics.Raycast(At(0f, 1.05f, 0f), Vector3.forward * end, out RaycastHit hit, Long * size, ZipperPath.Solid, QueryTriggerInteraction.Ignore);
        return Zipper.Cut(hit, Vector3.forward * end, size, Draw.Material(new Rgb(0xBFE3FF)));
    }

    private void Slab(Vector3 at, Vector3 thick)
    {
        var slab = new GameObject("Chud zipper wall");
        slab.transform.SetParent(root.transform, false);
        slab.transform.localPosition = at;
        slab.AddComponent<BoxCollider>().size = thick;
        slab.AddComponent<GorillaSurfaceOverride>().overrideIndex = 0;
    }

    public bool Holds(Vector3 point) => Vector3.Distance(point, At(0f, Tall / 2f, 0f)) < Long * size;

    public void Remove()
    {
        Entrance.Remove();
        Exit.Remove();
        Object.Destroy(root);
        Object.Destroy(mesh);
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
