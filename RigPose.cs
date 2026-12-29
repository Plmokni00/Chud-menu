using System;
using UnityEngine;

namespace Chud.Core;

internal static class RigPose
{
    private static object owner;
    private static Action<VRRig> drive;
    private static bool placed;

    public static int Sent { get; private set; }

    public static bool Driven => drive != null;

    public static bool IsOwner(object who) => owner == who;

    public static void Claim(object who, Action<VRRig> pose)
    {
        owner = who;
        drive = pose;
        placed = false;
        Sent = 0;
    }

    public static void Release(object who)
    {
        if (owner != who) return;
        owner = null;
        drive = null;
    }

    public static void Apply(VRRig rig)
    {
        if (!Log.Try("Rig pose", () => drive(rig))) Release(owner);
        placed = Driven;
    }

    public static void Count()
    {
        if (placed) Sent++;
    }
}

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

    private Pose3(Pose body, Pose head, Pose left, Pose right)
    {
        this.body = body;
        this.head = head;
        this.left = left;
        this.right = right;
    }

    public Pose3 Toward(Pose3 other, float amount) => new(Between(body, other.body, amount), Between(head, other.head, amount),
        Between(left, other.left, amount), Between(right, other.right, amount));

    private static Pose Between(Pose from, Pose to, float amount) =>
        new(Vector3.Lerp(from.position, to.position, amount), Quaternion.Slerp(from.rotation, to.rotation, amount));

    public void Apply(VRRig rig, bool withBody = true)
    {
        if (withBody) rig.transform.SetPositionAndRotation(body.position, body.rotation);
        rig.head.rigTarget.SetPositionAndRotation(head.position, head.rotation);
        rig.leftHand.rigTarget.SetPositionAndRotation(left.position, left.rotation);
        rig.rightHand.rigTarget.SetPositionAndRotation(right.position, right.rotation);
    }

    private static Pose Of(Transform t) => new(t.position, t.rotation);
}
