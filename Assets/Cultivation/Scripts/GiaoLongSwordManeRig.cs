using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(SkinnedMeshRenderer))]
public sealed class GiaoLongSwordManeRig : MonoBehaviour
{
    const int BoneCount = 6;
    const int Columns = 12;
    const int Rows = 40;
    const float BoneBottom = -.72f;
    const float BoneSpacing = .288f;

    [SerializeField] SkinnedMeshRenderer leftSkin;
    [SerializeField] SkinnedMeshRenderer rightSkin;
    [SerializeField] SpriteRenderer preview;
    [SerializeField] Sprite sourceSprite;
    [SerializeField] Transform[] leftBones = new Transform[BoneCount];
    [SerializeField] Transform[] rightBones = new Transform[BoneCount];
    [SerializeField, Range(0f, 360f)] float waveDegrees = 360f;
    [SerializeField, Range(0f, 12f)] float waveSpeed = 1.5f;
    [SerializeField, Range(0f, 3f)] float twistTurnsAlongLength = 1.5f;
    [SerializeField, Range(0f, 1.5f)] float sidePhaseOffset = .38f;

    static readonly Dictionary<Sprite, Mesh[]> Meshes = new Dictionary<Sprite, Mesh[]>();
    static readonly Dictionary<Texture2D, Material> Materials = new Dictionary<Texture2D, Material>();
    MaterialPropertyBlock propertyBlock;
    SpriteRenderer centerBlade;
    SkinnedMeshRenderer leftBack, rightBack;
    static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    static readonly int BladePlane = Shader.PropertyToID("_BladePlane");
    static readonly int DepthSide = Shader.PropertyToID("_DepthSide");
    public Material BoundMaterial { get; private set; }

#if UNITY_EDITOR
    public bool IsPreviewing { get; private set; }
    double previewStart;
#endif

    bool refreshRequested;
    Vector4 lastPlane;
    bool layeringDirty = true;

    void OnEnable()
    {
        refreshRequested = false;
        if (sourceSprite) Bind(sourceSprite);
    }

    void OnValidate()
    {
        refreshRequested = true;
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        Preview(false);
#endif
        ResetBones();
    }

    void CacheRenderers()
    {
        if (!leftSkin) leftSkin = GetComponent<SkinnedMeshRenderer>();
        if (!rightSkin)
            foreach (var candidate in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (candidate != leftSkin) { rightSkin = candidate; break; }
    }

    public void Bind(Sprite sprite)
    {
        CacheRenderers();
        if (!sprite || !leftSkin || !rightSkin || !ValidBones(leftBones) || !ValidBones(rightBones)) return;
        sourceSprite = sprite;
        if (preview) preview.enabled = false;

        if (!Meshes.TryGetValue(sprite, out var meshes))
            Meshes[sprite] = meshes = new Mesh[2];

        // Unity may unload either native mesh while its managed cache entry survives.
        if (!meshes[0]) meshes[0] = BuildMesh(sprite, true);
        if (!meshes[1]) meshes[1] = BuildMesh(sprite, false);
        BindSide(leftSkin, leftBones, meshes[0]);
        BindSide(rightSkin, rightBones, meshes[1]);

        var material = leftSkin.sharedMaterial;
        if ((!material || !material.shader || !material.shader.isSupported || material.mainTexture != sprite.texture)
            && (!Materials.TryGetValue(sprite.texture, out material) || !material || !material.shader || !material.shader.isSupported))
        {
            var shader = Resources.Load<Shader>("LinhThu/Shaders/SwordAura/GiaoLongWeave");
            if (!shader) shader = Shader.Find("TuTien/Mobile/Expedition/GiaoLongWeave");
            if (!shader || !shader.isSupported) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported) return;
            material = new Material(shader) { name = "Giao Long Spirit Mane" };
            material.mainTexture = sprite.texture;
            Materials[sprite.texture] = material;
        }
        BoundMaterial = material;
        leftSkin.sharedMaterial = material;
        rightSkin.sharedMaterial = material;
        var aura = GetComponentInParent<SpiritSwordAura>();
        centerBlade = aura ? aura.Blade : null;
        bool splitMane = Application.isPlaying;
#if UNITY_EDITOR
        splitMane |= IsPreviewing;
#endif
        if (splitMane && centerBlade)
        {
            BindBack(ref leftBack, leftSkin);
            BindBack(ref rightBack, rightSkin);
        }
        layeringDirty = true;
        ApplyLayering();
    }

    public bool HasBothMeshes => leftSkin && rightSkin && leftSkin.sharedMesh && rightSkin.sharedMesh;

    public void RefreshMeshes()
    {
        if (sourceSprite) Bind(sourceSprite);
    }

    static bool ValidBones(Transform[] chain)
    {
        if (chain == null || chain.Length != BoneCount) return false;
        foreach (var bone in chain) if (!bone) return false;
        return true;
    }

    void BindSide(SkinnedMeshRenderer renderer, Transform[] chain, Mesh mesh)
    {
        renderer.sharedMesh = mesh;
        renderer.bones = chain;
        renderer.rootBone = chain[0];
        renderer.updateWhenOffscreen = true;
        renderer.localBounds = mesh.bounds;
    }

    // Both passes use the same bones and UVs. The blade plane splits each strand per pixel.
    void BindBack(ref SkinnedMeshRenderer back, SkinnedMeshRenderer front)
    {
        if (!back)
        {
            var child = new GameObject("Bờm sau lưỡi kiếm");
            if (!Application.isPlaying) child.hideFlags = HideFlags.HideAndDontSave;
            child.layer = front.gameObject.layer;
            child.transform.SetParent(front.transform, false);
            back = child.AddComponent<SkinnedMeshRenderer>();
        }
        back.sharedMesh = front.sharedMesh;
        back.bones = front.bones;
        back.rootBone = front.rootBone;
        back.localBounds = front.localBounds;
        back.updateWhenOffscreen = true;
        back.sharedMaterial = front.sharedMaterial;
    }

    void ApplyLayering()
    {
        if (!centerBlade || !sourceSprite) return;
        var axis = centerBlade.transform.forward;
        var plane = new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(axis, centerBlade.transform.position));
        if (!layeringDirty && plane == lastPlane) return;
        lastPlane = plane;
        layeringDirty = false;
        SetLayer(leftSkin, leftBack ? -1 : 0, plane);
        SetLayer(rightSkin, rightBack ? -1 : 0, plane);
        SetLayer(leftBack, 1, plane);
        SetLayer(rightBack, 1, plane);
    }

    void SetLayer(SkinnedMeshRenderer renderer, int side, Vector4 plane)
    {
        if (!renderer) return;
        renderer.sortingLayerID = centerBlade.sortingLayerID;
        renderer.sortingOrder = centerBlade.sortingOrder + (side > 0 ? -1 : 1);
        propertyBlock ??= new MaterialPropertyBlock();
        renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetTexture(MainTexture, sourceSprite.texture);
        propertyBlock.SetColor("_Color", centerBlade.color);
        propertyBlock.SetVector(BladePlane, plane);
        propertyBlock.SetFloat(DepthSide, side);
        renderer.SetPropertyBlock(propertyBlock);
    }

    void LateUpdate()
    {
        if (refreshRequested)
        {
            refreshRequested = false;
            if (sourceSprite) Bind(sourceSprite);
        }
        if (!Application.isPlaying)
        {
#if UNITY_EDITOR
            if (IsPreviewing) SamplePreview((float)(UnityEditor.EditorApplication.timeSinceStartup - previewStart));
#endif
            return;
        }
        SampleWave(Time.unscaledTime);
        ApplyLayering();
    }

    void SampleWave(float time)
    {
        float t = time * waveSpeed;
        SampleChain(leftBones, t, 0f);
        SampleChain(rightBones, t, sidePhaseOffset);
    }

    void SampleChain(Transform[] chain, float time, float sidePhase)
    {
        if (!ValidBones(chain)) return;
        float previousTwist = 0f;
        for (int i = 0; i < BoneCount; i++)
        {
            // Bone 5 is the upper tip: start its twist first, then pass it downward.
            // Each side keeps its own phase offset and independent bone chain.
            float distanceFromTop = BoneCount - 1 - i;
            // A continuously advancing turn creates a drill-like 360-degree loop.
            // Phase delay makes the rotation travel from the upper tip downward.
            float phasePerBone = Mathf.PI * 2f * twistTurnsAlongLength / (BoneCount - 1);
            float phase = time - distanceFromTop * phasePerBone + sidePhase;
            float cycle = Mathf.Repeat(phase, Mathf.PI * 2f) / (Mathf.PI * 2f);
            float desiredTwist = waveDegrees * cycle;
            // Bones are nested. Apply only the delta so accumulated world twist
            // follows the travelling wave instead of stacking into a rigid spin.
            chain[i].localRotation = Quaternion.Euler(0, desiredTwist - previousTwist, 0);
            previousTwist = desiredTwist;
        }
    }

    void ResetBones()
    {
        ResetChain(leftBones);
        ResetChain(rightBones);
    }

    static void ResetChain(Transform[] chain)
    {
        if (chain == null) return;
        foreach (var bone in chain) if (bone) bone.localRotation = Quaternion.identity;
    }

#if UNITY_EDITOR
    public void Preview(bool run)
    {
        UnityEditor.EditorApplication.update -= TickPreview;
        IsPreviewing = run;
        if (run)
        {
            if (sourceSprite) Bind(sourceSprite);
            previewStart = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update += TickPreview;
            TickPreview();
        }
        else
        {
            ResetBones();
            if (!Application.isPlaying)
            {
                if (leftBack) DestroyImmediate(leftBack.gameObject);
                if (rightBack) DestroyImmediate(rightBack.gameObject);
            }
            layeringDirty = true;
            ApplyLayering();
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }
    }

    void TickPreview()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || this == null) { Preview(false); return; }
        SamplePreview((float)(UnityEditor.EditorApplication.timeSinceStartup - previewStart));
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditor.SceneView.RepaintAll();
    }

    void SamplePreview(float elapsed) => SampleWave(elapsed);
#endif

    static Mesh BuildMesh(Sprite sprite, bool leftSide)
    {
        var bounds = sprite.bounds;
        var texture = sprite.texture;
        Rect rect = sprite.textureRect;
        float middleX = (bounds.min.x + bounds.max.x) * .5f;
        float middleU = rect.x + rect.width * .5f;
        float minX = leftSide ? bounds.min.x : middleX;
        float maxX = leftSide ? middleX : bounds.max.x;
        float minU = leftSide ? rect.x : middleU;
        float maxU = leftSide ? middleU : rect.xMax;

        var mesh = new Mesh { name = leftSide ? "Giao Long Left Mane Skin" : "Giao Long Right Mane Skin" };
        mesh.MarkDynamic();
        int width = Columns + 1;
        int height = Rows + 1;
        var vertices = new Vector3[width * height];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var weights = new BoneWeight[vertices.Length];
        var triangles = new int[Columns * Rows * 6];

        for (int y = 0; y < height; y++)
        {
            float v = y / (float)Rows;
            float bonePosition = v * (BoneCount - 1);
            int bone0 = Mathf.Min(BoneCount - 1, Mathf.FloorToInt(bonePosition));
            int bone1 = Mathf.Min(BoneCount - 1, bone0 + 1);
            float weight1 = bonePosition - bone0;
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)Columns;
                int index = y * width + x;
                vertices[index] = new Vector3(Mathf.Lerp(minX, maxX, u),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, v), 0);
                uv[index] = new Vector2(Mathf.Lerp(minU, maxU, u) / texture.width,
                    (rect.y + rect.height * v) / texture.height);
                colors[index] = Color.white;
                weights[index] = new BoneWeight
                {
                    boneIndex0 = bone0,
                    boneIndex1 = bone1,
                    weight0 = 1f - weight1,
                    weight1 = weight1
                };
            }
        }

        int triangle = 0;
        for (int y = 0; y < Rows; y++)
        for (int x = 0; x < Columns; x++)
        {
            int bottomLeft = y * width + x;
            int bottomRight = bottomLeft + 1;
            int topLeft = bottomLeft + width;
            int topRight = topLeft + 1;
            triangles[triangle++] = bottomLeft;
            triangles[triangle++] = bottomRight;
            triangles[triangle++] = topLeft;
            triangles[triangle++] = bottomRight;
            triangles[triangle++] = topRight;
            triangles[triangle++] = topLeft;
        }

        var bindposes = new Matrix4x4[BoneCount];
        for (int i = 0; i < BoneCount; i++)
            bindposes[i] = Matrix4x4.Translate(new Vector3(0, BoneBottom * -1 - BoneSpacing * i, 0));
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.boneWeights = weights;
        mesh.bindposes = bindposes;
        mesh.triangles = triangles;
        // The sheet twists around Y, so its skinned vertices travel through Z.
        // Keep a generous depth bound or Unity culls the ribbon at the extremes.
        mesh.bounds = new Bounds(new Vector3((minX + maxX) * .5f, bounds.center.y, 0),
            new Vector3(maxX - minX + .04f, bounds.size.y + .24f, bounds.size.x + .5f));
        return mesh;
    }
}
