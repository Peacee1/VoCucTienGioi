using System.Collections;
using UnityEngine;

// One component per authored page/overlay. SetVisible delays deactivation until exit finishes.
[DisallowMultipleComponent,RequireComponent(typeof(CanvasGroup))]
public sealed class MobileUIPanelMotion:MonoBehaviour
{
 public float openDuration=.20f,closeDuration=.13f,openScale=.975f;
 public bool scalePanel=true;
 CanvasGroup group;
 Coroutine transition;
 Vector3 restScale;
 bool captured,presented,wantedVisible,suppressEnable;
 static int setupDepth;
 public static void BeginSetup(){setupDepth++;}
 public static void EndSetup(){setupDepth=Mathf.Max(0,setupDepth-1);}
 public bool IsTransitioning=>transition!=null;
 public bool IsShown=>gameObject.activeSelf&&wantedVisible;
 void Capture(){if(captured)return;group=GetComponent<CanvasGroup>();restScale=transform.localScale;captured=true;}
 void OnEnable(){Capture();wantedVisible=true;if(!Application.isPlaying||suppressEnable||setupDepth>0){ResetVisual();return;}presented=true;bool parentOpening=false;for(var p=transform.parent;p;p=p.parent){var parent=p.GetComponent<MobileUIPanelMotion>();if(parent&&parent.IsTransitioning&&parent.wantedVisible){parentOpening=true;break;}}if(parentOpening)ResetVisual();else Begin(true);}
 void OnDisable(){if(transition!=null)StopCoroutine(transition);transition=null;wantedVisible=false;ResetVisual();}
 void ResetVisual(){if(!captured)return;if(scalePanel)transform.localScale=restScale;if(group){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}}
 public static bool IsVisible(GameObject target){if(!target||!target.activeSelf)return false;var panel=target.GetComponent<MobileUIPanelMotion>();return !panel||panel.wantedVisible;}
 public static bool IsVisibleInHierarchy(GameObject target){if(!target||!target.activeInHierarchy)return false;for(var p=target.transform;p;p=p.parent){var panel=p.GetComponent<MobileUIPanelMotion>();if(panel&&!panel.wantedVisible)return false;}return true;}
 public static void SetVisible(GameObject target,bool visible,bool immediate=false){if(!target)return;var panel=target.GetComponent<MobileUIPanelMotion>();if(!Application.isPlaying||!panel){target.SetActive(visible);return;}panel.Set(visible,immediate||setupDepth>0);}
 void Set(bool visible,bool immediate){Capture();if(immediate||(!visible&&!presented)){if(transition!=null)StopCoroutine(transition);transition=null;wantedVisible=visible;ResetVisual();suppressEnable=true;gameObject.SetActive(visible);suppressEnable=false;return;}
  // A hidden ancestor prevents coroutines; OnEnable will animate once the parent is shown.
  if(!gameObject.activeInHierarchy){if(transition!=null)StopCoroutine(transition);transition=null;wantedVisible=visible;ResetVisual();gameObject.SetActive(visible);return;}
  if(visible){if(!gameObject.activeSelf){gameObject.SetActive(true);return;}if(wantedVisible)return;wantedVisible=true;Begin(true);}else{if(!gameObject.activeSelf||!wantedVisible)return;wantedVisible=false;Begin(false);}
 }
 void Begin(bool opening){if(transition!=null)StopCoroutine(transition);transition=StartCoroutine(Animate(opening));}
 IEnumerator Animate(bool opening){group.interactable=opening;group.blocksRaycasts=opening;float fromAlpha=group.alpha;Vector3 fromScale=transform.localScale;if(opening&&fromAlpha>=.999f){fromAlpha=0;if(scalePanel)fromScale=restScale*openScale;}float duration=Mathf.Max(.03f,opening?openDuration:closeDuration);Vector3 toScale=restScale*(opening||!scalePanel?1:openScale);
  for(float t=0;t<duration;t+=Time.unscaledDeltaTime){float p=1-Mathf.Pow(1-Mathf.Clamp01(t/duration),3);group.alpha=Mathf.Lerp(fromAlpha,opening?1:0,p);if(scalePanel)transform.localScale=Vector3.LerpUnclamped(fromScale,toScale,p);yield return null;}
  transition=null;if(opening){ResetVisual();}else{gameObject.SetActive(false);}
 }
}
