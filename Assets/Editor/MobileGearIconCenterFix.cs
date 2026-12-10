using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad]
static class MobileGearIconCenterFix
{
    static bool editDone,playDone;
    static MobileGearIconCenterFix(){MobileEditorMigrations.Register(Apply);}
    static void Apply()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        bool play=EditorApplication.isPlaying;if(play?playDone:editDone)return;
        int count=0;UnityEngine.SceneManagement.Scene scene=default;
        foreach(var slot in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if(!slot||!slot.gameObject.scene.IsValid()||EditorSceneManager.IsPreviewScene(slot.gameObject.scene))continue;
            if(!slot.name.StartsWith("Gear ")||slot.name.Length!=6||slot.name[5]<'0'||slot.name[5]>'5')continue;
            var icon=slot.Find("Icon") as RectTransform;if(!icon)continue;
            icon.anchorMin=icon.anchorMax=icon.pivot=new Vector2(.5f,.5f);
            icon.anchoredPosition=Vector2.zero;icon.sizeDelta=new Vector2(40,40);
            scene=slot.gameObject.scene;count++;
        }
        if(count==0)return;
        if(play)playDone=true;
        else{editDone=true;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
        Debug.Log("MOBILE_GEAR_ICONS_CENTERED: "+count);
    }
}
