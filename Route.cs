using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Chud.Core;

internal sealed class Route
{
    public const int Head = 1, Places = 4, Fingers = 16, Turns = 22, Size = 38;
    private const int Stamp = 0x4F524843;

    public string Name, Zone = "";
    public readonly List<float[]> Frames = new();

    public float Length => Frames.Count == 0 ? 0f : Frames[Frames.Count - 1][0];

    public static Vector3 Spot(float[] frame, int at = Head) => new(frame[at], frame[at + 1], frame[at + 2]);

    public float[] At(float time)
    {
        int low = 0, high = Frames.Count - 1;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (Frames[middle][0] <= time) low = middle;
            else high = middle;
        }

        float[] a = Frames[low], b = Frames[high], made = new float[Size];
        float span = b[0] - a[0], t = span > 0f ? Mathf.Clamp01((time - a[0]) / span) : 0f;
        for (int i = 0; i < Turns; i++) made[i] = a[i] + (b[i] - a[i]) * t;
        for (int turn = Turns; turn < Size; turn += 4)
        {
            float same = 0f;
            for (int i = turn; i < turn + 4; i++) same += a[i] * b[i];
            for (int i = turn; i < turn + 4; i++) made[i] = a[i] + ((same < 0f ? -b[i] : b[i]) - a[i]) * t;
        }
        return made;
    }

    public float Nearest(Vector3 from, out float distance)
    {
        float time = 0f, best = float.MaxValue;
        foreach (float[] frame in Frames)
        {
            float far = (Spot(frame) - from).sqrMagnitude;
            if (far >= best) continue;
            best = far;
            time = frame[0];
        }
        distance = MathF.Sqrt(best);
        return time;
    }

    public static Route Pick(IEnumerable<Route> routes, Vector3 from, float reach, out float time)
    {
        Route start = null, along = null;
        float startAway = reach, alongAway = reach, alongTime = 0f;
        foreach (Route route in routes)
        {
            float away = (Spot(route.Frames[0]) - from).magnitude;
            if (away <= startAway) (start, startAway) = (route, away);
            float at = route.Nearest(from, out away);
            if (away <= alongAway) (along, alongAway, alongTime) = (route, away, at);
        }
        time = start != null ? 0f : alongTime;
        return start ?? along;
    }

    public void Write(Stream file)
    {
        using var writer = new BinaryWriter(file);
        writer.Write(Stamp);
        writer.Write(Zone);
        writer.Write(Frames.Count);
        foreach (float[] frame in Frames)
            foreach (float value in frame) writer.Write(value);
    }

    public static Route Read(Stream file, string name)
    {
        using var reader = new BinaryReader(file);
        if (reader.ReadInt32() != Stamp) throw new InvalidDataException("This is not a macro");
        var route = new Route { Name = name, Zone = reader.ReadString() };
        int count = reader.ReadInt32();
        if (count < 2 || file.Length - file.Position != (long)count * Size * sizeof(float)) throw new InvalidDataException("Part of this macro is missing");

        float last = 0f;
        for (int i = 0; i < count; i++)
        {
            var frame = new float[Size];
            for (int j = 0; j < Size; j++)
            {
                frame[j] = reader.ReadSingle();
                if (float.IsNaN(frame[j]) || float.IsInfinity(frame[j])) throw new InvalidDataException("This macro is damaged");
            }
            if (frame[0] < last) throw new InvalidDataException("This macro is out of order");
            last = frame[0];
            route.Frames.Add(frame);
        }
        if (last <= 0f) throw new InvalidDataException("This macro is empty");
        return route;
    }
}
