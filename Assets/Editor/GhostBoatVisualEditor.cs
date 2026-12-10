using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GhostBoatVisual))]
public sealed class GhostBoatVisualEditor : Editor
{
    private AnimationClip clip;
    private double started;
    private GhostBoatVisual visual;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (Application.isPlaying) return;
        using (new EditorGUI.DisabledScope(!clip && AnimationMode.InAnimationMode()))
        {
            if (GUILayout.Button(clip ? "Stop Preview" : "Play Preview"))
            {
                if (clip) StopPreview();
                else StartPreview();
            }
        }
    }

    private void StartPreview()
    {
        visual = (GhostBoatVisual)target;
        if (EditorUtility.IsPersistent(visual))
        {
            AssetDatabase.OpenAsset(visual.gameObject);
            return;
        }

        var bones = serializedObject.FindProperty("ribbonBones");
        if (bones.arraySize != GhostBoatVisual.JointsPerRibbon * 2) return;
        clip = new AnimationClip { hideFlags = HideFlags.HideAndDontSave, frameRate = 60 };
        const int samples = 120;
        for (int i = 0; i < bones.arraySize; i++)
        {
            var bone = bones.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (!bone) continue;
            var keys = new Keyframe[samples + 1];
            for (int sample = 0; sample <= samples; sample++)
            {
                float time = GhostBoatVisual.RibbonPeriod * sample / samples;
                keys[sample] = new Keyframe(time, GhostBoatVisual.RibbonAngle(time,
                    i / GhostBoatVisual.JointsPerRibbon, i % GhostBoatVisual.JointsPerRibbon));
            }
            var path = AnimationUtility.CalculateTransformPath(bone, visual.transform);
            var curve = new AnimationCurve(keys);
            for (int key = 0; key < keys.Length; key++) curve.SmoothTangents(key, 0);
            AnimationUtility.SetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), curve);
        }
        var tassels=serializedObject.FindProperty("tasselBones");
        for(int i=0;i<tassels.arraySize;i++)
        {
            var bone=tassels.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if(!bone)continue;
            var keys=new Keyframe[samples+1];
            for(int sample=0;sample<=samples;sample++)
            {
                float time=GhostBoatVisual.RibbonPeriod*sample/samples;
                keys[sample]=new Keyframe(time,GhostBoatVisual.TasselAngle(time,i));
            }
            var curve=new AnimationCurve(keys);
            for(int key=0;key<keys.Length;key++)curve.SmoothTangents(key,0);
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(
                AnimationUtility.CalculateTransformPath(bone,visual.transform),typeof(Transform),
                "localEulerAnglesRaw.z"),curve);
        }
        started = EditorApplication.timeSinceStartup;
        AnimationMode.StartAnimationMode();
        EditorApplication.update += TickPreview;
    }

    private void TickPreview()
    {
        if (!clip || !visual || !AnimationMode.InAnimationMode() ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StopPreview();
            return;
        }
        AnimationMode.BeginSampling();
        try
        {
            AnimationMode.SampleAnimationClip(visual.gameObject, clip,
                (float)((EditorApplication.timeSinceStartup - started) % GhostBoatVisual.RibbonPeriod));
        }
        finally { AnimationMode.EndSampling(); }
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }

    private void OnDisable() => StopPreview();

    private void StopPreview()
    {
        EditorApplication.update -= TickPreview;
        if (!clip) return;
        if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
        DestroyImmediate(clip);
        clip = null;
        SceneView.RepaintAll();
    }
}
