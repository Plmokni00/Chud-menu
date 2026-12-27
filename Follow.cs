using UnityEngine;

namespace Chud.UI;

internal sealed class Follow
{
    private const float TurnAt = 35f, TurnDone = 3f, MoveAt = 0.12f, MoveDone = 0.02f, Speed = 6f;

    public Vector3 Spot { get; private set; }
    public float Yaw { get; private set; }

    private bool turning, moving;

    public void Start(Vector3 head, Vector3 look)
    {
        Spot = head;
        Yaw = Heading(look, Yaw);
        turning = moving = false;
    }

    public void Step(Vector3 head, Vector3 look, float time)
    {
        float ease = 1f - Mathf.Exp(-Speed * time);

        float turn = Mathf.DeltaAngle(Yaw, Heading(look, Yaw));
        if (Mathf.Abs(turn) > TurnAt) turning = true;
        else if (Mathf.Abs(turn) < TurnDone) turning = false;
        if (turning) Yaw += turn * ease;

        Vector3 gap = head - Spot;
        if (gap.magnitude > MoveAt) moving = true;
        else if (gap.magnitude < MoveDone) moving = false;
        if (moving) Spot += gap * ease;
    }

    private static float Heading(Vector3 look, float otherwise) =>
        look.x * look.x + look.z * look.z < 0.1f ? otherwise : Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
}
