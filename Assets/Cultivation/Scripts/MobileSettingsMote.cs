using UnityEngine;using UnityEngine.UI;
public sealed class MobileSettingsMote:MonoBehaviour {
 public Vector2 origin;public float phase,speed=1;public Vector2 drift;RawImage image;
 void OnEnable(){image=GetComponent<RawImage>();}
 void Update(){float t=Time.unscaledTime*speed+phase;var r=transform as RectTransform;r.anchoredPosition=origin+new Vector2(Mathf.Sin(t*.5f)*drift.x,Mathf.Sin(t*.36f)*drift.y);if(image)image.color=new Color(1,.91f,.55f,.25f+.45f*(.5f+.5f*Mathf.Sin(t)));}
}
