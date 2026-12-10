using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad]static class MobileQuestBoardInstall{
 static MobileQuestBoardInstall(){MobileEditorMigrations.Register(Apply);}
 static RectTransform Rect(string n,Transform p,Vector2 pos,Vector2 size){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
 static Font font;
 static Text Label(string n,Transform p,string value,Vector2 pos,Vector2 size,int fs){var r=Rect(n,p,pos,size);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=fs;t.color=new Color(.9f,.94f,.85f);t.raycastTarget=false;return t;}
 static Button Button(string n,Transform p,string value,Vector2 pos,Vector2 size){var r=Rect(n,p,pos,size);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.10f,.25f,.28f,.98f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;var t=Label("Label",r,value,Vector2.zero,size,13);t.alignment=TextAnchor.MiddleCenter;return b;}
 static void Apply(){const string flag="Library/MobileQuestBoard.pending";if(!File.Exists(flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 foreach(var hud in Resources.FindObjectsOfTypeAll<RectTransform>()){
 if(!hud||hud.name!="Quest HUD"||!hud.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(hud.gameObject.scene))continue;if(hud.GetComponent<MobileQuestBoard>()){File.Delete(flag);return;}
 font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Shared/Cultivation/Fonts/BeVietnamPro-SemiBold.ttf");
 var board=hud.gameObject.AddComponent<MobileQuestBoard>();board.compact=Label("Quest summary",hud,"Đang tải nhiệm vụ…",new Vector2(12,-45),new Vector2(155,55),12);
 // Compact panel follows safe-area proportions; its labels use the same reference canvas units.
 board.compact.rectTransform.anchorMin=new Vector2(.06f,.08f);board.compact.rectTransform.anchorMax=new Vector2(.94f,.65f);board.compact.rectTransform.offsetMin=board.compact.rectTransform.offsetMax=Vector2.zero;
 var hit=hud.GetComponent<RawImage>();hit.raycastTarget=true;board.open=hud.gameObject.AddComponent<Button>();board.open.targetGraphic=hit;
 var root=Rect("Quest Details",hud.parent,new Vector2(12,-100),new Vector2(406,780));root.gameObject.AddComponent<MobileUILayout>();root.anchorMin=root.anchorMax=new Vector2(0,1);var bg=root.gameObject.AddComponent<Image>();bg.color=new Color(.03f,.09f,.12f,.99f);root.SetAsLastSibling();board.details=root.gameObject;
 Label("Heading",root,"Nhiệm Vụ",new Vector2(18,-12),new Vector2(260,36),24);board.close=Button("Close",root,"Đóng",new Vector2(320,-12),new Vector2(70,36));
 board.labels=new Text[8];board.claims=new Button[8];
 for(int i=0;i<8;i++){board.labels[i]=Label("Mission "+i,root,"",new Vector2(16,-64-i*78),new Vector2(264,72),15);board.claims[i]=Button("Claim "+i,root,"Chưa đạt",new Vector2(286,-72-i*78),new Vector2(104,40));}
 board.feedback=Label("Feedback",root,"",new Vector2(16,-708),new Vector2(374,60),13);root.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);EditorSceneManager.SaveScene(hud.gameObject.scene);File.Delete(flag);Debug.Log("MOBILE_QUEST_BOARD_SAVED");return;
 }}
}
