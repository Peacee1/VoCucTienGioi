using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MobileJoystick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler,IInitializePotentialDragHandler
{
    public Vector2 Value {get;private set;}
    RectTransform knob,visual;CanvasGroup visibility;int activePointer=int.MinValue;
    RectTransform touchArea;
    Vector2 homePosition;
    Vector2 touchOrigin;
    void Awake()
    {
        touchArea=(RectTransform)transform;
        visual=(RectTransform)transform.Find("Visual");
        homePosition=visual.anchoredPosition;
        knob=(RectTransform)visual.Find("Handle");visibility=visual.GetComponent<CanvasGroup>();
        if(!visibility)visibility=visual.gameObject.AddComponent<CanvasGroup>();
        visibility.blocksRaycasts=false;visibility.alpha=.72f;
    }
    internal void ApplySectArt(string sect)
    {
        if(!visual)visual=transform.Find("Visual") as RectTransform;
        if(visual&&!knob)knob=visual.Find("Handle") as RectTransform;
        if(!visual||!knob)return;
        string prefix="Mobile/UI/Expedition/Joystick-"+sect;
        SetArt(visual.GetComponent<Image>(),GameResources.Load<Sprite>(prefix+"-Base"));
        SetArt(knob.GetComponent<Image>(),GameResources.Load<Sprite>(prefix+"-Handle"));
    }
    static void SetArt(Image image,Sprite sprite)
    {
        if(!image||!sprite)return;
        image.sprite=sprite;
        image.color=Color.white;
        image.preserveAspect=true;
    }
    public void OnInitializePotentialDrag(PointerEventData e)=>e.useDragThreshold=false;
    public void OnPointerDown(PointerEventData e)
    {
        if(activePointer!=int.MinValue || e.button!=PointerEventData.InputButton.Left)return;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(touchArea,e.position,e.pressEventCamera,out touchOrigin))return;
        activePointer=e.pointerId;
        float margin=visual.rect.width*.5f;
        var bounds=touchArea.rect;
        visual.anchoredPosition=new Vector2(
            Mathf.Clamp(touchOrigin.x,bounds.xMin+margin,Mathf.Max(bounds.xMin+margin,bounds.xMax-margin)),
            Mathf.Clamp(touchOrigin.y,bounds.yMin+margin,Mathf.Max(bounds.yMin+margin,bounds.yMax-margin)));
        visibility.alpha=1;
    }
    public void OnDrag(PointerEventData e)
    {
        if(e.pointerId!=activePointer)return;
        if(RectTransformUtility.ScreenPointToLocalPointInRectangle(touchArea,e.position,e.pressEventCamera,out var p))
        {float radius=visual.rect.width*.32f;Value=Vector2.ClampMagnitude((p-touchOrigin)/radius,1);knob.anchoredPosition=Value*radius;}
    }
    public void OnPointerUp(PointerEventData e){if(e.pointerId==activePointer)ResetStick();}
    void OnDisable(){ResetStick();}
    void OnApplicationFocus(bool focused){if(!focused)ResetStick();}
    void OnApplicationPause(bool paused){if(paused)ResetStick();}
    void ResetStick(){Value=Vector2.zero;activePointer=int.MinValue;if(knob)knob.anchoredPosition=Vector2.zero;if(visual)visual.anchoredPosition=homePosition;if(visibility)visibility.alpha=.72f;}
}
