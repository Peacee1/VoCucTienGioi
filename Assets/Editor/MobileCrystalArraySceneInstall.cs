using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad] static class MobileCrystalArraySceneInstall {
 static MobileCrystalArraySceneInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){const string flag="Library/MobileCrystalArrayNoStreamsV4.pending";if(!System.IO.File.Exists(flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 RectTransform layout=null;foreach(var r in Resources.FindObjectsOfTypeAll<RectTransform>())if(r.name=="Crystals"&&r.gameObject.scene.IsValid()&&!EditorSceneManager.IsPreviewScene(r.gameObject.scene)){layout=r.Find("Layout") as RectTransform;break;}if(!layout)return;
 if(!layout.Find("Crystal Array")||!layout.Find("Crystal Bag")){var authoredPage=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Mobile/UI/Crystals/CrystalPageTemplate.prefab");if(!authoredPage)return;var sourceLayout=authoredPage.transform.Find("Layout");foreach(string name in new[]{"Crystal Array","Crystal Bag","Bag Heading","Gem Actions"}){if(!layout.Find(name)&&sourceLayout.Find(name)){var clone=Object.Instantiate(sourceLayout.Find(name).gameObject,layout,false);clone.name=name;}}foreach(string name in new[]{"Previous","Page","Next"}){var target=layout.Find(name) as RectTransform;var authored=sourceLayout.Find(name) as RectTransform;if(target&&authored){target.anchoredPosition=authored.anchoredPosition;target.sizeDelta=authored.sizeDelta;}}}

 var crystalBag=layout.Find("Crystal Bag");if(crystalBag)for(int i=0;i<24;i++){var icon=crystalBag.Find("Gem slot "+i+"/Item Icon") as RectTransform;if(!icon)continue;icon.anchorMin=icon.anchorMax=icon.pivot=new Vector2(.5f,.5f);icon.anchoredPosition=Vector2.zero;icon.sizeDelta=new Vector2(50,50);icon.localScale=Vector3.one;}
 var array=layout.Find("Crystal Array");if(array)for(int i=0;i<6;i++){var wind=array.Find("Wind "+i);if(wind)wind.gameObject.SetActive(false);}
 var viewport=layout.Find("Viewport") as RectTransform;viewport.anchoredPosition=new Vector2(16,-555);viewport.sizeDelta=new Vector2(398,310);viewport.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);EditorSceneManager.SaveScene(layout.gameObject.scene);System.IO.File.Delete(flag);Debug.Log("MOBILE_CRYSTAL_ARRAY_SAVED");}
}
