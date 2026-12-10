using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileFishingPond
{
    private Button stoneButton;
    private Text stepPopup;
    private FishingWaterImpacts waterImpacts;
    private bool throwingStone;
    private int contacts, hop;
    private float hopStart, hopDuration, hopHeight, splashTime = -10;
    private Vector2 hopFrom, hopTo, firstTouch, lastTouch, splashAt;
    private Vector2[] fleeOffset, fleeSpeed;

    private void SetupStones()
    {
        waterImpacts = canvas.GetComponentInChildren<FishingLakeAtmosphere>().Water;
        stoneButton = RodButton((RectTransform)back.transform.parent,"Ném đá",Vector2.one,
            new Vector2(-54,-84),new Vector2(100,43));
        stoneButton.transform.SetSiblingIndex(changeRod.transform.GetSiblingIndex());
        stoneButton.onClick.AddListener(ThrowAtRandomFish);
        stepPopup = new GameObject("Số bước lia đá", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline)).GetComponent<Text>();
        var popupRect = stepPopup.rectTransform;
        popupRect.SetParent(rectTransform,false);
        popupRect.anchorMin = popupRect.anchorMax = rectTransform.pivot;
        popupRect.sizeDelta = new Vector2(100,36);
        stepPopup.font = status.font;
        stepPopup.fontSize = 20;
        stepPopup.fontStyle = FontStyle.Bold;
        stepPopup.alignment = TextAnchor.MiddleCenter;
        stepPopup.color = new Color(1f,.88f,.54f);
        stepPopup.raycastTarget = false;
        var outline = stepPopup.GetComponent<Outline>();
        outline.effectColor = new Color(.05f,.12f,.14f,.9f);
        outline.effectDistance = new Vector2(1.3f,-1.3f);
        stepPopup.enabled = false;
        fleeOffset = new Vector2[shoal.Length];
        fleeSpeed = new Vector2[shoal.Length];
    }

    private void ThrowAtRandomFish()
    {
        if (leaving || throwingStone || loadingRods || rodMenu.activeSelf || phase != Phase.Ready) return;
        RawImage chosen = null;
        int available = 0;
        foreach (var fish in shoal)
        {
            if (!fish || !fish.isActiveAndEnabled) continue;
            available++;
            if (Random.Range(0,available)==0) chosen=fish;
        }
        if (!chosen) return;
        var body=chosen.rectTransform;
        var center=rectTransform.InverseTransformPoint(body.TransformPoint(body.rect.center));
        ThrowStone(Rect.PointToNormalized(rectTransform.rect,center));
    }

    private static int RollContacts()
    {
        const float ratio = .84f;
        float draw = Random.value * (1f-Mathf.Pow(ratio,30))/(1f-ratio);
        float weight=1;
        for (int n=1;n<30;n++){
            if (draw < weight) return n;
            draw-=weight;
            weight*=ratio;
        }
        return 30;
    }

    private void ThrowStone(Vector2 targetUv)
    {
        recastAt = float.PositiveInfinity;
        throwingStone=true;
        stepPopup.enabled=false;
        contacts=RollContacts();
        hop=0;
        Rect bounds=rectTransform.rect;
        Vector2 start=new Vector2(.22f,.21f);
        firstTouch=Rect.NormalizedToPoint(bounds,targetUv);
        Vector2 travel=(targetUv-start).normalized;
        Vector2 margin=new Vector2(travel.x>=0 ? .95f-targetUv.x : targetUv.x-.05f,.68f-targetUv.y);
        float distance=Mathf.Min(.45f,Mathf.Min(margin.x/Mathf.Max(.001f,Mathf.Abs(travel.x)),margin.y/Mathf.Max(.001f,travel.y)));
        lastTouch=Rect.NormalizedToPoint(bounds,targetUv+travel*Mathf.Min(distance,.047f*(contacts-1)));
        hopFrom=Rect.NormalizedToPoint(bounds,start);
        hopTo=firstTouch;
        hopHeight=bounds.height*.10f;
        hopStart=Time.unscaledTime;
        hopDuration=.48f;
        status.text="Đang lia đá…";
    }

    private void TickStone(float now)
    {
        while (throwingStone && now>=hopStart+hopDuration)
        {
            hopStart+=hopDuration;
            hop++;
            float energy=Mathf.Pow(.88f,hop-1);
            splashTime=hopStart;
            splashAt=hopTo;
            stepPopup.text="Bước "+hop;
            stepPopup.enabled=true;
            waterImpacts.Touch(rectTransform.TransformPoint(hopTo),.55f+.95f*energy);
            ScareFish(hopTo,energy);
            if (hop>=contacts){
                throwingStone=false;
                status.text="Đá chìm sau "+contacts+" lần chạm nước.";
                break;
            }
            hopFrom=hopTo;
            float fraction=(1-Mathf.Pow(.96f,hop))/(1-Mathf.Pow(.96f,contacts-1));
            hopTo=Vector2.Lerp(firstTouch,lastTouch,fraction);
            hopDuration=.12f+.26f*energy;
            hopHeight=rectTransform.rect.height*(.006f+.040f*energy);
        }
        if (stepPopup.enabled)
        {
            float age=Mathf.Max(0,now-splashTime);
            float duration=throwingStone ? .48f : 1.25f;
            float f=Mathf.Clamp01(age/duration);
            var label=stepPopup.rectTransform;
            Rect bounds=rectTransform.rect;
            label.anchoredPosition=new Vector2(Mathf.Clamp(splashAt.x,bounds.xMin+55,bounds.xMax-55),splashAt.y+24+12*f);
            label.localScale=Vector3.one*(1+.12f*(1-Mathf.SmoothStep(0,1,age/.14f)));
            stepPopup.canvasRenderer.SetAlpha(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,f)));
            stepPopup.enabled=f<1;
        }
        bool idle=phase==Phase.Ready && !loadingRods && !rodMenu.activeSelf;
        stoneButton.interactable=idle && !throwingStone;
        if (phase==Phase.Ready) action.interactable=!throwingStone;
        changeRod.interactable=idle && !throwingStone;
    }

    private void ScareFish(Vector2 impact,float energy)
    {
        Vector3 world=rectTransform.TransformPoint(impact);
        for(int i=0;i<shoal.Length;i++){
            var fish=shoal[i].rectTransform;
            var parent=(RectTransform)fish.parent;
            Vector2 away=(Vector2)fish.localPosition-(Vector2)parent.InverseTransformPoint(world);
            float radius=parent.rect.width*(.14f+.14f*energy);
            if(away.magnitude>=radius)continue;
            Vector2 dir=away.sqrMagnitude<1 ? Vector2.right : away.normalized;
            Vector2 impulse=dir*(.22f+.38f*energy)*(1-away.magnitude/radius);
            fleeSpeed[i]+=Vector2.Scale(impulse,new Vector2(1,parent.rect.width/parent.rect.height));
            fleeSpeed[i]=Vector2.ClampMagnitude(fleeSpeed[i],.7f);
        }
    }

    private void StoneArt(VertexHelper mesh,float now,float u)
    {
        if(throwingStone){
            float f=Mathf.Clamp01((now-hopStart)/hopDuration);
            Vector2 p=Vector2.Lerp(hopFrom,hopTo,f)+Vector2.up*(4*f*(1-f)*hopHeight);
            Pebble(mesh,p,u*(hop==0?1:.85f),now);
        }
        float t=(now-splashTime)/.32f;
        if(t<0 || t>=1)return;
        for(int i=0;i<5;i++){
            Vector2 drop=splashAt+new Vector2((i-2)*9*t,(15+5*Mathf.Cos(i))*4*t*(1-t))*u;
            Stroke(mesh,drop,drop+Vector2.up*3*u,2*u,Color.Lerp(Color.white,new Color(.78f,.99f,1,0),t));
        }
        if(!throwingStone && t<.7f) Pebble(mesh,splashAt-Vector2.up*(6*t*u),u*(1-t/.7f),now);
    }

    private static void Pebble(VertexHelper mesh,Vector2 p,float size,float now)
    {
        int k=mesh.currentVertCount;
        for(int i=0;i<6;i++){
            float a=i*Mathf.PI/3;
            Vector2 v=new Vector2(6*Mathf.Cos(a), (2.8f+.8f*Mathf.Cos(now*18))*Mathf.Sin(a));
            mesh.AddVert(p+v*size,i<3 ? new Color(.65f,.69f,.65f) : new Color(.24f,.29f,.28f),Vector2.zero);
        }
        for(int i=1;i<5;i++)mesh.AddTriangle(k,k+i,k+i+1);
    }
}
