using System;
using System.Collections.Generic;
using System.Linq;
using GorillaLocomotion;
using GorillaNetworking;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chud.Core;

/// <summary>A see-through copy of your gorilla that stays on your real body while a mod has the visible one elsewhere.</summary>
internal static class GhostBody
{
    // By name, because half of these are only here to be thrown away.
    private static readonly HashSet<string> Unwanted = new()
    {
        "PhotonTransformView", "PhotonView", "AutoSyncTransforms", "TagEffectsPackToggle", "RigidbodyWaterInteraction",
        "ConstantForce", "GorillaPlayerScoreboardLine"
    };

    private static VRRig ghost;
    private static Material material;
    private static Renderer[] skins;
    private static int madeAt;

    /// <summary>True while the copy is being made, when it does not have its own identity yet.</summary>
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
        // Removed parts only disappear at the end of the frame, and must be gone before the copy wakes up.
        if (ghost == null || Time.frameCount <= madeAt) return;
        if (!ghost.gameObject.activeSelf) ghost.gameObject.SetActive(true);
        Follow();
    }

    private static void Follow()
    {
        VRRig me = Game.Me;
        float scale = me.scaleFactor;
        Transform eyes = Game.Player.mainCamera.transform;
        Vector3 head = eyes.position + eyes.rotation * me.head.trackingPositionOffset * scale;
        Quaternion body = GTPlayerTransform.BodyRotation;
        ghost.transform.SetPositionAndRotation(head + body * me.headBodyOffset * scale, body);
        ghost.head.rigTarget.SetPositionAndRotation(head, eyes.rotation);

        if (Controls.IsVr)
        {
            ghost.leftHand.MapMine(scale, me.playerOffsetTransform);
            ghost.rightHand.MapMine(scale, me.playerOffsetTransform);
            float speed = me.lerpValueFingers;
            ghost.leftIndex.MapMyFinger(speed);
            ghost.leftMiddle.MapMyFinger(speed);
            ghost.leftThumb.MapMyFinger(speed);
            ghost.rightIndex.MapMyFinger(speed);
            ghost.rightMiddle.MapMyFinger(speed);
            ghost.rightThumb.MapMyFinger(speed);
        }

        Color color = me.playerColor.maxColorComponent < 0.02f ? Color.white : me.playerColor;
        color.a = 0.5f;
        material.color = color;
        foreach (Renderer skin in skins)
            if (skin != null) skin.sharedMaterial = material;
    }

    private static void Make()
    {
        VRRig me = Game.Me;
        var holder = new GameObject("Chud ghost holder");
        holder.SetActive(false);
        Copying = true;
        try { ghost = Object.Instantiate(me, me.transform.position, me.transform.rotation, holder.transform); }
        finally { Copying = false; }

        ghost.name = "Chud ghost";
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

        // Cosmetics and anything you hold belong to the real gorilla.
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

    // The copy must never run the start-up code of a real player.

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
