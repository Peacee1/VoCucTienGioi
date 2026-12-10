using UnityEngine;
using UnityEngine.EventSystems;

public sealed class NganSuongHoRig : MonoBehaviour, IPointerClickHandler
{
    public RectTransform stage;
    public NganSuongTailSkin[] tails;
    public NganSuongBodySkin body;
    float clock, displayTime=1;
    public void OnPointerClick(PointerEventData data) { if(data.button==PointerEventData.InputButton.Left) PlayDisplay(); }
    public void PlayDisplay() { if(displayTime>=1)displayTime=0; }
    void LateUpdate()
    {
        Rect area=((RectTransform)transform).rect;
        float scale=Mathf.Min(area.width/stage.sizeDelta.x,area.height/stage.sizeDelta.y);
        stage.localScale=Vector3.one*scale;
        clock=Mathf.Repeat(clock+Time.unscaledDeltaTime*1.65f,2*Mathf.PI);
        displayTime=Mathf.Min(1,displayTime+Time.unscaledDeltaTime/1.7f);
        float show=Mathf.Sin(displayTime*Mathf.PI);
        stage.anchoredPosition=new Vector2(0,(2*Mathf.Sin(clock)+4*show)*scale);
        if (body) body.Pose(clock, show * show);
        foreach(var tail in tails)tail.Pose(clock,show*show);
    }
}
