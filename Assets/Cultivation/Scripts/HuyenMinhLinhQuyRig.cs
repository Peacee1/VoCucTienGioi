using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Sprites;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class HuyenMinhLinhQuyRig : MaskableGraphic, IPointerClickHandler
{
    [SerializeField] Sprite artwork;
    [SerializeField] LinhQuyWaterShield shield;
    const float Duration = 1.80f;
    const int Columns = 32, Rows = 24;
    float phase, elapsed = Duration;

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;
    public void PlayDisplay() { if (elapsed >= Duration) elapsed = 0; }
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) PlayDisplay(); }

    protected override void OnDisable()
    {
        elapsed = Duration;
        if (shield) shield.gameObject.SetActive(false);
        base.OnDisable();
    }

    void Update() => Advance(Time.unscaledDeltaTime);

    void Advance(float delta)
    {
        phase = Mathf.Repeat(phase + delta * 1.52f, 2 * Mathf.PI);
        elapsed = Mathf.Min(Duration, elapsed + delta);
        if (artwork && shield)
        {
            bool discharge = elapsed >= .30f && elapsed < Duration;
            if (shield.gameObject.activeSelf != discharge) shield.gameObject.SetActive(discharge);
            if (discharge) shield.SetPulse(FittedSize(), (elapsed - .30f)/(Duration-.30f));
        }
        SetVerticesDirty();
    }

#if UNITY_EDITOR
    public void ResetPreview(bool clicked)
    {
        phase = 0;
        elapsed = clicked ? 0 : Duration;
        Advance(0);
    }

    public void SamplePreview(float delta, Mesh bodyMesh, Mesh shieldMesh)
    {
        Advance(delta);
        using (var vertices = new VertexHelper())
        {
            OnPopulateMesh(vertices);
            vertices.FillMesh(bodyMesh);
        }
        shieldMesh.Clear();
        if (shield && shield.gameObject.activeSelf) shield.BuildPreviewMesh(shieldMesh);
    }
#endif

    Vector2 FittedSize()
    {
        Rect frame = GetPixelAdjustedRect();
        return artwork.rect.size * (.82f * Mathf.Min(frame.width / artwork.rect.width, frame.height / artwork.rect.height));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!artwork) return;
        Vector2 size = FittedSize(), center = GetPixelAdjustedRect().center;
        Vector4 uv = DataUtility.GetOuterUV(artwork);
        float breath = Mathf.Sin(phase);
        float brace = Mathf.SmoothStep(0,1,elapsed/.32f)*(1-Mathf.SmoothStep(0,1,(elapsed-.62f)/.72f));
        float pulse = Mathf.Sin(Mathf.Clamp01((elapsed-.18f)/1.12f)*Mathf.PI);
        for (int y=0; y<=Rows; y++)
        for (int x=0; x<=Columns; x++)
        {
            float u=(float)x/Columns, v=(float)y/Rows;
            float head = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,.88f,u))*Mathf.InverseLerp(.23f,.48f,v);
            float tail = (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.23f,u)))*Mathf.InverseLerp(.15f,.32f,v);
            float shell = Mathf.InverseLerp(.28f,.72f,v)*(1-head);
            float dx = head*(.004f*breath-.033f*brace);
            float dy = shell*(.009f*breath-.012f*brace)+head*(.011f*Mathf.Sin(phase-.28f)-.026f*brace)
                     + tail*.017f*Mathf.Sin(phase-.7f+u*6);
            float sweep = Mathf.Clamp01(1-Mathf.Abs(u-(elapsed-.18f)*1.6f)*6);
            Color tint = Color.Lerp(color,new Color(.61f,1f,1f,color.a),shell*pulse*sweep*.72f);
            mesh.AddVert(center+Vector2.Scale(new Vector2(u-.5f+dx,v-.5f+dy),size),tint,
                new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,v)));
            if(x==0 || y==0) continue;
            int i=y*(Columns+1)+x;
            mesh.AddTriangle(i-Columns-2,i-1,i);
            mesh.AddTriangle(i-Columns-2,i,i-Columns-1);
        }
    }
}
