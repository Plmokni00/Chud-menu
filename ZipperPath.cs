using System.Collections.Generic;
using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal struct Spot
{
    public Vector3 At, Up, Way;

    public readonly Vector3 Side => Vector3.Cross(Way, Up);
}

internal static class ZipperPath
{
    public const float Stride = 0.04f, Lane = 0.05f, Longest = 1.6f, Shortest = 0.6f;
    public const int Lanes = 9;

    private const float Bend = 70f, Reach = 0.12f;

    public static int Solid => Controls.AimMask & Game.Player.locomotionEnabledLayers.value;

    public static List<Spot> Trace(RaycastHit hit, Vector3 look, float size)
    {
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, hit.normal);
        Vector3 way = up.magnitude > 0.7f ? up : Vector3.ProjectOnPlane(-look, hit.normal);
        if (way.magnitude < 0.05f) way = Vector3.ProjectOnPlane(Vector3.forward, hit.normal);
        var middle = new Spot { At = hit.point, Up = hit.normal, Way = way.normalized };
        int most = Mathf.RoundToInt(Longest / Stride), half = most / 2;

        List<Spot> ahead = Walk(middle, 1f, Stride * size, half, hit.collider);
        List<Spot> behind = Walk(middle, -1f, Stride * size, most - ahead.Count, hit.collider);
        if (ahead.Count == half && behind.Count < half) ahead = Walk(middle, 1f, Stride * size, most - behind.Count, hit.collider);

        ahead.Reverse();
        ahead.Add(middle);
        ahead.AddRange(behind);
        return ahead;
    }

    public static List<Spot> Walk(Spot from, float sign, float step, int count, Collider on)
    {
        var spots = new List<Spot>();
        while (spots.Count < count && Step(from, sign, step, on, out Spot next))
        {
            spots.Add(next);
            from = next;
        }
        return spots;
    }

    private static bool Step(Spot from, float sign, float step, Collider on, out Spot next)
    {
        next = from;
        Vector3 way = from.Way * sign;
        float lift = Reach * step / Stride;
        if (Physics.Raycast(from.At + from.Up * (lift * 0.4f), way, out _, step, Solid, QueryTriggerInteraction.Ignore)) return false;
        if (!Physics.Raycast(from.At + way * step + from.Up * lift, -from.Up, out RaycastHit hit, lift * 2.2f, Solid, QueryTriggerInteraction.Ignore)) return false;
        if (Vector3.Angle(from.Up, hit.normal) > Bend) return false;
        if (hit.collider != on && (hit.rigidbody != null || on.attachedRigidbody != null)) return false;

        next.At = hit.point;
        next.Up = hit.normal;
        next.Way = Vector3.ProjectOnPlane(Quaternion.FromToRotation(from.Up, hit.normal) * from.Way, hit.normal).normalized;
        return true;
    }
}
