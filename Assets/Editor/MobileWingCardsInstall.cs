using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
[InitializeOnLoad]
static class MobileWingCardsInstall
{
    const string Flag="Library/MobileWingCardsV1.pending";
    static MobileWingCardsInstall(){MobileEditorMigrations.Register(Apply);}
    static void Apply()
    {
        if(!File.Exists(Flag)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var frame=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Canh/Sprites/Wing-Card.png");if(!frame)return;
        foreach(var page in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if(!page||page.name!="Wings"||!page.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(page.gameObject.scene))continue;
            var content=page.Find("Layout/Viewport/Content");if(!content)continue;
            int count=0;
            for(int i=0;i<12;i++)
            {
                var row=content.Find("Row "+i);if(!row)continue;
                var background=row.GetComponent<RawImage>();if(background){background.texture=frame;background.material=null;background.color=Color.white;background.enabled=true;background.uvRect=new Rect(0.023241590214067277f,0.0446985446985447f,0.9535168195718654f,0.9137214137214137f);}
                var icon=row.Find("Icon");if(!icon)continue;
                var source=icon.GetComponent<RawImage>();
                for(int side=0;side<2;side++)
                {
                    string name=side==0?"Wing Left":"Wing Right";
                    var child=icon.Find(name) as RectTransform;
                    if(!child){child=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RectTransform>();child.SetParent(icon,false);}
                    child.anchorMin=new Vector2(side*.5f,0);child.anchorMax=new Vector2((side+1)*.5f,1);child.pivot=new Vector2(side==0?1:0,.5f);child.anchoredPosition=Vector2.zero;child.sizeDelta=Vector2.zero;child.localScale=Vector3.one;
                    var art=child.GetComponent<RawImage>();art.texture=source.texture;art.uvRect=new Rect(side*.5f,0,.5f,1);art.raycastTarget=false;art.color=Color.white;
                }
                var motion=icon.GetComponent<MobileWingCardMotion>();if(!motion)motion=icon.gameObject.AddComponent<MobileWingCardMotion>();motion.amplitude=30;motion.period=2.8f;motion.phase=i*.47f;source.enabled=false;count++;
            }
            if(count!=12)return;
            EditorSceneManager.MarkSceneDirty(page.gameObject.scene);EditorSceneManager.SaveScene(page.gameObject.scene);File.Delete(Flag);Debug.Log("MOBILE_WING_CARDS_SAVED: animated previews");return;
        }
    }
}
