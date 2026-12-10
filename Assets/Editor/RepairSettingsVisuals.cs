using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
[InitializeOnLoad] static class RepairSettingsVisuals {
 static bool applying;
 static RepairSettingsVisuals(){MobileEditorMigrations.Register(Apply);}
 static Rect UV(Texture2D t){if(!t)return new Rect(0,0,1,1);var path=AssetDatabase.GetAssetPath(t);if(string.IsNullOrEmpty(path)||!File.Exists(path))return new Rect(0,0,1,1);var source=new Texture2D(2,2,TextureFormat.RGBA32,false);try{if(!source.LoadImage(File.ReadAllBytes(path)))return new Rect(0,0,1,1);var p=source.GetPixels32();int l=source.width,r=0,b=source.height,top=0;for(int y=0;y<source.height;y++)for(int x=0;x<source.width;x++)if(p[y*source.width+x].a>24){l=Mathf.Min(l,x);r=Mathf.Max(r,x);b=Mathf.Min(b,y);top=Mathf.Max(top,y);}return r>=l&&top>=b?new Rect(l/(float)source.width,b/(float)source.height,(r-l+1f)/source.width,(top-b+1f)/source.height):new Rect(0,0,1,1);}finally{Object.DestroyImmediate(source);}}
 static Texture2D Tex(string n){return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Mobile/UI/Settings/"+n+".png");}
 static void Apply(){const string flag="Library/RepairSettingsVisuals.pending";if(applying||!File.Exists(flag)||EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;var roots=Resources.FindObjectsOfTypeAll<RectTransform>();RectTransform panel=null;foreach(var r in roots)if(r&&r.name=="Settings Scene UI"&&r.gameObject.scene.IsValid()&&r.gameObject.scene.path=="Assets/Scenes/Mobile/KhuTapDich.unity"&&!EditorSceneManager.IsPreviewScene(r.gameObject.scene)){panel=r.Find("Panel") as RectTransform;break;}if(!panel)return;
 applying=true;try {
 var knob=Tex("Settings-Knob");var box=Tex("Settings-Checkbox-Unchecked");
 if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||!panel||Application.IsPlaying(panel.gameObject))return;
 foreach(string n in new[]{"Music","Sound"}){var h=panel.Find(n+"/Slider/Handle Area/Handle") as RectTransform;if(h){var area=h.parent as RectTransform;area.sizeDelta=new Vector2(area.sizeDelta.x,27);area.anchoredPosition=new Vector2(area.anchoredPosition.x,-2.5f);h.anchorMin=new Vector2(0,0);h.anchorMax=new Vector2(0,1);h.sizeDelta=new Vector2(27,0);h.anchoredPosition=new Vector2(h.anchoredPosition.x,0);var raw=h.GetComponent<RawImage>();raw.texture=knob;raw.material=null;raw.color=Color.white;raw.uvRect=UV(knob);}}
 foreach(string n in new[]{"Music/Enabled","Sound/Enabled","Quality 0","Quality 1","Quality 2"}){var tr=panel.Find(n);if(!tr)continue;var toggle=tr.GetComponent<Toggle>();var img=tr.GetComponent<Image>();if(img)Object.DestroyImmediate(img);var raw=tr.GetComponent<RawImage>();if(!raw)raw=tr.gameObject.AddComponent<RawImage>();raw.texture=box;raw.uvRect=UV(box);raw.material=null;raw.color=Color.white;raw.raycastTarget=true;toggle.targetGraphic=raw;}
 foreach(string n in new[]{"Logout","Redeem"}){var tr=panel.Find(n) as RectTransform;if(!tr)continue;var texture=Tex(n=="Logout"?"Settings-Logout":"Settings-Redeem");var image=tr.GetComponent<RawImage>();if(!image)continue;var crop=UV(texture);image.texture=texture;image.uvRect=crop;image.material=null;image.color=Color.white;image.enabled=true;image.raycastTarget=true;tr.gameObject.SetActive(true);tr.localScale=Vector3.one;tr.anchorMin=tr.anchorMax=tr.pivot=new Vector2(0,1);float width=n=="Logout"?140:150;float height=width/(crop.width*texture.width/(crop.height*texture.height));tr.sizeDelta=new Vector2(width,height);tr.anchoredPosition=new Vector2(n=="Logout"?40:208,-541.5f+height*.5f);tr.SetAsLastSibling();var button=tr.GetComponent<Button>();if(button)button.targetGraphic=image;Debug.Log("SETTINGS_BUTTON_REPAIRED "+n+" texture="+texture.width+"x"+texture.height+" rect="+tr.sizeDelta+" uv="+crop);}
 if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||Application.IsPlaying(panel.gameObject))return;
 EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);EditorSceneManager.SaveScene(panel.gameObject.scene);File.Delete(flag);Debug.Log("SETTINGS_VISUALS_REPAIRED_AND_SAVED");EditorApplication.update-=Apply;
 } finally {applying=false;} }
}

