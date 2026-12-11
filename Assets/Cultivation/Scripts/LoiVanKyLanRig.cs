using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Sprites;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class LoiVanKyLanRig : MaskableGraphic, IPointerClickHandler
{
    [SerializeField] Sprite artwork;
    [SerializeField] KyLanLightning lightning;
    const float Duration = 1.45f;
    const int Columns = 32, Rows = 24;
    float phase, elapsed = Duration;

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;
    public void PlayDisplay() { if (elapsed >= Duration) elapsed = 0; }
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) PlayDisplay(); }

    protected override void OnDisable()
    {
        elapsed = Duration;
        if (lightning) lightning.gameObject.SetActive(false);
        base.OnDisable();
    }

    void Update()
    {
        phase = Mathf.Repeat(phase + Time.unscaledDeltaTime * 1.95f, 2 * Mathf.PI);
        elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
        if (artwork && lightning)
        {
            bool discharge = elapsed >= .39f && elapsed < .88f;
            if (lightning.gameObject.activeSelf != discharge) lightning.gameObject.SetActive(discharge);
            if (discharge) lightning.SetStrike(FittedSize(), elapsed - .39f);
        }
        SetVerticesDirty();
    }

    Vector2 FittedSize()
    {
        Rect frame = GetPixelAdjustedRect();
        return artwork.rect.size * (.91f * Mathf.Min(frame.width / artwork.rect.width, frame.height / artwork.rect.height));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!artwork) return;
        Vector2 size = FittedSize(), center = GetPixelAdjustedRect().center;
        Vector4 uv = DataUtility.GetOuterUV(artwork);
        float breath = Mathf.Sin(phase);
        float lift = Mathf.SmoothStep(0,1,elapsed/.39f) * (1-Mathf.SmoothStep(0,1,(elapsed-.39f)/.19f));
        float recoil = Mathf.Sin(Mathf.Clamp01((elapsed-.51f)/.62f)*Mathf.PI);
        for (int y=0; y<=Rows; y++)
        for (int x=0; x<=Columns; x++)
        {
            float u=(float)x/Columns, v=(float)y/Rows;
            float head=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.60f,u))) * Mathf.InverseLerp(.37f,.73f,v);
            float tail=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.94f,u)) * Mathf.InverseLerp(.44f,.66f,v);
            float chest=Mathf.Max(0,1-Mathf.Abs(u-.37f)*3.3f) * Mathf.InverseLerp(.18f,.48f,v);
            float hoof=(1-Mathf.InverseLerp(.13f,.48f,v)) * (1-Mathf.InverseLerp(.18f,.46f,u));
            float wave=Mathf.Sin(phase-4*(u-.6f));
            float dx=tail*.012f*wave + head*(.003f*breath+.012f*lift) - hoof*.024f*lift;
            float dy=tail*.026f*wave + chest*.008f*breath + head*(.006f*breath+.030f*lift)
                + hoof*(.050f*lift-.026f*recoil) + .005f*breath;
            mesh.AddVert(center+Vector2.Scale(new Vector2(u-.5f+dx,v-.5f+dy),size),color,
                new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,v)));
            if(x==0 || y==0) continue;
            int i=y*(Columns+1)+x;
            mesh.AddTriangle(i-Columns-2,i-1,i);
            mesh.AddTriangle(i-Columns-2,i,i-Columns-1);
        }
    }
}
