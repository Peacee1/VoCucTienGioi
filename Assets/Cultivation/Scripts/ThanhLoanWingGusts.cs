using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ThanhLoanWingGusts : MaskableGraphic
{
    const int Segments = 80;
    const float FirstBeat = .19f, SecondBeat = .69f, RingDuration = .46f;
    internal const float EndPhase = SecondBeat + RingDuration;
    float phase;
    Vector2 birdSize;

    internal void SetPose(float progress, Vector2 size)
    {
        phase = progress;
        birdSize = size;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        DrawRing(mesh, (phase - FirstBeat) / RingDuration);
        DrawRing(mesh, (phase - SecondBeat) / RingDuration);
    }

    void DrawRing(VertexHelper mesh, float age)
    {
        if (age <= 0 || age >= 1) return;
        float unit = Mathf.Min(birdSize.x, birdSize.y);
        Vector2 center = rectTransform.rect.center + Vector2.Scale(new Vector2(.08f,.09f), birdSize);
        float radius = unit * Mathf.Lerp(.055f,.48f,1 - (1-age)*(1-age));
        float width = unit * Mathf.Lerp(.009f,.016f,age);
        float opacity = Mathf.SmoothStep(0,1,age/.10f) * (1-Mathf.SmoothStep(0,1,age));
        Color edge = new Color(.27f,.84f,.78f,0);
        Color inner = new Color(.35f,.86f,.80f,.32f*opacity);
        Color crest = new Color(.78f,1,.95f,.94f*opacity);
        int first = mesh.currentVertCount;
        for (int i=0; i<=Segments; i++)
        {
            float angle = (i % Segments) * (2*Mathf.PI/Segments);
            Vector2 direction = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            Vector2 point = center + direction*radius;
            mesh.AddVert(point-direction*width,edge,Vector2.zero);
            mesh.AddVert(point-direction*(width*.38f),inner,Vector2.zero);
            mesh.AddVert(point,crest,Vector2.zero);
            mesh.AddVert(point+direction*(width*.45f),edge,Vector2.zero);
            if (i==0) continue;
            int row=first+i*4;
            for (int j=0;j<3;j++)
            {
                int k=row+j;
                mesh.AddTriangle(k-4,k,k+1);
                mesh.AddTriangle(k-4,k+1,k-3);
            }
        }
    }
}
