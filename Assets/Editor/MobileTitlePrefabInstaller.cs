using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad]
static class MobileTitlePrefabInstaller
{
 const string Flag="Library/InstallMobileTitlePrefabs.pending";
 static MobileTitlePrefabInstaller(){MobileEditorMigrations.Register(Check);}
 static void Check(){if(!File.Exists(Flag)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;Install();}
 [MenuItem("Tu Tien Online/Mobile/Cài prefab danh hiệu và FX")]
 public static void Install()
 {
  if(EditorApplication.isPlaying)return;
  var active=EditorSceneManager.GetActiveScene();if(active.isDirty){Debug.LogWarning("Lưu scene hiện tại trước khi gắn prefab danh hiệu.");return;}
  string dir="Assets/Resources/Mobile/UI/Titles";Directory.CreateDirectory(dir);
  string[] ids={"thien-duyen-hoi-tu","loi-dai-vo-song","van-thu-chi-ton","sect-master","kim-duyen-chi-ton"};
  string[] arts={"Title-ThienDuyenHoiTu","Title-LoiDaiVoSong","Title-VanThuChiTon","SectMasterTitle","Title-KimDuyenChiTon"};
  var prefabs=new GameObject[5];
  for(int n=0;n<ids.Length;n++)
  {
   string path=dir+"/"+ids[n]+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing){prefabs[n]=existing;continue;}
   var root=new GameObject(ids[n],typeof(RectTransform));var rect=root.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(260,85);
   var badge=new GameObject("Sprite danh hiệu",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();badge.transform.SetParent(root.transform,false);badge.texture=GameResources.Load<Texture2D>("Shared/Cultivation/"+arts[n]);badge.raycastTarget=false;badge.rectTransform.sizeDelta=new Vector2(260,260f*badge.texture.height/badge.texture.width);
   var fx=root.AddComponent<MobileTitlePrefabFx>();fx.titleId=ids[n];fx.badge=badge;int count=n==0?18:n==2?6:n==4?0:5;fx.effects=new RawImage[count];
   for(int i=0;i<count;i++){
    string art=n==0?"Peach-Petal":n==1?"Title-Violet-Lightning":n==2?"Title-Beast-Shockwave":"TitleLightning"+(i%3+1);
    var image=new GameObject("FX "+i+" · "+art,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();image.transform.SetParent(root.transform,false);image.texture=GameResources.Load<Texture2D>("Shared/Cultivation/"+art);image.raycastTarget=false;image.rectTransform.sizeDelta=n==0?Vector2.one*8:n==2?new Vector2(265,95):new Vector2(82,26);image.color=new Color(1,1,1,n==0?.65f:0);fx.effects[i]=image;
   }
   prefabs[n]=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
  }
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");Transform holder=null;
  foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name=="Equipped Title")holder=t;
  if(!holder){Debug.LogError("Missing native Equipped Title holder");return;}
  foreach(string id in ids){var old=holder.Find(id);if(old)Object.DestroyImmediate(old.gameObject);}
  var raw=holder.GetComponent<RawImage>();if(raw)raw.enabled=false;
  for(int i=0;i<ids.Length;i++){var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i],scene);go.transform.SetParent(holder,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=Vector2.zero;go.SetActive(i==0);}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();if(File.Exists(Flag))File.Delete(Flag);Debug.Log("MOBILE_TITLE_PREFABS_INSTALLED");
 }
}
