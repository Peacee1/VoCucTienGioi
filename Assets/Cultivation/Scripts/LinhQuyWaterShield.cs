using UnityEngine;
using UnityEngine.UI;

// Two wave fronts climb the dome from the shell rim, then spread into a protective veil.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LinhQuyWaterShield : MaskableGraphic
{
    Vector2 portraitSize;
    float progress;

    public void SetPulse(Vector2 size, float t)
    {
        portraitSize = size;
        progress = t;
        SetVerticesDirty();
    }

#if UNITY_EDITOR
    public void BuildPreviewMesh(Mesh mesh)
    {
        using (var vertices = new VertexHelper())
        {
            OnPopulateMesh(vertices);
            vertices.FillMesh(mesh);
        }
    }
#endif

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int wave = 0; wave < 2; wave++)
        {
            float t = (progress - wave * .21f) / .79f;
            if (t <= 0 || t >= 1) continue;
            float expand = Mathf.SmoothStep(0, 1, t);
            float opacity = Mathf.Sin(t * Mathf.PI);
            Vector2 center = GetPixelAdjustedRect().center + Vector2.Scale(new Vector2(-.065f,-.135f),portraitSize);
            Vector2 radius = Vector2.Scale(new Vector2(.345f+.13f*expand,.60f+.15f*expand),portraitSize);
            for (int i=0; i<=48; i++)
            {
                float angle = Mathf.Lerp(-.09f, Mathf.PI+.09f, i/48f);
                Vector2 radial = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Vector2 rim = center + Vector2.Scale(radial,radius);
                float alpha = opacity * Mathf.Clamp01(3*Mathf.Sin(angle)+.3f);
                int k = mesh.currentVertCount;
                mesh.AddVert(center+Vector2.Scale(radial,radius*.82f), new Color(.13f,.52f,.68f,0), Vector2.zero);
                mesh.AddVert(rim, new Color(.38f,.83f,.90f,alpha*.44f), Vector2.zero);
                mesh.AddVert(rim+radial*(portraitSize.y*.007f), new Color(.87f,.98f,.94f,alpha*.82f),Vector2.zero);
                if(i==0) continue;
                for(int j=0;j<2;j++){
                    mesh.AddTriangle(k-3+j,k+j,k+1+j);
                    mesh.AddTriangle(k-3+j,k+1+j,k-2+j);
                }
            }
        }
    }
}
