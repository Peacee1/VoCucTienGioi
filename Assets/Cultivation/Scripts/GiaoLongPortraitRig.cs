using UnityEngine;

[ExecuteAlways]
public sealed class GiaoLongPortraitRig : MonoBehaviour
{
    [System.Serializable]
    struct Joint
    {
        public Transform bone;
        public float restAngle, swing, phase;
        public float gust;
    }

    [SerializeField] Joint[] joints;
    [SerializeField] Texture2D spiritSilk;
    public Texture2D SpiritSilk => spiritSilk;
    const float IdleRate = 1.55f;
    const float ManeStart = .48f;
    const float ManeDuration = 2 * Mathf.PI / (3 * IdleRate);
    float roarStart = float.NegativeInfinity;
    public float Lift { get; private set; }
    public Vector2 Shake { get; private set; }

    public bool Roar()
    {
        if (!float.IsNegativeInfinity(roarStart)) return false;
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject))
        {
            if (!IsPreviewing) Preview(true);
            roarStart = (float)(UnityEditor.EditorApplication.timeSinceStartup - previewStart);
            return true;
        }
#endif
        roarStart = Time.unscaledTime;
        return true;
    }

    public void StopRoar()
    {
        roarStart = float.NegativeInfinity;
        Lift = 0;
        Shake = Vector2.zero;
        foreach (var layer in layers) layer.SetNeckPose(0, 0);
    }

    // From the tail plume through Spine_16 ... Spine_01 to the base of the head.
    public const int SpinePointCount = 20;
    public void SampleSpine(Vector2[] path)
    {
        Matrix4x4 inverse = transform.worldToLocalMatrix;
        for (int i = 0; i < SpinePointCount; i++)
        {
            int index = i < 3 ? 35 - i : 19 - i;
            path[i] = layers[0].BendNeck(inverse.MultiplyPoint3x4(joints[index].bone.position));
        }
    }
    [SerializeField] GiaoLongSkinGraphic[] layers;
    void OnDisable()
    {
        StopRoar();
#if UNITY_EDITOR
        if (IsPreviewing) Preview(false);
#endif
    }

#if UNITY_EDITOR
    public bool IsPreviewing { get; private set; }
    double previewStart;

    public void Preview(bool run)
    {
        UnityEditor.EditorApplication.update -= TickPreview;
        IsPreviewing = run;
        if (run)
        {
            previewStart = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update += TickPreview;
            TickPreview();
        }
        else
        {
            StopRoar();
            Sample(0, false);
        }
    }

    void TickPreview()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) { Preview(false); return; }
        Sample((float)(UnityEditor.EditorApplication.timeSinceStartup - previewStart), true);
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditor.SceneView.RepaintAll();
    }
#endif

    void LateUpdate()
    {
        if (Application.IsPlaying(gameObject)) Sample(Time.unscaledTime, true);
    }

    void Sample(float seconds, bool animate)
    {
        float elapsed = seconds - roarStart;
        if (elapsed >= 2.1f && !float.IsNegativeInfinity(roarStart)) StopRoar();
        float extension = Mathf.SmoothStep(0, 1, elapsed / .48f) * Mathf.SmoothStep(1, 0, (elapsed - 1.48f) / .62f);
        Lift = Mathf.SmoothStep(0, 1, (elapsed - .08f) / .55f) * Mathf.SmoothStep(1, 0, (elapsed - 1.46f) / .58f);
        float impact = elapsed - .94f;
        Shake = Vector2.zero;
        if (impact >= 0 && impact < .54f)
        {
            float decay = 1 - impact / .54f;
            Shake = new Vector2(4 * Mathf.Sin(impact * 88), 5 * Mathf.Sin(impact * 113)) * (decay * decay);
        }
        // One extra complete cycle returns the mane to the idle phase without a jump.
        float extra = Mathf.Clamp(elapsed - ManeStart, 0, ManeDuration) * 3 * IdleRate;
        for (int i = 0; i < joints.Length; i++)
        {
            Joint j = joints[i];
            float phase = seconds * IdleRate - j.phase;
            float idleWave = Mathf.Sin(phase);
            idleWave += j.gust * Mathf.Sin(2f * phase - .72f);
            float delta = animate ? j.swing * idleWave : 0f;
            bool headMane = i >= 17 && i <= 26;
            bool mane = headMane || i >= 33 && i <= 35;
            if (animate && mane)
            {
                float eventMask = Mathf.SmoothStep(0, 1, (elapsed - ManeStart) / .12f) *
                                  Mathf.SmoothStep(1, 0, (elapsed - ManeStart - ManeDuration) / .12f);
                float roarRate = 3 * IdleRate;
                float travelingWave = Mathf.Sin(roarRate * elapsed - i * .72f);
                // Keep each weighted mane joint below a degree so the local rotations
                // form a flowing wave without accumulating into a visible kink.
                float waveDegrees = headMane
                    ? Mathf.Lerp(.18f, .38f, (i - 17) / 9f)
                    : Mathf.Lerp(.12f, .22f, (i - 33) / 2f);
                delta = Mathf.Lerp(delta, waveDegrees * travelingWave, eventMask);
            }
            if (animate && j.gust != 0f && !mane)
                delta += j.swing * j.gust * Mathf.Sin(2f * phase - .72f);
            j.bone.localRotation = Quaternion.Euler(0, 0, j.restAngle + delta);
        }
        foreach (var layer in layers)
        {
            layer.SetNeckPose(Lift, extension);
            layer.SetVerticesDirty();
        }
    }
}
