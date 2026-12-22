using UnityEngine;

public class AntiGravityFloat : MonoBehaviour
{
    public float floatAmplitude = 0.22f;
    public float floatSpeed = 0.75f;
    public float driftUpSpeed = 0.08f;
    public float maxDriftHeight = 2.4f;
    public Vector3 rotateSpeed = new Vector3(10f, 18f, 8f);

    Vector3 startPos;
    float phaseOffset;
    float currentDrift;

    void Start()
    {
        startPos = transform.position;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        currentDrift = Random.Range(0f, maxDriftHeight);
    }

    void Update()
    {
        currentDrift += driftUpSpeed * Time.deltaTime;
        if (currentDrift > maxDriftHeight)
        {
            currentDrift = 0f;
        }

        float wave = Mathf.Sin(Time.time * floatSpeed + phaseOffset) * floatAmplitude;
        float swayX = Mathf.Cos(Time.time * (floatSpeed * 0.6f) + phaseOffset) * (floatAmplitude * 0.45f);

        transform.position = startPos + new Vector3(swayX, currentDrift + wave, 0f);
        transform.Rotate(rotateSpeed * Time.deltaTime);
    }
}
