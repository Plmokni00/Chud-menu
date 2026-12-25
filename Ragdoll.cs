using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal sealed class Ragdoll : Mod
{
    private const float Fastest = 5f, Shortest = 3f, Longest = 8f, RiseTime = 0.5f, Lost = 50f;

    private FloppyBody body;
    private Vector3 spot;
    private List<GTZone> zones;
    private float since;

    public Ragdoll() { Name = "Ragdoll"; Tip = "Press B to flop over while you float out as a ghost. Press B again to get up early."; Group = "body"; }

    public override void Tick()
    {
        if (!Controls.Aim.SecondaryDown) return;
        if (RigPose.IsOwner(this))
        {
            if (body != null) GetUp(Game.Me);
        }
        else if (RigPose.Driven) Toasts.Show("Can't ragdoll right now", "Another mod is holding your body", Tone.Warn);
        else Fall();
    }

    private void Fall()
    {
        body?.Remove();
        spot = Game.Player.bodyCollider.transform.position;
        zones = new List<GTZone>(ZoneManagement.instance.activeZones);
        since = Time.time;
        Vector3 tip = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Vector3.right * 2f;
        body = new FloppyBody(Game.Me, Vector3.ClampMagnitude(Game.Body.linearVelocity, Fastest * Game.Scale), tip, Longest + 1f);
        RigPose.Claim(this, Flop);
    }

    private void Flop(VRRig rig)
    {
        if (body.Gone)
        {
            RigPose.Release(this);
            return;
        }

        body.Apply(rig);
        float passed = Time.time - since;
        if (passed >= Longest || passed >= Shortest && body.Still || body.Center.y < spot.y - Lost) GetUp(rig);
    }

    private void GetUp(VRRig rig)
    {
        Vector3 at = body.Center.y < spot.y - Lost ? spot : body.Center;
        var lying = new Pose3(rig);
        body.Remove();
        body = null;
        if (zones.All(ZoneManagement.instance.activeZones.Contains))
        {
            float lift = 0.35f * Game.Scale;
            if (Physics.Raycast(at, Vector3.up, out RaycastHit roof, lift * 2f, Game.Player.locomotionEnabledLayers, QueryTriggerInteraction.Ignore)) lift = roof.distance / 2f;
            Game.TeleportTo(at + Vector3.up * lift);
            Game.Body.linearVelocity = Vector3.zero;
        }

        since = Time.time;
        RigPose.Claim(this, me =>
        {
            float risen = (Time.time - since) / RiseTime;
            if (risen >= 1f) RigPose.Release(this);
            else lying.Toward(new Pose3(me), Mathf.SmoothStep(0f, 1f, risen)).Apply(me);
        });
    }

    public override void Disable()
    {
        RigPose.Release(this);
        body?.Remove();
        body = null;
    }
}
