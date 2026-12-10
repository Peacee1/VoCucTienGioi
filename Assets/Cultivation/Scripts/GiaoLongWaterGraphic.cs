using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GiaoLongWaterGraphic : MaskableGraphic, IPointerClickHandler
{
    bool thumbnail;
    bool foreground;
    GiaoLongPortraitRig rig;
    Vector2[] path;
    public override Texture mainTexture => rig ? rig.SpiritSilk : base.mainTexture;
    float pulseStart = float.NegativeInfinity;
    float upgradeStart = float.NegativeInfinity;
    GiaoLongSkinGraphic artwork;
    static readonly Color Water = new Color(.46f, .91f, .88f);
    static readonly Color Pearl = new Color(.96f, 1f, .90f);

    public static GiaoLongWaterGraphic Attach(RectTransform parent, bool small)
    {
        var fx = CreateLayer(parent, "Long châu");
        fx.thumbnail = small;
        fx.raycastTarget = !small;
        if (!small)
        {
            fx.rectTransform.SetAsFirstSibling();
            fx.artwork = parent.GetComponentInChildren<GiaoLongSkinGraphic>(true);
            var portrait = parent.GetComponent<GiaoLongPortraitRig>();
            if (portrait && portrait.SpiritSilk)
            {
                for (int i = 0; i < 2; i++)
                {
                    var silk = CreateLayer(parent, i == 0 ? "Thủy Phong - Sau" : "Thủy Phong - Trước");
                    silk.rig = portrait;
                    silk.path = new Vector2[GiaoLongPortraitRig.SpinePointCount + 3];
                    silk.artwork = fx.artwork;
                    silk.foreground = i == 1;
                    silk.raycastTarget = false;
                    if (!silk.foreground) silk.rectTransform.SetAsFirstSibling();
                }
            }
        }
        return fx;
    }

    static GiaoLongWaterGraphic CreateLayer(RectTransform parent, string layerName)
    {
        var go = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go.AddComponent<GiaoLongWaterGraphic>();
    }

    public void PlayDisplay()
    {
        var dragon = GetComponentInParent<GiaoLongPortraitRig>();
        if (thumbnail || !dragon || !dragon.Roar()) return;
        upgradeStart = pulseStart = Time.unscaledTime;
    }

    protected override void OnDisable()
    {
        if (!rig && artwork) artwork.UpgradeLift = 0;
        upgradeStart = pulseStart = float.NegativeInfinity;
        base.OnDisable();
    }

    public event System.Action Pressed;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || thumbnail) return;
        PlayDisplay();
        Pressed?.Invoke();
    }

    void Update()
    {
        if (thumbnail) return;
        if (artwork && !float.IsNegativeInfinity(upgradeStart))
        {
            float t = Mathf.Clamp01((Time.unscaledTime - upgradeStart) / 1.8f);
            float rise = Mathf.Sin(t * Mathf.PI);
            artwork.UpgradeLift = t >= 1 ? 0 : rise * rise;
            if (t >= 1) upgradeStart = float.NegativeInfinity;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float scale = Mathf.Min(rect.width / 1199f, rect.height / 1312f) / (295f / 1312f);
        float time = thumbnail ? 0 : Time.unscaledTime;
        Vector2 orb = rect.center + new Vector2(115, 69 + 2 * Mathf.Sin(time * 1.32f)) * scale;
        if (artwork) orb = artwork.BendNeck(orb);
        float age = time - pulseStart;
        float upgrade = time - upgradeStart;
        if (!thumbnail)
        {
            if (rig)
            {
                rig.SampleSpine(path);
                float lift = artwork ? artwork.UpgradeLift : 0;
                int neck = GiaoLongPortraitRig.SpinePointCount - 1;
                for (int i = 0; i <= neck; i++)
                    path[i] = path[i] * (1 + .065f * lift) + Vector2.up * (16 * lift);
                // Turn under the jaw and anchor the last sample to the moving pearl.
                path[neck + 1] = Vector2.Lerp(path[neck], orb, .33f) + Vector2.down * (10 * scale);
                path[neck + 2] = orb + new Vector2(-23, -13) * scale;
                path[neck + 3] = orb;
                for (int strand = 0; strand < 6; strand++)
                    DrawCurrent(mesh, time, lift, strand);
                return;
            }
            Vector2 surface = rect.center + new Vector2(-16, -133) * scale;
            for (int i = 0; i < 2; i++)
            {
                float p = Mathf.Repeat(time * .35f + i * .5f, 1);
                Ring(mesh, surface, (18 + 63 * p) * scale, .14f, .45f * Mathf.Sin(p * Mathf.PI), scale);
            }
            if (upgrade < 1.8f) UpgradeWaves(mesh, surface, orb, scale, upgrade);


            for (int i = 0; i < 6; i++)
            {
                float t = (age - .09f * i) / .72f;
                if (t <= 0 || t >= 1) continue;
                Vector2 start = rect.center + new Vector2(54 + i * 4, -20 + i * 3) * scale;
                Vector2 pos = Vector2.Lerp(start, orb, t) + new Vector2(12, -7) * (Mathf.Sin(t * Mathf.PI) * scale);
                float size = 2.3f * scale * Mathf.Sin(t * Mathf.PI);
                Disc(mesh, pos, size * 2.5f, Water, Color.clear);
                Disc(mesh, pos, size, Pearl, Water);
            }
        }
        float flare = !thumbnail && age >= 0 && age < 1.7f ? Mathf.Pow(Mathf.Sin(Mathf.PI * age / 1.7f), 2) : 0;
        float radius = (thumbnail ? 10 : 7.5f + flare * (upgrade < 1.8f ? 6 : 2)) * scale;
        float pulse = thumbnail ? 0 : .5f + .25f * (Mathf.Cos(time * 2.95f) + Mathf.Cos(time * 3.52f + 2.39f));
        Disc(mesh, orb, radius * (2.7f + flare + .65f * pulse), new Color(.53f,1,.96f,.54f + .24f * pulse), new Color(.36f,.98f,.96f,0));
        Disc(mesh, orb, radius, Pearl, new Color(.32f,.73f,.73f));
        Disc(mesh, orb + new Vector2(-.27f,.33f) * radius, radius * .37f, Color.white, Pearl);
    }

    static void UpgradeWaves(VertexHelper mesh, Vector2 surface, Vector2 orb, float scale, float age)
    {
        float wave = Mathf.Clamp01(age / 1.3f);
        Ring(mesh, surface, (24 + 122 * wave) * scale, .18f, 1 - wave, 2 * scale);
        for (int i = 0; i < 18; i++)
        {
            float t = (age - i * .025f) / .84f;
            if (t <= 0 || t >= 1) continue;
            float angle = i * 2.4f + t * 4;
            Vector2 swirl = new Vector2(105 * Mathf.Cos(angle), 18 * Mathf.Sin(angle));
            Vector2 pos = Vector2.Lerp(surface, orb, t * t) + swirl * ((1 - t) * scale);
            float r = (1.6f + i % 3) * Mathf.Sin(t * Mathf.PI) * scale;
            Disc(mesh, pos, 3 * r, Water, Color.clear);
            Disc(mesh, pos, r, Pearl, Water);
        }
        float burst = Mathf.Clamp01((age - .84f) / .96f);
        if (burst > 0)
            Ring(mesh, orb, (10 + 57 * burst) * scale, 1, 1 - burst, 1.6f * scale);
    }

    static void Ring(VertexHelper mesh, Vector2 center, float radius, float aspect, float alpha, float width)
    {
        int first = mesh.currentVertCount;
        for (int i = 0; i <= 64; i++)
        {
            float a = i * Mathf.PI / 32;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * aspect);
            Vector2 pos = center + dir * radius;
            Vector2 normal = new Vector2(dir.x * aspect, Mathf.Sin(a)).normalized * width;
            Color tint = Pearl;
            tint.a = alpha * (.72f + .28f * Mathf.Sin(a * 3));
            mesh.AddVert(pos - normal, Color.clear, Vector2.zero);
            mesh.AddVert(pos, tint, Vector2.zero);
            mesh.AddVert(pos + normal, Color.clear, Vector2.zero);
            if (i == 0) continue;
            for (int edge = 0; edge < 2; edge++)
            {
                int k = first + i * 3 + edge;
                mesh.AddTriangle(k - 3, k, k + 1);
                mesh.AddTriangle(k - 3, k + 1, k - 2);
            }
        }
    }

    static void Disc(VertexHelper mesh, Vector2 center, float radius, Color inner, Color outer)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center, inner, Vector2.zero);
        const int sides = 20;
        for (int i = 0; i < sides; i++)
        {
            float a = i * (2 * Mathf.PI / sides);
            mesh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, outer, Vector2.zero);
            mesh.AddTriangle(first, first + 1 + (i + 1) % sides, first + 1 + i);
        }
    }

    void DrawCurrent(VertexHelper mesh, float time, float lift, int strand)
    {
        const int steps = 132;
        const float tau = 2 * Mathf.PI;
        bool wind = strand % 2 == 1;
        int pair = strand / 2;
        float offset = strand * 2.39996f;
        float breath = .5f + .5f * Mathf.Sin(time * (1.12f + .13f * strand) + offset);
        float opacity = Mathf.Lerp(.055f, pair == 0 ? .93f : .63f, breath * breath);
        Color tint = wind ? new Color(.91f, 1f, .81f) : new Color(.43f, .88f, 1f);
        float travel = time * ((wind ? .56f : .47f) + pair * .045f) + (wind ? .38f : 0) + pair * .31f;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= steps; i++)
        {
            float u = i / (float)steps;
            float along = u * (path.Length - 1);
            int segment = Mathf.Min((int)along, path.Length - 2);
            float t = along - segment;
            Vector2 start = path[segment];
            Vector2 end = path[segment + 1];
            Vector2 a = .5f * (end - path[Mathf.Max(0, segment - 1)]);
            Vector2 b = .5f * (path[Mathf.Min(path.Length - 1, segment + 2)] - start);
            Vector2 c = 3 * (end - start) - 2 * a - b;
            Vector2 d = a + b - 2 * (end - start);
            Vector2 pos = start + t * (a + t * (c + t * d));
            Vector2 normal = Vector2.Perpendicular(a + t * (2 * c + 3 * t * d)).normalized;

            float twist = tau * (2.25f * u - (.24f + pair * .019f) * time + pair / 3f) + (wind ? Mathf.PI : 0);
            float front = Mathf.SmoothStep(0, 1, .5f + 3 * Mathf.Sin(twist));
            float fade = Mathf.SmoothStep(0, 1, u * 10);
            float spread = Mathf.SmoothStep(0, 1, (1 - u) * 7);
            float orbit = Mathf.Lerp(10, 21 + pair * 3, Mathf.SmoothStep(0, 1, u * 2)) * spread;
            pos += normal * (orbit * Mathf.Cos(twist));
            float shimmer = .75f + .25f * Mathf.Sin(24 * u - time * 2.8f + offset);
            tint.a = fade * (foreground ? front : 1 - front) * Mathf.Lerp(opacity * shimmer, .95f, lift);
            float thickness = (wind ? 5.5f : 7.5f) - pair * 1.3f + 2 * lift;
            Vector2 width = normal * (thickness * Mathf.Clamp01((1 - u) * 16));

            // Split at each texture seam so the tip never stretches back across the stroke.
            float phase = 3 * u - travel;
            float x = Mathf.Repeat(phase, 1);
            if (i > 0 && x < 3f / steps)
            {
                AddSection(mesh, pos, width, tint, 1, true);
                first = mesh.currentVertCount;
            }
            AddSection(mesh, pos, width, tint, x, mesh.currentVertCount > first);
        }
    }

    static void AddSection(VertexHelper mesh, Vector2 pos, Vector2 width, Color tint, float x, bool connect)
    {
        int k = mesh.currentVertCount;
        mesh.AddVert(pos - width, tint, new Vector2(x, .29f));
        mesh.AddVert(pos + width, tint, new Vector2(x, .65f));
        if (!connect) return;
        mesh.AddTriangle(k - 2, k - 1, k);
        mesh.AddTriangle(k, k - 1, k + 1);
    }
}
