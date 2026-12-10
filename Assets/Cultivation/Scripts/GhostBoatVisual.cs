using UnityEngine;
using UnityEngine.UI;
using UnityEngine.U2D.Animation;

public sealed class GhostBoatVisual : MonoBehaviour
{
    [SerializeField] private RawImage boatPortrait;
    [SerializeField] private SpriteRenderer boatSprite;
    private static GameObject prefab;
    public const int JointsPerRibbon = 5;
    public const float RibbonPeriod = Mathf.PI * 2f / 1.65f;
    [SerializeField] private Transform[] ribbonBones;
    [SerializeField] private Transform[] tasselBones;

    private void LateUpdate()
    {
        if (!boatPortrait.enabled && !boatSprite.enabled) return;
        if (ribbonBones == null || ribbonBones.Length != 2 * JointsPerRibbon) return;
        float time = Time.unscaledTime;
        for (int side = 0; side < 2; side++)
        {
            for (int joint = 0; joint < JointsPerRibbon; joint++)
            {
                ribbonBones[side * JointsPerRibbon + joint].localRotation =
                    Quaternion.Euler(0, 0, RibbonAngle(time,side,joint));
            }
        }
        if(tasselBones != null)
            for(int i=0;i<tasselBones.Length;i++)
                if(tasselBones[i]) tasselBones[i].localRotation=Quaternion.Euler(0,0,TasselAngle(time,i));
    }

    public static float RibbonAngle(float time, int side, int joint) =>
        (side == 0 ? 1f : -1f) * Mathf.Sin(time * 1.65f - joint * .55f) *
        Mathf.Lerp(1.4f, 7f, joint / (JointsPerRibbon - 1f));

    public static float TasselAngle(float time,int index) =>
        Mathf.Sin(time * 1.65f - (index == 1 ? .5f : 0)) * (index == 2 ? -5f : 5f);

    private static GhostBoatVisual Spawn(Transform parent)
    {
        if (!prefab) prefab = GameResources.Load<GameObject>("Mobile/Expedition/Mounts/GhostBoat");
        return Instantiate(prefab, parent, false).GetComponent<GhostBoatVisual>();
    }

    internal static SpriteRenderer CreateWorld(Transform parent, int order)
    {
        var visual = Spawn(parent);
        var renderer = visual.boatSprite;
        renderer.sortingOrder = order;
        visual.transform.localPosition = Vector3.up * .35f;
        if (renderer.sprite)
        {
            var bounds = renderer.sprite.bounds.size;
            visual.transform.localScale = Vector3.one *
                (ExpeditionPlayerVisual.GhostBoatWidth / Mathf.Max(bounds.x, bounds.y));
        }
        return renderer;
    }

    internal static RawImage CreatePortrait(Transform parent)
    {
        var visual = Spawn(parent);
        visual.name = "Ghost Boat";
        visual.boatSprite.forceRenderingOff = true;
        visual.GetComponent<SpriteSkin>().forceCpuDeformation = true;
        visual.boatPortrait.enabled = true;
        return visual.boatPortrait;
    }
}