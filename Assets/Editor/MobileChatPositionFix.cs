using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Update the already loaded scene as well as the saved asset; never rebuild its UI.
[InitializeOnLoad]
static class MobileChatPositionFix
{
    static bool appliedInPlay, appliedInEdit;
    static MobileChatPositionFix() { MobileEditorMigrations.Register(Apply); }
    static void Apply()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        bool play = EditorApplication.isPlaying;
        if (play ? appliedInPlay : appliedInEdit) return;
        foreach (var hud in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if (!hud || hud.name != "Chat HUD" || !hud.gameObject.scene.IsValid()
                || EditorSceneManager.IsPreviewScene(hud.gameObject.scene)) continue;
            Set(hud, "Background", 0, 0);
            Set(hud, "Messages", 67, -13);
            Set(hud, "Open", 13, -22.2f);
            Set(hud, "Composer", 0, 62);
            if (play) appliedInPlay = true;
            else
            {
                EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
                EditorSceneManager.SaveScene(hud.gameObject.scene);
                appliedInEdit = true;
            }
            Debug.Log("MOBILE_CHAT_POSITION_FIXED: chat directly above taskbar");
            break;
        }
    }
    static void Set(Transform hud, string child, float x, float y)
    {
        var rect = hud.Find(child) as RectTransform;
        if (rect) rect.anchoredPosition = new Vector2(x, y);
    }
}
