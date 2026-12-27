using UnityEngine;

namespace Chud.Core;

internal sealed class LooseArm
{
    private const float Upper = 0.406f, Lower = 0.382f, Bend = 95f, Fold = 0.8f, TopSpeed = 6f;

    private readonly Transform arm, hand;
    private readonly Vector3 rest;
    private readonly Quaternion grab;
    private readonly float reach;
    private Vector3 spot, local, speed;
    private float bend, fold;

    public LooseArm(VRRig rig, Transform arm, Quaternion upper, Quaternion lower, Transform hand, Vector3 speed)
    {
        this.arm = arm;
        this.hand = hand;
        this.speed = speed;
        rest = (upper * (Vector3.up * Upper + lower * Vector3.up * Lower)).normalized;
        reach = arm.parent.TransformVector(Vector3.up).magnitude * (Upper + Lower);
        spot = hand.position;
        local = rig.transform.InverseTransformPoint(spot);
        bend = Vector3.Angle(Rest, spot - arm.position);
        fold = Vector3.Distance(spot, arm.position) / reach;
        grab = Quaternion.Inverse(Along) * hand.rotation;
    }

    private Vector3 Rest => arm.parent.rotation * rest;

    private Quaternion Along => Quaternion.FromToRotation(Rest, spot - arm.position) * arm.parent.rotation;

    public void Move(VRRig rig, Transform chest, float length, float calm, int world)
    {
        float time = Mathf.Clamp(Time.deltaTime, 0.001f, 0.03f), size = Game.Scale;
        speed = (speed + Physics.gravity * time) * Mathf.Exp(-1.5f * time);
        bend = Mathf.Max(Bend, bend - 250f * time);
        fold = Mathf.MoveTowards(fold, Fold, 1.5f * time);
        Vector3 next = spot + speed * time, shoulder = arm.position;
        bool touching = false;

        for (int i = 0; i < 2; i++)
        {
            Vector3 spine = chest.position + chest.forward * Mathf.Clamp(Vector3.Dot(next - chest.position, chest.forward), -length / 2f, length / 2f);
            if (Vector3.Distance(next, spine) < 0.2f * size) next = spine + (next - spine).normalized * 0.2f * size;

            Vector3 way = next - chest.position;
            touching = Physics.SphereCast(chest.position, 0.05f * size, way.normalized, out RaycastHit wall, way.magnitude, world, QueryTriggerInteraction.Ignore);
            if (touching) next += wall.normal * Mathf.Max(0f, Vector3.Dot(wall.point - next, wall.normal) + 0.05f * size);

            Vector3 stretch = next - shoulder;
            next = shoulder + Vector3.RotateTowards(Rest, stretch.normalized, bend * Mathf.Deg2Rad, 0f) * Mathf.Clamp(stretch.magnitude, reach * Mathf.Min(fold, 0.95f), reach * 0.95f);
        }

        local = Vector3.MoveTowards(local, rig.transform.InverseTransformPoint(next), TopSpeed * Mathf.Exp(-1.5f * calm) * time);
        next = rig.transform.TransformPoint(local);
        speed = (next - spot) / time * (touching ? Mathf.Exp(-8f * time) : 1f);
        spot = next;
        hand.SetPositionAndRotation(spot, Along * grab);
    }
}
