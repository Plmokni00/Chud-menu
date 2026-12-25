using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal sealed class ZipperMan : Mod
{
    private const float Range = 30f, Step = 0.36f;

    private readonly List<Zipper> placed = new();
    private ZipperStand stand;
    private ZipperRoom room;
    private Zipper came, other;
    private LineRenderer line;
    private RaycastHit wall;
    private Vector3 look;
    private float cutAt, told;
    private bool leftHeld, rightHeld;

    public ZipperMan()
    {
        Name = "Zipper Man";
        Tip = "Hold grip to aim and pull trigger to put a zipper on something solid. Place two, grab a pull tab with grip, slide it open and step in.";
        Group = "gun";
        Remembered = false;
    }

    public override void Enable() => stand = new ZipperStand();

    public override void Tick()
    {
        if (room != null && !room.Holds(Game.Head.position)) Leave();
        if (room == null) Forget();
        if (cutAt > 0f && Time.time >= cutAt) Cut();

        foreach (Zipper zipper in placed) zipper.Tick();
        room?.Entrance.Tick();
        room?.Exit.Tick();

        if (Controls.Left.Grip && !leftHeld) Grab(Controls.Left);
        if (Controls.Right.Grip && !rightHeld) Grab(Controls.Right);
        leftHeld = Controls.Left.Grip;
        rightHeld = Controls.Right.Grip;
        if (room == null && !placed.Exists(z => z.Held)) Aim();
        else Hide();
        Travel();
    }

    private IEnumerable<Zipper> Reachable => room == null ? placed : new[] { room.Entrance, room.Exit };

    private void Forget()
    {
        for (int i = placed.Count - 1; i >= 0; i--)
        {
            if (!placed[i].Gone) continue;
            placed[i].Remove();
            placed.RemoveAt(i);
        }
    }

    private void Grab(Hand hand)
    {
        foreach (Zipper zipper in Reachable)
        {
            if (!zipper.Held && zipper.Grab(hand)) return;
        }
    }

    private void Aim()
    {
        if (!Controls.Aim.Grip || cutAt > 0f)
        {
            Hide();
            return;
        }

        Ray ray = Controls.AimRay(Controls.Aim);
        bool hit = Physics.Raycast(ray, out wall, Range * Game.Scale, ZipperPath.Solid, QueryTriggerInteraction.Ignore);
        look = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up);
        List<Spot> path = hit ? ZipperPath.Trace(wall, look, Game.Scale) : null;
        bool fits = hit && path.Count * ZipperPath.Stride >= ZipperPath.Shortest;

        if (line == null) line = Draw.Line("Chud zipper aim", 0.03f, true);
        line.enabled = true;
        Draw.Tint(line, fits ? new Color(1f, 0.75f, 0.25f) : new Color(1f, 0.3f, 0.3f));
        line.positionCount = hit ? path.Count : 2;
        for (int i = 0; hit && i < path.Count; i++) line.SetPosition(i, path[i].At + path[i].Up * (0.02f * Game.Scale));
        if (!hit)
        {
            line.SetPosition(0, ray.origin);
            line.SetPosition(1, ray.GetPoint(3f * Game.Scale));
        }

        if (!Controls.Aim.TriggerDown) return;
        if (!fits)
        {
            Toasts.Show("No room for a zipper", hit ? "That spot is too small" : "Aim at something solid", Tone.Warn);
            return;
        }
        stand.Strike(wall.point, wall.normal);
        cutAt = Time.time + ZipperStand.Reach;
    }

    private void Hide()
    {
        if (line != null) line.enabled = false;
    }

    private void Cut()
    {
        cutAt = 0f;
        Zipper made = wall.collider == null ? null : Zipper.Cut(wall, look, Game.Scale, ZipperRoom.Streaks);
        if (made == null) return;
        stand.Hit();
        if (placed.Count == 2)
        {
            placed[0].Remove();
            placed.RemoveAt(0);
        }
        placed.Add(made);
    }

    private void Travel()
    {
        if (room != null)
        {
            if (Stepped(room.Exit)) GoOut(other, room.Forward);
            else if (Stepped(room.Entrance)) GoOut(came, -room.Forward);
            return;
        }

        foreach (Zipper zipper in placed)
        {
            if (!Stepped(zipper)) continue;
            Zipper end = placed.Find(z => z != zipper);
            if (end != null && end.Loaded)
            {
                GoIn(zipper, end);
                return;
            }

            if (Time.time < told) continue;
            told = Time.time + 4f;
            if (end == null) Toasts.Show("Place one more zipper", "It takes two to go through", Tone.Info);
            else Toasts.Show("Can't go through yet", "The other zipper's map isn't loaded", Tone.Warn);
        }
    }

    private static bool Stepped(Zipper zipper)
    {
        if (!zipper.Ready) return false;
        CapsuleCollider body = Game.Player.bodyCollider;
        Vector3 head = Game.Head.position, feet = body.transform.position - body.transform.up * (body.height * 0.5f * body.transform.lossyScale.y);
        for (int i = 0; i <= 4; i++)
        {
            if (zipper.Inside(Vector3.Lerp(head, feet, i / 4f), Step * Game.Scale)) return true;
        }
        return false;
    }

    private void GoIn(Zipper from, Zipper to)
    {
        came = from;
        other = to;
        room = new ZipperRoom(from.Middle, Game.Scale);
        Move(room.Start, Mathf.Abs(from.Out.y) < 0.7f ? -from.Out : Flat(Game.Head.forward), room.Forward);
        room.Entrance.CloseIn(0.6f);
        from.CloseIn(0.1f);
    }

    private void GoOut(Zipper to, Vector3 facing)
    {
        bool wall = Mathf.Abs(to.Out.y) < 0.7f;
        float far = (wall ? 0.65f : 0.9f) * Game.Scale;
        if (Physics.Raycast(to.Middle + to.Out * 0.05f, to.Out, out RaycastHit hit, far * 1.4f, ZipperPath.Solid, QueryTriggerInteraction.Ignore)) far = hit.distance * 0.6f;
        Leave();
        to.Open();
        to.CloseIn(1.2f);
        Move(to.Middle + to.Out * far, facing, wall ? to.Out : facing);
    }

    private void Leave()
    {
        room?.Remove();
        room = null;
    }

    private static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

    private static void Move(Vector3 to, Vector3 from, Vector3 ahead)
    {
        float turn = Vector3.SignedAngle(Flat(from), Flat(ahead), Vector3.up);
        Game.Player.Turn(turn);
        Game.TeleportTo(to);
        Game.Body.linearVelocity = Quaternion.AngleAxis(turn, Vector3.up) * Game.Body.linearVelocity;
    }

    public override void LateTick()
    {
        Vector3 eye = (Controls.UsesScreen ? Controls.FlatCamera : Game.Player.mainCamera).transform.position;
        foreach (Zipper zipper in placed) zipper.Show(eye);
        room?.Entrance.Show(eye, false);
        room?.Exit.Show(eye, false);
        stand.Show(room == null);
    }

    public override void Disable()
    {
        if (room != null) GoOut(came, -room.Forward);
        foreach (Zipper zipper in placed) zipper.Remove();
        placed.Clear();
        Draw.Remove(line);
        line = null;
        stand?.Remove();
        stand = null;
        cutAt = 0f;
    }
}
