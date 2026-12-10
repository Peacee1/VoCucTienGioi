using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Native scene component: feedback only, never changes actions or creates UI.
[DisallowMultipleComponent]
public sealed class MobileUIFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
 IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler
{
 public RectTransform visual;
 public Graphic glow;
 public float hoverScale=1.035f, pressedScale=.95f, clickScale=1.065f;
 public float glowMultiplier=1.5f, duration=.12f;
 public bool taskbar;
 public bool reactWhenDisabled;
 Selectable control;
 Vector3 restScale;
 Color restGlow;
 Coroutine motion;
 bool captured,over,pressed;
 void Awake(){Capture();}
 void Capture(){if(captured)return;control=GetComponent<Selectable>();if(name=="Back"||name=="Back button hit area"){var artwork=transform.parent?transform.parent.Find("Back Artwork") as RectTransform:null;if(!artwork)artwork=transform.Find("Artwork") as RectTransform;if(artwork)visual=artwork;}if(!visual)visual=transform as RectTransform;if(!visual)return;restScale=visual.localScale;if(glow)restGlow=glow.color;captured=true;}
 bool CanReact()=>isActiveAndEnabled&&MobileUIPanelMotion.IsVisibleInHierarchy(gameObject)&&(!control||(control.IsActive()&&(control.IsInteractable()||reactWhenDisabled)));
 bool CanClickReact()=>CanReact()||(!reactWhenDisabled&&isActiveAndEnabled&&control&&control.IsActive()&&control.interactable);

 void OnEnable(){Capture();ResetVisual();}
 void OnDisable(){if(motion!=null)StopCoroutine(motion);motion=null;ResetVisual();}
 void ResetVisual(){over=pressed=false;if(captured&&visual)visual.localScale=restScale;if(captured&&glow)glow.color=restGlow;}
 public void OnPointerEnter(PointerEventData e){if(!CanReact())return;over=true;Animate(false);}
 public void OnPointerExit(PointerEventData e){over=false;if(!pressed)Animate(false);}
 public void OnPointerDown(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left||!CanReact())return;pressed=true;Animate(false);}
 public void OnPointerUp(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left)return;pressed=false;if(e is ExtendedPointerEventData pointer&&pointer.pointerType==UIPointerType.Touch)over=false;Animate(false);}
 public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&CanClickReact())Animate(true);}
 public void OnSelect(BaseEventData e){if(!over&&CanReact())Animate(true);}
 public void OnDeselect(BaseEventData e){if(!over&&!pressed)Animate(false);}
 void Animate(bool pulse){if(!captured||!visual||!isActiveAndEnabled)return;if(motion!=null)StopCoroutine(motion);motion=StartCoroutine(Play(pulse));}
 void Apply(float scale,float light){if(visual)visual.localScale=restScale*scale;if(glow){var c=restGlow;c.a=Mathf.Clamp01(restGlow.a*light);glow.color=c;}}
 IEnumerator Play(bool pulse){
  float start=restScale.x!=0?visual.localScale.x/restScale.x:1;
  float startLight=glow&&restGlow.a>0?glow.color.a/restGlow.a:1;
  float target=CanReact()?(pressed?pressedScale:over?hoverScale:1):1;
  float targetLight=CanReact()&&(over||pressed)?glowMultiplier:1;
  if(pulse){float punch=taskbar?Mathf.Max(clickScale,hoverScale):clickScale;for(float t=0;t<.07f;t+=Time.unscaledDeltaTime){float p=Mathf.SmoothStep(0,1,t/.07f);Apply(Mathf.Lerp(start,punch,p),Mathf.Lerp(startLight,glowMultiplier,p));yield return null;}start=punch;startLight=glowMultiplier;}
  float length=Mathf.Max(.03f,duration);for(float t=0;t<length;t+=Time.unscaledDeltaTime){float p=1-Mathf.Pow(1-Mathf.Clamp01(t/length),3);Apply(Mathf.Lerp(start,target,p),Mathf.Lerp(startLight,targetLight,p));yield return null;}
  Apply(target,targetLight);
  // Only the hovered control stays awake; disabled controls cannot retain a hover glow.
  while(over&&CanReact())yield return null;
  if(!CanReact())Apply(1,1);
  motion=null;
 }
}
