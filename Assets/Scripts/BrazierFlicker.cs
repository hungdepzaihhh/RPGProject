using UnityEngine;

/// <summary>
/// Gentle organic firelight flicker for Northwest Dragon Arena braziers.
/// </summary>
public class BrazierFlicker : MonoBehaviour
{
    public float baseIntensity = 2.1f;
    public float flickerAmplitude = 0.45f;
    public float flickerSpeed = 6.5f;

    private Light pointLight;
    private float seed;

    private void Awake()
    {
        pointLight = GetComponent<Light>();
        seed = Random.Range(0f, 100f);
    }

    private void Update()
    {
        if (pointLight == null) return;
        float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
        pointLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmplitude;
    }
}
