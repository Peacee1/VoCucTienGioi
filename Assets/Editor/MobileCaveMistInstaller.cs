using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class MobileCaveMistInstaller
{
 const string Flag="Library/MobileCaveMist.pending";
 static MobileCaveMistInstaller(){if(File.Exists(Flag))MobileEditorMigrations.Register(Install);}
 static void Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  if(EditorApplication.isUpdating||EditorApplication.isCompiling){MobileEditorMigrations.Register(Install);return;}
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");
  var bg=Camera.main.transform.Find("Cave Background");if(!bg)return;
  string path="Assets/Resources/Mobile/Courtyard/CaveCornerMist.mat";
  var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Mobile/Courtyard/CaveCornerMist.shader"));AssetDatabase.CreateAsset(mat,path);}
  mat.SetColor("_Color",new Color(.28f,.49f,.50f,.85f));mat.SetFloat("_Density",.95f);mat.SetFloat("_Speed",.24f);
  var saved=bg.Find("Animated Corner Mist");var go=saved?saved.gameObject:GameObject.CreatePrimitive(PrimitiveType.Quad);
  go.name="Animated Corner Mist";go.transform.SetParent(bg,false);go.transform.localPosition=new Vector3(0,0,-.1f);go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
  var collider=go.GetComponent<Collider>();if(collider)Object.DestroyImmediate(collider);
  var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.sortingOrder=-950;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.Delete(Flag);
  Debug.Log("CAVE_CORNER_MIST_INSTALLED");
 }
}
