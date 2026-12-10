using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad] static class MobileCollectionScrollInstall
{
 const string Flag="Library/MobileCollectionScroll.pending";
 static MobileCollectionScrollInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){
 if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 int pages=0;
 foreach(var page in Resources.FindObjectsOfTypeAll<RectTransform>()){
 if(!page||!page.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(page.gameObject.scene))continue;
 int capacity=page.name=="Wings"?25:page.name=="Relics"?30:page.name=="Titles"?12:0;if(capacity==0)continue;
 var layout=page.Find("Layout");var content=layout?layout.Find("Viewport/Content") as RectTransform:null;if(!content)continue;
 foreach(string name in new[]{"Page","Previous","Next"}){var control=layout.Find(name);if(control)control.gameObject.SetActive(false);}
 var template=content.Find("Row 0");if(!template)continue;
 for(int i=0;i<capacity;i++){
 var row=content.Find("Row "+i) as RectTransform;
 if(!row){row=Object.Instantiate(template.gameObject,content).GetComponent<RectTransform>();row.name="Row "+i;}
 row.anchoredPosition=new Vector2(0,-250*i);row.gameObject.SetActive(false);
 }
 var scroll=layout.GetComponentInChildren<ScrollRect>(true);if(scroll){scroll.movementType=ScrollRect.MovementType.Clamped;scroll.vertical=true;scroll.horizontal=false;}
 content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(744,capacity*250));
 EditorSceneManager.MarkSceneDirty(page.gameObject.scene);EditorSceneManager.SaveScene(page.gameObject.scene);pages++;
 }
 if(pages==3){File.Delete(Flag);Debug.Log("MOBILE_COLLECTION_SCROLL_SAVED");}
 }
}
