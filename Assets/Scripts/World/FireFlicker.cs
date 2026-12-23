using UnityEngine;

/// <summary>Makes a point light flicker like fire, using Perlin noise over time.</summary>
[RequireComponent(typeof(Light))]
public class FireFlicker : MonoBehaviour
{
    public float baseIntensity = 3f;
    public float flickerAmount = 1f;
    public float speed = 3f;

    Light fireLight;
    float seed;

    void Awake()
    {
        fireLight = GetComponent<Light>();
        seed = Random.value * 100f;
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed);   // 0..1, smooth
        fireLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
    }
}
