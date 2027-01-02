using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaLocomotion;
using UnityEngine;

namespace Chud.Mods;

internal sealed class WebShooters : Mod
{
    private const float Pull = 26f, TurnSpeed = 3f, LeastUp = 0.5f, Lean = 0.35f;

    private readonly Web left = new(Controls.Left), right = new(Controls.Right);
    private Vector3 up;
    private bool turned;

    public WebShooters() { Name = "Web Shooters"; Tip = "Hold trigger to shoot webs and swing"; Group = "gun"; }

    public override void Enable() => Web.Prepare();

    public override void Tick()
    {
        left.Aim();
        right.Aim();
        float pull = left.Stuck && right.Stuck ? Pull / 2f : Pull;
        left.Swing(pull);
        right.Swing(pull);
        Turn();
    }

    private void Turn()
    {
        if (WallWalk.Active)
        {
            turned = false;
            return;
        }

        bool stuck = left.Stuck || right.Stuck;
        if (!turned && !stuck) return;
        if (!turned) up = Game.Body.rotation * Vector3.up;
        turned = true;

        Vector3 rope = left.Rope + right.Rope;
        if (left.Stuck && right.Stuck) rope /= 2f;
        Vector3 goal = stuck ? Vector3.Slerp(Vector3.up, new Vector3(rope.x, Mathf.Max(rope.y, LeastUp), rope.z).normalized, Lean) : Vector3.up;
        up = Vector3.Slerp(up, goal, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
        if (!stuck && Vector3.Angle(up, goal) < 0.5f) StandUp();
        else Face(up);
    }

    private void StandUp()
    {
        if (!turned) return;
        turned = false;
        Face(Vector3.up);
    }

    private static void Face(Vector3 way)
    {
        Quaternion now = Game.Body.rotation;
        GTPlayerTransform.ApplyRotationOverride(Quaternion.FromToRotation(now * Vector3.up, way) * now, Time.frameCount);
    }

    public override void LateTick()
    {
        left.Show();
        right.Show();
    }

    public override void Disable()
    {
        left.Remove();
        right.Remove();
        StandUp();
    }
}

internal sealed class Web
{
    private const float ReelTo = 0.5f, Fastest = 25f, Ease = 2.5f;
    private const float Range = 300f, Miss = 40f, Speed = 150f, Thickness = 0.02f, Twist = 0.11f;
    private const int Points = 64;
    private static Material rope, web;
    private static Mesh shape;
    private static AudioClip shoot;
    private static AudioSource speaker;

    private readonly Hand hand;
    private readonly Vector3[] points = new Vector3[Points];
    private LineRenderer line;
    private GameObject splat;
    private Vector3 end, normal, roll;
    private float shotAt, flight, rest;
    private bool held, hit, reeled;

    public Web(Hand hand) => this.hand = hand;

    private float Landed => Time.time - shotAt - flight;

    public bool Stuck => held && hit && Landed >= 0f;

    public Vector3 Rope
    {
        get
        {
            if (!Stuck) return Vector3.zero;
            Vector3 to = end - Game.Player.bodyCollider.transform.position;
            return to / Mathf.Max(to.magnitude, 2f * Game.Scale);
        }
    }

    public void Aim()
    {
        bool hold = Controls.IsVr || hand == Controls.Aim ? hand.Trigger : Controls.Aim.Grip;
        if (hold && !held) Shoot();
        held = hold;
    }

    private void Shoot()
    {
        Ray ray = Controls.AimRay(hand);
        int solid = Controls.AimMask & Game.Player.locomotionEnabledLayers.value;
        hit = Physics.Raycast(ray, out RaycastHit wall, Range, solid, QueryTriggerInteraction.Ignore);
        end = hit ? wall.point : ray.GetPoint(Miss * Game.Scale);
        normal = hit ? wall.normal : -ray.direction;
        roll = hand.Palm.forward;
        shotAt = Time.time;
        flight = Mathf.Clamp(Vector3.Distance(ray.origin, end) / Speed, 0.06f, 0.4f);
        rest = 0f;
        if (shoot != null) speaker.PlayOneShot(shoot, 0.85f);
    }

    public static void Prepare()
    {
        if (shoot == null) Soundboard.LoadOwn("web shoot.mp3", clip => shoot = clip);
        if (speaker != null) return;
        speaker = Runner.Instance.gameObject.AddComponent<AudioSource>();
        speaker.spatialBlend = 0f;
    }

    public void Swing(float pull)
    {
        if (!Stuck) return;
        Vector3 to = end - hand.Palm.position;
        Vector3 toward = to.normalized;
        if (rest <= 0f)
        {
            rest = Mathf.Max(to.magnitude * ReelTo, Game.Scale);
            reeled = false;
        }

        float left = to.magnitude - rest, inward = Vector3.Dot(Game.Body.linearVelocity, toward), wanted = Mathf.Max(inward, 0f), top = Fastest * Game.Scale;
        reeled |= left < 0.3f * Game.Scale;
        if (reeled && left <= 0f) return;
        if (reeled) wanted = Mathf.Max(inward, Mathf.Min(left * 5f, 2f * Game.Scale));
        else
        {
            if (wanted < top) wanted = Mathf.Min(wanted + pull * Game.Scale * Time.deltaTime, top);
            wanted = Mathf.Min(wanted, left * Ease);
        }
        Game.Body.linearVelocity += toward * (wanted - inward);
    }

    public void Show()
    {
        bool visible = held && (hit || Landed < 0f);
        if (line == null)
        {
            if (!visible) return;
            Make();
        }

        line.enabled = visible;
        splat.SetActive(visible && Landed >= 0f);
        if (!visible) return;

        float since = Mathf.Max(0f, Landed);
        Vector3 from = hand.Palm.position;
        float size = Mathf.Max(0.45f * Game.Scale, Vector3.Distance(from, end) * 0.02f) * Mathf.Clamp01(0.3f + since / 0.1f);
        splat.transform.localScale = Vector3.one * size;
        splat.transform.position = end + normal * 0.01f;
        splat.transform.rotation = Quaternion.LookRotation(normal, roll);

        Vector3 tip = Landed < 0f ? Vector3.Lerp(from, end, 1f + Landed / flight) : end + normal * 0.02f;
        float away = Vector3.Distance(from, tip);
        line.startWidth = Thickness * Game.Scale;
        line.endWidth = Thickness * Game.Scale + away * 0.002f;
        line.textureScale = new Vector2(1f / (Twist * Game.Scale), 1f);
        Bend(from, tip, away, Mathf.Exp(-7f * since));
        line.SetPositions(points);
    }

    private void Bend(Vector3 from, Vector3 to, float away, float loose)
    {
        Vector3 along = to - from, side = Vector3.Cross(along, Vector3.up);
        side = side.sqrMagnitude < 0.0001f ? Vector3.right : side.normalized;
        Vector3 up = Vector3.Cross(side, along).normalized;
        float sway = Mathf.Min(0.12f * Game.Scale, away * 0.04f) * loose;
        for (int i = 0; i < Points; i++)
        {
            float at = i / (Points - 1f), bend = Mathf.Sin(at * Mathf.PI) * sway;
            points[i] = from + along * at + side * Mathf.Sin(at * 14f - Time.time * 30f) * bend + up * Mathf.Cos(at * 11f - Time.time * 26f) * bend;
        }
    }

    private void Make()
    {
        if (rope == null) rope = Draw.Picture("web rope.png", Color.white, true);
        if (web == null) web = Draw.Picture("web.png", Color.white, true);
        if (shape == null)
        {
            shape = new Mesh
            {
                vertices = new Vector3[] { new(-1f, -1f), new(-1f, 1f), new(1f, 1f), new(1f, -1f) },
                uv = new Vector2[] { new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
        }

        line = Draw.Line("Web", Thickness, false, Points);
        Object.Destroy(line.sharedMaterial);
        line.sharedMaterial = new Material(rope);
        line.textureMode = LineTextureMode.Tile;

        splat = new GameObject("Web splat");
        splat.AddComponent<MeshFilter>().sharedMesh = shape;
        splat.AddComponent<MeshRenderer>().sharedMaterial = web;
    }

    public void Remove()
    {
        held = false;
        if (line == null) return;
        Draw.Remove(line);
        if (splat != null) Object.Destroy(splat);
        line = null;
    }
}
