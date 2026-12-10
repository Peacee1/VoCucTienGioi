using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.UI;using System.IO;
[InitializeOnLoad] static class MobileMailboxNativeInstall {
 static bool running;
 static MobileMailboxNativeInstall(){MobileEditorMigrations.Register(Apply);}
 static void Apply(){const string flag="Library/MobileMailboxRewardSlotsV6.pending";if(running||!File.Exists(flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Mobile/KhuTapDich.unity");if(!scene.IsValid()||!scene.isLoaded)return;Transform home=null;
 foreach(var root in scene.GetRootGameObjects())foreach(var tr in root.GetComponentsInChildren<Transform>(true))if(tr.name=="Mobile Home UI")home=tr;
 if(!home)return;running=true;try{
 const string path="Assets/Resources/Thu/Prefabs/MailPanel.prefab";
 AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)return;int count=prefab.GetComponentsInChildren<RawImage>(true).Length;
 foreach(var image in prefab.GetComponentsInChildren<RawImage>(true))if(image.uvRect.width<=0||image.uvRect.height<=0){Debug.LogError("MAILBOX_IMPORT_FAILED: zero UV on "+image.name);return;}
 if(count<140){Debug.LogError("MAILBOX_IMPORT_FAILED: expected at least 140 UGUI images, got "+count);return;}
 var old=home.Find("Mail Scene UI");if(old)Object.DestroyImmediate(old.gameObject);
 var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,home);instance.name="Mail Scene UI";PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
 var opener=home.Find("Safe Area/Mail Button");if(opener){var badge=opener.Find("Unread Badge");if(!badge){var go=new GameObject("Unread Badge",typeof(RectTransform));go.transform.SetParent(opener,false);badge=go.transform;}
 GameObjectUtility.RemoveMonoBehavioursWithMissingScript(badge.gameObject);var rect=(RectTransform)badge;rect.anchorMin=rect.anchorMax=new Vector2(.7f,.82f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(20,20);var image=badge.GetComponent<RawImage>();if(!image)image=badge.gameObject.AddComponent<RawImage>();image.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/GiaoDien/Sprites/MenuIcons/Notification-Dot.png");image.raycastTarget=false;image.uvRect=new Rect(378f/1254,384f/1254,487f/1254,492f/1254);rect.anchorMin=rect.anchorMax=new Vector2(.7f,.82f);badge.gameObject.SetActive(false);}
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.Delete(flag);
 Debug.Log("MOBILE_MAILBOX_NATIVE_SAVED verifiedUGUIImages="+instance.GetComponentsInChildren<RawImage>(true).Length);EditorApplication.update-=Apply;
 }finally{running=false;}}
}
