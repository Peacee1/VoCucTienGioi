using UnityEngine;
using UnityEngine.UI;

public sealed class FishingWaterImpacts : MonoBehaviour
{
    private const int Slots = 8;
    private const float Lifetime = 1.55f;
    private readonly Vector4[] waves = new Vector4[Slots];
    private readonly float[] born = new float[Slots];
    private static readonly int Impacts = Shader.PropertyToID("_Impacts");
    private Material surface;
    private RectTransform water;
    private int cursor;
    private bool moving;

    private void Awake()
    {
        var graphic = GetComponent<RawImage>();
        water = graphic.rectTransform;
        surface = new Material(graphic.material);
        graphic.material = surface;
    }

    public void Touch(Vector3 world, float strength)
    {
        var uv = Rect.PointToNormalized(water.rect,water.InverseTransformPoint(world));
        waves[cursor] = new Vector4(uv.x,uv.y,0,strength);
        born[cursor] = Time.unscaledTime;
        cursor=(cursor+1)%Slots;
        surface.SetVectorArray(Impacts,waves);
        surface.EnableKeyword("POND_RIPPLES");
        moving=true;
    }

    private void Update()
    {
        if (!moving) return;
        moving=false;
        for (int i=0;i<Slots;i++)
        {
            if (waves[i].w<=0) continue;
            waves[i].z=(Time.unscaledTime-born[i])/Lifetime;
            if (waves[i].z>=1) waves[i].w=0;
            else moving=true;
        }
        if (moving) surface.SetVectorArray(Impacts,waves);
        else surface.DisableKeyword("POND_RIPPLES");
    }

    private void OnDestroy(){ if (surface) Destroy(surface); }
}
