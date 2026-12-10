using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class GiaoLongSkinGraphic : MaskableGraphic
{
    [System.Serializable]
    struct SkinVertex
    {
        public Vector2 point, uv;
        public Vector4 indices, weights;
    }

    [SerializeField] Sprite artwork;
    [SerializeField] Transform[] bones;
    [SerializeField] Vector2[] bindPoints;
    [SerializeField] SkinVertex[] vertices;
    [SerializeField] int[] triangles;
    Matrix4x4[] pose;
    public float UpgradeLift { get; set; }
    float shear, rise, extension;

    public void SetNeckPose(float lift, float bodyExtension)
    {
        extension = bodyExtension;
        // A shallower neck lift keeps the head mane from being sheared by the
        // weighted mesh while preserving the upward roar silhouette.
        float angle = lift * 18 * Mathf.Deg2Rad;
        shear = Mathf.Tan(angle * .5f);
        rise = Mathf.Sin(angle);
    }

    // Three shears rotate the face rigidly while the lower neck eases into the pose.
    public Vector3 BendNeck(Vector3 point)
    {
        if (rise == 0 && extension == 0) return point;
        point.x -= shear * Mathf.Max(0, point.y - 76);
        float blend = Mathf.SmoothStep(0, 1, (point.y - 35) / 41);
        float lever = Mathf.Max(-13, point.x - 36);
        point.y += rise * lever * blend;
        point.x -= shear * Mathf.Max(0, point.y - 76);
        // Uncoil from the lower bend, carrying the shoulders and head together.
        point.y += 6 * extension * Mathf.SmoothStep(0, 1, (point.y + 50) / 118);
        point.x += 4 * extension * Mathf.SmoothStep(0, 1, (point.y + 40) / 110);
        return point;
    }

    public override Texture mainTexture => artwork ? artwork.texture : Texture2D.whiteTexture;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!artwork || vertices == null || triangles == null || bones == null || bindPoints == null ||
            bindPoints.Length != bones.Length) return;
        if (pose == null || pose.Length != bones.Length) pose = new Matrix4x4[bones.Length];
        var inverse = transform.worldToLocalMatrix;
        for (int i = 0; i < bones.Length; i++)
            pose[i] = inverse * bones[i].localToWorldMatrix * Matrix4x4.Translate(-(Vector3)bindPoints[i]);

        foreach (var v in vertices)
        {
            Vector3 point = Vector3.zero;
            for (int j = 0; j < 4; j++)
                point += pose[(int)v.indices[j]].MultiplyPoint3x4(v.point) * v.weights[j];
            point = BendNeck(point);
            point *= 1 + .065f * UpgradeLift;
            point.y += 16 * UpgradeLift;
            mesh.AddVert(point, color, v.uv);
        }
        for (int i = 0; i < triangles.Length; i += 3)
            mesh.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
    }
}
