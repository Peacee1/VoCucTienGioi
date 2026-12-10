using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad] static class MobileEquipmentBagInstall {
 static MobileEquipmentBagInstall(){MobileEditorMigrations.Register(Apply);}
 static void CopyRect(RectTransform a,RectTransform b){a.anchorMin=b.anchorMin;a.anchorMax=b.anchorMax;a.pivot=b.pivot;a.anchoredPosition=b.anchoredPosition;a.sizeDelta=b.sizeDelta;a.localScale=b.localScale;}
 static void Apply(){const string flag="Library/MobileEquipmentBagV3.pending";if(!System.IO.File.Exists(flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 var template=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Mobile/UI/Equipment/EquipmentPageTemplate.prefab");if(!template)return;var source=template.transform.Find("Layout");
 foreach(var root in Resources.FindObjectsOfTypeAll<RectTransform>()){if(!root)continue;if((root.name!="Equipment"&&root.name!="Enhancement")||!root.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(root.gameObject.scene))continue;var layout=root.Find("Layout");if(!layout)continue;
 foreach(string name in new[]{"Equipment Bag","Equipment Bag Heading","Equipment Actions"}){var old=layout.Find(name);if(old)Object.DestroyImmediate(old.gameObject);var clone=Object.Instantiate(source.Find(name).gameObject,layout,false);clone.name=name;}
 var content=layout.Find("Viewport/Content");var authored=source.Find("Viewport/Content");for(int i=0;i<6;i++){var old=content.Find("Row "+i);if(old)Object.DestroyImmediate(old.gameObject);var row=Object.Instantiate(authored.Find("Row "+i).gameObject,content,false);row.name="Row "+i;}
 CopyRect(content as RectTransform,authored as RectTransform);CopyRect(layout.Find("Viewport") as RectTransform,source.Find("Viewport") as RectTransform);var scroll=layout.Find("Viewport").GetComponent<UnityEngine.UI.ScrollRect>();if(scroll)scroll.vertical=false;
 foreach(string name in new[]{"Previous","Page","Next"})CopyRect(layout.Find(name) as RectTransform,source.Find(name) as RectTransform);
 EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);Debug.Log("MOBILE_EQUIPMENT_BAG_SAVED: "+root.name);}
 System.IO.File.Delete(flag);return;}
}
