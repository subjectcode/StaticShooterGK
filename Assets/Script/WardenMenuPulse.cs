using UnityEngine;

public class WardenMenuPulse : MonoBehaviour
{
    public Light sculkHeartLight;
    public float minIntensity = 0.25f;
    public float maxIntensity = 2.1f;
    public float beatPeriod = 1.9f;
    public float headTiltAngle = 4.5f;

    Quaternion baseRot;

    void Start()
    {
        baseRot = transform.localRotation;
    }

    void Update()
    {
        // Efek detak jantung halus pada cahaya cyan sculk di dada/tanduk Warden
        if (sculkHeartLight != null)
        {
            float t = (Time.time % beatPeriod) / beatPeriod;
            float beat1 = Mathf.Exp(-Mathf.Pow((t - 0.14f) / 0.06f, 2f));
            float beat2 = Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.07f, 2f)) * 0.65f;
            float pulse = Mathf.Clamp01(beat1 + beat2);
            sculkHeartLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, pulse);
        }

        // Gerakan miring halus seperti sedang mendengarkan mangsa
        float listenYaw = Mathf.Sin(Time.time * 0.55f) * headTiltAngle;
        transform.localRotation = baseRot * Quaternion.Euler(0f, listenYaw, 0f);
    }
}
