using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(GiaoLongPortraitRig))]
public sealed class GiaoLongPortraitRigEditor : Editor
{
    void OnEnable() => PrefabStage.prefabSaving += BeforeSave;
    void OnDisable()
    {
        PrefabStage.prefabSaving -= BeforeSave;
        StopPreview(target as GiaoLongPortraitRig);
    }

    void BeforeSave(GameObject root) => StopPreview(root.GetComponent<GiaoLongPortraitRig>());

    static void StopPreview(GiaoLongPortraitRig rig)
    {
        if (rig && rig.IsPreviewing) rig.Preview(false);
    }

    public override void OnInspectorGUI()
    {
        var rig = (GiaoLongPortraitRig)target;
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            bool idle = GUILayout.Button(rig.IsPreviewing ? "Dừng preview" : "▶ Chạy preview idle");
            bool roar = GUILayout.Button("▶ Ngửa cổ · Long ngâm");
            if (idle || roar)
            {
                if (EditorUtility.IsPersistent(rig))
                {
                    var stage = PrefabStageUtility.OpenPrefab(AssetDatabase.GetAssetPath(rig));
                    rig = stage.prefabContentsRoot.GetComponent<GiaoLongPortraitRig>();
                    Selection.activeGameObject = rig.gameObject;
                }
                if (roar) rig.Roar();
                else rig.Preview(!rig.IsPreviewing);
            }
        }
        DrawDefaultInspector();
    }
}
