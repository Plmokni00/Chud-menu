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
    private readonly Rigidbody chest, skull;
    private readonly Pose body;
    private readonly Vector3 head;
    private readonly Quaternion look;
    private readonly LooseArm left, right;
    private readonly float length;
    private readonly int world = Game.Player.locomotionEnabledLayers.value & ~(1 << Layer);
    private float calm;

    public FloppyBody(VRRig rig, Vector3 speed)
    {
        GorillaIK bones = rig.GetComponent<GorillaIK>();
        float size = Game.Scale;
        Vector3 neck = bones.headBone.position, up = rig.transform.up;
        root = new GameObject("Chud ragdoll");
        Object.DontDestroyOnLoad(root);

        length = Room(neck, -up, 0.15f * size, Height(Game.Player) * size);
        chest = Part(neck, neck - up * length, 0.15f * size, 20f);
        skull = Part(neck, neck + up * 0.12f * size, 0.13f * size, 4f);
        Join(skull, chest, neck, 50f);

        Vector3 run = Vector3.ProjectOnPlane(speed, Vector3.up);
        Vector3 over = run.magnitude > 0.5f ? Vector3.Cross(Vector3.up, run.normalized) : rig.transform.right * (Random.value < 0.5f ? 1f : -1f);
        chest.linearVelocity = skull.linearVelocity = speed;
        chest.angularVelocity = over * (4f + run.magnitude / 2f);

        Collider[] mine = rig.GetComponentsInChildren<Collider>(true);
        foreach (Collider part in root.GetComponentsInChildren<Collider>())
            foreach (Collider own in mine) Physics.IgnoreCollision(part, own);

        body = From(chest.transform, rig.transform);
        head = rig.transform.InverseTransformPoint(rig.head.rigTarget.position);
        look = From(skull.transform, rig.head.rigTarget).rotation;
        left = new LooseArm(rig, bones.leftUpperArm, bones.initialUpperLeft, bones.initialLowerLeft, rig.leftHand.rigTarget, speed);
        right = new LooseArm(rig, bones.rightUpperArm, bones.initialUpperRight, bones.initialLowerRight, rig.rightHand.rigTarget, speed);
    }

    public bool Gone => root == null;

    public void Apply(VRRig rig)
    {
        bool lying = Mathf.Abs(chest.transform.forward.y) < 0.7f;
        calm = chest.linearVelocity.magnitude > 1.5f ? 0f : calm + Time.deltaTime * (lying ? 1f : 0.1f);
        chest.angularDamping = skull.angularDamping = 1f + 5f * calm;
        chest.linearDamping = skull.linearDamping = 0.2f + 3f * calm;
        Put(rig.transform, chest.transform, body);
        rig.head.rigTarget.SetPositionAndRotation(rig.transform.TransformPoint(head), skull.transform.rotation * look);
        left.Move(rig, chest.transform, length, calm, world);
        right.Move(rig, chest.transform, length, calm, world);
    }

    public void Remove()
    {
        if (root != null) Object.Destroy(root);
    }

    private static float Room(Vector3 from, Vector3 way, float thick, float most)
    {
        LayerMask world = Game.Player.locomotionEnabledLayers;
        float room = most;
        if (Physics.SphereCast(from, thick, way, out RaycastHit ground, most, world, QueryTriggerInteraction.Ignore)) room = ground.distance;
        if (Physics.Raycast(from, way, out ground, most + thick, world, QueryTriggerInteraction.Ignore)) room = Mathf.Min(room, ground.distance - thick);
        return Mathf.Max(room, thick / 3f);
    }

    private Rigidbody Part(Vector3 from, Vector3 to, float thick, float mass)
    {
        var made = new GameObject("Chud ragdoll part") { layer = Layer };
        made.transform.SetParent(root.transform);
        made.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.LookRotation(to - from));

        if (grip == null) grip = new PhysicsMaterial
        {
            bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum,
            dynamicFriction = 0.9f, staticFriction = 0.9f, frictionCombine = PhysicsMaterialCombine.Maximum
        };
        var shape = made.AddComponent<CapsuleCollider>();
        shape.direction = 2;
        shape.radius = thick;
        shape.height = Vector3.Distance(from, to) + thick;
        shape.sharedMaterial = grip;

        var part = made.AddComponent<Rigidbody>();
        part.includeLayers = world;
        part.excludeLayers = ~world;
        part.mass = mass;
        part.maxAngularVelocity = 15f;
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
