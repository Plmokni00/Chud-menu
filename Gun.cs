using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal abstract class Gun : Mod
{
    private const float Range = 300f, Width = 0.025f;

    protected bool Locks, Players = true;
    protected VRRig Locked;
    private bool aiming;

    protected Vector3 Point;

    protected bool Hit;

    private LineRenderer beam;
    private GameObject dot;

    protected Gun()
    {
        Group = "gun";
        Remembered = false;
    }

    protected virtual void Fire(VRRig rig) { }

    protected virtual void Hold(VRRig rig) { }

    protected virtual void Unlock() { }

    public override void Tick()
    {
        if (Locked != null && (Locked.Creator == null || !Locked.isActiveAndEnabled)) Drop();

        aiming = Controls.Aim.Grip && !(MenuHost.IsOpen && !Controls.IsVr);
        if (!aiming)
        {
            if (Locks) Drop();
            Show(false);
            return;
        }

        VRRig rig = Look();
        if (Controls.Aim.TriggerDown)
        {
            if (Locks && rig != null) Locked = rig;
            Fire(rig);
        }
        if (Controls.Aim.Trigger) Hold(rig);
    }

    private VRRig Look()
    {
        VRRig rig = Cast(out Point, out Hit);
        if (Locked == null) return rig;
        Point = Locked.transform.position;
        return Locked;
    }

    public override void Enable() => Application.onBeforeRender += Follow;

    public override void LateTick() => Follow();

    private void Follow()
    {
        if (!aiming || !Game.Ready) return;
        Look();
        Draw(Controls.Aim.Trigger || Locked != null);
    }

    public override void Disable()
    {
        Application.onBeforeRender -= Follow;
        aiming = false;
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

    private VRRig Cast(out Vector3 point, out bool struck)
    {
        Ray ray = Controls.UsesScreen ? Controls.Sight : Controls.AimRay(Controls.Aim);
        int solid = Controls.AimMask & Game.Player.locomotionEnabledLayers.value;
        struck = Physics.Raycast(ray, out RaycastHit hit, Range, solid, QueryTriggerInteraction.Ignore);
        float reach = struck ? hit.distance : Range;

        VRRig best = null;
        float nearest = reach + 0.3f;
        if (Players) foreach (VRRig rig in Game.Others())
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
        point = best == null ? ray.GetPoint(reach) : Controls.UsesScreen || !Locks ? ray.GetPoint(nearest) : best.transform.position;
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
        dot.transform.localScale = Vector3.one * Mathf.Max(0.15f * Game.Scale, Mathf.Min(0.15f, Vector3.Distance(Game.Head.position, Point) * 0.015f));
    }
}
