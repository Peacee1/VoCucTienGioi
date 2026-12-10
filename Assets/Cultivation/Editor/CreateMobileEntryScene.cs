#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CreateMobileEntryScene
{
 [MenuItem("Tu Tien Online/Mobile/Mở scene Đăng nhập")]
 public static void Build(){if(EditorSceneManager.GetActiveScene().isDirty&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene("Assets/Scenes/Mobile/MobileEntry.unity");}
}
#endif
