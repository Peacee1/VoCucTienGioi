using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Coordinates are relative to the portrait, measured from its lower left.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ThanhLoanFlightGraphic : MaskableGraphic, IPointerClickHandler
{
    const int Columns = 32, Rows = 36;
    const float Period = 2.8f;
    [SerializeField] Sprite artwork;
    [SerializeField] ThanhLoanWingGusts gusts;
    float clock;
    const float DisplayDuration = 1.65f;
    float displayTime = DisplayDuration * ThanhLoanWingGusts.EndPhase;

    public void PlayDisplay() { if(displayTime >= DisplayDuration) displayTime = 0f; }
    public void OnPointerClick(PointerEventData eventData)
    {
        if(eventData.button == PointerEventData.InputButton.Left) PlayDisplay();
    }
    protected override void OnDisable()
    {
        displayTime = DisplayDuration * ThanhLoanWingGusts.EndPhase;
        base.OnDisable();
    }
    readonly struct Joint
    {
        readonly Vector2 pivot;
        readonly float sine, cosineDelta;
        public Joint(float x, float y, float degrees)
        {
            pivot = new Vector2(x,y);
            float angle = degrees * Mathf.Deg2Rad;
            sine = Mathf.Sin(angle);
            cosineDelta = Mathf.Cos(angle)-1;
        }
        public Vector2 Offset(Vector2 p)
        {
            Vector2 r = p-pivot;
            return new Vector2(r.x*cosineDelta-r.y*sine,r.x*sine+r.y*cosineDelta);
        }
    }

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;
    void Update()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime,.1f);
        displayTime = Mathf.Min(DisplayDuration * ThanhLoanWingGusts.EndPhase,displayTime+step);
        clock = Mathf.Repeat(clock+step,Period);
        if (gusts)
        {
            bool visible = displayTime < DisplayDuration * ThanhLoanWingGusts.EndPhase;
            if(gusts.gameObject.activeSelf != visible) gusts.gameObject.SetActive(visible);
            if(visible && artwork)
            {
                Rect rect = GetPixelAdjustedRect();
                float fit = Mathf.Min(rect.width/artwork.rect.width,rect.height/artwork.rect.height)*.955f;
                gusts.SetPose(displayTime/DisplayDuration,artwork.rect.size*fit);
            }
        }
        SetVerticesDirty();
    }
    static float Ramp(float a,float b,float value)
    {
        float t = Mathf.InverseLerp(a,b,value);
        return t*t*(3-2*t);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if(!artwork)return;
        Rect frame = GetPixelAdjustedRect();
        float fit = Mathf.Min(frame.width/artwork.rect.width,frame.height/artwork.rect.height)*.955f;
        Vector2 size = artwork.rect.size*fit;
        Vector4 uv = DataUtility.GetOuterUV(artwork);
        float phase = clock*(2*Mathf.PI/Period);
        float t = Mathf.Clamp01(displayTime/DisplayDuration);
        float envelope = Mathf.Pow(Mathf.Sin(t*Mathf.PI),2);
        float flourish = envelope*Mathf.Sin(t*4*Mathf.PI);
        float stroke = Mathf.Sin(phase) + 1.75f*flourish;
        var left = new Joint(.53f,.60f,-3.8f*stroke);
        var right = new Joint(.68f,.57f,3.8f*stroke);
        var leftTips = new Joint(.31f,.73f,-1.6f*Mathf.Sin(phase-.48f));
        var rightTips = new Joint(.83f,.67f,1.6f*Mathf.Sin(phase-.48f));
        var neck = new Joint(.62f,.67f,.95f*Mathf.Sin(phase-.36f)+3.4f*envelope);
        float rise = .008f*Mathf.Sin(phase-1.1f)+.022f*envelope;
        for(int y=0;y<=Rows;y++)
        {
            float v = (float)y/Rows;
            float aboveTail = Ramp(.45f,.57f,v);
            float tail = 1-Ramp(.23f,.52f,v);
            float delayed = Mathf.Sin(phase-.55f-(1-v)*1.5f);
            for(int x=0;x<=Columns;x++)
            {
                float u = (float)x/Columns;
                Vector2 p = new Vector2(u,v);
                float lw = (1-Ramp(.38f,.55f,u))*aboveTail;
                float rw = Ramp(.66f,.80f,u)*aboveTail;
                float head = Ramp(.68f,.82f,v)*Ramp(.48f,.61f,u)*(1-Ramp(.71f,.8f,u));
                Vector2 d = left.Offset(p)*lw + right.Offset(p)*rw + neck.Offset(p)*head;
                d += leftTips.Offset(p)*(lw*(1-Ramp(.15f,.38f,u)));
                d += rightTips.Offset(p)*(rw*Ramp(.80f,.96f,u));
                d.x += tail*(.014f*delayed+.021f*envelope*Mathf.Sin(t*4*Mathf.PI-(1-v)*1.6f));
                d.y += rise + tail*.006f*delayed;
                mesh.AddVert(frame.center+Vector2.Scale(p+d-Vector2.one*.5f,size),color,
                    new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,v)));
                if(x==0||y==0)continue;
                int i=y*(Columns+1)+x;
                mesh.AddTriangle(i-Columns-2,i-1,i);
                mesh.AddTriangle(i-Columns-2,i,i-Columns-1);
            }
        }
    }
}
