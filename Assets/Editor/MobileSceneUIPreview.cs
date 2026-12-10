using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class MobileSceneUIPreview : EditorWindow
{
 static readonly string[] Keys={"Home","Character","Inventory","Equipment","Wings","Mounts","Relics","Titles","Outfits","Skills","Enhancement","Sect","Crystals"};
 static readonly string[] Labels={"Sân tu luyện / Taskbar","Nhân Vật","Túi Đồ","Trang bị","Cánh","Tọa Kỵ","Pháp Bảo","Danh Hiệu","Ngoại Trang","Kĩ Năng","Cường Hóa","Tông Môn","Huyền Tinh"};
 string selected="Home";Vector2 scroll;
 [MenuItem("Tu Tien Online/Mobile/Chỉnh toàn bộ UI trong Scene")]
 public static void OpenWindow(){GetWindow<MobileSceneUIPreview>("Mobile UI trong Scene").Show();}
 void OnGUI()
 {
  EditorGUILayout.LabelField("UI có sẵn trong KhuTapDich",EditorStyles.boldLabel);
  EditorGUILayout.HelpBox("Chọn trang để hiện đúng giao diện trong Scene/Game khi chưa Play. Sửa trực tiếp sprite, chữ và RectTransform trong Hierarchy. Không dựng UI khi chạy.",MessageType.Info);
  using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))
  {
   scroll=EditorGUILayout.BeginScrollView(scroll);
   for(int i=0;i<Keys.Length;i++)if(GUILayout.Button((selected==Keys[i]?"✓ ":"")+Labels[i],GUILayout.Height(30))){selected=Keys[i];ShowPage(selected);}
   EditorGUILayout.EndScrollView();
   EditorGUILayout.Space();
   foreach(string form in new[]{"Login Form","Register Form","Loading","Signed In"})if(GUILayout.Button("Entry · "+form)){ShowEntry(form);}
   if(GUILayout.Button("Hiện khung chi tiết vật phẩm")){ShowPage("Inventory");var root=Find("Inventory Scene Panel");if(root){var popup=root.transform.Find("Inventory Layout/Item Details");popup.gameObject.SetActive(true);Selection.activeGameObject=popup.gameObject;}}
  }
 }
 static void ShowEntry(string form)
 {
  if(EditorApplication.isPlaying)return;var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="MobileEntry"){if(scene.isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/MobileEntry.unity");}
  GameObject selected=null;foreach(string name in new[]{"Login Form","Register Form","Loading","Signed In"}){var go=Find(name);if(go){go.SetActive(name==form);if(name==form)selected=go;}}
  Selection.activeGameObject=selected;Canvas.ForceUpdateCanvases();SceneView.RepaintAll();EditorSceneManager.MarkSceneDirty(scene);
 }
 static GameObject Find(string name){foreach(var t in Resources.FindObjectsOfTypeAll<Transform>())if(t.name==name&&t.gameObject.scene.IsValid())return t.gameObject;return null;}
 public static void ShowPage(string key)
 {
  if(EditorApplication.isPlaying)return;
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="KhuTapDich"||!Find("Mobile Menus UI"))
  {
   if(scene.isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");
  }
  var menus=Find("Mobile Menus UI");menus.SetActive(true);
  foreach(Transform child in menus.transform)child.gameObject.SetActive(child.name==key);
  var inventory=Find("Inventory Scene Panel");if(inventory)inventory.SetActive(key=="Inventory");
  var focus=Find("Focus Return");if(focus)focus.GetComponent<Canvas>().enabled=false;
  GameObject selection=key=="Inventory"?inventory:key=="Home"?Find("Mobile Home UI"):menus.transform.Find(key).gameObject;
  Selection.activeGameObject=selection;Canvas.ForceUpdateCanvases();SceneView.RepaintAll();EditorSceneManager.MarkSceneDirty(scene);
 }
}
