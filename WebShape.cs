using System.Collections.Generic;
using UnityEngine;

namespace Chud.UI;

internal static class WebShape
{
    public const int Strands = 3, Points = 96;
    public const float Lift = 0.22f;

    private static readonly float[] Reach = { 1f, 0.82f, 0.95f, 0.76f, 1f, 0.86f, 0.92f, 0.78f, 0.97f };
    private static readonly float[] Turn = { 0f, 0.09f, -0.06f, 0.05f, 0.1f, -0.08f, 0.04f, -0.05f, 0.07f };
    private static readonly float[] Rings = { 0.16f, 0.33f, 0.52f, 0.72f, 0.9f };

    public static void Strand(Vector3[] line, Vector3 from, Vector3 to, int strand, float loose, float time, float scale)
    {
        Vector3 along = to - from;
        float length = along.magnitude;
        Vector3 side = Vector3.Cross(along, Vector3.up);
        if (side.sqrMagnitude < 0.0001f) side = Vector3.right;
        side = side.normalized;
        Vector3 up = Vector3.Cross(side, along).normalized;
        float turns = Mathf.Min(length / (0.22f * scale), Points / 10f);
        float sway = Mathf.Min(0.12f * scale, length * 0.04f) * loose;
        for (int i = 0; i < line.Length; i++)
        {
            float step = i / (line.Length - 1f), at = step * step;
            float angle = (step * turns + (float)strand / Strands) * Mathf.PI * 2f;
            float thick = (0.0055f * scale + length * at * 0.0006f) * Mathf.Min(1f, 12f * step);
            float bend = Mathf.Sin(at * Mathf.PI) * sway;
            line[i] = from + along * at
                      + side * (Mathf.Cos(angle) * thick + Mathf.Sin(at * 14f - time * 30f) * bend)
                      + up * (Mathf.Sin(angle) * thick + Mathf.Cos(at * 11f - time * 26f) * bend);
        }
    }

    public static void Splat(List<Vector3> points, List<int> faces)
    {
        int spokes = Reach.Length;
        for (int i = 0; i < spokes; i++)
        {
            for (int part = 0; part < 6; part++) Thread(points, faces, On(i, part / 6f), On(i, (part + 1) / 6f), 0.016f);
            foreach (float ring in Rings)
            {
                Vector3 last = On(i, ring), end = On(i + 1, ring);
                for (int part = 1; part <= 4; part++)
                {
                    float at = part / 4f;
                    Vector3 next = Vector3.Lerp(On(i, ring), end, at);
                    next *= 1f - 0.14f * Mathf.Sin(at * Mathf.PI);
                    next.z = Height(next);
                    Thread(points, faces, last, next, 0.011f);
                    last = next;
                }
            }
        }
    }

    private static Vector3 On(int spoke, float out01)
    {
        spoke %= Reach.Length;
        float angle = (float)spoke / Reach.Length * Mathf.PI * 2f + Turn[spoke];
        var point = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Reach[spoke] * out01;
        point.z = Height(point);
        return point;
    }

    private static float Height(Vector3 point)
    {
        float left = Mathf.Max(0f, 1f - Mathf.Sqrt(point.x * point.x + point.y * point.y));
        return Lift * left * left * left;
    }

    private static void Thread(List<Vector3> points, List<int> faces, Vector3 from, Vector3 to, float width)
    {
        Vector3 side = Vector3.Cross(to - from, Vector3.forward).normalized * width;
        int first = points.Count;
        points.AddRange(new[] { from - side, from + side, to + side, to - side });
        foreach (int corner in new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 }) faces.Add(first + corner);
    }
}
