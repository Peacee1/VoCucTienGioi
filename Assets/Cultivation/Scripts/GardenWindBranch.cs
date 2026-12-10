using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class GardenWindBranch : MonoBehaviour
{
    [SerializeField] Vector2 edge;
    [SerializeField] float widthFraction;
    [SerializeField] float restAngle;
    [SerializeField] float phase;
    Quaternion rest;
    Camera view;
    int width, height;

    void Start()
    {
        view = Camera.main;
        Place(view);
    }

    public void Place(Camera camera)
    {
        width = camera.pixelWidth;
        height = camera.pixelHeight;
        var sprite = GetComponent<SpriteRenderer>().sprite;
        float visibleWidth = camera.orthographicSize * 2 * camera.aspect;
        transform.localScale = Vector3.one * (widthFraction * visibleWidth / sprite.bounds.size.x);
        transform.position = camera.ViewportToWorldPoint(new Vector3(edge.x,edge.y,8));
        rest = camera.transform.rotation * Quaternion.Euler(0,0,restAngle);
        transform.rotation = rest;
    }

    void LateUpdate()
    {
        if (view.pixelWidth != width || view.pixelHeight != height) Place(view);
        float t = Time.time;
        float breeze = Mathf.Sin(t * .89f + phase) + .28f * Mathf.Sin(t * 2.15f + phase);
        float gust = Mathf.SmoothStep(.55f,2.55f,(1 + Mathf.Sin(t * .41f)) * .5f);
        transform.rotation = rest * Quaternion.Euler(0,0,breeze * gust);
    }
}