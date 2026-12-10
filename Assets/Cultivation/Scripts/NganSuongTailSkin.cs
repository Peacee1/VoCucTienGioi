using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class NganSuongTailSkin : MaskableGraphic
{
    public Sprite artwork;
    public Transform[] joints;
    public float phase;
    readonly Matrix4x4[] skin = new Matrix4x4[3];

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;

    public void Pose(float clock, float flourish)
    {
        for (int i=0;i<3;i++)
        {
            float angle = Mathf.Sin(clock + phase - i*.66f)*(2.1f+i*.85f)
                        + flourish*Mathf.Sin(phase*.45f+i*.6f+clock*2)*5;
            joints[i].localRotation = Quaternion.Euler(0,0,angle);
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!artwork || joints==null || joints.Length!=3) return;
        Vector2 dims=artwork.rect.size, pivot=artwork.pivot;
        Vector3 rest=Vector3.zero;
        for(int j=0;j<3;j++)
        {
            rest+=joints[j].localPosition;
            skin[j]=rectTransform.worldToLocalMatrix*joints[j].localToWorldMatrix*Matrix4x4.Translate(-rest);
        }
        Vector4 uv=DataUtility.GetOuterUV(artwork);
        const int cols=20,rows=8;
        for(int y=0;y<=rows;y++)
        for(int x=0;x<=cols;x++)
        {
            float u=x/(float)cols,v=y/(float)rows;
            Vector2 p=Vector2.Scale(new Vector2(u,v),dims)-pivot;
            float along=Mathf.Clamp((u-.12f)*2.7f,0,2);
            int j=Mathf.Min(1,(int)along);
            var pos=Vector3.Lerp(skin[j].MultiplyPoint3x4(p),skin[j+1].MultiplyPoint3x4(p),Mathf.SmoothStep(0,1,along-j));
            mesh.AddVert(pos,color,new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,v)));
            if(x==0 || y==0)continue;
            int i=y*(cols+1)+x;
            mesh.AddTriangle(i-cols-2,i-1,i);
            mesh.AddTriangle(i-cols-2,i,i-cols-1);
        }
    }
}
