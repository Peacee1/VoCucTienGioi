using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GiaoLongSwordManeRig))]
public sealed class GiaoLongSwordManeRigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var rig = (GiaoLongSwordManeRig)target;
        GUILayout.Space(6);
        EditorGUILayout.HelpBox(rig.HasBothMeshes
            ? "Lưới trái và phải đã được gắn riêng; có thể chọn từng nhánh xương để xem biến dạng."
            : "Mesh chưa được tạo cho cả hai bên. Hãy làm mới lưới trước khi xoay xương trong Inspector.",
            rig.HasBothMeshes ? MessageType.Info : MessageType.Warning);
        if (GUILayout.Button("Làm mới lưới hai bên bờm"))
        {
            Undo.RecordObject(rig, "Refresh Giao Long Mane Meshes");
            rig.RefreshMeshes();
            EditorUtility.SetDirty(rig);
            SceneView.RepaintAll();
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(rig.IsPreviewing ? "Stop Preview" : "Preview Bờm"))
                rig.Preview(!rig.IsPreviewing);
            if (GUILayout.Button("Reset Pose"))
                rig.Preview(false);
        }
    }
}
