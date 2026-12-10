using UnityEditor;

using UnityEditor.SceneManagement;

using UnityEngine;

using UnityEngine.UI;

using System.IO;

[InitializeOnLoad]

static class MobileCharacterHudInstaller

{

 const string Flag="Library/MobileCharacterHud.pending";

 static MobileCharacterHudInstaller(){if(File.Exists(Flag))MobileEditorMigrations.Register(Install);}

 static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)

 {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}

 static void Label(Transform parent,string name,string value,float x,float y,float w,float h,int size,bool serif=false)

 {var r=Rect(parent,name,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Shared/Cultivation/Fonts/"+(serif?"CombatPower-Palatino":"BeVietnamPro-SemiBold")+".ttf");t.text=value;t.fontSize=size;t.alignment=TextAnchor.MiddleLeft;t.color=new Color(1,.86f,.55f);t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=18;t.resizeTextMaxSize=size;}

 static void Install()

 {

  if(EditorApplication.isPlayingOrWillChangePlaymode)return;

  if(EditorApplication.isUpdating||EditorApplication.isCompiling){MobileEditorMigrations.Register(Install);return;}

  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Mobile/KhuTapDich.unity");

  var old=GameObject.Find("Character Power HUD");if(old)Object.DestroyImmediate(old);

  var root=new GameObject("Character Power HUD",typeof(Canvas),typeof(CanvasScaler));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;

  var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=0;

  var panel=Rect(root.transform,"Character HUD",8,8,1000,343);

  var portrait=Rect(panel,"Avatar Circle",47,31,232,232);var mask=portrait.gameObject.AddComponent<Image>();

  var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];for(int y=0;y<128;y++)for(int x=0;x<128;x++){float a=Mathf.Clamp01((63-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f)))*2);pixels[y*128+x]=new Color(1,1,1,a);}tex.SetPixels(pixels);tex.Apply();

  string maskPath="Assets/Resources/DongPhu/Sprites/HudCircleMask.png";File.WriteAllBytes(maskPath,tex.EncodeToPNG());AssetDatabase.ImportAsset(maskPath);var importer=(TextureImporter)AssetImporter.GetAtPath(maskPath);importer.textureType=TextureImporterType.Sprite;importer.alphaIsTransparency=true;importer.SaveAndReimport();mask.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(maskPath);portrait.gameObject.AddComponent<Mask>().showMaskGraphic=false;

  var face=Rect(portrait,"HUD Avatar",0,0,232,232);face.gameObject.AddComponent<RawImage>().raycastTarget=false;

  var frame=Rect(panel,"HUD Frame",0,0,1000,343);frame.gameObject.AddComponent<RawImage>().texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/DangNhap/Sprites/CharacterHUD-Frame.png");

  Label(panel,"Combat Power Value","0",330,48,550,65,54,true);

  Label(panel,"HUD Sect","Linh Khê Tông",340,128,420,37,28);

  Label(panel,"HUD TikTok","@…",340,177,380,34,25);

  foreach(var bar in new[]{"HP","MP"}){float y=bar=="HP"?230:264;var fill=Rect(panel,"HUD "+bar+" Fill",334,y,544,18);fill.gameObject.AddComponent<Image>().color=bar=="HP"?new Color(.65f,.12f,.18f):new Color(.08f,.35f,.75f);Label(panel,"HUD "+bar,bar=="HP"?"HP":"MP —",345,y-4,510,26,20);}

  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.Delete(Flag);

 }

}

 

