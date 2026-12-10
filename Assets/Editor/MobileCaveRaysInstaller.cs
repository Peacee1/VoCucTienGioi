using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
[InitializeOnLoad]
static class MobileCaveRaysInstaller
{
 const string Flag="Library/MobileCaveRays.pending";
 static MobileCaveRaysInstaller(){if(File.Exists(Flag))MobileEditorMigrations.Register(Install);}
 static void Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  if(EditorApplication.isUpdating||EditorApplication.isCompiling){MobileEditorMigrations.Register(Install);return;}
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");
  var bg=Camera.main.transform.Find("Cave Background");if(!bg)return;
  string path="Assets/Resources/Mobile/Courtyard/CaveSkylightRays.mat";
  var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Mobile/Courtyard/CaveSkylightRays.shader"));AssetDatabase.CreateAsset(mat,path);}
  mat.SetColor("_Color",new Color(.81f,.94f,.86f,.26f));mat.SetFloat("_Speed",.35f);
  var saved=bg.Find("Animated Skylight Rays");var go=saved?saved.gameObject:GameObject.CreatePrimitive(PrimitiveType.Quad);
  go.name="Animated Skylight Rays";go.transform.SetParent(bg,false);go.transform.localPosition=new Vector3(0,0,-.15f);go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
  var collider=go.GetComponent<Collider>();if(collider)Object.DestroyImmediate(collider);
  var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.sortingOrder=-940;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.Delete(Flag);
  Debug.Log("CAVE_SKYLIGHT_RAYS_INSTALLED");
 }
}
