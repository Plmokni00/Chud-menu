using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chud.UI;

internal static class ZipperSight
{
    private const int Bit = 64;

    private static readonly GameObject[] marks = new GameObject[2];
    private static Shader glass;
    private static Mesh card;
    private static Camera lens;

    public static readonly List<Vector3> Eyes = new();

    private static Shader Glass => glass != null ? glass : glass = Shader.Find("UI/Default");

    public static bool HasGlass => Glass != null;

    public static Material Pane(Texture picture, bool leftOnly)
    {
        Material pane = Made(2502, leftOnly ? CompareFunction.Equal : CompareFunction.Always, StencilOp.Keep, 15);
        pane.mainTexture = picture;
        pane.SetInt("unity_GUIZTestMode", (int)CompareFunction.LessEqual);
        return pane;
    }

    private static Material Made(int queue, CompareFunction when, StencilOp then, int colors)
    {
        var made = new Material(Glass) { renderQueue = queue };
        made.SetInt("_Stencil", Bit);
        made.SetInt("_StencilReadMask", Bit);
        made.SetInt("_StencilWriteMask", Bit);
        made.SetInt("_StencilComp", (int)when);
        made.SetInt("_StencilOp", (int)then);
        made.SetInt("_ColorMask", colors);
        made.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        return made;
    }

    public static void Look(Camera by)
    {
        Eyes.Clear();
        Transform head = by.transform;
        if (HasGlass && by.stereoEnabled && Split(by, out float apart, out float far, out float edge))
        {
            Eyes.Add(head.position + head.right * (apart / 2f));
            Eyes.Add(head.position - head.right * (apart / 2f));
            Mark(head, far, -apart / 2f - 6f * far, edge - apart / 2f);
            return;
        }

        Eyes.Add(head.position);
        foreach (GameObject mark in marks)
            if (mark != null) mark.SetActive(false);
    }

    private static bool Split(Camera by, out float apart, out float far, out float edge)
    {
        Vector3 left = by.GetStereoViewMatrix(Camera.StereoscopicEye.Left).inverse.GetColumn(3), right = by.GetStereoViewMatrix(Camera.StereoscopicEye.Right).inverse.GetColumn(3);
        Matrix4x4 leftLens = by.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left), rightLens = by.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right);
        float leftInner = (1f + leftLens.m02) / leftLens.m00, rightInner = (1f - rightLens.m02) / rightLens.m00;
        apart = Vector3.Distance(left, right);
        far = Mathf.Min(apart / 3f, 0.75f * apart / (leftInner + rightInner));
        edge = (apart + (leftInner - rightInner) * far) / 2f;
        return apart > 0.0001f && far > by.nearClipPlane * 1.1f;
    }

    private static void Mark(Transform head, float far, float from, float to)
    {
        if (card == null)
        {
            card = new Mesh();
            card.SetVertices(new List<Vector3> { new(-0.5f, -0.5f, 0f), new(0.5f, -0.5f, 0f), new(-0.5f, 0.5f, 0f), new(0.5f, 0.5f, 0f) });
            card.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            card.RecalculateBounds();
        }

        for (int i = 0; i < marks.Length; i++)
        {
            if (marks[i] == null) marks[i] = Zipper.Part("Chud zipper eye", null, card, Made(i == 0 ? 2501 : 2503, CompareFunction.Always, i == 0 ? StencilOp.Replace : StencilOp.Zero, 0));
            marks[i].SetActive(true);
            Transform mark = marks[i].transform;
            if (mark.parent != head) mark.SetParent(head, false);
            float size = 1f / head.lossyScale.x;
            mark.localPosition = new Vector3((from + to) / 2f, 0f, far) * size;
            mark.localRotation = Quaternion.identity;
            mark.localScale = new Vector3(to - from, 12f * far, 1f) * size;
        }
    }

    public static void Shoot(Camera by, RenderTexture onto, Vector3 at, Quaternion turn, Rect window, float ahead, float sees)
    {
        if (lens == null)
        {
            lens = new GameObject("Chud zipper camera").AddComponent<Camera>();
            lens.enabled = false;
        }

        float near = Mathf.Max(ahead, 0.01f), shrink = near / ahead;
        lens.CopyFrom(by);
        lens.stereoTargetEye = StereoTargetEyeMask.None;
        lens.useOcclusionCulling = false;
        lens.targetTexture = onto;
        lens.rect = new Rect(0f, 0f, 1f, 1f);
        lens.nearClipPlane = near;
        lens.farClipPlane = sees;
        lens.transform.SetPositionAndRotation(at, turn);
        lens.projectionMatrix = Matrix4x4.Frustum(window.xMin * shrink, window.xMax * shrink, window.yMin * shrink, window.yMax * shrink, near, sees);
        lens.Render();
    }

    public static void Remove()
    {
        foreach (GameObject mark in marks)
        {
            if (mark == null) continue;
            Object.Destroy(mark.GetComponent<MeshRenderer>().sharedMaterial);
            Object.Destroy(mark);
        }
        if (lens != null) Object.Destroy(lens.gameObject);
    }
}
