using UnityEngine;

namespace Chud.UI;

internal static class ZipperBody
{
    private const float Line = 0.0035f;

    public enum Joint { Hips, Chest, Head, LeftArm, LeftFist, RightArm, RightFist, LeftLeg, LeftFoot, RightLeg, RightFoot }

    public static readonly (Joint On, Vector3 At)[] Bones =
    {
        (Joint.Hips, Vector3.zero),
        (Joint.Hips, new Vector3(0f, 0.03f, 0f)),
        (Joint.Chest, new Vector3(0f, 0.27f, 0.004f)),
        (Joint.Chest, new Vector3(-0.112f, 0.222f, 0f)),
        (Joint.LeftArm, new Vector3(0f, -0.15f, 0f)),
        (Joint.Chest, new Vector3(0.112f, 0.222f, 0f)),
        (Joint.RightArm, new Vector3(0f, -0.15f, 0f)),
        (Joint.Hips, new Vector3(-0.047f, -0.055f, 0f)),
        (Joint.LeftLeg, new Vector3(0f, -0.225f, 0f)),
        (Joint.Hips, new Vector3(0.047f, -0.055f, 0f)),
        (Joint.RightLeg, new Vector3(0f, -0.225f, 0f))
    };

    public static Mesh Make(Joint joint)
    {
        var s = new Sculpt();
        switch (joint)
        {
            case Joint.Hips: Hips(s); break;
            case Joint.Chest: Chest(s); break;
            case Joint.Head: Head(s); break;
            case Joint.LeftArm: Arm(s, -1f); break;
            case Joint.RightArm: Arm(s, 1f); break;
            case Joint.LeftFist: Fist(s, -1f); break;
            case Joint.RightFist: Fist(s, 1f); break;
            case Joint.LeftLeg: case Joint.RightLeg: Leg(s); break;
            case Joint.LeftFoot: Foot(s, -1f); break;
            default: Foot(s, 1f); break;
        }

        var mesh = new Mesh();
        s.Fill(mesh, Line);
        return mesh;
    }

    private static void Up(Sculpt s, Paint color, params (float Y, float Wide, float Deep, float Z)[] rings) =>
        s.Tube(color, Vector3.right, Vector3.forward, System.Array.ConvertAll(rings, r => (new Vector3(0f, r.Y, r.Z), r.Wide, r.Deep)));

    private static void Shell(Sculpt s, Paint color, float from, float to, params (float Y, float Wide, float Deep, float Z)[] rings) =>
        s.Tube(color, Vector3.right, Vector3.forward, System.Array.ConvertAll(rings, r => (new Vector3(0f, r.Y, r.Z), r.Wide, r.Deep)), from, to);

    private static void Ribs(Sculpt s, float top, float bottom, int count, float wide, float deep, float shrink)
    {
        float step = (bottom - top) / count;
        for (int i = 0; i < count; i++)
        {
            float size = Mathf.Lerp(1f, shrink, i / (count - 1f)), y = top + step * i;
            Up(s, Paint.White, (y, wide * size * 0.86f, deep * size * 0.86f, 0f), (y + step * 0.3f, wide * size, deep * size, 0f),
                (y + step * 0.75f, wide * size, deep * size, 0f), (y + step * 1.02f, wide * size * 0.86f, deep * size * 0.86f, 0f));
        }
    }

    private static void Teeth(Sculpt s, Vector3 from, Vector3 to, Vector3 front, float size)
    {
        Vector3 way = (to - from).normalized, side = Vector3.Cross(front, way).normalized;
        int count = Mathf.RoundToInt(Vector3.Distance(from, to) / (size * 1.5f));
        for (int i = 0; i <= count; i++)
            s.Box(Paint.Gold, Vector3.Lerp(from, to, i / (float)count) + front * (size * 0.4f) + side * (i % 2 == 0 ? size * 0.35f : -size * 0.35f), side * size * 0.7f, way * size * 0.5f, front * size * 0.6f);
    }

    private static void Hips(Sculpt s)
    {
        Up(s, Paint.White, (0.012f, 0.062f, 0.046f, 0f), (-0.02f, 0.077f, 0.056f, 0f), (-0.055f, 0.083f, 0.06f, 0f), (-0.082f, 0.064f, 0.052f, 0f), (-0.112f, 0.024f, 0.036f, 0f), (-0.122f, 0.008f, 0.02f, 0f));
        Up(s, Paint.White, (0.034f, 0.06f, 0.044f, 0f), (0.029f, 0.071f, 0.053f, 0f), (0.016f, 0.073f, 0.055f, 0f), (0.011f, 0.064f, 0.048f, 0f));
        Up(s, Paint.White, (0.011f, 0.066f, 0.05f, 0f), (0.006f, 0.077f, 0.058f, 0f), (-0.008f, 0.079f, 0.06f, 0f), (-0.013f, 0.07f, 0.054f, 0f));
        for (int i = -3; i <= 3; i++)
        {
            if (i == 0) continue;
            float angle = i * 24f * Mathf.Deg2Rad;
            var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            foreach (float face in new[] { 1f, -1f })
                s.Box(Paint.Black, new Vector3(way.x * 0.0815f, -0.036f, way.z * 0.0595f * face), new Vector3(0.0012f, 0f, 0f), new Vector3(0f, 0.018f, 0f), new Vector3(0f, 0f, 0.0015f));
        }
        s.Box(Paint.Gold, new Vector3(0f, 0.004f, 0.063f), new Vector3(0.011f, 0f, 0f), new Vector3(0f, 0.014f, 0f), new Vector3(0f, 0f, 0.006f));
        s.Pull(new Vector3(0f, 0.002f, 0.071f), new Vector3(0f, -0.985f, 0.17f), new Vector3(0f, 0.17f, 0.985f), 0.15f);
    }

    private static void Chest(Sculpt s)
    {
        Up(s, Paint.Blue, (-0.01f, 0.058f, 0.042f, 0f), (0.03f, 0.06f, 0.044f, 0f), (0.08f, 0.072f, 0.05f, 0f), (0.14f, 0.09f, 0.06f, 0f), (0.19f, 0.1f, 0.062f, 0f), (0.225f, 0.098f, 0.054f, 0f), (0.25f, 0.066f, 0.042f, 0f), (0.265f, 0.034f, 0.032f, 0f));
        Shell(s, Paint.White, -58f, 58f, (0.035f, 0.045f, 0.047f, 0.003f), (0.085f, 0.06f, 0.055f, 0.003f), (0.112f, 0.068f, 0.058f, 0.003f));
        Shell(s, Paint.White, -66f, 66f, (0.108f, 0.072f, 0.056f, 0.004f), (0.122f, 0.079f, 0.067f, 0.005f), (0.155f, 0.086f, 0.074f, 0.006f), (0.195f, 0.086f, 0.071f, 0.005f), (0.225f, 0.074f, 0.058f, 0.003f), (0.247f, 0.056f, 0.044f, 0.002f));
        foreach (float side in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++)
                s.Box(Paint.Black, new Vector3(side * 0.025f, 0.05f + i * 0.02f, 0.0475f + i * 0.0035f), new Vector3(0.014f, side * 0.002f, 0f), new Vector3(0f, 0.001f, 0f), new Vector3(0f, 0f, 0.002f));
            s.Tube(Paint.Blue, new Vector3(side, 0f, 0f), Vector3.forward, new[]
            {
                (new Vector3(side * 0.07f, 0.243f, 0.005f), 0.012f, 0.04f), (new Vector3(side * 0.086f, 0.2f, 0.01f), 0.011f, 0.052f),
                (new Vector3(side * 0.082f, 0.15f, 0.01f), 0.01f, 0.05f), (new Vector3(side * 0.068f, 0.09f, 0.006f), 0.007f, 0.038f)
            });
        }
        Up(s, Paint.White, (0.243f, 0.05f, 0.04f, 0f), (0.25f, 0.062f, 0.052f, 0.002f), (0.262f, 0.06f, 0.05f, 0.002f), (0.268f, 0.046f, 0.038f, 0f));
        Up(s, Paint.White, (0.264f, 0.042f, 0.036f, 0f), (0.271f, 0.052f, 0.045f, 0.002f), (0.281f, 0.048f, 0.042f, 0.002f), (0.286f, 0.034f, 0.03f, 0f));
        Teeth(s, new Vector3(0f, 0.246f, 0.05f), new Vector3(0f, 0.2f, 0.076f), new Vector3(0f, 0.4f, 0.9f).normalized, 0.0055f);
        Teeth(s, new Vector3(0f, 0.198f, 0.0765f), new Vector3(0f, 0.125f, 0.0735f), Vector3.forward, 0.0055f);
        Teeth(s, new Vector3(0f, 0.107f, 0.0615f), new Vector3(0f, 0.04f, 0.051f), new Vector3(0f, -0.15f, 0.99f), 0.0045f);
        s.Pull(new Vector3(0f, 0.222f, 0.077f), new Vector3(0f, -0.98f, 0.18f), new Vector3(0f, 0.18f, 0.98f), 0.072f);
    }

    private static void Head(Sculpt s)
    {
        Up(s, Paint.Skin, (-0.012f, 0.027f, 0.027f, 0f), (0.012f, 0.026f, 0.027f, 0.002f), (0.026f, 0.029f, 0.034f, 0.008f), (0.036f, 0.036f, 0.042f, 0.01f), (0.06f, 0.043f, 0.05f, 0.006f), (0.09f, 0.044f, 0.05f, 0.002f), (0.1f, 0.03f, 0.03f, 0f));
        s.Tube(Paint.Skin, Vector3.right, Vector3.up, new[] { (new Vector3(0f, 0.064f, 0.045f), 0.0075f, 0.014f), (new Vector3(0f, 0.058f, 0.0575f), 0.0048f, 0.007f), (new Vector3(0f, 0.056f, 0.0605f), 0.002f, 0.002f) });
        s.Box(Paint.Black, new Vector3(0f, 0.0425f, 0.0525f), new Vector3(0.012f, 0f, 0f), new Vector3(0f, 0.0013f, 0f), new Vector3(0f, 0f, 0.0025f));
        foreach (float side in new[] { -1f, 1f })
            Teeth(s, new Vector3(side * 0.017f, 0.0425f, 0.0515f), new Vector3(side * 0.042f, 0.052f, 0.018f), new Vector3(side * 0.62f, -0.1f, 0.78f).normalized, 0.0042f);

        var dome = new (float Y, float Wide, float Deep, float Z)[9];
        for (int i = 0; i < dome.Length; i++)
        {
            float angle = Mathf.Lerp(-34f, 89f, i / 8f) * Mathf.Deg2Rad;
            dome[i] = (0.09f + Mathf.Sin(angle) * 0.058f, Mathf.Cos(angle) * 0.055f, Mathf.Cos(angle) * 0.065f, 0.001f);
        }
        Up(s, Paint.Blue, dome);
        foreach (float side in new[] { -1f, 1f }) Shell(s, Paint.Navy, side * 52f - 9f, side * 52f + 9f, System.Array.ConvertAll(dome, r => (r.Y + 0.001f, r.Wide * 1.03f, r.Deep * 1.03f, r.Z)));
        foreach (float side in new[] { -1f, 1f }) Shell(s, Paint.Navy, side * 128f - 9f, side * 128f + 9f, System.Array.ConvertAll(dome, r => (r.Y + 0.001f, r.Wide * 1.03f, r.Deep * 1.03f, r.Z)));

        var crest = new (Vector3, float, float)[13];
        for (int i = 0; i < crest.Length; i++)
        {
            float angle = Mathf.Lerp(-30f, 205f, i / 12f) * Mathf.Deg2Rad;
            crest[i] = (new Vector3(0f, 0.09f + Mathf.Sin(angle) * 0.0585f, 0.001f + Mathf.Cos(angle) * 0.066f), 0.0125f, 0.004f);
        }
        for (int i = 0; i < crest.Length - 1; i++)
        {
            Vector3 a = crest[i].Item1, b = crest[i + 1].Item1, away = ((a + b) / 2f - new Vector3(0f, 0.09f, 0.001f)).normalized;
            s.Box(Paint.Navy, (a + b) / 2f, Vector3.right * 0.0125f, (b - a) * 0.53f, away * 0.003f);
            s.Tube(Paint.Pale, Vector3.right, (b - a).normalized, new[] { ((a + b) / 2f + away * 0.002f, 0.0058f, 0.0058f), ((a + b) / 2f + away * 0.012f, 0.0032f, 0.0032f), ((a + b) / 2f + away * 0.024f, 0.0004f, 0.0004f) });
        }
    }

    private static void Arm(Sculpt s, float side)
    {
        Up(s, Paint.Blue, (0.02f, 0.02f, 0.02f, 0f), (0f, 0.034f, 0.035f, 0f), (-0.05f, 0.036f, 0.038f, 0.002f), (-0.1f, 0.029f, 0.031f, 0.001f), (-0.15f, 0.025f, 0.026f, 0f));
        for (int i = 0; i < 4; i++)
        {
            float y = 0.034f - i * 0.024f, size = i == 0 ? 0.9f : i == 3 ? 0.93f : 1f;
            Up(s, Paint.White, (y, 0.036f * size, 0.038f * size, 0f), (y - 0.006f, 0.0455f * size, 0.0475f * size, 0f), (y - 0.019f, 0.047f * size, 0.049f * size, 0f), (y - 0.025f, 0.039f * size, 0.041f * size, 0f));
        }
        Up(s, Paint.White, (0.042f, 0.004f, 0.004f, 0f), (0.039f, 0.02f, 0.022f, 0f), (0.03f, 0.034f, 0.036f, 0f), (0.024f, 0.036f, 0.038f, 0f));
        Up(s, Paint.White, (-0.128f, 0.026f, 0.027f, 0f), (-0.132f, 0.031f, 0.032f, 0f), (-0.142f, 0.031f, 0.032f, 0f), (-0.146f, 0.026f, 0.027f, 0f));
    }

    private static void Fist(Sculpt s, float side)
    {
        Up(s, Paint.Blue, (0.012f, 0.02f, 0.02f, 0f), (0f, 0.026f, 0.027f, 0f), (-0.06f, 0.025f, 0.026f, 0f), (-0.135f, 0.017f, 0.018f, 0f), (-0.15f, 0.016f, 0.02f, 0f));
        s.Tube(Paint.White, Vector3.right, Vector3.up, new[] { (new Vector3(0f, 0f, -0.018f), 0.024f, 0.026f), (new Vector3(0f, 0f, -0.03f), 0.021f, 0.022f), (new Vector3(0f, 0f, -0.036f), 0.01f, 0.01f) });
        Ribs(s, -0.018f, -0.128f, 7, 0.034f, 0.036f, 0.72f);
        s.Box(Paint.Gold, new Vector3(side * 0.024f, -0.128f, 0f), new Vector3(0.004f, 0f, 0f), new Vector3(0f, 0.008f, 0f), new Vector3(0f, 0f, 0.008f));
        s.Pull(new Vector3(side * 0.029f, -0.126f, 0f), new Vector3(side * 0.25f, -0.968f, 0f), new Vector3(side * 0.968f, 0.25f, 0f), 0.05f);

        s.Tube(Paint.Blue, Vector3.right, Vector3.forward, new[] { (new Vector3(0f, -0.146f, 0f), 0.013f, 0.018f), (new Vector3(0f, -0.162f, 0f), 0.0165f, 0.027f), (new Vector3(0f, -0.185f, 0.001f), 0.0165f, 0.029f), (new Vector3(0f, -0.194f, 0.001f), 0.012f, 0.024f) });
        for (int i = 0; i < 4; i++)
        {
            float z = 0.0215f - i * 0.0138f, big = i == 3 ? 0.0062f : 0.0071f;
            var knuckle = new Vector3(side * 0.006f, -0.193f, z);
            var bend = new Vector3(-side * 0.017f, -0.2f, z);
            var tip = new Vector3(-side * 0.021f, -0.176f, z);
            Finger(s, knuckle, bend, big);
            Finger(s, bend, tip, big * 0.95f);
        }
        Finger(s, new Vector3(-side * 0.004f, -0.158f, 0.026f), new Vector3(-side * 0.02f, -0.176f, 0.03f), 0.0075f);
        Finger(s, new Vector3(-side * 0.02f, -0.176f, 0.03f), new Vector3(-side * 0.0285f, -0.186f, 0.014f), 0.0068f);
    }

    private static void Finger(Sculpt s, Vector3 from, Vector3 to, float size)
    {
        Vector3 way = (to - from).normalized, side = Vector3.Cross(way, Mathf.Abs(way.z) < 0.9f ? Vector3.forward : Vector3.up).normalized;
        s.Tube(Paint.Blue, side, Vector3.Cross(way, side), new[] { (from - way * size, size * 0.3f, size * 0.3f), (from - way * size * 0.5f, size * 0.87f, size * 0.87f), (from, size, size), (to, size, size), (to + way * size * 0.5f, size * 0.87f, size * 0.87f), (to + way * size, size * 0.3f, size * 0.3f) });
    }

    private static void Leg(Sculpt s) =>
        Up(s, Paint.Blue, (0.035f, 0.02f, 0.03f, 0f), (0.015f, 0.042f, 0.05f, 0f), (-0.03f, 0.05f, 0.056f, 0.001f), (-0.09f, 0.0485f, 0.053f, 0.004f), (-0.16f, 0.039f, 0.042f, 0.003f), (-0.215f, 0.032f, 0.034f, 0f), (-0.235f, 0.028f, 0.03f, 0f));

    private static void Foot(Sculpt s, float side)
    {
        Up(s, Paint.White, (0.01f, 0.026f, 0.028f, 0f), (-0.012f, 0.034f, 0.034f, 0f), (-0.055f, 0.0385f, 0.044f, -0.006f), (-0.1f, 0.034f, 0.038f, -0.005f), (-0.16f, 0.0235f, 0.026f, 0f), (-0.2f, 0.021f, 0.024f, 0f), (-0.215f, 0.02f, 0.023f, 0f));
        s.Tube(Paint.White, Vector3.right, Vector3.up, new[] { (new Vector3(0f, 0f, 0.012f), 0.035f, 0.038f), (new Vector3(0f, 0f, 0.03f), 0.034f, 0.037f), (new Vector3(0f, 0.001f, 0.042f), 0.025f, 0.028f), (new Vector3(0f, 0.002f, 0.047f), 0.01f, 0.012f) });
        Up(s, Paint.White, (0.04f, 0.031f, 0.033f, 0f), (0.034f, 0.038f, 0.04f, 0.001f), (0.02f, 0.037f, 0.039f, 0.001f), (0.014f, 0.031f, 0.033f, 0f));
        for (int i = 0; i < 3; i++)
            Shell(s, Paint.Navy, side * 95f - 42f, side * 95f + 42f, (-0.04f - i * 0.024f, 0.0405f - i * 0.0015f, 0.046f - i * 0.0015f, -0.0055f), (-0.052f - i * 0.024f, 0.0405f - i * 0.0018f, 0.046f - i * 0.0018f, -0.0055f));
        Teeth(s, new Vector3(0f, -0.042f, 0.0385f), new Vector3(0f, -0.1f, 0.034f), new Vector3(0f, -0.08f, 0.99f), 0.0045f);
        Teeth(s, new Vector3(0f, -0.1f, 0.034f), new Vector3(0f, -0.195f, 0.026f), new Vector3(0f, -0.09f, 0.99f), 0.0045f);
        Up(s, Paint.White, (-0.196f, 0.022f, 0.026f, 0f), (-0.201f, 0.029f, 0.034f, 0.001f), (-0.212f, 0.03f, 0.035f, 0.001f), (-0.217f, 0.023f, 0.027f, 0f));

        s.Tube(Paint.White, Vector3.right, Vector3.up, new[]
        {
            (new Vector3(0f, -0.243f, -0.034f), 0.008f, 0.01f), (new Vector3(0f, -0.238f, -0.027f), 0.021f, 0.022f), (new Vector3(0f, -0.234f, -0.005f), 0.026f, 0.028f),
            (new Vector3(0f, -0.239f, 0.025f), 0.0275f, 0.023f), (new Vector3(0f, -0.246f, 0.06f), 0.027f, 0.0165f), (new Vector3(0f, -0.25f, 0.09f), 0.019f, 0.0115f), (new Vector3(0f, -0.252f, 0.112f), 0.006f, 0.006f)
        });
        s.Box(Paint.Navy, new Vector3(0f, -0.264f, -0.012f), new Vector3(0.018f, 0f, 0f), new Vector3(0f, 0.005f, 0f), new Vector3(0f, 0f, 0.018f));
        s.Pull(new Vector3(0f, -0.216f, 0.031f), new Vector3(0f, -0.38f, 0.925f), new Vector3(0f, 0.925f, 0.38f), 0.062f);
    }
}
