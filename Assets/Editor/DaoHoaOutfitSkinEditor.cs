using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

[CustomEditor(typeof(DaoHoaOutfitSkin))]
public sealed class DaoHoaOutfitSkinEditor : Editor
{
    private DaoHoaOutfitSkin visual;
    private AnimationClip previewClip;
    private double started;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        visual = (DaoHoaOutfitSkin)target;
        if (Application.isPlaying)
        {
            if (GUILayout.Button(visual.AnimationEnabled ? "Dừng anim" : "Chạy anim"))
                visual.SetAnimationEnabled(!visual.AnimationEnabled);
            return;
        }
        if (GUILayout.Button(previewClip ? "Dừng anim" : "Chạy anim"))
        {
            if (previewClip) StopPreview();
            else StartPreview();
        }
    }

    private void StartPreview()
    {
        visual = (DaoHoaOutfitSkin)target;
        if (EditorUtility.IsPersistent(visual))
        {
            AssetDatabase.OpenAsset(visual.gameObject);
            return;
        }
        previewClip = new AnimationClip { hideFlags=HideFlags.HideAndDontSave, frameRate=30 };
        AddBones("leftRibbon", 1f);
        AddBones("rightRibbon", -1f);
        var chest = serializedObject.FindProperty("chest").objectReferenceValue as Transform;
        if (chest)
        {
            string path = AnimationUtility.CalculateTransformPath(chest, visual.transform);
            var x = new AnimationCurve();
            var y = new AnimationCurve();
            var lift = new AnimationCurve();
            float restY = chest.localPosition.y;
            for (int i = 0; i <= 120; i++)
            {
                float time = DaoHoaOutfitSkin.FloatPeriod * i / 120f;
                Vector3 scale = DaoHoaOutfitSkin.BreathScale(time);
                x.AddKey(time, scale.x);
                y.AddKey(time, scale.y);
                lift.AddKey(time, restY + DaoHoaOutfitSkin.BreathLift(time, restY));
            }
            AnimationUtility.SetEditorCurve(previewClip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalScale.x"), x);
            AnimationUtility.SetEditorCurve(previewClip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalScale.y"), y);
            AnimationUtility.SetEditorCurve(previewClip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.y"), lift);
        }
        started=EditorApplication.timeSinceStartup;
        AnimationMode.StartAnimationMode();
        EditorApplication.update += Tick;
        SceneView.duringSceneGui += PreviewSceneGUI;
    }

    private void AddBones(string field, float direction)
    {
        var bones=serializedObject.FindProperty(field);
        const int samples=240;
        for(int i=0;i<bones.arraySize;i++)
        {
            var bone=bones.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if(!bone)continue;
            var keys=new Keyframe[samples+1];
            for(int sample=0;sample<=samples;sample++)
            {
                float t=DaoHoaOutfitSkin.FloatPeriod*sample/samples;
                keys[sample]=new Keyframe(t,DaoHoaOutfitSkin.Angle(t,i,bones.arraySize,direction));
            }
            var path=AnimationUtility.CalculateTransformPath(bone,visual.transform);
            AnimationUtility.SetEditorCurve(previewClip,
                EditorCurveBinding.FloatCurve(path,typeof(Transform),"localEulerAnglesRaw.z"),
                new AnimationCurve(keys));
        }
    }

    private void Tick()
    {
        if (!previewClip || !visual || !AnimationMode.InAnimationMode() || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StopPreview();
            return;
        }
        AnimationMode.BeginSampling();
        try
        {
            AnimationMode.SampleAnimationClip(visual.gameObject,previewClip,
                (float)((EditorApplication.timeSinceStartup-started)%DaoHoaOutfitSkin.FloatPeriod));
        }
        finally { AnimationMode.EndSampling(); }
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }

    private void PreviewSceneGUI(SceneView sceneView)
    {
        if (!visual) return;
        var skin=visual.GetComponentInChildren<SpriteSkin>();
        if (skin) skin.OnPreviewUpdate();
    }

    private void OnDisable() => StopPreview();

    private void StopPreview()
    {
        EditorApplication.update -= Tick;
        SceneView.duringSceneGui -= PreviewSceneGUI;
        if (!previewClip) return;
        if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
        DestroyImmediate(previewClip);
        previewClip=null;
        SceneView.RepaintAll();
    }
}
