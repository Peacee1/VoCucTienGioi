using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad] static class MobileTitleCardsInstall
{
 const string Flag="Library/MobileTitleCardsV1.pending";
 static MobileTitleCardsInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){
 if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Canh/Sprites/Wing-Card.png");if(!texture)return;
 string[] ids={"thien-duyen-hoi-tu","loi-dai-vo-song","van-thu-chi-ton","sect-master","kim-duyen-chi-ton"};
 foreach(var page in Resources.FindObjectsOfTypeAll<RectTransform>()){
 if(!page||page.name!="Titles"||!page.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(page.gameObject.scene))continue;
 var content=page.Find("Layout/Viewport/Content");if(!content)continue;
 for(int i=0;i<12;i++){
 var row=content.Find("Row "+i);if(!row)continue;
 var bg=row.GetComponent<RawImage>();if(bg){bg.texture=texture;bg.color=Color.white;bg.material=null;bg.uvRect=new Rect(.02f,.04f,.96f,.92f);}
 var icon=row.Find("Icon") as RectTransform;if(!icon)continue;
 foreach(string id in ids){
 var child=icon.Find(id) as RectTransform;
 if(!child){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/DanhHieu/Prefabs/"+id+".prefab");if(!prefab)return;child=((GameObject)PrefabUtility.InstantiatePrefab(prefab,icon)).GetComponent<RectTransform>();child.name=id;}
 child.anchorMin=child.anchorMax=child.pivot=new Vector2(.5f,.5f);child.anchoredPosition=Vector2.zero;
 // Prefab effects are authored around a 284-wide badge.
 child.localScale=Vector3.one*(icon.rect.width/284f);child.gameObject.SetActive(i<ids.Length&&id==ids[i]);
 }
 icon.GetComponent<RawImage>().enabled=false;
 var label=row.Find("Primary/Label");if(label)label.GetComponent<Text>().text="Mặc";
 }
 EditorSceneManager.MarkSceneDirty(page.gameObject.scene);EditorSceneManager.SaveScene(page.gameObject.scene);File.Delete(Flag);Debug.Log("MOBILE_TITLE_CARDS_SAVED: shared wing frame and prefab FX");return;
 }
 }
}
