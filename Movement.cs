using System.Linq;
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

    public static IEnumerable<Item> Items()
    {
        yield return new Fly();
        yield return new StickFly();
        yield return new KeyboardFly();
        yield return new SpeedBoost();
        yield return new NoGravity();
        yield return new Noclip();
        yield return new Platforms();
        yield return new Choice
        {
            Name = "Platform Type", Tip = "Changes the kind of platform you make", Options = new[] { "Flat", "Sticky" },
            Changed = i => Platforms.Sticky = i == 1
        };
        yield return new Pull();
        yield return new TeleportGun();
        yield return new Command { Name = "Teleport to Stump", Tip = "Teleports you to stump", Run = () => Game.TeleportTo(new Vector3(-66.871f, 12.086f, -82.637f)) };
        yield return new GroundSlam();
        yield return new WallWalk();
        yield return new HandLead();
        yield return new LongArms();
        yield return Numbers("Arm Length", "Changes how long Long Arms makes your arms", 1, v => LongArms.Amount = v, 1.08f, 1.15f, 1.25f, 1.4f, 1.6f);
        yield return new Resize();
        yield return new Thrusters();
        yield return new Throw();
        yield return new WebShooters();
        yield return new Ragdoll();
        yield return new Command { Name = "Set Checkpoint", Tip = "Sets a checkpoint where you are", Run = Checkpoint.Set };
        yield return new Command { Name = "Go to Checkpoint", Tip = "Teleports you to your checkpoint", Run = Checkpoint.Go };
        yield return new Command { Name = "Clear Checkpoint", Tip = "Removes your checkpoint", Run = Checkpoint.Clear };
    }

    public static Choice Numbers(string name, string tip, int start, System.Action<float> changed, params float[] values) => new()
    {
        Name = name, Tip = tip, Default = start,
        Options = System.Array.ConvertAll(values, v => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)),
        Changed = i => changed(values[i])
    };

    public static Choice Named(string name, string tip, int start, System.Action<float> changed, params (string Name, float Value)[] options) => new()
    {
        Name = name, Tip = tip, Default = start, Options = System.Array.ConvertAll(options, o => o.Name), Changed = i => changed(options[i].Value)
    };

    public static Choice In(this Choice choice, string unit)
    {
        choice.Options = System.Array.ConvertAll(choice.Options, o => o + unit);
        return choice;
    }
}

internal sealed class Fly : Mod
{
    public Fly() { Name = "Fly"; Tip = "Hold B to fly"; Group = "fly"; }

    public override void Tick()
    {
        if (Controls.Aim.Secondary)
        {
            Gravity.Set(this, () => Vector3.zero);
            Game.MoveBy(Game.Head.forward * Movement.FlySpeed * Game.Scale * Time.deltaTime);
        }
        else Gravity.Clear(this);
    }

    public override void Disable() => Gravity.Clear(this);
}

internal sealed class StickFly : Mod
{
    public StickFly() { Name = "Joystick Fly"; Tip = "Fly with your joysticks"; Group = "fly"; }

    public override void Enable() => Gravity.Set(this, () => Vector3.zero);

    public override void Tick()
    {
        Vector2 move = Controls.Left.Stick;
        float rise = Controls.Right.Stick.y;
        if (move.magnitude < 0.12f) move = Vector2.zero;
        if (Mathf.Abs(rise) < 0.12f) rise = 0f;
        Vector3 forward = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(Game.Head.right, Vector3.up).normalized;
        Game.MoveBy((forward * move.y + right * move.x + Vector3.up * rise).normalized * Movement.FlySpeed * Game.Scale * Time.deltaTime);
    }

    public override void Disable() => Gravity.Clear(this);
}

internal sealed class KeyboardFly : Mod
{
    public static float Sense = 1.25f;
    public static bool FreeMouse;
    private float yaw, pitch;
    private bool wasLooking;

    public KeyboardFly() { Name = "WASD Fly"; Tip = "Fly with your keyboard and mouse"; Group = "fly"; }

    public override void Enable() => Gravity.Set(this, () => Vector3.zero);

    public override void Tick()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keys == null || mouse == null || MenuHost.Typing) return;

        float Axis(bool plus, bool minus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);
        Vector3 forward = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(Game.Head.right, Vector3.up).normalized;
        Vector3 move = forward * Axis(keys.wKey.isPressed, keys.sKey.isPressed)
                       + right * Axis(keys.dKey.isPressed, keys.aKey.isPressed)
                       + Vector3.up * Axis(keys.spaceKey.isPressed, keys.ctrlKey.isPressed);
        Game.MoveBy(move.normalized * Movement.FlySpeed * Game.Scale * Time.deltaTime);

        Transform neck = Controls.Right.Controller.parent;
        bool looking = neck != null && mouse.rightButton.isPressed && !MenuHost.IsOpen;
        Lock(looking && !FreeMouse);
        bool started = looking && !wasLooking;
        wasLooking = looking;
        if (!looking) return;
        if (started)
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
        wasLooking = false;
    }
}

internal sealed class SpeedBoost : Mod
{
    private static readonly float[] Speeds = { 7.5f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f };
    private static readonly float[] Pushes = { 1.1f, 1.5f, 1.6f, 1.7f, 1.8f, 1.9f, 2f, 2.15f, 2.3f, 2.45f };

    private const float Limit = 1.9f;

    public static int Level = 1;
    private static bool active;

    public SpeedBoost() { Name = "Speed Boost"; Tip = "Makes you faster"; }

    public override void Enable() => active = true;

    public override void Disable() => active = false;

    public static void Apply()
    {
        if (!active) return;
        GorillaGameManager mode = GorillaGameManager.instance;
        Game.Player.maxJumpSpeed = mode == null ? Speeds[Level] : Mathf.Min(Speeds[Level], mode.fastJumpLimit * Limit);
        Game.Player.jumpMultiplier = mode == null ? Pushes[Level] : Mathf.Min(Pushes[Level], mode.fastJumpMultiplier * Limit);
        Vector3 speed = Game.Body.linearVelocity;
        if (Game.Player.BodyOnGround && speed.y > 0f) Game.Body.linearVelocity = new Vector3(speed.x, 0f, speed.z);
    }
}

internal sealed class LongArms : Mod
{
    public static float Amount = 1.15f;

    public LongArms() { Name = "Long Arms"; Tip = "Makes your arms longer"; }

    public override void Tick() => Game.Player.transform.localScale = Vector3.one * Amount;

    public override void Disable() => Game.Player.transform.localScale = Vector3.one;
}

internal sealed class Resize : Mod
{
    private const float Smallest = 0.1f, Biggest = 4f, Speed = 1.2f;
    private static float size = 1f;
    private bool rest;

    public Resize() { Name = "Size Changer"; Tip = "Hold left trigger to shrink and right trigger to grow"; }

    public override void Enable() => size = 1f;

    public override void Disable() => size = 1f;

    public override void Tick()
    {
        if (!Controls.IsVr) return;
        bool shrink = Controls.Left.Trigger && !Controls.Left.Grip, grow = Controls.Right.Trigger && !Controls.Right.Grip;
        if (shrink == grow)
        {
            rest &= shrink;
            return;
        }
        if (rest) return;
        float next = Mathf.Clamp(size * Mathf.Exp((grow ? Speed : -Speed) * Time.deltaTime), Smallest, Biggest);
        rest = (size - 1f) * (next - 1f) < 0f;
        size = rest ? 1f : next;
    }

    [HarmonyPatch(typeof(GTPlayer), "SetScaleMultiplier")]
    private static class Keep
    {
        private static void Prefix(ref float __0)
        {
            if (size != 1f) __0 = size;
        }
    }
}

internal sealed class Platforms : Mod
{
    public const int Alone = 3;
    public static bool Sticky;
    private GameObject left, right;

    public Platforms() { Name = "Platforms"; Tip = "Hold grip to make platforms"; }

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
        if (platform == null) platform = Make(hand);
        int layer = Noclip.Through ? Alone : 0;
        if (platform.layer == layer) return platform;
        platform.layer = layer;
        foreach (Collider part in platform.GetComponentsInChildren<Collider>()) part.gameObject.layer = layer;
        return platform;
    }

    private static GameObject Make(Hand hand)
    {
        var root = new GameObject("Platform");
        root.transform.SetPositionAndRotation(hand.Controller.position, hand.Controller.rotation);
        root.transform.localScale = Vector3.one * Game.Scale;
        Slab(root, new Vector3(0f, -0.02f, 0f), new Vector3(0.025f, 0.28f, 0.38f), true);
        if (!Sticky) return root;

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
        var slab = new GameObject("Slab");
        slab.transform.SetParent(root.transform, false);
        slab.transform.localPosition = at;
        slab.transform.localScale = size;
        slab.AddComponent<BoxCollider>();
        slab.AddComponent<GorillaSurfaceOverride>().overrideIndex = 0;
        if (!visible) return;
        GameObject look = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(look.GetComponent<Collider>());
        look.transform.SetParent(slab.transform, false);
        look.GetComponent<Renderer>().sharedMaterial = Draw.Material(Theme.Current.Accent);
    }
}

internal sealed class Noclip : Mod
{
    public static bool Through { get; private set; }

    private LayerMask solid, excluded;

    public Noclip() { Name = "Noclip"; Tip = "Hold B to go through walls"; }

    public override void Tick() => Set(Controls.Aim.Secondary && !Ragdoll.Active);

    public override void Disable() => Set(false);

    private void Set(bool on)
    {
        if (on == Through) return;
        Through = on;
        if (on)
        {
            solid = Game.Player.locomotionEnabledLayers;
            excluded = Game.Body.excludeLayers;
            Game.Body.excludeLayers = excluded | solid;
            Game.Player.locomotionEnabledLayers = 1 << Platforms.Alone;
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

    public Pull() { Name = "Pull Mod"; Tip = "Hold grip to pull yourself forward"; }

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
            Game.Player.transform.position += speed / Mathf.Max(Game.Player.maxJumpSpeed, 1f) * Amount;
        }
        touched = touching;
    }
}

internal sealed class WallWalk : Mod
{
    private static readonly AccessTools.FieldRef<GTPlayer, RaycastHit> LastTouch =
        AccessTools.FieldRefAccess<GTPlayer, RaycastHit>("lastHitInfoHand");

    public static bool Active { get; private set; }

    private Quaternion tilt = Quaternion.identity, target = Quaternion.identity;

    public WallWalk() { Name = "Spider monke"; Tip = "Lets you walk on walls"; }

    public override void Enable()
    {
        Active = true;
        tilt = target = GTPlayerTransform.BodyRotation;
        Gravity.Set(this, () => tilt * Physics.gravity);
    }

    public override void Tick()
    {
        if (Game.Player.IsHandTouching(true) || Game.Player.IsHandTouching(false))
        {
            Vector3 normal = LastTouch(Game.Player).normal;
            if (normal.sqrMagnitude > 0.5f) target = Quaternion.FromToRotation(tilt * Vector3.up, normal) * tilt;
        }

        tilt = Quaternion.Slerp(tilt, target, 1f - Mathf.Exp(-5f * Time.deltaTime));
        GTPlayerTransform.ApplyRotationOverride(tilt, Time.frameCount);
    }

    public override void Disable()
    {
        Active = false;
        Gravity.Clear(this);
        Vector3 forward = Vector3.ProjectOnPlane(tilt * Vector3.forward, Vector3.up);
        Quaternion upright = Quaternion.LookRotation(forward.sqrMagnitude > 0.01f ? forward : Vector3.forward, Vector3.up);
        GTPlayerTransform.ApplyRotationOverride(upright, Time.frameCount);
    }
}

internal sealed class NoGravity : Mod
{
    public NoGravity() { Name = "No Gravity"; Tip = "Makes you float in place"; }

    public override void Enable() => Gravity.Set(this, () =>
    {
        Game.Body.linearVelocity = Vector3.zero;
        return Vector3.zero;
    });

    public override void Disable() => Gravity.Clear(this);
}

internal sealed class Thrusters : Mod
{
    public Thrusters() { Name = "Thrusters"; Tip = "Hold grip to boost from your hands"; }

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

internal sealed class Throw : Mod
{
    private const float Strength = 8f, Jump = 0.5f;
    private Vector3 left, right;

    public Throw() { Name = "Throw"; Tip = "Hold grip and swing your hands to throw yourself"; }

    public override void Enable()
    {
        left = Controls.Left.Controller.localPosition;
        right = Controls.Right.Controller.localPosition;
    }

    public override void Tick()
    {
        Swing(Controls.Left, ref left);
        Swing(Controls.Right, ref right);
    }

    private static void Swing(Hand hand, ref Vector3 last)
    {
        Vector3 now = hand.Controller.localPosition, moved = now - last;
        last = now;
        if (!hand.Grip || moved.magnitude > Jump || Game.Player.IsHandTouching(hand.IsLeft)) return;
        Game.Body.linearVelocity -= hand.Controller.parent.TransformVector(moved) * Strength;
    }
}

internal sealed class GroundSlam : Mod
{
    private AudioClip jump, land;
    private bool ready, falling;

    public GroundSlam() { Name = "Minos Prime"; Tip = "Press B to launch up and A to slam"; }

    public override void Enable()
    {
        if (jump == null) Soundboard.LoadOwn("CRUSH !.mp3", c => jump = c);
        if (land == null) Soundboard.LoadOwn("slam sound.mp3", c => land = c);
    }

    public override void Tick()
    {
        if (Controls.Aim.SecondaryDown && !Ragdoll.Active)
        {
            Vector3 speed = Game.Body.linearVelocity;
            Game.Body.linearVelocity = new Vector3(speed.x, 20f * Game.Scale, speed.z);
            ready = true;
            falling = false;
            Soundboard.Play(jump, true);
        }
        else if (Controls.Aim.PrimaryDown && ready)
        {
            Game.Body.linearVelocity = Game.Head.forward * 35f * Game.Scale;
            ready = false;
            falling = true;
        }
        else if (ready && Game.Body.linearVelocity.magnitude < 5f * Game.Scale && (Game.Player.BodyOnGround || Game.Player.IsHandTouching(true) || Game.Player.IsHandTouching(false))) ready = false;
        else if (falling && Game.Body.linearVelocity.magnitude < 5f * Game.Scale)
        {
            falling = false;
            Soundboard.Play(land, true);
        }
    }

    public override void Disable() => ready = falling = false;
}

internal sealed class TeleportGun : Gun
{
    public TeleportGun() { Name = "TP Gun"; Tip = "Teleports you where you shoot"; Remembered = true; Players = false; }

    protected override void Fire(VRRig rig)
    {
        if (Hit) Game.TeleportTo(Point + Vector3.up * 0.6f * Game.Scale);
    }
}
