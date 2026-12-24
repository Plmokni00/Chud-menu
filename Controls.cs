using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Chud.Core;

internal sealed class Hand
{
    public bool IsLeft;
    public bool Grip, Trigger, Primary, Secondary;
    public bool TriggerDown, PrimaryDown, SecondaryDown;
    public Vector2 Stick;

    public Transform Palm => IsLeft ? Game.Tagger.leftHandTransform : Game.Tagger.rightHandTransform;

    public Transform Controller => Game.Player.GetControllerTransform(IsLeft);

    public Vector3 Pointing => -Palm.up;

    public void Set(bool grip, bool trigger, bool primary, bool secondary, Vector2 stick)
    {
        TriggerDown = trigger && !Trigger;
        PrimaryDown = primary && !Primary;
        SecondaryDown = secondary && !Secondary;
        Grip = grip;
        Trigger = trigger;
        Primary = primary;
        Secondary = secondary;
        Stick = stick;
    }
}

internal static class Controls
{
    public static readonly Hand Left = new() { IsLeft = true };
    public static readonly Hand Right = new();

    public static bool MenuOnRight;
    public static bool MouseGuns = true;
    public static Hand Aim => MenuOnRight ? Left : Right;
    public static Hand Off => MenuOnRight ? Right : Left;

    public static bool IsVr { get; private set; }
    public static bool HandButton { get; private set; }

    public static bool ScreenButton { get; private set; }

    private static Camera flatCamera;

    public static Camera FlatCamera
    {
        get
        {
            if (flatCamera == null) flatCamera = Game.Tagger.thirdPersonCamera.GetComponentInChildren<Camera>();
            return flatCamera != null && flatCamera.isActiveAndEnabled ? flatCamera : Camera.main;
        }
    }

    public static void Poll()
    {
        IsVr = XRSettings.isDeviceActive;
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        ScreenButton = keys != null && keys.qKey.isPressed;
        if (IsVr || keys == null || mouse == null)
        {
            ControllerInputPoller p = ControllerInputPoller.instance;
            Left.Set(p.leftGrab, p.leftControllerIndexFloat > 0.7f, p.leftControllerPrimaryButton, p.leftControllerSecondaryButton, p.leftControllerPrimary2DAxis);
            Right.Set(p.rightGrab, p.rightControllerIndexFloat > 0.7f, p.rightControllerPrimaryButton, p.rightControllerSecondaryButton, p.rightControllerPrimary2DAxis);
            HandButton = IsVr && Off.Secondary;
            return;
        }

        HandButton = false;
        bool typing = UI.MenuHost.Typing;
        bool guns = MouseGuns && !UI.MenuHost.IsOpen;
        Aim.Set(guns && mouse.rightButton.isPressed, guns && mouse.leftButton.isPressed,
            !typing && keys.gKey.isPressed, !typing && keys.fKey.isPressed, Vector2.zero);
        Off.Set(false, false, !typing && keys.tKey.isPressed, false, Vector2.zero);
    }

    public static Ray MouseRay => Cursor.lockState == CursorLockMode.Locked
        ? FlatCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
        : FlatCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

    public static bool UsesScreen => !IsVr && FlatCamera != null && Mouse.current != null;

    public static Ray Sight
    {
        get
        {
            Ray look = MouseRay;
            look.origin = look.GetPoint(Mathf.Max(0f, Vector3.Dot(Game.Head.position - look.origin, look.direction)));
            return look;
        }
    }

    public static Ray AimRay(Hand hand)
    {
        if (!UsesScreen) return new Ray(hand.Palm.position, hand.Pointing);
        Vector3 origin = hand.Palm.position;
        Ray look = Sight;
        Vector3 target = Physics.Raycast(look, out RaycastHit hit, 500f, AimMask) ? hit.point : look.GetPoint(100f);
        return new Ray(origin, target - origin);
    }

    private static int aimMask;

    public static int AimMask
    {
        get
        {
            if (aimMask == 0)
            {
                aimMask = ~LayerMask.GetMask("TransparentFX", "Ignore Raycast", "Zone", "Gorilla Trigger",
                    "Gorilla Boundary", "GorillaCosmetics", "GorillaParticle");
            }
            return aimMask;
        }
    }
}
