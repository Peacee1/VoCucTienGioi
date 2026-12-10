using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider))]
public sealed class GardenSpecimen : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] MobileItemDefinition seed;
    [SerializeField] Renderer spirit;
    static readonly int TouchProgress = Shader.PropertyToID("_TouchProgress");
    MaterialPropertyBlock properties;
    Coroutine pulse;

    public MobileItemDefinition Seed => seed;
    public int Slot { get; set; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        GetComponentInParent<MobileHerbGarden>().SelectBed(Slot);
        if (!spirit) return;
        if (pulse != null) StopCoroutine(pulse);
        pulse = StartCoroutine(Bloom());
    }

    IEnumerator Bloom()
    {
        float start = Time.unscaledTime;
        const float duration = 1.15f;
        while (Time.unscaledTime - start < duration)
        {
            SetProgress((Time.unscaledTime - start) / duration);
            yield return null;
        }
        SetProgress(-1);
        pulse = null;
    }

    void SetProgress(float value)
    {
        properties ??= new MaterialPropertyBlock();
        spirit.GetPropertyBlock(properties);
        properties.SetFloat(TouchProgress,value);
        spirit.SetPropertyBlock(properties);
    }

    void OnDisable()
    {
        if (pulse == null) return;
        StopCoroutine(pulse);
        pulse = null;
        SetProgress(-1);
    }
}
