using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
[InitializeOnLoad]
static class MobileCombatPowerInstaller
{
 const string Flag="Library/MobileCombatPower.pending";
 static MobileCombatPowerInstaller(){if(File.Exists(Flag))MobileEditorMigrations.Register(Install);}
 static void Install()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  if(EditorApplication.isUpdating||EditorApplication.isCompiling){MobileEditorMigrations.Register(Install);return;}
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");
  var old=GameObject.Find("Character Power HUD");if(old)Object.DestroyImmediate(old);
  var go=new GameObject("Character Power HUD",typeof(Canvas),typeof(CanvasScaler));
  go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;
  var number=new GameObject("Combat Power Value",typeof(RectTransform),typeof(Text),typeof(Shadow));
  var r=number.GetComponent<RectTransform>();r.SetParent(go.transform,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(205,-55);r.sizeDelta=new Vector2(800,94);
  var text=number.GetComponent<Text>();text.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Shared/Cultivation/Fonts/CombatPower-SerifBold.ttf");text.fontSize=64;text.color=new Color(1,.79f,.32f);text.alignment=TextAnchor.MiddleLeft;text.text="0";text.raycastTarget=false;text.resizeTextForBestFit=true;text.resizeTextMinSize=36;text.resizeTextMaxSize=64;
  number.GetComponent<Shadow>().effectColor=new Color(.08f,.04f,.01f,.9f);number.GetComponent<Shadow>().effectDistance=new Vector2(2,-3);
  var label=new GameObject("Power Caption",typeof(RectTransform),typeof(Text));var lr=label.GetComponent<RectTransform>();lr.SetParent(go.transform,false);lr.anchorMin=lr.anchorMax=new Vector2(0,1);lr.pivot=new Vector2(0,1);lr.anchoredPosition=new Vector2(205,-20);lr.sizeDelta=new Vector2(450,38);
  var caption=label.GetComponent<Text>();caption.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Shared/Cultivation/Fonts/BeVietnamPro-SemiBold.ttf");caption.fontSize=26;caption.text="LỰC CHIẾN";caption.color=new Color(1,.9f,.66f);caption.raycastTarget=false;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.Delete(Flag);
 }
}
