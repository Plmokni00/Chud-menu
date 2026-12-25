using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using UnityEngine;

namespace Chud.Mods;

internal sealed class Ragdoll : Mod
{
    private const float HardHit = 10f, Reach = 1.5f, Shortest = 3f, Longest = 8f, RiseTime = 0.5f, Lost = 50f;

    private FloppyBody body;
    private Vector3 speed, place, spot;
    private List<GTZone> zones;
    private float since;

    public Ragdoll() { Name = "Ragdoll"; Tip = "Hit something too hard and your body flops over while you float out as a ghost"; }

    public override void Enable() => Remember();

    public override void Tick()
    {
        Vector3 before = speed, last = place;
        Remember();
        if (!RigPose.IsOwner(this))
        {
            Drop();
            if (!RigPose.Driven && Hit(before, last, out Vector3 wall)) Fall(before, wall);
            return;
        }

        float passed = Time.time - since;
        if (body == null)
        {
            if (passed >= RiseTime) RigPose.Release(this);
        }
        else if (body.Gone) RigPose.Release(this);
        else if (passed >= Longest || passed >= Shortest && body.Still || body.Center.y < spot.y - Lost) GetUp();
    }

    private void Remember()
    {
        speed = Game.Body.linearVelocity;
        place = Game.Player.transform.position;
    }

    private bool Hit(Vector3 before, Vector3 last, out Vector3 wall)
    {
        wall = Vector3.zero;
        float hard = HardHit * Game.Scale;
        if (before.magnitude < hard || Vector3.Distance(place, last) > before.magnitude * Time.deltaTime + 1f) return false;
        if (!Ahead(Game.Head.position, before, out RaycastHit hit) && !Ahead(Game.Player.bodyCollider.transform.position, before, out hit)) return false;
        wall = hit.normal;
        return -Vector3.Dot(before, wall) >= hard && Vector3.Dot(speed - before, wall) >= hard / 2f;
    }

    private static bool Ahead(Vector3 from, Vector3 way, out RaycastHit hit) => Physics.SphereCast(from, 0.08f * Game.Scale, way.normalized, out hit,
        Reach * Game.Scale, Game.Player.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);

    private void Fall(Vector3 before, Vector3 wall)
    {
        spot = Game.Player.bodyCollider.transform.position;
        zones = new List<GTZone>(ZoneManagement.instance.activeZones);
        since = Time.time;
        Vector3 bounce = before - wall * Vector3.Dot(before, wall) * 1.3f;
        body = new FloppyBody(Game.Me, bounce, Vector3.Cross(wall, before) * 0.5f + Random.insideUnitSphere * 5f);
        RigPose.Claim(this, body.Apply);
    }

    private void GetUp()
    {
        Vector3 at = body.Center.y < spot.y - Lost ? spot : body.Center;
        var lying = new Pose3(Game.Me);
        Drop();
        if (zones.All(ZoneManagement.instance.activeZones.Contains))
        {
            float lift = 0.35f * Game.Scale;
            if (Physics.Raycast(at, Vector3.up, out RaycastHit roof, lift * 2f, Game.Player.locomotionEnabledLayers, QueryTriggerInteraction.Ignore)) lift = roof.distance / 2f;
            Game.TeleportTo(at + Vector3.up * lift);
            Game.Body.linearVelocity = Vector3.zero;
        }

        Remember();
        since = Time.time;
        RigPose.Claim(this, rig => lying.Toward(new Pose3(rig), Mathf.SmoothStep(0f, 1f, (Time.time - since) / RiseTime)).Apply(rig));
    }

    private void Drop()
    {
        body?.Remove();
        body = null;
    }

    public override void Disable()
    {
        RigPose.Release(this);
        Drop();
    }
}
