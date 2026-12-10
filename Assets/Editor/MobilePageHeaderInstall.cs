using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad]
static class MobilePageHeaderInstall
{
    const string Flag="Library/MobilePageHeadersInventoryPosition.pending";
    static int count;
    static MobilePageHeaderInstall(){MobileEditorMigrations.Register(Apply);}
    static void Apply()
    {
        if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        count=0;
        Install("Titles", "DanhHieu", new Vector2(124.4935661764706f,-22.0f), new Vector2(251.0128676470588f,69.0f), new Rect(0.04742173112338858f,0.11187845303867404f,0.9111418047882136f,0.7513812154696132f));
        Install("Wings", "Canh", new Vector2(131.56906077348066f,-22.0f), new Vector2(236.86187845303868f,69.0f), new Rect(0.08011049723756906f,0.12569060773480664f,0.858195211786372f,0.75f));
        Install("Relics", "PhapBao", new Vector2(124.85413005272407f,-22.0f), new Vector2(250.29173989455185f,69.0f), new Rect(0.04604051565377532f,0.17403314917127072f,0.9502762430939227f,0.7859116022099447f));
        Install("Mounts", "ToaKy", new Vector2(131.29234972677597f,-22.0f), new Vector2(237.4153005464481f,69.0f), new Rect(0.07504604051565378f,0.13674033149171272f,0.8697053406998159f,0.7582872928176796f));
        if(count==4){File.Delete(Flag);Debug.Log("MOBILE_PAGE_HEADERS_SAVED: inventory header position");}
    }
    static void Install(string page,string key,Vector2 position,Vector2 size,Rect uv)
    {
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/GiaoDien/Sprites/Headers/Header-"+key+".png");if(!texture)return;
        foreach(var root in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if(!root||root.name!=page||!root.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(root.gameObject.scene))continue;
            var title=root.Find("Layout/Title") as RectTransform;if(!title)continue;
            var text=title.GetComponent<Text>();if(text)Object.DestroyImmediate(text);
            var art=title.GetComponent<RawImage>();if(!art)art=title.gameObject.AddComponent<RawImage>();
            art.texture=texture;art.material=null;art.color=Color.white;art.raycastTarget=false;art.uvRect=uv;
            title.anchorMin=title.anchorMax=title.pivot=new Vector2(0,1);title.anchoredPosition=position;title.sizeDelta=size;
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);count++;return;
        }
    }
}
