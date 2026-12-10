using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FishingKoiSwim : BaseMeshEffect
{
    private float heading, beat, strength;

    public void Pose(float angle, float phase, float amplitude)
    {
        heading = angle;
        beat = phase;
        strength = amplitude;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount != 4) return;
        var rect = graphic.rectTransform.rect;
        var vertex = UIVertex.simpleVert;
        mesh.PopulateUIVertex(ref vertex, 0);
        mesh.Clear();
        const int slices = 16;
        float cosine = Mathf.Cos(heading), sine = Mathf.Sin(heading);
        for (int i = 0; i <= slices; ++i)
        {
            float u = i / (float)slices;
            float tail = 1f - u;
            float bend = Mathf.Sin(beat - tail * 4.4f) * tail * tail * rect.width * strength;
            for (int side = 0; side <= 1; ++side)
            {
                float x = (u - .5f) * rect.width;
                float y = (side - .5f) * rect.height + bend;
                // Rotate in the lake plane, then project depth towards the horizon.
                vertex.position = rect.center + new Vector2(x*cosine - y*sine, (x*sine + y*cosine)*.65f);
                vertex.uv0 = new Vector2(u,side);
                mesh.AddVert(vertex);
            }
            if (i == 0) continue;
            int a = 2*i-2;
            mesh.AddTriangle(a,a+1,a+3);
            mesh.AddTriangle(a,a+3,a+2);
        }
    }
}
