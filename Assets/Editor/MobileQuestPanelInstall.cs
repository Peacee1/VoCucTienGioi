using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad] static class MobileQuestPanelInstall
{
 const string Flag="Library/MobileQuestPanel.pending";
 static MobileQuestPanelInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){
 if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 const string path="Assets/Resources/Mobile/UI/Quests/Quest-Panel.png";
 var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(!texture)return;
 foreach(var home in Resources.FindObjectsOfTypeAll<RectTransform>()){
 if(!home||home.name!="Mobile Home UI"||!home.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(home.gameObject.scene))continue;
 var safe=home.Find("Safe Area") as RectTransform;if(!safe)continue;
 var root=safe.Find("Quest HUD") as RectTransform;
 if(!root){root=new GameObject("Quest HUD",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RectTransform>();root.SetParent(safe,false);}
 // Reference screenshot: left edge 2%, top 18%, width 39% of portrait safe area.
 root.anchorMin=new Vector2(.02f,.69f);root.anchorMax=new Vector2(.41f,.82f);root.pivot=new Vector2(0,1);root.offsetMin=root.offsetMax=Vector2.zero;
 var art=root.GetComponent<RawImage>();art.texture=texture;art.color=Color.white;art.raycastTarget=true;
 art.uvRect=new Rect(0.041614907f,0.100307062f,0.915527950f,0.842374616f);if(!root.GetComponent<MobileQuestPanelFit>())root.gameObject.AddComponent<MobileQuestPanelFit>();
 EditorSceneManager.MarkSceneDirty(home.gameObject.scene);EditorSceneManager.SaveScene(home.gameObject.scene);File.Delete(Flag);Debug.Log("MOBILE_QUEST_PANEL_SAVED");return;
 }
 }
}
