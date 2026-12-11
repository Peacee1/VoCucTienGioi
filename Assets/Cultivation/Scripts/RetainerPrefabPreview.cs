using UnityEngine;
using UnityEngine.UI;

public sealed class RetainerPrefabPreview : MonoBehaviour
{
    private GameObject stage;
    private Camera capture;
    private RenderTexture target;

    public void Show(GameObject prefab, RawImage image)
    {
        image.raycastTarget = false;
        if (!prefab) { image.enabled = false; return; }
        stage = new GameObject("Retainer preview stage");
        stage.transform.position = new Vector3(-3100, -3100, 0);
        var actor = Instantiate(prefab, stage.transform, false);
        if (actor.TryGetComponent<RetainerFlightMotion>(out var flight)) flight.enabled = false;
        if (actor.TryGetComponent<Animation>(out var idle) && idle.clip)
        {
            idle.cullingType = AnimationCullingType.AlwaysAnimate;
            idle.Play(idle.clip.name);
            idle.Sample();
        }

        var bounds = new Bounds(actor.transform.position, Vector3.zero);
        foreach (var part in actor.GetComponentsInChildren<Renderer>())
            if (part.enabled && !part.forceRenderingOff) bounds.Encapsulate(part.bounds);

        float aspect = Mathf.Clamp(bounds.size.x / Mathf.Max(.01f, bounds.size.y), .25f, 3);
        target = new RenderTexture(Mathf.CeilToInt(768 * aspect), 768, 24, RenderTextureFormat.ARGB32);
        target.name = "Tống Quân Uyển idle";
        capture = new GameObject("Retainer preview camera").AddComponent<Camera>();
        capture.transform.SetParent(stage.transform, false);
        capture.transform.position = bounds.center - Vector3.forward * (bounds.extents.z + 10);
        capture.clearFlags = CameraClearFlags.SolidColor;
        capture.backgroundColor = Color.clear;
        capture.orthographic = true;
        capture.orthographicSize = Mathf.Max(.1f, bounds.extents.y * 1.10f);
        capture.farClipPlane = 20 + bounds.size.z;
        capture.allowHDR = false;
        capture.allowMSAA = false;
        capture.targetTexture = target;
        capture.aspect = aspect;
        image.texture = target;
        var fit = image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = aspect;
    }

    private void OnEnable() { if (stage) stage.SetActive(true); }
    private void OnDisable() { if (stage) stage.SetActive(false); }
    private void OnDestroy()
    {
        if (capture) capture.targetTexture = null;
        if (stage) Destroy(stage);
        if (target) { target.Release(); Destroy(target); }
    }
}
