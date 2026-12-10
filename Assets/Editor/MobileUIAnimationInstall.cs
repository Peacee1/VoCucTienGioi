using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Author components in Edit mode; no runtime scanning or UI creation.
[InitializeOnLoad]
public static class MobileUIAnimationInstall
{
 const string Flag="Library/MobileUIAnimationsV2.pending";
 static bool running;
 static MobileUIAnimationInstall(){MobileEditorMigrations.Register(Pending);}
 static void Pending(){if(running||!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;var scene=SceneManager.GetSceneByPath("Assets/Scenes/Mobile/KhuTapDich.unity");if(!scene.IsValid()||!scene.isLoaded)return;running=true;try{int count=0;for(int n=0;n<SceneManager.sceneCount;n++){var loaded=SceneManager.GetSceneAt(n);if(!loaded.isLoaded||!loaded.path.StartsWith("Assets/Scenes/Mobile/"))continue;foreach(var root in loaded.GetRootGameObjects())count+=ConfigureTree(root.transform);EditorSceneManager.MarkSceneDirty(loaded);EditorSceneManager.SaveScene(loaded);}File.Delete(Flag);Debug.Log("MOBILE_UI_ANIMATIONS_SAVED: "+count+" interactables");}finally{running=false;}}
 [MenuItem("Tu Tien Online/Mobile/Cấu hình animation UI")]
 public static void ConfigureOpenScenes(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())ConfigureTree(root.transform);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());}
 public static int ConfigureTree(Transform root){int count=0;foreach(var selectable in root.GetComponentsInChildren<Selectable>(true)){var fx=selectable.GetComponent<MobileUIFeedback>();if(!fx)fx=selectable.gameObject.AddComponent<MobileUIFeedback>();var icon=selectable.transform.Find("Icon") as RectTransform;if(!icon)icon=selectable.transform.Find("Item Icon") as RectTransform;fx.visual=icon?icon:selectable.transform as RectTransform;bool back=selectable.name=="Back"||selectable.name=="Back button hit area";if(back){var artwork=selectable.transform.parent?selectable.transform.parent.Find("Back Artwork") as RectTransform:null;if(!artwork)artwork=selectable.transform.Find("Artwork") as RectTransform;if(artwork){fx.visual=artwork;var graphic=artwork.GetComponent<Graphic>();if(graphic)graphic.raycastTarget=false;}}bool star=selectable.name=="Secondary"&&selectable.GetComponentInChildren<Text>(true)&&selectable.GetComponentInChildren<Text>(true).text=="Nâng sao";fx.reactWhenDisabled=star;bool task=selectable.transform.parent&&selectable.transform.parent.name=="Taskbar"&&selectable.name.StartsWith("Task ");fx.taskbar=task;fx.hoverScale=task?1.14f:selectable is Button ? 1.035f : 1.015f;fx.pressedScale=task?1.08f:selectable is Button ? .95f : .985f;fx.clickScale=task?1.18f:selectable is Button ? 1.065f : 1.025f;if(back||star){fx.hoverScale=1.05f;fx.pressedScale=.9f;fx.clickScale=1.10f;fx.duration=.10f;var visual=fx.visual;if(visual){var pivot=new Vector2(.5f,back ? .75f : .5f);visual.anchoredPosition+=Vector2.Scale(visual.rect.size,pivot-visual.pivot);visual.pivot=pivot;}}fx.glowMultiplier=1.5f;if(!back&&!star)fx.duration=.12f;if(task){var glow=selectable.transform.Find("Icon Glow");fx.glow=glow?glow.GetComponent<Graphic>():null;if(icon){var pivot=new Vector2(.5f,.5f);icon.anchoredPosition+=Vector2.Scale(icon.rect.size,pivot-icon.pivot);icon.pivot=pivot;}}EditorUtility.SetDirty(fx);count++;}
 foreach(var rect in root.GetComponentsInChildren<RectTransform>(true)){if(!IsPanel(rect))continue;var motion=rect.GetComponent<MobileUIPanelMotion>();if(!motion)motion=rect.gameObject.AddComponent<MobileUIPanelMotion>();motion.scalePanel=!rect.GetComponent<MobileUILayout>()&&!rect.GetComponent<MobileChatPreview>()&&!rect.GetComponent<MobileHomeSideIcons>()&&rect.name!="Mobile Menus UI";motion.openScale=.975f;motion.openDuration=.20f;motion.closeDuration=.13f;EditorUtility.SetDirty(motion);}
 return count;}
 static bool IsPanel(Transform t){string n=t.name,p=t.parent?t.parent.name:"";if(n=="Mobile Menus UI"||n=="Inventory Scene Panel"||n=="Settings Scene UI"||n=="Mail Scene UI"||n=="Shop Scene UI"||n=="Mentorship Scene UI"||n=="Quest Details")return true;
 if(p=="Mobile Menus UI"&&n!="Safe Area")return true;
 if(n=="SettingsPanel")return true;
 if((n=="Crystals"||n=="Equipment")&&!t.parent)return true;
 if(n=="Login Form"||n=="Register Form"||n=="Signed In")return true;
 if(n=="Composer")return true;
 if(n=="Inbox"||n=="Reading")return p=="Layout"&&t.parent.parent&&t.parent.parent.name=="Mail Scene UI";
 if(n=="Selection"&&p=="Quest Interaction")return true;
 if(n=="Purchase"&&p=="Layout")return true;
 if(n=="Confirmation"&&p=="Layout")return true;
 return n=="Redeem Form"||n=="Bulk Popup"||n=="Item Actions"||n=="Gem Actions"||n=="Equipment Actions"||n=="Gear Remove";
 }
}
