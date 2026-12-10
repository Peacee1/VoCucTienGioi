using UnityEngine;

[RequireComponent(typeof(Animation))]
public sealed class RetainerFlightMotion : MonoBehaviour
{
    [SerializeField] private string flightClipName = "DiepTieuManFlight";
    [SerializeField] private bool facesRight;
    public string FlightClipName => flightClipName;
    private Animation actor;
    private Vector3 previous;
    private float lastMovement;
    private bool flying;
    private Transform nameLabel;
    private float originalFacing, originalLabelFacing;

    private void OnEnable()
    {
        actor = GetComponent<Animation>();
        nameLabel = transform.Find("Tên môn khách");
        originalFacing = Mathf.Sign(transform.localScale.x);
        if (nameLabel) originalLabelFacing = Mathf.Sign(nameLabel.localScale.x);
        previous = transform.position;
        flying = false;
        lastMovement = float.NegativeInfinity;
    }

    private void LateUpdate()
    {
        var position = transform.position;
        Vector3 delta = position - previous;
        Vector3 localDelta = transform.parent ? transform.parent.InverseTransformVector(delta) : delta;
        if (Mathf.Abs(localDelta.x) > .001f && Mathf.Abs(localDelta.x) > .12f * localDelta.magnitude)
        {
            float facing = (localDelta.x > 0) == facesRight ? 1f : -1f;
            Face(transform, facing);
            if (nameLabel) Face(nameLabel, originalLabelFacing * facing / originalFacing);
        }
        if (delta.sqrMagnitude > 0.000001f)
            lastMovement = Time.time;
        previous = position;
        bool moving = Time.time - lastMovement < .12f;
        if (moving == flying) return;
        flying = moving;
        actor.CrossFade(moving ? flightClipName : actor.clip.name, .2f);
    }

    private static void Face(Transform target, float sign)
    {
        var scale = target.localScale;
        if (Mathf.Sign(scale.x) == sign) return;
        scale.x = Mathf.Abs(scale.x) * sign;
        target.localScale = scale;
    }

    private void OnDisable()
    {
        Face(transform, originalFacing);
        if (nameLabel) Face(nameLabel, originalLabelFacing);
    }
}
