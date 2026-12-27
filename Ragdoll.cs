using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal sealed class Ragdoll : Mod
{
    private const float ReturnTime = 0.5f, TopSpeed = 40f;

    public static bool Active { get; private set; }

    private FloppyBody body;

    public Ragdoll() { Name = "Ragdoll"; Tip = "Press B to flop over while you float out as a ghost. Press B again to bring your body back to you."; Group = "body"; }

    public override void Enable() => Active = true;

    public override void Tick()
    {
        if (!RigPose.IsOwner(this)) Drop();
        if (!Controls.Aim.SecondaryDown) return;
        if (RigPose.IsOwner(this))
        {
            if (body != null) Return();
        }
        else if (RigPose.Driven) Toasts.Show("Can't ragdoll right now", "Another mod is holding your body", Tone.Warn);
        else Fall();
    }

    private void Fall()
    {
        body = new FloppyBody(Game.Me, Vector3.ClampMagnitude(Game.Player.AveragedVelocity, TopSpeed));
        RigPose.Claim(this, rig =>
        {
            if (body.Gone)
            {
                RigPose.Release(this);
                return;
            }

            body.Apply(rig);
            BodyMods.OpenHands(rig);
        });
    }

    private void Return()
    {
        var lying = new Pose3(Game.Me);
        float since = Time.time;
        Drop();
        RigPose.Claim(this, rig =>
        {
            float done = (Time.time - since) / ReturnTime;
            if (done >= 1f) RigPose.Release(this);
            else lying.Toward(new Pose3(rig), Mathf.SmoothStep(0f, 1f, done)).Apply(rig);
        });
    }

    public override void Disable()
    {
        Active = false;
        RigPose.Release(this);
        Drop();
    }

    private void Drop()
    {
        body?.Remove();
        body = null;
    }
}
