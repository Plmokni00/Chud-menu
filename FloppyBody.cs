using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;

namespace Chud.Core;

internal sealed class FloppyBody
{
    private const int Layer = 2;
    private static readonly AccessTools.FieldRef<GTPlayer, float> Height = AccessTools.FieldRefAccess<GTPlayer, float>("_bodyInitialHeight");

    private static PhysicsMaterial grip;

    private readonly GameObject root;
    private readonly Rigidbody chest, skull, left, right;
    private readonly Pose body, leftHand, rightHand;
    private readonly Vector3 head;
    private readonly Quaternion look;

    public FloppyBody(VRRig rig, Vector3 spin)
    {
        GorillaIK bones = rig.GetComponent<GorillaIK>();
        float size = Game.Scale;
        Vector3 neck = bones.headBone.position, up = rig.transform.up;
        root = new GameObject("Chud ragdoll");
        Object.DontDestroyOnLoad(root);

        chest = Part(neck, neck - up * Room(neck, -up, 0.15f * size, Height(Game.Player) * size), 0.15f * size, 20f, true);
        skull = Part(neck, neck + up * 0.12f * size, 0.13f * size, 4f, true);
        Join(skull, chest, neck, 50f);
        left = Arm(bones.leftUpperArm.position, bones.leftLowerArm.position, bones.leftHand.position, size);
        right = Arm(bones.rightUpperArm.position, bones.rightLowerArm.position, bones.rightHand.position, size);
        chest.angularVelocity = spin;

        Collider[] mine = rig.GetComponentsInChildren<Collider>(true);
        foreach (Collider part in root.GetComponentsInChildren<Collider>())
            foreach (Collider own in mine) Physics.IgnoreCollision(part, own);

        body = From(chest, rig.transform);
        head = rig.transform.InverseTransformPoint(rig.head.rigTarget.position);
        look = From(skull, rig.head.rigTarget).rotation;
        leftHand = From(left, rig.leftHand.rigTarget);
        rightHand = From(right, rig.rightHand.rigTarget);
    }

    public bool Gone => root == null;

    public void Apply(VRRig rig)
    {
        Put(rig.transform, chest, body);
        rig.head.rigTarget.SetPositionAndRotation(rig.transform.TransformPoint(head), skull.transform.rotation * look);
        PutHand(rig.leftHand.rigTarget, left, leftHand);
        PutHand(rig.rightHand.rigTarget, right, rightHand);
    }

    public void Remove()
    {
        if (root != null) Object.Destroy(root);
    }

    private static float Room(Vector3 from, Vector3 way, float thick, float most) => Physics.SphereCast(from, thick, way, out RaycastHit ground, most,
        Game.Player.locomotionEnabledLayers, QueryTriggerInteraction.Ignore) ? Mathf.Max(ground.distance, thick / 3f) : most;

    private Rigidbody Arm(Vector3 shoulder, Vector3 elbow, Vector3 wrist, float size)
    {
        Rigidbody upper = Part(shoulder, elbow, 0.05f * size, 0.5f, false), lower = Part(elbow, wrist, 0.06f * size, 0.5f, false);
        Join(upper, chest, shoulder, 110f);
        Join(lower, upper, elbow, 100f);
        return lower;
    }

    private Rigidbody Part(Vector3 from, Vector3 to, float thick, float mass, bool solid)
    {
        var made = new GameObject("Chud ragdoll part") { layer = Layer };
        made.transform.SetParent(root.transform);
        made.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.LookRotation(to - from));

        var shape = made.AddComponent<CapsuleCollider>();
        shape.direction = 2;
        shape.radius = thick;
        shape.height = Vector3.Distance(from, to) + thick;
        if (grip == null) grip = new PhysicsMaterial
        {
            bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum,
            dynamicFriction = 0.9f, staticFriction = 0.9f, frictionCombine = PhysicsMaterialCombine.Maximum
        };
        shape.sharedMaterial = grip;

        int world = solid ? Game.Player.locomotionEnabledLayers.value & ~(1 << Layer) : 0;
        var part = made.AddComponent<Rigidbody>();
        part.includeLayers = world;
        part.excludeLayers = ~world;
        part.mass = mass;
        part.linearDamping = 0.2f;
        part.angularDamping = solid ? 8f : 20f;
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

    private static Pose From(Rigidbody part, Transform target) =>
        new(part.transform.InverseTransformPoint(target.position), Quaternion.Inverse(part.transform.rotation) * target.rotation);

    private static void Put(Transform target, Rigidbody part, Pose place) =>
        target.SetPositionAndRotation(part.transform.TransformPoint(place.position), part.transform.rotation * place.rotation);

    private void PutHand(Transform hand, Rigidbody arm, Pose place)
    {
        Put(hand, arm, place);
        if (Physics.Linecast(chest.transform.position, hand.position, out RaycastHit wall, Game.Player.locomotionEnabledLayers, QueryTriggerInteraction.Ignore))
            hand.position = wall.point + wall.normal * 0.05f * Game.Scale;
    }
}
