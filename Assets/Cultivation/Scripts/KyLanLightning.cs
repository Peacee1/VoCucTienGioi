using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class KyLanLightning : MaskableGraphic
{
    Vector2 size;
    float age;
    public void SetStrike(Vector2 fittedSize, float seconds)
    {
        size=fittedSize;
        age=seconds;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float flash=Mathf.Max(0,1-age/.19f);
        float echo=Mathf.Clamp01(1-Mathf.Abs(age-.29f)/.12f);
        float opacity=Mathf.Max(flash,.75f*echo);
        if(opacity<=0) return;
        float width=Mathf.Min(size.x,size.y);
        Vector2 source=new Vector2(.245f,.895f);
        Vector2 fork=new Vector2(.123f,.555f);
        Vector2 foot=new Vector2(.105f,.21f);
        for(int pass=0;pass<2;pass++)
        {
            float radius=width*(pass==0?.009f:.0027f);
            Color tint=pass==0?new Color(.64f,.38f,1,.45f*opacity):new Color(.95f,.92f,1,opacity);
            Bolt(mesh,source,fork,6,radius,tint,0);
            Bolt(mesh,fork,foot,7,radius*.84f,tint,2);
            Bolt(mesh,fork,new Vector2(.022f,.40f),4,radius*.48f,tint,4);
        }
    }

    void Bolt(VertexHelper mesh,Vector2 a,Vector2 b,int steps,float width,Color tint,int seed)
    {
        Vector2 axis=b-a;
        Vector2 side=new Vector2(-axis.y,axis.x).normalized;
        Vector2 center=GetPixelAdjustedRect().center;
        Vector2 previous=center+Vector2.Scale(a-Vector2.one*.5f,size);
        for(int i=1;i<=steps;i++)
        {
            float t=(float)i/steps;
            float noise=Mathf.Sin((i+seed)*16.37f+Mathf.Floor(age*19)*3.1f);
            Vector2 point=a+axis*t+side*(i==steps?0:noise*.032f);
            Vector2 next=center+Vector2.Scale(point-Vector2.one*.5f,size);
            Vector2 delta=(next-previous).normalized;
            Vector2 offset=new Vector2(-delta.y,delta.x)*width;
            int k=mesh.currentVertCount;
            mesh.AddVert(previous-offset,tint,Vector2.zero);
            mesh.AddVert(previous+offset,tint,Vector2.zero);
            mesh.AddVert(next+offset,tint,Vector2.zero);
            mesh.AddVert(next-offset,tint,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
            previous=next;
        }
    }
}
