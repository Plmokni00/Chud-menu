using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chud.Mods;

internal static class Movement
{
    public static float FlySpeed = 8f;

    private static Vector3? checkpoint;

    public static IEnumerable<Item> Items()
    {
        yield return new Fly();
        yield return new StickFly();
        yield return new KeyboardFly();
        yield return Numbers("Fly Speed", "For every kind of flying", 6, v => FlySpeed = v, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f, 17f, 18f, 19f, 20f, 35f, 60f);
        yield return Numbers("WASD Sense", "Mouse speed for WASD Fly", 4, v => KeyboardFly.Sense = v, 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 2.75f, 3f);
        yield return Safety.Switch("No Mouse Lock", "WASD Fly leaves your mouse free while you look around", false, on => KeyboardFly.FreeMouse = on);
        yield return new SpeedBoost();
        yield return new Choice
        {
            Name = "Speed Boost Settings", Tip = "The high ones get you reported in public rooms", Default = 1,
            Options = new[] { "Normal", "Slightly Fast", "Fast", "Faster", "Much Faster", "Very Fast", "Extremely Fast", "Incredibly Fast", "Unbelievably Fast", "Maximum" },
            Changed = i => SpeedBoost.Level = i
        };
        yield return new Choice
        {
            Name = "Gravity", Tip = "How hard you get pulled down. None holds you still in the air.",
            Options = new[] { "Normal", "Moon", "None", "Heavy", "Up" }, Changed = SetGravity
        };
        yield return new LongArms();
        yield return Numbers("Arm Length", "How much Long Arms adds", 1, v => LongArms.Amount = v, 1.08f, 1.15f, 1.25f, 1.4f, 1.6f);
        yield return new Platforms();
        yield return new Choice
        {
            Name = "Platform Type", Tip = "Sticky ones hold your hand in place", Options = new[] { "Flat", "Sticky" },
            Changed = i => Platforms.Sticky = i == 1
        };
        yield return new Noclip();
        yield return new Pull();
        yield return Named("Pull Power", "How far each Pull Mod step goes", 2, v => Pull.Amount = v,
            ("Slightly Weak", 0.15f), ("Normal", 0.25f), ("Slightly Strong", 0.4f), ("Strong", 0.5f), ("Stronger", 0.75f),
            ("Much Stronger", 1f), ("Very Strong", 1.5f), ("Extremely Strong", 2f), ("Maximum", 2.5f));
        yield return new HandLead();
        yield return Named("Controller Predictions Settings", "How far ahead your hands go", 0, v => HandLead.Amount = v,
            ("Low", 0.00625f), ("Normal", 0.0125f), ("High", 0.025f), ("Extreme", 0.05f));
        yield return new WallWalk();
        yield return new Thrusters();
        yield return new Grapple();
        yield return new GroundSlam();
        yield return new TeleportGun();
        yield return new Command { Name = "Set Checkpoint", Tip = "Remembers where you are standing", Run = SaveCheckpoint };
        yield return new Command { Name = "Go to Checkpoint", Tip = "Takes you back to it", Run = GoToCheckpoint };
        yield return new Command { Name = "Teleport to Stump", Tip = "Takes you to the tree house in Forest", Run = () => Game.TeleportTo(new Vector3(-66.871f, 12.086f, -82.637f)) };
    }

    /// <summary>A setting whose options are plain numbers.</summary>
    public static Choice Numbers(string name, string tip, int start, System.Action<float> changed, params float[] values) => new()
    {
        Name = name, Tip = tip, Default = start,
        Options = System.Array.ConvertAll(values, v => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)),
        Changed = i => changed(values[i])
    };

    /// <summary>A setting whose options are numbers with a name.</summary>
    public static Choice Named(string name, string tip, int start, System.Action<float> changed, params (string Name, float Value)[] options) => new()
    {
        Name = name, Tip = tip, Default = start, Options = System.Array.ConvertAll(options, o => o.Name), Changed = i => changed(options[i].Value)
    };

    /// <summary>Puts a unit behind every option.</summary>
    public static Choice In(this Choice choice, string unit)
    {
        choice.Options = System.Array.ConvertAll(choice.Options, o => o + unit);
        return choice;
    }

    private static readonly object GravityOwner = new();

    private static void SetGravity(int index)
    {
        if (index == 0) { Gravity.Clear(GravityOwner); return; }
        float factor = index switch { 1 => 0.3f, 2 => 0f, 3 => 2f, _ => -0.5f };
        Gravity.Set(GravityOwner, () =>
        {
            if (factor == 0f) Game.Body.linearVelocity = Vector3.zero;
            return Physics.gravity * factor;
        });
    }

    private static void SaveCheckpoint()
    {
        checkpoint = Game.Player.bodyCollider.transform.position;
        Toasts.Show("Checkpoint set", null, Tone.Done);
    }

    private static void GoToCheckpoint()
    {
        if (checkpoint == null) Toasts.Show("No checkpoint yet", "Set one first", Tone.Warn);
        else Game.TeleportTo(checkpoint.Value);
    }
}

internal sealed class Fly : Mod
{
    public Fly() { Name = "Fly"; Tip = "Hold B to fly where you look"; Group = "fly"; }

    public override void Tick()
    {
        if (Controls.Aim.Secondary)
        {
            Gravity.Set(this, () => Vector3.zero);
            Game.MoveBy(Game.Head.forward * Movement.FlySpeed * Time.deltaTime);
        }
        else Gravity.Clear(this);
    }

    public override void Disable() => Gravity.Clear(this);
}

internal sealed class StickFly : Mod
{
    public StickFly() { Name = "Joystick Fly"; Tip = "Left stick moves, right stick goes up and down"; Group = "fly"; }

    public override void Enable() => Gravity.Set(this, () => Vector3.zero);

    public override void Tick()
    {
        Vector2 move = Controls.Left.Stick;
        float rise = Controls.Right.Stick.y;
        if (move.magnitude < 0.12f) move = Vector2.zero;
        if (Mathf.Abs(rise) < 0.12f) rise = 0f;
        Vector3 forward = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(Game.Head.right, Vector3.up).normalized;
        // Always called, so letting go of the sticks hovers in place.
        Game.MoveBy((forward * move.y + right * move.x + Vector3.up * rise).normalized * Movement.FlySpeed * Time.deltaTime);
    }

    public override void Disable() => Gravity.Clear(this);
}

internal sealed class KeyboardFly : Mod
{
    public static float Sense = 1.25f;
    public static bool FreeMouse;
    private float yaw, pitch;

    public KeyboardFly() { Name = "WASD Fly"; Tip = "WASD, Space and Ctrl. Hold right mouse to look."; Group = "fly"; }

    public override void Enable() => Gravity.Set(this, () => Vector3.zero);

    public override void Tick()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keys == null || mouse == null) return;

        float Axis(bool plus, bool minus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
        Vector3 forward = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(Game.Head.right, Vector3.up).normalized;
        Vector3 move = forward * Axis(keys.wKey.isPressed, keys.sKey.isPressed)
                       + right * Axis(keys.dKey.isPressed, keys.aKey.isPressed)
                       + Vector3.up * Axis(keys.spaceKey.isPressed, keys.ctrlKey.isPressed);
        Game.MoveBy(move.normalized * Movement.FlySpeed * Time.deltaTime);

        Transform neck = Controls.Right.Controller.parent;
        bool looking = neck != null && mouse.rightButton.isPressed && !MenuHost.IsOpen;
        Lock(looking && !FreeMouse);
        if (!looking) return;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            Vector3 now = neck.eulerAngles;
            yaw = now.y;
            pitch = now.x > 180f ? now.x - 360f : now.x;
        }

        Vector2 turn = mouse.delta.ReadValue() * Sense * 0.15f;
        yaw += turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -89f, 89f);
        neck.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private static void Lock(bool on)
    {
        if (on == (Cursor.lockState == CursorLockMode.Locked)) return;
        Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !on;
    }

    public override void Disable()
    {
        Gravity.Clear(this);
        Lock(false);
    }
}

internal sealed class SpeedBoost : Mod
{
    private static readonly float[] Speeds = { 7.5f, 8f, 9f, 12f, 15f, 20f, 30f, 50f, 100f, 200f };
    private static readonly float[] Pushes = { 1.1f, 1.5f, 2f, 2.5f, 3f, 4f, 5f, 6f, 8f, 10f };

    public static int Level = 1;
    private static bool active;

    public SpeedBoost() { Name = "Speed Boost"; Tip = "Every push throws you further"; }

    public override void Enable() => active = true;

    public override void Disable() => active = false;

    /// <summary>The game writes both numbers fresh every frame, so this runs straight after and never stacks up.</summary>
    public static void Apply()
    {
        if (!active) return;
        Game.Player.maxJumpSpeed = Speeds[Level];
        Game.Player.jumpMultiplier = Pushes[Level];
        // Keeps you from bouncing off the ground at high speeds.
        Vector3 speed = Game.Body.linearVelocity;
        if (Game.Player.BodyOnGround && speed.y > 0f) Game.Body.linearVelocity = new Vector3(speed.x, 0f, speed.z);
    }
}

internal sealed class LongArms : Mod
{
    public static float Amount = 1.15f;

    public LongArms() { Name = "Long Arms"; Tip = "Your real arm movements reach further"; }

    public override void Tick() => Game.Player.transform.localScale = Vector3.one * Amount;

    public override void Disable() => Game.Player.transform.localScale = Vector3.one;
}

internal sealed class Platforms : Mod
{
    public static bool Sticky;
    private GameObject left, right;

    public Platforms() { Name = "Platforms"; Tip = "Hold grip to make one under that hand"; }

    public override void Tick()
    {
        left = Hold(Controls.Left, left);
        right = Hold(Controls.Right, right);
    }

    public override void Disable()
    {
        if (left != null) Object.Destroy(left);
        if (right != null) Object.Destroy(right);
        left = right = null;
    }

    private static GameObject Hold(Hand hand, GameObject platform)
    {
        if (!hand.Grip)
        {
            if (platform != null) Object.Destroy(platform);
            return null;
        }
        return platform != null ? platform : Make(hand);
    }

    private static GameObject Make(Hand hand)
    {
        var root = new GameObject("Chud platform");
        root.transform.SetPositionAndRotation(hand.Controller.position, hand.Controller.rotation);
        root.transform.localScale = Vector3.one * Game.Scale;
        Slab(root, new Vector3(0f, -0.02f, 0f), new Vector3(0.025f, 0.28f, 0.38f), true);
        if (!Sticky) return root;

        // Six unseen walls close around the hand, so it cannot slide off in any direction.
        const float gap = 0.1f, thick = 0.03f, side = gap * 2f + thick;
        for (int axis = 0; axis < 3; axis++)
        {
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 at = Vector3.zero, size = Vector3.one * side;
                at[axis] = sign * gap;
                size[axis] = thick;
                Slab(root, at, size, false);
            }
        }
        return root;
    }

    private static void Slab(GameObject root, Vector3 at, Vector3 size, bool visible)
    {
        GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.transform.SetParent(root.transform, false);
        slab.transform.localPosition = at;
        slab.transform.localScale = size;
        slab.AddComponent<GorillaSurfaceOverride>().overrideIndex = 0;
        if (visible) slab.GetComponent<Renderer>().sharedMaterial = Draw.Material(Theme.Current.Accent);
        else slab.GetComponent<Renderer>().enabled = false;
    }
}

internal sealed class Noclip : Mod
{
    private LayerMask solid, excluded;
    private bool through;

    public Noclip() { Name = "Noclip"; Tip = "Hold B to pass through walls. With Fly on you fly through them."; }

    public override void Tick() => Set(Controls.Aim.Secondary);

    public override void Disable() => Set(false);

    private void Set(bool on)
    {
        if (on == through) return;
        through = on;
        if (on)
        {
            solid = Game.Player.locomotionEnabledLayers;
            excluded = Game.Body.excludeLayers;
            // Only what you can stand on: trigger zones keep working, so maps still load as you pass.
            Game.Body.excludeLayers = excluded | solid;
            Game.Player.locomotionEnabledLayers = 0;
        }
        else
        {
            Game.Player.locomotionEnabledLayers = solid;
            Game.Body.excludeLayers = excluded;
        }
    }
}

internal sealed class Pull : Mod
{
    public static float Amount = 0.4f;
    private bool leftTouched, rightTouched;

    public Pull() { Name = "Pull Mod"; Tip = "Hold grip while running for longer strides"; }

    public override void Tick()
    {
        Step(Controls.Left, ref leftTouched);
        Step(Controls.Right, ref rightTouched);
    }

    private static void Step(Hand hand, ref bool touched)
    {
        bool touching = Game.Player.IsHandTouching(hand.IsLeft);
        if (hand.Grip && touched && !touching)
        {
            Vector3 speed = Game.Body.linearVelocity;
            speed.y = 0f;
            Game.Player.transform.position += speed / Mathf.Max(Game.Player.maxJumpSpeed, 1f) * Amount * Game.Scale;
        }
        touched = touching;
    }
}

internal sealed class WallWalk : Mod
{
    private static readonly AccessTools.FieldRef<GTPlayer, RaycastHit> LastTouch =
        AccessTools.FieldRefAccess<GTPlayer, RaycastHit>("lastHitInfoHand");

    private Quaternion tilt = Quaternion.identity, target = Quaternion.identity;

    public WallWalk() { Name = "Spider monke"; Tip = "Whatever you touch becomes the floor"; }

    public override void Enable()
    {
        tilt = target = GTPlayerTransform.BodyRotation;
        Gravity.Set(this, () => tilt * Physics.gravity);
    }

    public override void Tick()
    {
        if (Game.Player.IsHandTouching(true) || Game.Player.IsHandTouching(false))
        {
            Vector3 normal = LastTouch(Game.Player).normal;
            // Turning from the current pose keeps the view from spinning when the surface changes.
            if (normal.sqrMagnitude > 0.5f) target = Quaternion.FromToRotation(tilt * Vector3.up, normal) * tilt;
        }

        tilt = Quaternion.Slerp(tilt, target, 1f - Mathf.Exp(-5f * Time.deltaTime));
        GTPlayerTransform.ApplyRotationOverride(tilt, Time.frameCount);
    }

    public override void Disable()
    {
        Gravity.Clear(this);
        Vector3 forward = Vector3.ProjectOnPlane(tilt * Vector3.forward, Vector3.up);
        Quaternion upright = Quaternion.LookRotation(forward.sqrMagnitude > 0.01f ? forward : Vector3.forward, Vector3.up);
        GTPlayerTransform.ApplyRotationOverride(upright, Time.frameCount);
    }
}

internal sealed class Thrusters : Mod
{
    public Thrusters() { Name = "Thrusters"; Tip = "Hold grip to be pushed away from that palm"; }

    public override void Tick()
    {
        Push(Controls.Left, Vector3.right);
        Push(Controls.Right, Vector3.left);
    }

    private static void Push(Hand hand, Vector3 palm)
    {
        if (!hand.Grip) return;
        Game.Player.AddForce(-(hand.Controller.rotation * palm) * 18f * Game.Scale * Time.deltaTime, ForceMode.VelocityChange);
        Game.Tagger.StartVibration(hand.IsLeft, 0.12f, Time.deltaTime);
    }
}

internal sealed class Grapple : Gun
{
    private Vector3? hook;

    public Grapple() { Name = "Grapple Gun"; Tip = "Grip to aim, hold trigger to be reeled in"; Remembered = true; }

    protected override void Fire(VRRig rig) => hook = Hit ? Point : null;

    public override void Tick()
    {
        base.Tick();
        if (!Aiming || !Controls.Aim.Trigger) { hook = null; return; }
        if (hook == null) return;
        Vector3 to = hook.Value - Controls.Aim.Palm.position;
        if (to.magnitude < 1f) return;
        Game.Player.AddForce(to.normalized * 26f * Game.Scale * Time.deltaTime, ForceMode.VelocityChange);
    }
}

internal sealed class GroundSlam : Mod
{
    private const string Files = "https://raw.githubusercontent.com/Plmokni00/Chud-menu-files/main/";
    private AudioClip jump, land;
    private bool ready, falling;

    public GroundSlam() { Name = "Minos Prime"; Tip = "B launches you up, then A slams you where you look"; }

    public override void Enable()
    {
        if (jump == null) Soundboard.Load(Files + "CRUSH%20!.mp3", c => jump = c);
        if (land == null) Soundboard.Load(Files + "slam%20sound.mp3", c => land = c);
    }

    public override void Tick()
    {
        if (Controls.Aim.SecondaryDown)
        {
            Vector3 speed = Game.Body.linearVelocity;
            Game.Body.linearVelocity = new Vector3(speed.x, 20f, speed.z);
            ready = true;
            falling = false;
            Soundboard.Play(jump, true);
        }
        else if (Controls.Aim.PrimaryDown && ready)
        {
            Game.Body.linearVelocity = Game.Head.forward * 35f;
            ready = false;
            falling = true;
        }
        else if (falling && Game.Body.linearVelocity.magnitude < 5f)
        {
            falling = false;
            Soundboard.Play(land, true);
        }
    }

    public override void Disable() => ready = falling = false;
}

internal sealed class TeleportGun : Gun
{
    public TeleportGun() { Name = "TP Gun"; Tip = "Grip to aim, trigger to go there"; Remembered = true; }

    protected override void Fire(VRRig rig)
    {
        if (Hit) Game.TeleportTo(Point + Vector3.up * 0.6f * Game.Scale);
    }
}
