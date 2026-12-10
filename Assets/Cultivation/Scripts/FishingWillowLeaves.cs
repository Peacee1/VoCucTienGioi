using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class FishingWillowLeaves : MaskableGraphic
{
    private struct Leaf
    {
        public bool landed;
        public Vector2 origin;
        public float release, flight, drift, drop, phase, length;
    }

    private readonly Leaf[] leaves = new Leaf[4];
    public FishingWaterImpacts Water { private get; set; }
    private int count;
    private float now;

    public void Release(Vector2 origin, float time, float width, float height)
    {
        if (count == leaves.Length) return;
        leaves[count++] = new Leaf {
            origin = origin, release = time, flight = Random.Range(2.6f, 3.9f),
            drift = width * Random.Range(.08f, .16f),
            drop = Mathf.Max(height * .14f, origin.y - (rectTransform.rect.yMin + height * Random.Range(.50f, .64f))),
            phase = Random.Range(0f, 6.28f), length = width * Random.Range(.013f, .021f)
        };
    }

    public void Tick(float time)
    {
        if (count == 0) return;
        now = time;
        for (int i = count - 1; i >= 0; --i)
        {
            ref Leaf leaf = ref leaves[i];
            float ageOnWater = time - leaf.release - leaf.flight;
            if (!leaf.landed && ageOnWater >= 0)
            {
                leaf.landed = true;
                Vector2 impact = leaf.origin - new Vector2(leaf.drift,leaf.drop);
                if (Water && ageOnWater < 1.2f) Water.Touch(rectTransform.TransformPoint(impact),.48f);
            }
            if (ageOnWater > 1.2f) leaves[i] = leaves[--count];
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = 0; i < count; ++i)
        {
            var l = leaves[i];
            float age = Mathf.Max(0, now - l.release);
            float f = Mathf.Clamp01(age / l.flight);
            float floating = Mathf.Max(0, age - l.flight);
            float phase = f * 10 + l.phase;
            float sway = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * f);
            Vector2 p = l.origin + new Vector2(-l.drift * (f + floating * .08f) + l.length * 1.7f * sway,
                -l.drop * (.3f * f + .7f * f * f));
            float angle = .24f + .95f * Mathf.Cos(phase) * (1-f);
            Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * l.length;
            Vector2 side = Vector2.Perpendicular(axis) * (.06f + .12f * Mathf.Abs(Mathf.Cos(phase)));
            float opacity = Mathf.Clamp01(1 - floating / 1.2f);
            Color sun = new Color(.78f,.81f,.32f,opacity);
            Color shade = new Color(.39f,.51f,.17f,opacity);
            int k = mesh.currentVertCount;
            mesh.AddVert(p - axis * .5f, shade, Vector2.zero);
            mesh.AddVert(p - axis * .08f + side, sun, Vector2.zero);
            mesh.AddVert(p + axis * .5f + side * .5f, sun, Vector2.zero);
            mesh.AddVert(p + axis * .04f - side, shade, Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
        }
    }
}
