using UnityEngine;

public class SaveBeaconSpin : MonoBehaviour
{
    public float spinSpeed = 55f;
    public float bobAmplitude = 0.14f;
    public float bobFrequency = 2.2f;

    private Vector3 baseLocalPos;

    void Start()
    {
        baseLocalPos = transform.localPosition;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = baseLocalPos + new Vector3(0f, offsetY, 0f);
    }
}
