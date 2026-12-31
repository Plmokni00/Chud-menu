using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GorillaLocomotion;
using GorillaNetworking;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Core;

internal static class GhostBody
{
    private static readonly HashSet<string> Unwanted = new()
    {
        "PhotonTransformView", "PhotonView", "AutoSyncTransforms", "TagEffectsPackToggle", "RigidbodyWaterInteraction",
        "ConstantForce", "GorillaPlayerScoreboardLine"
    };

    private static VRRig ghost;
    private static Material material;
    private static Renderer[] skins;
    private static int madeAt;

    public static bool Copying { get; private set; }

    public static bool Is(VRRig rig) => Copying || (ghost != null && rig == ghost);

    public static void Show(bool on)
    {
        if (!on)
        {
            if (ghost != null) ghost.gameObject.SetActive(false);
            return;
        }

        if (ghost == null) Make();
        if (ghost == null || Time.frameCount <= madeAt) return;
        if (!ghost.gameObject.activeSelf) ghost.gameObject.SetActive(true);
        Follow();
    }

    private static void Follow()
    {
        VRRig me = Game.Me;
        float scale = me.transform.localScale.x;
        ghost.transform.localScale = me.transform.localScale;
        Transform eyes = Game.Player.mainCamera.transform;
        Vector3 head = eyes.position + eyes.rotation * me.head.trackingPositionOffset * scale;
        Quaternion body = GTPlayerTransform.BodyRotation;
        ghost.transform.SetPositionAndRotation(head + body * me.headBodyOffset * scale, body);
        ghost.head.rigTarget.SetPositionAndRotation(head, eyes.rotation);

        ghost.leftHand.MapMine(scale, me.playerOffsetTransform);
        ghost.rightHand.MapMine(scale, me.playerOffsetTransform);
        float speed = me.lerpValueFingers;
        ghost.leftIndex.MapMyFinger(speed);
        ghost.leftMiddle.MapMyFinger(speed);
        ghost.leftThumb.MapMyFinger(speed);
        ghost.rightIndex.MapMyFinger(speed);
        ghost.rightMiddle.MapMyFinger(speed);
        ghost.rightThumb.MapMyFinger(speed);

        Color color = me.playerColor.maxColorComponent < 0.02f ? Color.white : me.playerColor;
        color.a = 0.5f;
        material.color = color;
        foreach (Renderer skin in skins)
            if (skin != null) skin.sharedMaterial = material;
    }

    private static void Make()
    {
        VRRig me = Game.Me;
        var holder = new GameObject("Ghost holder");
        holder.SetActive(false);
        Copying = true;
        try { ghost = Object.Instantiate(me, me.transform.position, me.transform.rotation, holder.transform); }
        finally { Copying = false; }

        ghost.name = "Ghost";
        ghost.isOfflineVRRig = true;
        ghost.gameObject.SetActive(false);
        ghost.transform.SetParent(me.transform.parent);
        Object.Destroy(holder);
        madeAt = Time.frameCount;

        foreach (string slide in new[] { "VR Constraints/LeftArm/Left Arm IK/SlideAudio", "VR Constraints/RightArm/Right Arm IK/SlideAudio", "rig/body_pivot/SlideAudio" })
        {
            Transform sound = ghost.transform.Find(slide);
            if (sound != null) sound.gameObject.SetActive(false);
        }

        foreach (VRRig inner in ghost.GetComponentsInChildren<VRRig>(true))
            if (inner != ghost) Object.Destroy(inner.gameObject);

        var cosmetics = new CosmeticsController.CosmeticSet();
        if (CosmeticsController.instance != null) cosmetics.ClearSet(CosmeticsController.instance.nullItem);
        ghost.cosmeticSet = cosmetics;
        ghost.cosmeticsObjectRegistry = new CosmeticItemRegistry(ghost);
        foreach (GameObject worn in ghost.GetComponentsInChildren<PlayerColoredCosmetic>(true).Select(c => c.gameObject)
                     .Concat(ghost.GetComponentsInChildren<HoldableObject>(true).Select(h => h.gameObject)).ToList())
        {
            worn.SetActive(false);
            Object.Destroy(worn);
        }

        foreach (Component part in ghost.GetComponentsInChildren<Component>(true))
            if (part is Collider || (part != null && Unwanted.Contains(part.GetType().Name))) Object.Destroy(part);
        foreach (Rigidbody body in ghost.GetComponentsInChildren<Rigidbody>(true)) Object.Destroy(body);

        skins = ghost.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (material == null) material = SeeThrough();
    }

    private static Material SeeThrough()
    {
        var made = new Material(Shader.Find("GorillaTag/UberShader") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? UI.Draw.SeeThrough);
        foreach ((string property, float value) in new[] { ("_Surface", 1f), ("_Blend", 0f), ("_SrcBlend", 5f), ("_DstBlend", 10f), ("_ZWrite", 0f) })
            if (made.HasProperty(property)) made.SetFloat(property, value);
        made.renderQueue = 3000;
        return made;
    }

    [HarmonyPatch]
    private static class LostHands
    {
        private static MethodBase TargetMethod() => AccessTools.Method("HandTransformFollowOffset:UpdatePositionRotation");

        private static void Prefix(ref Transform ___followTransform)
        {
            if (Game.Me != null) ___followTransform = ghost != null && ghost.gameObject.activeSelf ? ghost.transform : Game.Me.transform;
        }
    }

    [HarmonyPatch(typeof(VRRig), "Awake")]
    private static class NoAwake { private static bool Prefix(VRRig __instance) => !Is(__instance); }

    [HarmonyPatch(typeof(VRRig), "OnEnable")]
    private static class NoEnable { private static bool Prefix(VRRig __instance) => !Is(__instance); }

    [HarmonyPatch(typeof(VRRig), "OnDisable")]
    private static class NoDisable { private static bool Prefix(VRRig __instance) => !Is(__instance); }

    [HarmonyPatch(typeof(PlayerColoredCosmetic), "Awake")]
    private static class NoColoring { private static bool Prefix() => !Copying; }

    [HarmonyPatch(typeof(BodyDockPositions), "RefreshTransferrableItems")]
    private static class NoItems { private static bool Prefix(BodyDockPositions __instance) => !Is(__instance.GetComponentInParent<VRRig>()); }
}
