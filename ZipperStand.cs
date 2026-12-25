using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class ZipperStand
{
    public const float Reach = 0.14f;

    private const float Tall = 1.3f, Stay = 0.45f;

    private static readonly Vector3[] Idle =
    {
        new(0f, 0f, 0f), new(-4f, 8f, 0f), new(6f, 6f, 0f), new(-8f, 0f, -26f), new(-52f, 0f, 14f), new(-14f, 0f, 22f), new(-38f, 0f, -8f),
        new(-26f, 0f, -7f), new(48f, 0f, 0f), new(-4f, 0f, 6f), new(20f, 0f, 0f)
    };

    private static readonly Vector3[] Punch =
    {
        new(0f, 0f, 0f), new(8f, -34f, 0f), new(-4f, 26f, 0f), new(42f, 0f, -34f), new(-105f, 0f, 0f), new(-94f, 24f, 4f), new(-4f, 0f, 0f),
        new(-58f, 0f, -6f), new(84f, 0f, 0f), new(16f, 0f, 8f), new(26f, 0f, 0f)
    };

    private static Mesh[] shapes;

    private readonly Transform[] bones = new Transform[ZipperBody.Bones.Length];
    private readonly Shade shade = new();
    private readonly AudioSource voice;
    private Vector3 target, normal;
    private float hitAt = -10f;

    public ZipperStand()
    {
        shapes ??= new Mesh[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            if (shapes[i] == null) shapes[i] = ZipperBody.Make((ZipperBody.Joint)i);
            bones[i] = Zipper.Part("Chud Zipper Man", i == 0 ? null : bones[(int)ZipperBody.Bones[i].On], shapes[i], shade.Materials).transform;
            bones[i].localPosition = ZipperBody.Bones[i].At;
        }
        bones[0].localScale = Vector3.one * (Tall * Game.Scale);
        Home(out Vector3 at, out Quaternion turn);
        bones[0].SetPositionAndRotation(at, turn);
        voice = bones[0].gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.PlayOneShot(ZipperSound.Rise, 0.7f);
    }

    public void Hit() => voice.PlayOneShot(ZipperSound.Punch, 0.8f);

    public void Strike(Vector3 point, Vector3 up)
    {
        target = point;
        normal = up;
        hitAt = Time.time + Reach;
    }

    private static void Home(out Vector3 at, out Quaternion turn)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(Game.Head.forward, Vector3.up);
        if (ahead.magnitude < 0.1f) ahead = Vector3.ProjectOnPlane(Game.Head.up, Vector3.up);
        turn = Quaternion.LookRotation(ahead, Vector3.up);
        at = Game.Head.position + turn * (new Vector3(0.62f, 0.16f + Mathf.Sin(Time.time * 1.7f) * 0.03f, -0.3f) * Game.Scale);
    }

    public void Show(bool lit)
    {
        if (lit) shade.Follow(bones[0].position, Vector3.down, 5f * Game.Scale);
        else shade.Bright();
        bones[0].localScale = Vector3.one * (Tall * Game.Scale);
        bool strike = Time.time < hitAt + Stay;
        Home(out Vector3 at, out Quaternion turn);
        if (strike)
        {
            turn = Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : turn * Vector3.forward);
            at = target + (normal * 0.49f + turn * new Vector3(-0.07f, -0.2f, 0f)) * (Tall * Game.Scale);
        }

        float ease = 1f - Mathf.Exp(-(strike ? 26f : 7f) * Time.deltaTime);
        bones[0].SetPositionAndRotation(Vector3.Lerp(bones[0].position, at, ease), Quaternion.Slerp(bones[0].rotation, turn, ease));
        Vector3[] pose = strike ? Punch : Idle;
        float sway = Mathf.Sin(Time.time * 1.7f - 0.8f) * (strike ? 0f : 3f);
        for (int i = 1; i < bones.Length; i++)
            bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, Quaternion.Euler(pose[i] + new Vector3(sway, 0f, 0f)), ease);
    }

    public void Remove()
    {
        Object.Destroy(bones[0].gameObject);
        shade.Remove();
    }
}
