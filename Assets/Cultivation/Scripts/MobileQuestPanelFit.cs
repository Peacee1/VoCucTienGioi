using UnityEngine;using UnityEngine.UI;
[ExecuteAlways] public sealed class MobileQuestPanelFit:MonoBehaviour {
 void OnEnable(){Fit();}void LateUpdate(){Fit();}
 void Fit(){var r=transform as RectTransform;var p=transform.parent as RectTransform;if(!r||!p)return;r.anchorMin=r.anchorMax=new Vector2(.02f,.82f);r.pivot=new Vector2(0,1);r.anchoredPosition=Vector2.zero;var art=GetComponent<RawImage>();if(!art||!art.texture)return;float aspect=(art.texture.width*art.uvRect.width)/(art.texture.height*art.uvRect.height);float width=p.rect.width*.42f;r.sizeDelta=new Vector2(width,width/aspect);art.raycastTarget=true;}
}
