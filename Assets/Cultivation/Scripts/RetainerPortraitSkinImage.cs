using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class RetainerPortraitSkinImage : RawImage
{
    private SkinnedMeshRenderer skin;
    private Mesh pose;
    private Sprite sprite;
    private Vector2[] uv;
    private int[] triangles;
    private readonly List<Vector3> vertices = new List<Vector3>();

    public void Bind(SkinnedMeshRenderer renderer, Sprite source)
    {
        skin = renderer;
        sprite = source;
        texture = source.texture;
        raycastTarget = false;
        pose = new Mesh { name = "Retainer portrait pose" };
        pose.MarkDynamic();
        uv = renderer.sharedMesh.uv;
        triangles = renderer.sharedMesh.triangles;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (skin) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        if (!skin) { base.OnPopulateMesh(helper); return; }
        skin.BakeMesh(pose);
        pose.GetVertices(vertices);
        var rect = GetPixelAdjustedRect();
        helper.Clear();
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector2 unit = ((Vector2)vertices[i] * sprite.pixelsPerUnit + sprite.pivot) / sprite.rect.size;
            helper.AddVert(rect.min + Vector2.Scale(unit, rect.size), color, uv[i]);
        }
        for (int i = 0; i < triangles.Length; i += 3)
            helper.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
    }

    protected override void OnDestroy()
    {
        if (pose)
        {
            if (Application.IsPlaying(gameObject)) Destroy(pose);
            else DestroyImmediate(pose);
        }
        base.OnDestroy();
    }
}
