using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class RetainerIdlePreview
{
    private static Animation preview;
    private static AnimationClip previewClip;
    private static RetainerWheelSpin wheel;
    private static RetainerSwordFormation swords;
    private static double started;
    private static bool running;
    private static (Transform bone, Vector3 position, Quaternion rotation)[] restPose;

    static RetainerIdlePreview()
    {
        Editor.finishedDefaultHeaderGUI += DrawButtons;
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        PrefabStage.prefabStageClosing += stage =>
        {
            if (preview && preview.gameObject.scene == stage.scene) Stop();
        };
    }

    private static void DrawButtons(Editor editor)
    {
        if (editor.targets.Length != 1 || !(editor.target is GameObject selected)) return;
        var stage = PrefabStageUtility.GetPrefabStage(selected);
        bool inStage = stage != null && stage.prefabContentsRoot == selected;
        string path = inStage ? stage.assetPath : AssetDatabase.GetAssetPath(selected);
        if (!path.StartsWith("Assets/Resources/MonKhach/Prefabs/") || !selected.TryGetComponent<RetainerFlightMotion>(out var motion)) return;
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode ||
                                            (!running && AnimationMode.InAnimationMode())))
        {
            if (running)
            {
                if (GUILayout.Button("Dừng preview")) Stop();
                return;
            }
            bool idle = GUILayout.Button("▶ Chạy preview idle");
            bool flight = GUILayout.Button("▶ Chạy preview bay");
            if (!idle && !flight) return;
            if (!inStage) stage = PrefabStageUtility.OpenPrefab(path);
            if (stage == null) return;
            var animation = stage.prefabContentsRoot.GetComponent<Animation>();
            Begin(animation, flight ? animation.GetClip(motion.FlightClipName) : animation.clip);
        }
    }

    internal static void Start(Animation animation) => Begin(animation, animation ? animation.clip : null);

    private static void Begin(Animation animation, AnimationClip clip)
    {
        if (!animation || !clip || clip.length <= 0 || AnimationMode.InAnimationMode()) return;
        var bones = animation.GetComponentsInChildren<Transform>(true);
        restPose = System.Array.ConvertAll(bones, bone => (bone, bone.localPosition, bone.localRotation));
        preview = animation;
        previewClip = clip;
        wheel = animation.GetComponentInChildren<RetainerWheelSpin>();
        swords = animation.GetComponentInChildren<RetainerSwordFormation>();
        started = EditorApplication.timeSinceStartup;
        AnimationMode.StartAnimationMode();
        running = true;
        EditorApplication.update += Tick;
        Tick();
    }

    private static void Tick()
    {
        if (!preview || !previewClip || !AnimationMode.InAnimationMode() || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Stop();
            return;
        }
        float elapsed = (float)(EditorApplication.timeSinceStartup - started);
        float time = elapsed % previewClip.length;
        AnimationMode.BeginSampling();
        try { AnimationMode.SampleAnimationClip(preview.gameObject, previewClip, time); }
        finally { AnimationMode.EndSampling(); }
        if (wheel) wheel.SamplePreview(elapsed);
        if (swords) swords.Sample(elapsed);
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }

    internal static void Stop()
    {
        if (!running) return;
        running = false;
        EditorApplication.update -= Tick;
        if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
        if (restPose != null)
            foreach (var pose in restPose)
                if (pose.bone) pose.bone.SetLocalPositionAndRotation(pose.position, pose.rotation);
        restPose = null;
        preview = null;
        previewClip = null;
        wheel = null;
        swords = null;
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }
}
