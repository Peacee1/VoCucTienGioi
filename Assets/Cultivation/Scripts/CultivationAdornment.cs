using UnityEngine;

public sealed class CultivationAdornment : MonoBehaviour
{
    private readonly SpriteRenderer[] wheels = new SpriteRenderer[6];
    private readonly SpriteRenderer[] relics = new SpriteRenderer[4];
    private int realm;
    private int bodyOrder;
    private float phase;
    private SpriteRenderer followBody;
    private bool hideWheels;
    public void SetWheelsHidden(bool hidden)
    {
        hideWheels=hidden;
        for(int i=0;i<wheels.Length;i++)if(wheels[i])wheels[i].gameObject.SetActive(!hidden&&i<CultivationArtifactSelection.VisibleWheels(realm));
    }
    public void FollowBody(SpriteRenderer body){followBody=body;}

    public void Initialize(Material material, float animationPhase, DiscipleState state)
    {
        phase = animationPhase;
        CultivationArtifactSelection.Ensure(state);
        CultivationArtifacts.Load();
        for (int i = 0; i < wheels.Length; i++)
        {
            SpriteRenderer wheel = MakeSprite("Pháp luân " + (i + 1), material);
            wheel.sprite = CultivationArtifacts.Wheel(CultivationArtifactSelection.WheelFor(state, i));
            Fit(wheel, CultivationArtifactSelection.WheelDiameter(i));
            wheel.transform.localPosition = new Vector3(0, .12f, 0);
            wheels[i] = wheel;
        }
        for (int i = 0; i < relics.Length; i++)
        {
            SpriteRenderer relic = MakeSprite("Pháp bảo " + (i + 1), material);
            relic.sprite = CultivationArtifacts.Relic(state.relicStyles[i]);
            Fit(relic, .48f);
            relics[i] = relic;
        }
    }

    public void RefreshRelics(DiscipleState state)
    {
        if (state.relicStyles == null) return;
        for (int i = 0; i < relics.Length && i < state.relicStyles.Length; i++)
            if (relics[i] != null) relics[i].sprite = CultivationArtifacts.Relic(state.relicStyles[i]);
    }

    public void SetRealm(int value, int sortingOrder)
    {
        realm = value;
        bodyOrder = sortingOrder;
        int ringCount = CultivationArtifactSelection.VisibleWheels(value);
        int relicCount = RelicCountForRealm(value);
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].gameObject.SetActive(!hideWheels && i < ringCount);
            wheels[i].sortingOrder = bodyOrder - 2 - i;
        }
        for (int i = 0; i < relics.Length; i++)
            relics[i].gameObject.SetActive(i < relicCount);
    }

    public void SetOpacity(float opacity)
    {
        var tint = new Color(1, 1, 1, opacity);
        foreach (SpriteRenderer wheel in wheels) wheel.color = tint;
        foreach (SpriteRenderer relic in relics) relic.color = tint;
    }

    internal static int RelicCountForRealm(int realm) => realm >= 9 ? 4 : realm >= 7 ? 3 : realm >= 5 ? 2 : 0;
    internal static float RelicAngle(float time, int index, int count, float phase = 0) =>
        time * .45f + phase + index * Mathf.PI * 2 / count;
    internal static Vector2 RelicOffset(float angle) =>
        new(Mathf.Cos(angle) * 1.06f, .1f + Mathf.Sin(angle) * .4f);
    internal static float RelicRotation(float angle) => Mathf.Sin(angle) * 18f;
    internal static bool RelicInFront(float angle) => Mathf.Sin(angle) < 0;

    private void LateUpdate()
    {
        Vector3 center=followBody!=null?transform.InverseTransformPoint(followBody.bounds.center):Vector3.zero;
        float speed = 12 + (realm - 4) * 2;
        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] == null || !wheels[i].gameObject.activeSelf) continue;
            wheels[i].transform.localPosition=followBody!=null?center:new Vector3(0,.12f,0);
            wheels[i].transform.localRotation = Quaternion.Euler(0, 0,
                phase * Mathf.Rad2Deg + Time.time * speed * (i % 2 == 0 ? 1 : -1));
        }
        int count = RelicCountForRealm(realm);
        for (int i = 0; i < count; i++)
        {
            if(relics[i]==null)continue;
            float angle = RelicAngle(Time.time, i, count, phase);
            relics[i].transform.localPosition = center + (Vector3)RelicOffset(angle);
            relics[i].transform.localRotation = Quaternion.Euler(0, 0, RelicRotation(angle));
            relics[i].sortingOrder = bodyOrder + (RelicInFront(angle) ? 2 : -1);
        }
    }

    private SpriteRenderer MakeSprite(string name, Material material)
    {
        var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sharedMaterial = material;
        return renderer;
    }

    private static void Fit(SpriteRenderer renderer, float size)
    {
        if (renderer.sprite == null) return;
        Vector3 bounds = renderer.sprite.bounds.size;
        renderer.transform.localScale = Vector3.one * (size / Mathf.Max(bounds.x, bounds.y));
    }
}
