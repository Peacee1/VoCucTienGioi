using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HuyenMinhLinhQuyRig))]
public sealed class HuyenMinhLinhQuyRigEditor : Editor
{
    PreviewRenderUtility preview;
    HuyenMinhLinhQuyRig sample;
    Material bodyMaterial, shieldMaterial;
    Mesh bodyMesh, shieldMesh;
    double lastFrame;
    bool playing;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.LabelField("Xem thử animation", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("▶ Idle")) StartPreview(false);
            if (GUILayout.Button("▶ Clicked")) StartPreview(true);
            using (new EditorGUI.DisabledScope(!playing))
                if (GUILayout.Button("Dừng")) playing = false;
        }

        if (!sample) return;
        Rect area = GUILayoutUtility.GetAspectRect(1.52f);
        if (Event.current.type != EventType.Repaint) return;
        double now = EditorApplication.timeSinceStartup;
        float delta = playing ? Mathf.Min(.08f,(float)(now-lastFrame)) : 0;
        lastFrame = now;
        sample.SamplePreview(delta,bodyMesh,shieldMesh);
        preview.BeginPreview(area,GUIStyle.none);
        preview.DrawMesh(bodyMesh,Matrix4x4.identity,bodyMaterial,0);
        if (shieldMesh.vertexCount > 0)
            preview.DrawMesh(shieldMesh,Matrix4x4.Translate(Vector3.back*.05f),shieldMaterial,0);
        preview.Render(true);
        GUI.DrawTexture(area,preview.EndPreview(),ScaleMode.StretchToFill,false);
    }

    void StartPreview(bool clicked)
    {
        if (!sample)
        {
            preview = new PreviewRenderUtility();
            preview.camera.orthographic = true;
            preview.camera.orthographicSize = 125;
            preview.camera.transform.SetPositionAndRotation(Vector3.back*10, Quaternion.identity);
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(.08f,.15f,.18f);
            sample = Instantiate((HuyenMinhLinhQuyRig)target);
            sample.gameObject.hideFlags = HideFlags.HideAndDontSave;
            preview.AddSingleGO(sample.gameObject);
            sample.rectTransform.anchorMin = sample.rectTransform.anchorMax = Vector2.one*.5f;
            sample.rectTransform.sizeDelta = new Vector2(365,240);
            bodyMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            shieldMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            var shader = Shader.Find("Sprites/Default");
            bodyMaterial = new Material(shader) { mainTexture = sample.mainTexture, hideFlags = HideFlags.HideAndDontSave };
            shieldMaterial = new Material(shader) { mainTexture = Texture2D.whiteTexture, renderQueue = 3001, hideFlags = HideFlags.HideAndDontSave };
        }
        sample.ResetPreview(clicked);
        lastFrame = EditorApplication.timeSinceStartup;
        playing = true;
        Repaint();
    }

    public override bool RequiresConstantRepaint() => playing;

    void OnDisable()
    {
        preview?.Cleanup();
        if (bodyMesh) DestroyImmediate(bodyMesh);
        if (shieldMesh) DestroyImmediate(shieldMesh);
        if (bodyMaterial) DestroyImmediate(bodyMaterial);
        if (shieldMaterial) DestroyImmediate(shieldMaterial);
    }
}
