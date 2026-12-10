using UnityEngine;
using UnityEngine.UI;
using UnityEngine.U2D.Animation;

public sealed class GhostBoatSkinImage : RawImage
{
    [SerializeField] private SpriteRenderer source;
    [SerializeField] private SpriteSkin skin;
    private bool useSourceCanvas;
    internal void BindMountPart(SpriteRenderer renderer, SpriteSkin deform)
    {
        source=renderer; skin=deform; texture=renderer.sprite.texture;
        raycastTarget=false; useSourceCanvas=true;
    }
    private Sprite cached;
    private Vector2[] vertices, uv;
    private ushort[] triangles;

    private void LateUpdate() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        var sprite = source ? source.sprite : null;
        if (!sprite) { base.OnPopulateMesh(mesh); return; }
        if (cached != sprite)
        {
            cached = sprite;
            vertices = sprite.vertices;
            uv = sprite.uv;
            triangles = sprite.triangles;
        }

        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        var bounds = sprite.bounds;
        void Add(int i, Vector2 point)
        {
            var normalized = useSourceCanvas
                ? (point * sprite.pixelsPerUnit + sprite.pivot) / sprite.rect.size
                : (point - (Vector2)bounds.min) / (Vector2)bounds.size;
            mesh.AddVert(rect.min + Vector2.Scale(normalized, rect.size), color, uv[i]);
        }
        int index = 0;
        if (skin && skin.HasCurrentDeformedVertices())
            foreach (var point in skin.GetDeformedVertexPositionData()) Add(index++, point);
        if (index == 0)
            for (; index < vertices.Length; index++) Add(index, vertices[index]);
        for (int i = 0; i < triangles.Length; i += 3)
            mesh.AddTriangle(triangles[i], triangles[i+1], triangles[i+2]);
    }
}
