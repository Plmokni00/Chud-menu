using System;
using UnityEngine;

namespace Chud.Core;

/// <summary>
/// Lets one mod at a time decide where everyone else sees your gorilla. Meanwhile <see cref="GhostBody"/> shows
/// where you really are.
/// </summary>
internal static class RigPose
{
    private static object owner;
    private static Action<VRRig> drive;

    public static bool Driven => drive != null;

    public static bool IsOwner(object who) => owner == who;

    public static void Claim(object who, Action<VRRig> pose)
    {
        owner = who;
        drive = pose;
    }

    public static void Release(object who)
    {
        if (owner != who) return;
        owner = null;
        drive = null;
    }

    /// <summary>Called in place of the game's own update of your gorilla.</summary>
    public static void Apply(VRRig rig)
    {
        if (!Log.Try("Rig pose", () => drive(rig))) Release(owner);
    }
}

/// <summary>A saved gorilla pose, relative to nothing: world space.</summary>
internal readonly struct Pose3
{
    private readonly Pose body, head, left, right;

    public Pose3(VRRig rig)
    {
        body = Of(rig.transform);
        head = Of(rig.head.rigTarget);
        left = Of(rig.leftHand.rigTarget);
        right = Of(rig.rightHand.rigTarget);
    }

    public void Apply(VRRig rig, bool withBody = true)
    {
        if (withBody) rig.transform.SetPositionAndRotation(body.position, body.rotation);
        rig.head.rigTarget.SetPositionAndRotation(head.position, head.rotation);
        rig.leftHand.rigTarget.SetPositionAndRotation(left.position, left.rotation);
        rig.rightHand.rigTarget.SetPositionAndRotation(right.position, right.rotation);
    }

    private static Pose Of(Transform t) => new(t.position, t.rotation);
}
