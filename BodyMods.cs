using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaLocomotion;
using UnityEngine;

namespace Chud.Mods;

/// <summary>Things that change how other people see your gorilla.</summary>
internal static class BodyMods
{
    public static IEnumerable<Item> Items()
    {
        yield return new Freeze();
        yield return new Invisible();
        yield return new CarryBody();
        yield return new CopyGun();
        yield return new StareGun();
        yield return new Pose("Look At Closest", "Your head follows whoever is nearest", StareAtClosest);
        yield return new Flip();
        yield return new Choice
        {
            Name = "Flip Direction", Tip = "Which way Flip goes", Options = new[] { "Back", "Front", "Side" },
            Changed = i => Mods.Flip.Axis = i switch { 0 => Vector3.left, 1 => Vector3.right, _ => Vector3.forward }
        };
        yield return new Pose("Spinning Torso", "Your body spins while your head and hands stay put", rig =>
            Turn(rig, Quaternion.AngleAxis(Time.time * 360f % 360f, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f)));
        yield return new Pose("Fake FBT", "Your body leans along with your head", rig => Turn(rig, Game.Head.rotation));
        yield return new Pose("Dinnerbone", "Stand on your head", rig =>
        {
            rig.transform.rotation = GTPlayerTransform.BodyRotation * Quaternion.Euler(0f, 0f, 180f);
            rig.transform.position += rig.transform.up * 0.25f * rig.scaleFactor;
        });
        yield return new Pose("Natsuki Neck", "Snaps your neck to the right", rig =>
            rig.head.rigTarget.rotation = Game.Head.rotation * Quaternion.Euler(0f, 0f, -90f));
        yield return new Pose("Head Spin", "Round and round", rig =>
            rig.head.rigTarget.rotation = Game.Head.rotation * Quaternion.Euler(0f, Time.time * 540f % 360f, 0f));
        yield return new Pose("Backwards Head", "Look the wrong way", rig =>
            rig.head.rigTarget.rotation = Game.Head.rotation * Quaternion.Euler(0f, 180f, 0f));
        yield return new Pose("T-pose", "Assert dominance", rig => TPose(rig, 0.9f));
        yield return new Pose("Swap Hands", "Left is right and right is left", SwapHands);
    }

    /// <summary>Turns the body, then puts the head and hands back where they really are.</summary>
    private static void Turn(VRRig rig, Quaternion rotation)
    {
        rig.transform.rotation = rotation;
        rig.head.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
        rig.leftHand.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
        rig.rightHand.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
    }

    public static void Stare(VRRig rig, VRRig at)
    {
        Vector3 to = Game.HeadOf(at) - rig.head.rigTarget.position;
        if (to.sqrMagnitude > 0.001f) rig.head.rigTarget.rotation = Quaternion.LookRotation(to, Vector3.up);
    }

    private static void StareAtClosest(VRRig rig)
    {
        VRRig best = null;
        float nearest = float.MaxValue;
        foreach (VRRig other in Game.Others())
        {
            float distance = (other.transform.position - rig.transform.position).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            best = other;
        }
        if (best != null) Stare(rig, best);
    }

    public static void TPose(VRRig rig, float reach)
    {
        Transform body = rig.transform;
        Arm(rig.leftHand.rigTarget, -1f);
        Arm(rig.rightHand.rigTarget, 1f);

        void Arm(Transform hand, float side) => hand.SetPositionAndRotation(
            body.position + (body.right * side * reach + body.up * 0.12f) * rig.scaleFactor,
            body.rotation * Quaternion.Euler(0f, 0f, -90f * side));
    }

    public static void OpenHands(VRRig rig)
    {
        foreach (VRMap finger in new VRMap[] { rig.leftThumb, rig.leftIndex, rig.leftMiddle, rig.rightThumb, rig.rightIndex, rig.rightMiddle })
        {
            finger.calcT = 0f;
            finger.LerpFinger(1f, false);
        }
    }

    private static void SwapHands(VRRig rig)
    {
        Transform left = rig.leftHand.rigTarget, right = rig.rightHand.rigTarget;
        Vector3 position = left.position;
        Quaternion rotation = left.rotation;
        left.SetPositionAndRotation(right.position, right.rotation);
        right.SetPositionAndRotation(position, rotation);
    }
}

/// <summary>A small change on top of your normal pose. Several can be on at once.</summary>
internal sealed class Pose : Mod
{
    private readonly System.Action<VRRig> change;

    public Pose(string name, string tip, System.Action<VRRig> change)
    {
        Name = name;
        Tip = tip;
        this.change = change;
    }

    public override void RigTick(VRRig rig) => change(rig);
}

internal sealed class Freeze : Mod
{
    public Freeze() { Name = "Ghost Monke"; Tip = "Press B to leave your body standing where it is"; Group = "body"; Remembered = false; }

    public override void Tick()
    {
        if (!Controls.Aim.SecondaryDown) return;
        if (RigPose.IsOwner(this)) { RigPose.Release(this); return; }
        var pose = new Pose3(Game.Me);
        RigPose.Claim(this, rig => pose.Apply(rig));
    }

    public override void Disable() => RigPose.Release(this);
}

internal sealed class Invisible : Mod
{
    public Invisible() { Name = "Invis Monke"; Tip = "Press A to vanish and again to come back"; Group = "body"; Remembered = false; }

    public override void Tick()
    {
        if (!Controls.Aim.PrimaryDown) return;
        if (RigPose.IsOwner(this)) RigPose.Release(this);
        else RigPose.Claim(this, rig => rig.transform.position = new Vector3(9999f, 9999f, 9999f));
    }

    public override void Disable() => RigPose.Release(this);
}

internal sealed class CarryBody : Mod
{
    public CarryBody() { Name = "Grab Rig"; Tip = "Hold grip to carry your own body around"; Group = "body"; Remembered = false; }

    public override void Tick()
    {
        if (Controls.Aim.Grip) RigPose.Claim(this, rig =>
        {
            Transform palm = Controls.Aim.Palm;
            rig.transform.SetPositionAndRotation(palm.position, palm.rotation);
            rig.head.rigTarget.rotation = palm.rotation;
        });
        else RigPose.Release(this);
    }

    public override void Disable() => RigPose.Release(this);
}

internal sealed class CopyGun : Gun
{
    public CopyGun() { Name = "Copy Movement Gun"; Tip = "Shoot someone to move exactly like them. Let go of grip to stop."; Locks = true; }

    protected override void Fire(VRRig rig)
    {
        if (Locked == null) return;
        VRRig target = Locked;
        RigPose.Claim(this, me => new Pose3(target).Apply(me));
    }

    protected override void Unlock() => RigPose.Release(this);
}

internal sealed class OrbitGun : Gun
{
    public OrbitGun() { Name = "Orbit Gun"; Tip = "Shoot someone to T-pose around them. Let go of grip to stop."; Locks = true; }

    protected override void Fire(VRRig rig)
    {
        if (Locked == null) return;
        VRRig target = Locked;
        RigPose.Claim(this, me =>
        {
            Vector3 center = target.transform.position;
            float angle = Time.time * 165f * Mathf.Deg2Rad;
            Vector3 at = center + new Vector3(Mathf.Cos(angle) * 1.5f, 0.9f, Mathf.Sin(angle) * 1.5f);
            me.transform.SetPositionAndRotation(at, Quaternion.LookRotation(center - at, Vector3.up));
            BodyMods.Stare(me, target);
            BodyMods.TPose(me, 1.1f);
            BodyMods.OpenHands(me);
        });
    }

    protected override void Unlock() => RigPose.Release(this);
}

internal sealed class StareGun : Gun
{
    public StareGun() { Name = "Look At Gun"; Tip = "Shoot someone to stare them down. Let go of grip to stop."; Locks = true; }

    public override void RigTick(VRRig rig)
    {
        if (Locked != null) BodyMods.Stare(rig, Locked);
    }
}

internal sealed class Flip : Mod
{
    public static Vector3 Axis = Vector3.left;
    private float turned = 360f;

    public Flip() { Name = "Flip"; Tip = "Press B to do one"; }

    public override void Tick()
    {
        if (Controls.Aim.SecondaryDown && turned >= 360f) turned = 0f;
    }

    public override void RigTick(VRRig rig)
    {
        if (turned >= 360f) return;
        turned += Time.deltaTime * 540f;
        rig.transform.rotation *= Quaternion.AngleAxis(turned, Axis);
    }
}

internal sealed class HandLead : Mod
{
    public static float Amount = 0.00625f;
    private Vector3 left, right, leftSpeed, rightSpeed;

    public HandLead() { Name = "Controller Predictions"; Tip = "Exaggerates your hand movement for everyone"; }

    public override void RigTick(VRRig rig)
    {
        if (Time.deltaTime < 0.0001f) return;
        // Measured from the head, so running does not count as moving your hands.
        Vector3 center = rig.head.rigTarget.position;
        Lead(rig.leftHand.rigTarget, center, ref left, ref leftSpeed);
        Lead(rig.rightHand.rigTarget, center, ref right, ref rightSpeed);
    }

    private static void Lead(Transform hand, Vector3 center, ref Vector3 last, ref Vector3 speed)
    {
        Vector3 now = hand.position - center;
        speed = Vector3.Lerp(speed, (now - last) / Time.deltaTime, 0.5f);
        last = now;
        hand.position += Vector3.ClampMagnitude(speed * Amount, 0.6f);
    }
}
