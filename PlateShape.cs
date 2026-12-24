using System.Collections.Generic;
using UnityEngine;

namespace Chud.UI;

internal static class PlateShape
{
    public const float Feather = 0.7f;
    private const int Corner = 8, Middle = 8;

    public static void Add(List<Vector3> points, List<float> solid, List<int> faces, float width, float height, float radius, float drop)
    {
        float w = width / 2f, h = height / 2f;
        radius = Mathf.Min(radius, Mathf.Min(w, h));
        int first = points.Count, last = 2 * Corner + Middle;
        for (int i = 0; i <= last; i++)
        {
            float angle = Mathf.PI / 2f * (i <= Corner ? 1f - (float)i / Corner : i < Corner + Middle ? 0f : -(float)(i - Corner - Middle) / Corner);
            float side = w - radius, up = i <= Corner ? h - radius : i < Corner + Middle ? (h - radius) * (1f - 2f * (i - Corner) / Middle) : radius - h;
            float outX = Mathf.Cos(angle), outY = Mathf.Sin(angle);
            Vector3 edge = new(side + outX * radius, up + outY * radius - drop, 0f), soft = new(edge.x + outX * Feather, edge.y + outY * Feather, 0f);
            points.Add(new Vector3(-soft.x, soft.y, 0f));
            points.Add(new Vector3(-edge.x, edge.y, 0f));
            points.Add(edge);
            points.Add(soft);
            solid.AddRange(new[] { 0f, 1f, 1f, 0f });
            if (i == 0) continue;
            int now = first + i * 4;
            for (int k = 0; k < 3; k++) Quad(faces, now - 4 + k, now - 3 + k, now + 1 + k, now + k);
        }

        Quad(faces, first, first + 3, first + 2, first + 1);
        int end = first + last * 4;
        Quad(faces, end + 1, end + 2, end + 3, end);
    }

    private static void Quad(List<int> faces, int a, int b, int c, int d) => faces.AddRange(new[] { a, b, c, a, c, d });
}
