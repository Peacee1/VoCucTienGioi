using UnityEngine;

public sealed class RetainerWheelSpin : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 10f;
    private float angle;

    private void Update()
    {
        angle = Mathf.Repeat(angle + degreesPerSecond * Time.deltaTime, 360f);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    public void SamplePreview(float elapsed)
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, elapsed * degreesPerSecond);
    }
}
