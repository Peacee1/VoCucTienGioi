using UnityEngine;
using UnityEngine.UI;

// Render the inventory artwork in lake space so its grip and tip track the animated line.
public sealed class FishingRodGraphic : MaskableGraphic
{
    private readonly Texture2D[] art = new Texture2D[5];
    private int level;
    private Vector2 grip, tip;
    private float bend;
    private static readonly Vector2 HandleUV = new Vector2(.14f, .16f);
    private static readonly Vector2 EyeUV = new Vector2(.95f, .96f);

    public override Texture mainTexture => level > 0 && art[level-1] ? art[level-1] : Texture2D.whiteTexture;

    public void Pose(int rod, Vector2 hand, Vector2 eye, float flex)
    {
        if (level != rod)
        {
            level = rod;
            if (!art[rod-1]) art[rod-1] = GameResources.Load<Texture2D>("Mobile/UI/Shop/FishingRod" + rod);
            SetMaterialDirty();
        }
        grip = hand;
        tip = eye;
        bend = flex;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (level == 0 || !art[level-1]) return;
        Vector2 eye = level == 1 ? new Vector2(.923f,.923f) : EyeUV;
        Vector2 uvShaft = eye - HandleUV;
        Vector2 shaft = tip - grip;
        Vector2 normal = Vector2.Perpendicular(shaft).normalized;
        const int slices = 32;
        for (int i=0;i<=slices;i++)
        {
            float x = i/(float)slices;
            // The hanging hook in the shop icon has its own line. Keep that region
            // outside the mesh; the playable rig draws the line from the rod eye.
            float edge = level==1 ? 0 : Mathf.Lerp(0, .935f, Mathf.InverseLerp(.34f,.965f,x));
            for (int j=0;j<2;j++)
            {
                Vector2 uv = new Vector2(x,j==0 ? edge : 1f);
                Vector2 d = uv - HandleUV;
                float along = Vector2.Dot(d,uvShaft)/uvShaft.sqrMagnitude;
                float across = Vector2.Dot(d,Vector2.Perpendicular(uvShaft))/uvShaft.sqrMagnitude;
                float f = Mathf.Clamp01(along);
                Vector2 position = grip + shaft*along + normal*(shaft.magnitude*across + bend*2*f*(1-f));
                mesh.AddVert(position,Color.white,uv);
            }
            if (i == 0) continue;
            int k = 2*i-2;
            mesh.AddTriangle(k,k+1,k+3);
            mesh.AddTriangle(k,k+3,k+2);
        }
    }
}
