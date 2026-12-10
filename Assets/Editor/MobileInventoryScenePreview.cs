using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
static class MobileInventoryScenePreview
{
 const string Flag="Library/ShowNativeInventory.pending";
 static MobileInventoryScenePreview(){EditorApplication.update+=Check;}
 [MenuItem("Tu Tien Online/Mobile/Mở Túi Đồ trong Scene")]
 public static void Open(){MobileSceneUIPreview.ShowPage("Inventory");}
 static void Check()
 {
  if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  File.Delete(Flag);Open();
 }
}
