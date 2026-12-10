using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad] static class MobileRelicCardBackgroundInstall
{
 const string Flag="Library/MobileRelicCardBackground.pending";
 static MobileRelicCardBackgroundInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){
 if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Canh/Sprites/Wing-Card.png");if(!texture)return;
 foreach(var page in Resources.FindObjectsOfTypeAll<RectTransform>()){
 if(!page||page.name!="Relics"||!page.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(page.gameObject.scene))continue;
 var content=page.Find("Layout/Viewport/Content");if(!content)continue;int count=0;
 for(int i=0;i<12;i++){var row=content.Find("Row "+i);if(!row)continue;var bg=row.GetComponent<RawImage>();if(!bg)continue;bg.texture=texture;bg.material=null;bg.color=Color.white;bg.enabled=true;bg.uvRect=new Rect(0.023241590214067277f,0.0446985446985447f,0.9535168195718654f,0.9137214137214137f);count++;}
 if(count!=12)return;
 EditorSceneManager.MarkSceneDirty(page.gameObject.scene);EditorSceneManager.SaveScene(page.gameObject.scene);File.Delete(Flag);Debug.Log("MOBILE_RELIC_CARD_BACKGROUNDS_SAVED");return;
 }
 }
}
