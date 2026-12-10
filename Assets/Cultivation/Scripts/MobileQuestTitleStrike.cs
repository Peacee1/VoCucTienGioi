using UnityEngine;using UnityEngine.UI;
[RequireComponent(typeof(Text))] public sealed class MobileQuestTitleStrike:BaseMeshEffect {
 public bool claimed;string lastText;float lastWidth=-1;readonly TextGenerator generator=new TextGenerator();
 public override void ModifyMesh(VertexHelper mesh){}
 public void SetClaimed(bool value){claimed=value;RefreshLine();}
 protected override void OnEnable(){base.OnEnable();RefreshLine();}
 void LateUpdate(){if(claimed)RefreshLine();}
 void RefreshLine(){var line=transform.Find("Title Strike") as RectTransform;if(!line)return;line.gameObject.SetActive(claimed);if(!claimed)return;var text=GetComponent<Text>();if(lastText==text.text&&Mathf.Approximately(lastWidth,text.rectTransform.rect.width))return;lastText=text.text;lastWidth=text.rectTransform.rect.width;string title=(text.text??"").Split('\n')[0];var settings=text.GetGenerationSettings(new Vector2(10000,text.rectTransform.rect.height));settings.generateOutOfBounds=true;float width=generator.GetPreferredWidth(title,settings)/text.pixelsPerUnit;line.anchorMin=line.anchorMax=new Vector2(0,1);line.pivot=new Vector2(0,.5f);line.anchoredPosition=new Vector2(0,-text.fontSize*.58f);line.sizeDelta=new Vector2(Mathf.Min(text.rectTransform.rect.width,width),2);line.SetAsLastSibling();}
}
