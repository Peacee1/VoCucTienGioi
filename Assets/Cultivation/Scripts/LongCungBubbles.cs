using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public sealed class LongCungBubbles : MonoBehaviour
{
    [SerializeField] private Camera mapCamera;
    [SerializeField] private SpriteRenderer[] plants;
    private ParticleSystem bubbles;
    private float nextEmission;

    private void Awake() => bubbles = GetComponent<ParticleSystem>();

    private void LateUpdate()
    {
        if (!mapCamera || Time.time < nextEmission) return;
        nextEmission = Time.time + .18f;
        int seen = 0;
        SpriteRenderer source = null;
        Vector2 eye = mapCamera.transform.position;
        float halfHeight = mapCamera.orthographicSize;
        float halfWidth = halfHeight * mapCamera.aspect;
        foreach (var plant in plants)
        {
            Vector2 delta = (Vector2)plant.bounds.center - eye;
            if (Mathf.Abs(delta.x) > halfWidth + 1 || Mathf.Abs(delta.y) > halfHeight + 1) continue;
            if (Random.Range(0, ++seen) == 0) source = plant;
        }
        if (!source) return;
        Bounds b = source.bounds;
        var emit = new ParticleSystem.EmitParams {
            position = b.center + new Vector3(Random.Range(-.32f,.32f)*b.size.x, Random.Range(.05f,.32f)*b.size.y),
            velocity = new Vector3(Random.Range(-.14f,.14f),Random.Range(.65f,1.15f)),
            startSize = Random.Range(.14f,.33f), startLifetime = Random.Range(1.65f,3.0f)
        };
        bubbles.Emit(emit, Random.value < .80f ? 1 : 2);
    }
}
