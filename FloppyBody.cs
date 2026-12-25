using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;

namespace Chud.Core;

internal sealed class FloppyBody
{
    private const int Layer = 2;
    private const float LimpTime = 0.4f;
    private static readonly AccessTools.FieldRef<GTPlayer, float> Height = AccessTools.FieldRefAccess<GTPlayer, float>("_bodyInitialHeight");

    private static PhysicsMaterial grip;

    private readonly GameObject root;
    private readonly Rigidbody chest, skull;
    private readonly Pose body, leftHand, rightHand;
    private readonly Vector3 head;
    private readonly Quaternion look;
    private readonly float born = Time.time;

    public FloppyBody(VRRig rig, float tip)
    {
        GorillaIK bones = rig.GetComponent<GorillaIK>();
        float size = Game.Scale;
        Vector3 neck = bones.headBone.position, up = rig.transform.up, front = rig.transform.forward;
        root = new GameObject("Chud ragdoll");
        Object.DontDestroyOnLoad(root);

        chest = Part(neck, neck - up * Room(neck, -up, 0.15f * size, Height(Game.Player) * size), front, 0.15f * size, 20f, true);
        skull = Part(neck, neck + up * 0.12f * size, front, 0.13f * size, 4f, false);
        Join(skull, chest, neck, 50f);
        chest.angularVelocity = rig.transform.right * tip;

        Collider[] mine = rig.GetComponentsInChildren<Collider>(true);
        foreach (Collider part in root.GetComponentsInChildren<Collider>())
            foreach (Collider own in mine) Physics.IgnoreCollision(part, own);

        body = From(chest.transform, rig.transform);
        head = rig.transform.InverseTransformPoint(rig.head.rigTarget.position);
        look = From(skull.transform, rig.head.rigTarget).rotation;
        leftHand = From(rig.transform, rig.leftHand.rigTarget);
        rightHand = From(rig.transform, rig.rightHand.rigTarget);
    }

    public bool Gone => root == null;

    public void Apply(VRRig rig)
    {
        chest.angularDamping = skull.angularDamping = 4f + 8f * (Time.time - born);
        Put(rig.transform, chest.transform, body);
        rig.head.rigTarget.SetPositionAndRotation(rig.transform.TransformPoint(head), skull.transform.rotation * look);
        Hang(rig, rig.leftHand.rigTarget, leftHand, -1f);
        Hang(rig, rig.rightHand.rigTarget, rightHand, 1f);
    }

    public void Remove()
    {
        if (root != null) Object.Destroy(root);
    }

    private void Hang(VRRig rig, Transform hand, Pose start, float side)
    {
        float limp = Mathf.SmoothStep(0f, 1f, (Time.time - born) / LimpTime);
        var relaxed = new Vector3(0.25f * side, -0.5f, 0.1f);
        Put(hand, rig.transform, new Pose(Vector3.Lerp(start.position, relaxed, limp),
            Quaternion.Slerp(start.rotation, Quaternion.Euler(0f, 0f, -165f * side), limp)));
    }

    private static float Room(Vector3 from, Vector3 way, float thick, float most)
    {
        LayerMask world = Game.Player.locomotionEnabledLayers;
        float room = most;
        if (Physics.SphereCast(from, thick, way, out RaycastHit ground, most, world, QueryTriggerInteraction.Ignore)) room = ground.distance;
        if (Physics.Raycast(from, way, out ground, most + thick, world, QueryTriggerInteraction.Ignore)) room = Mathf.Min(room, ground.distance - thick);
        return Mathf.Max(room, thick / 3f);
    }

    private Rigidbody Part(Vector3 from, Vector3 to, Vector3 front, float thick, float mass, bool wide)
    {
        var made = new GameObject("Chud ragdoll part") { layer = Layer };
        made.transform.SetParent(root.transform);
        made.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.LookRotation(to - from, front));

        if (grip == null) grip = new PhysicsMaterial
        {
            bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum,
            dynamicFriction = 0.9f, staticFriction = 0.9f, frictionCombine = PhysicsMaterialCombine.Maximum
        };
        foreach (float side in wide ? new[] { -0.6f, 0.6f } : new[] { 0f })
        {
            var shape = made.AddComponent<CapsuleCollider>();
            shape.direction = 2;
            shape.center = Vector3.right * side * thick;
            shape.radius = wide ? thick * 0.8f : thick;
            shape.height = Vector3.Distance(from, to) + thick;
            shape.sharedMaterial = grip;
        }

        int world = Game.Player.locomotionEnabledLayers.value & ~(1 << Layer);
        var part = made.AddComponent<Rigidbody>();
        part.includeLayers = world;
        part.excludeLayers = ~world;
        part.mass = mass;
        part.linearDamping = 0.2f;
        part.angularDamping = 4f;
        part.maxAngularVelocity = 5f;
        part.interpolation = RigidbodyInterpolation.Interpolate;
        part.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        part.maxDepenetrationVelocity = 1f;
        part.solverIterations = 16;
        return part;
    }

    private static void Join(Rigidbody part, Rigidbody to, Vector3 at, float bend)
    {
        var joint = part.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = to;
        joint.anchor = part.transform.InverseTransformPoint(at);
        joint.axis = Vector3.forward;
        joint.swingAxis = Vector3.right;
        joint.lowTwistLimit = new SoftJointLimit { limit = -40f };
        joint.highTwistLimit = new SoftJointLimit { limit = 40f };
        joint.swing1Limit = joint.swing2Limit = new SoftJointLimit { limit = bend };
        joint.enableProjection = true;
        joint.enablePreprocessing = false;
    }

    private static Pose From(Transform part, Transform target) =>
        new(part.InverseTransformPoint(target.position), Quaternion.Inverse(part.rotation) * target.rotation);

    private static void Put(Transform target, Transform part, Pose place) =>
        target.SetPositionAndRotation(part.TransformPoint(place.position), part.rotation * place.rotation);
}
