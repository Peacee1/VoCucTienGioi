using UnityEngine;

public sealed class JadeRayFinMotion : MonoBehaviour
{
    public Transform[] leftJoints, rightJoints;
    [Min(.2f)] public float period = 3.4f;
    [Range(0, 8)] public float bendDegrees = 3.2f;

    public Transform[] mouthJoints;
    [Min(.2f)] public float mouthPeriod = 2.8f;
    [Range(0,20)] public float pinchDegrees = 12f;

    void LateUpdate()
    {
        if (mouthJoints != null && mouthJoints.Length == 4)
        {
            float cycle = Time.time * (2 * Mathf.PI / Mathf.Max(.2f, mouthPeriod));
            float pinch = pinchDegrees * (.35f - .65f * Mathf.Cos(cycle));
            float curl = pinchDegrees * .45f * (.35f - .65f * Mathf.Cos(cycle - .22f));
            mouthJoints[0].localRotation = Quaternion.Euler(0,0,pinch);
            mouthJoints[1].localRotation = Quaternion.Euler(0,0,curl);
            mouthJoints[2].localRotation = Quaternion.Euler(0,0,-pinch);
            mouthJoints[3].localRotation = Quaternion.Euler(0,0,-curl);
        }
        float phase = Time.time * (2 * Mathf.PI / Mathf.Max(.2f, period));
        for (int i = 0; i < leftJoints.Length; i++)
        {
            float bend = bendDegrees * Mathf.Sin(phase - .34f * i);
            leftJoints[i].localRotation = Quaternion.Euler(0, 0, -bend);
            rightJoints[i].localRotation = Quaternion.Euler(0, 0, bend);
        }
    }

    void OnDisable()
    {
        if (mouthJoints != null) foreach(var joint in mouthJoints) if(joint) joint.localRotation=Quaternion.identity;
        if (leftJoints == null || rightJoints == null) return;
        foreach (var joint in leftJoints) if (joint) joint.localRotation = Quaternion.identity;
        foreach (var joint in rightJoints) if (joint) joint.localRotation = Quaternion.identity;
    }
}
