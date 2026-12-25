using Chud.Core;
using UnityEngine;

namespace Chud.UI;

internal sealed class ZipperTwin
{
    private readonly Mesh shape = new();
    private readonly GameObject part;
    private readonly MeshRenderer skin;

    public ZipperTwin()
    {
        part = Zipper.Part("Chud zipper twin", null, shape);
        skin = part.GetComponent<MeshRenderer>();
        part.SetActive(false);
    }

    public void Show(ZipperGate at, bool into)
    {
        SkinnedMeshRenderer body = Game.Me.mainSkin;
        bool shown = at != null && body != null && body.sharedMesh != null && body.sharedMesh.isReadable;
        part.SetActive(shown);
        if (!shown) return;

        body.BakeMesh(shape, true);
        skin.sharedMaterials = body.sharedMaterials;
        part.layer = body.gameObject.layer;
        Vector3 from = body.transform.position;
        part.transform.SetPositionAndRotation(into ? at.In(from) : at.Out(from), at.Spin(into) * body.transform.rotation);
        part.transform.localScale = body.transform.lossyScale;
    }

    public void Remove()
    {
        Object.Destroy(part);
        Object.Destroy(shape);
    }
}
