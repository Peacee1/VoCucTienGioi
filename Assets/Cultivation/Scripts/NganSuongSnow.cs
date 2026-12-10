using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class NganSuongSnow : MaskableGraphic
{
    [SerializeField, Range(8, 80)] private int flakeCount = 42;
    private float elapsed;

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float span = Mathf.Min(rect.width, rect.height);
        if (span <= 0f) return;

        for (int i = 0; i < flakeCount; i++)
        {
            float depth = Mathf.Repeat(i * .7548777f + .2f, 1f);
            float phase = Mathf.Repeat(i * .618034f + elapsed * Mathf.Lerp(.075f, .17f, depth), 1f);
            float breeze = Mathf.Sin(elapsed * .68f + i * 2.4f) * .024f + phase * .038f;
            float x = Mathf.Repeat(i * .414214f + .18f, 1f) * .92f - .48f + breeze;
            Vector2 center = rect.center + span * new Vector2(x, (.5f - phase) * .95f);
            float radius = span * Mathf.Lerp(.0033f, .009f, depth);
            Color tint = color;
            tint.a *= Mathf.Lerp(.45f, .94f, depth) * Mathf.Clamp01(Mathf.Min(phase, 1f - phase) * 12f);
            AddFlake(mesh, center, radius, elapsed * .36f + i, tint, depth > .72f);
        }
    }

    private static void AddFlake(VertexHelper mesh, Vector2 center, float radius, float angle, Color tint, bool crystal)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        int count = crystal ? 12 : 6;
        for (int j = 0; j < count; j++)
        {
            float a = angle + j * (Mathf.PI * 2f / count);
            float length = crystal && j % 2 == 1 ? radius * .32f : radius;
            Color edge = tint;
            edge.a *= crystal ? .72f : .12f;
            var direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            mesh.AddVert(center + direction * length, edge, Vector2.zero);
        }
        for (int j = 0; j < count; j++)
            mesh.AddTriangle(start, start + 1 + (j + 1) % count, start + 1 + j);
    }
}
