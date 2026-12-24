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

    /// <summary>The visible gorilla hand.</summary>
    public Transform Palm => IsLeft ? Game.Tagger.leftHandTransform : Game.Tagger.rightHandTransform;

    /// <summary>The raw controller.</summary>
    public Transform Controller => Game.Player.GetControllerTransform(IsLeft);

    /// <summary>Where the hand points.</summary>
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

/// <summary>
/// Input by role, not by side: <see cref="Aim"/> presses the menu and fires guns, <see cref="Off"/> wears the menu.
/// Swapping the menu hand swaps both, so no mod has to care which hand is which.
/// </summary>
internal static class Controls
{
    public static readonly Hand Left = new() { IsLeft = true };
    public static readonly Hand Right = new();

    public static bool MenuOnRight;
    public static bool MouseGuns = true;
    public static Hand Aim => MenuOnRight ? Left : Right;
    public static Hand Off => MenuOnRight ? Right : Left;

    public static bool IsVr { get; private set; }
    public static bool MenuButton { get; private set; }

    /// <summary>Q, which opens the menu on the computer's screen, headset or not.</summary>
    public static bool ScreenButton { get; private set; }

    private static Camera flatCamera;

    /// <summary>The camera behind the picture on the computer's screen.</summary>
    public static Camera FlatCamera
    {
        get
        {
            // The game turns it on a while after starting, so its stand-in is never remembered.
            if (flatCamera == null) flatCamera = Game.Tagger.thirdPersonCamera.GetComponentInChildren<Camera>();
            return flatCamera != null && flatCamera.isActiveAndEnabled ? flatCamera : Camera.main;
        }
    }

    public static void Poll()
    {
        IsVr = XRSettings.isDeviceActive;
        ControllerInputPoller p = ControllerInputPoller.instance;
        Left.Set(p.leftGrab, p.leftControllerIndexFloat > 0.7f, p.leftControllerPrimaryButton, p.leftControllerSecondaryButton, p.leftControllerPrimary2DAxis);
        Right.Set(p.rightGrab, p.rightControllerIndexFloat > 0.7f, p.rightControllerPrimaryButton, p.rightControllerSecondaryButton, p.rightControllerPrimary2DAxis);

        Keyboard keys = Keyboard.current;
        ScreenButton = keys != null && keys.qKey.isPressed;
        MenuButton = ScreenButton || IsVr && Off.Secondary;
        if (IsVr) return;

        Mouse mouse = Mouse.current;
        if (keys == null || mouse == null) return;

        // Flat-screen stand-ins: right mouse aims, left mouse fires, G and F are the two face buttons.
        bool guns = MouseGuns && !UI.MenuHost.IsOpen;
        Aim.Set(guns && mouse.rightButton.isPressed, guns && mouse.leftButton.isPressed,
            keys.gKey.isPressed, keys.fKey.isPressed, Vector2.zero);
    }

    public static Ray AimRay()
    {
        if (IsVr || FlatCamera == null || Mouse.current == null) return new Ray(Aim.Palm.position, Aim.Pointing);
        Vector3 origin = Aim.Palm.position;
        Ray look = FlatCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Vector3 target = Physics.Raycast(look, out RaycastHit hit, 500f, AimMask) ? hit.point : look.GetPoint(100f);
        return new Ray(origin, target - origin);
    }

    private static int aimMask;

    /// <summary>Solid things and players; none of the game's invisible trigger volumes.</summary>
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
