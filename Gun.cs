using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

/// <summary>Hold grip to aim, trigger to fire. With <see cref="Locks"/>, it holds on to whoever you hit until grip is let go.</summary>
internal abstract class Gun : Mod
{
    private const float Range = 300f, Width = 0.025f;

    protected bool Locks;
    protected VRRig Locked;
    protected bool Aiming;

    /// <summary>Where the beam ends.</summary>
    protected Vector3 Point;

    /// <summary>False when the beam ends in open air.</summary>
    protected bool Hit;

    private LineRenderer beam;
    private GameObject dot;

    protected Gun()
    {
        Group = "gun";
        Remembered = false;
    }

    /// <summary>Trigger pressed. <paramref name="rig"/> is null when no player was hit.</summary>
    protected virtual void Fire(VRRig rig) { }

    /// <summary>Every frame the trigger is held.</summary>
    protected virtual void Hold(VRRig rig) { }

    /// <summary>The lock was let go.</summary>
    protected virtual void Unlock() { }

    public override void Tick()
    {
        // Players come and go; a lock on someone who left is no lock.
        if (Locked != null && (Locked.Creator == null || !Locked.isActiveAndEnabled)) Drop();

        Aiming = Controls.Aim.Grip && !(MenuHost.IsOpen && !Controls.IsVr);
        if (!Aiming)
        {
            if (Locks) Drop();
            Show(false);
            return;
        }

        VRRig rig = Cast(out Point, out Hit);
        if (Locked != null)
        {
            rig = Locked;
            Point = Locked.transform.position;
        }

        Draw(Controls.Aim.Trigger || Locked != null);
        if (Controls.Aim.TriggerDown)
        {
            if (Locks && rig != null) Locked = rig;
            Fire(rig);
        }
        if (Controls.Aim.Trigger) Hold(rig);
    }

    public override void Disable()
    {
        Drop();
        UI.Draw.Remove(beam);
        if (dot != null) Object.Destroy(dot);
        beam = null;
        dot = null;
    }

    private void Drop()
    {
        if (!Locks) return;
        Locked = null;
        Unlock();
    }

    /// <summary>Players are hit by distance from the ray, so nobody has to be hit dead centre.</summary>
    private static VRRig Cast(out Vector3 point, out bool struck)
    {
        Ray ray = Controls.AimRay();
        int solid = Controls.AimMask & Game.Player.locomotionEnabledLayers.value;
        struck = Physics.Raycast(ray, out RaycastHit hit, Range, solid, QueryTriggerInteraction.Ignore);
        float reach = struck ? hit.distance : Range;

        VRRig best = null;
        float nearest = reach + 0.3f;
        foreach (VRRig rig in Game.Others())
        {
            Vector3 to = rig.transform.position - ray.origin;
            float along = Vector3.Dot(to, ray.direction);
            if (along <= 0f || along > nearest) continue;
            float miss = Vector3.Cross(ray.direction, to).magnitude;
            if (miss > 0.35f * rig.scaleFactor + along * 0.01f) continue;
            nearest = along;
            best = rig;
        }

        struck |= best != null;
        point = best != null ? best.transform.position : ray.GetPoint(reach);
        return best;
    }

    private void Show(bool on)
    {
        if (beam == null) return;
        beam.enabled = on;
        dot.SetActive(on);
    }

    private void Draw(bool hot)
    {
        if (beam == null)
        {
            beam = UI.Draw.Line("Chud beam", Width, false);
            dot = UI.Draw.Ball("Chud target", 0.15f);
        }

        Show(true);
        Color color = (hot ? Theme.Current.Accent : Theme.Current[Role.Muted]).ToColor();
        UI.Draw.Tint(beam, color);
        UI.Draw.Tint(dot, color);
        float pulse = Controls.Aim.Trigger ? 1f + Mathf.Sin(Time.time * 12f) * 0.4f : 1f;
        beam.startWidth = beam.endWidth = Width * pulse * Game.Scale;
        beam.SetPosition(0, Controls.Aim.Palm.position);
        beam.SetPosition(1, Point);
        dot.transform.position = Point;
    }
}
