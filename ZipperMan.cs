using System.Collections.Generic;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

namespace Chud.Mods;

internal sealed class ZipperMan : Mod
{
    private const float Range = 30f, Step = 0.36f, Plane = 0.05f;

    private static readonly List<ZipperGate> None = new();

    private readonly List<Zipper> placed = new();
    private ZipperStand stand;
    private ZipperRoom room;
    private ZipperTwin twin;
    private ZipperGate near, entered, left;
    private readonly Dictionary<ZipperGate, float> depths = new();
    private bool inside;
    private LineRenderer line;
    private RaycastHit wall;
    private Vector3 look;
    private float cutAt, told, passedAt;
    private bool leftHeld, rightHeld;

    public ZipperMan()
    {
        Name = "Zipper Man";
        Tip = "Hold grip to aim and pull trigger to put a zipper on something solid. Place two, grab a pull tab with grip, slide it open and climb through the hole.";
        Group = "gun";
        Remembered = false;
    }

    public override void Enable()
    {
        stand = new ZipperStand();
        twin = new ZipperTwin();
    }

    public override void Tick()
    {
        if (inside && !room.Holds(Game.Head.position)) Eject();
        if (!inside) Forget();
        if (cutAt > 0f && Time.time >= cutAt) Cut();

        foreach (Zipper zipper in placed) zipper.Tick();
        foreach (ZipperGate gate in Gates)
        {
            gate.Back.Tick();
            if (gate.Back.Held || gate.Back.Busy) gate.Front.Match(gate.Back);
            else gate.Back.Match(gate.Front);
        }

        if (Controls.Left.Grip && !leftHeld) Grab(Controls.Left);
        if (Controls.Right.Grip && !rightHeld) Grab(Controls.Right);
        leftHeld = Controls.Left.Grip;
        rightHeld = Controls.Right.Grip;
        if (!inside && !placed.Exists(z => z.Held)) Aim();
        else Hide();
        Reach();
    }

    private List<ZipperGate> Gates => room == null ? None : room.Gates;

    private void Forget()
    {
        for (int i = placed.Count - 1; i >= 0; i--)
        {
            if (!placed[i].Gone) continue;
            placed[i].Remove();
            placed.RemoveAt(i);
            Rebuild();
        }
    }

    private void Grab(Hand hand)
    {
        foreach (ZipperGate gate in Gates)
        {
            Zipper zipper = inside ? gate.Back : gate.Front;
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
        Zipper made = wall.collider == null ? null : Zipper.Cut(wall, look, Game.Scale);
        if (made == null) return;
        stand.Hit();
        if (placed.Count == 2)
        {
            placed[0].Remove();
            placed.RemoveAt(0);
        }
        placed.Add(made);
        Rebuild();
    }

    private void Rebuild()
    {
        Walls.Pocket(false);
        near = entered = left = null;
        depths.Clear();
        room?.Remove();
        room = placed.Count == 0 ? null : new ZipperRoom(placed, Game.Scale);
    }

    private void Reach()
    {
        bool pair = Gates.Count == 2;
        ZipperGate was = near;
        near = null;
        foreach (ZipperGate gate in Gates)
        {
            gate.Plug();
            if (gate.Front.Shut && gate.Mapped && !inside) gate.Forget();
            ZipperGate other = Gates.Find(g => g != gate);
            if (gate.Front.Shut && gate.Led)
            {
                gate.Led = false;
                if (!inside && left == null) other?.Front.CloseIn(0.05f);
            }
            if (!inside && pair && gate.Front.Wide)
            {
                if (!gate.Led && other.Front.Shut && other.Front.Loaded) other.Front.Slide(1f);
                gate.Led = true;
                if (!gate.Mapped) room.Place(null);
            }
            if (near == null && Close(inside ? gate.Back : gate.Front, gate == was)) near = gate;
        }

        if (!inside && near != null && (!pair || !Gates.Find(g => g != near).Front.Loaded))
        {
            if (Time.time >= told && near.Front.Beside(Game.Head.position, out float away) < 0.06f * Game.Scale && away < Step * Game.Scale)
            {
                told = Time.time + 4f;
                if (!pair) Toasts.Show("Place one more zipper", "It takes two to go through", Tone.Info);
                else Toasts.Show("Can't go through yet", "The other zipper's map isn't loaded", Tone.Warn);
            }
            near = null;
        }

        Walls.Pocket(inside || near != null);
        if (near != was && !inside && near != null) room.Place(near);
        if (near != null) return;
        if (inside && entered != null) entered.Front.CloseIn(0.05f);
        if (!inside && left != null)
            foreach (ZipperGate gate in Gates) gate.Front.CloseIn(0.6f);
        entered = left = null;
    }

    private static bool Close(Zipper face, bool already)
    {
        CapsuleCollider body = Game.Player.bodyCollider;
        Vector3 head = Game.Head.position, feet = body.transform.position - body.transform.up * (body.height * 0.5f * body.transform.lossyScale.y);
        float size = Game.Scale, wide = (already ? 0.2f : 0.05f) * size, front = (already ? 0.5f : 0.4f) * size;
        foreach (Vector3 part in new[] { head, Vector3.Lerp(head, feet, 0.5f), feet, Controls.Left.Palm.position, Controls.Right.Palm.position })
        {
            if (face.Beside(part, out float away) < wide && away < front && away > -1.2f * size) return true;
        }
        return false;
    }

    private void Pass()
    {
        if (near == null && !inside) return;
        Vector3 eye = Controls.UsesScreen ? Game.Head.position : Game.Player.mainCamera.transform.position;
        foreach (ZipperGate gate in inside ? Gates.ToArray() : new[] { near })
        {
            Zipper face = inside ? gate.Back : gate.Front;
            float beside = face.Beside(eye, out float away), size = Game.Scale;
            bool inward = depths.TryGetValue(gate, out float before) && away < before - 0.0001f;
            depths[gate] = away;
            if (!inward || beside > 0.08f * size || away > Plane * size || away < -0.7f * size || Time.time < passedAt + 0.25f && away > -0.1f * size) continue;
            if (inside && gate.Front.Gone) continue;

            Vector3 head = Game.Head.position;
            Game.Carry(inside ? gate.Out(head) : gate.In(head), inside ? -gate.Turn : gate.Turn);
            inside = !inside;
            passedAt = Time.time;
            depths.Clear();
            near = gate;
            entered = inside ? gate : null;
            left = inside ? null : gate;
            room.Place(inside ? null : gate);
            Walls.Pocket(true);
            return;
        }
    }

    private void Eject()
    {
        Zipper to = Gates.Find(g => !g.Front.Gone)?.Front ?? placed[0];
        float far = 0.7f * Game.Scale;
        if (Physics.Raycast(to.Middle + to.Out * 0.05f, to.Out, out RaycastHit hit, far * 1.4f, ZipperPath.Solid, QueryTriggerInteraction.Ignore)) far = hit.distance * 0.6f;
        inside = false;
        near = entered = left = null;
        depths.Clear();
        Walls.Pocket(false);
        Game.TeleportTo(to.Middle + to.Out * far);
        foreach (ZipperGate gate in Gates) gate.Front.CloseIn(0.05f);
    }

    public override void LateTick()
    {
        Pass();
        foreach (Zipper zipper in placed) zipper.Show();
        foreach (ZipperGate gate in Gates) gate.Back.Show();
        stand.Show(!inside);
        twin.Show(near, !inside);
        room?.Show(Controls.UsesScreen ? Controls.FlatCamera : Game.Player.mainCamera, inside);
    }

    public override void Disable()
    {
        if (inside) Eject();
        foreach (Zipper zipper in placed) zipper.Remove();
        placed.Clear();
        Rebuild();
        ZipperSight.Remove();
        Draw.Remove(line);
        line = null;
        stand?.Remove();
        stand = null;
        twin?.Remove();
        twin = null;
        cutAt = 0f;
    }
}
