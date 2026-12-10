using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class MobileEntryBackground : MonoBehaviour
{
    [SerializeField] private Texture2D[] backgrounds;
    [SerializeField, Min(1f)] private float interval = 8f;
    private Coroutine rotation;

    private void OnEnable()
    {
        if (backgrounds != null && backgrounds.Length > 0)
            rotation = StartCoroutine(Rotate(GetComponent<RawImage>()));
    }

    private void OnDisable()
    {
        if (rotation != null) StopCoroutine(rotation);
        rotation = null;
    }

    private IEnumerator Rotate(RawImage image)
    {
        var wait = new WaitForSecondsRealtime(interval);
        int index = 0;
        while (true)
        {
            if (backgrounds[index]) image.texture = backgrounds[index];
            index = (index + 1) % backgrounds.Length;
            yield return wait;
        }
    }
}
