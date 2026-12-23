using UnityEngine;

/// <summary>
/// A glowing piece of firewood.
/// SCRIPTED TRANSFORMS (Lecture 01): every frame it is moved (floats up and down),
/// rotated (spins) and scaled (pulses), all using Time.deltaTime / Time.time.
/// PHYSICS EVENT: walking into its trigger collider calls OnTriggerEnter -> collected.
/// </summary>
public class FirewoodPickup : MonoBehaviour
{
    public float floatHeight = 0.2f;
    public float spinSpeed = 60f;       // degrees per second
    public float pulse = 0.08f;
    public ParticleSystem pickupEffect;

    Vector3 startPosition;
    Vector3 startScale;
    float offset;

    void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
        offset = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time + offset;

        // Move
        transform.position = startPosition + Vector3.up * (Mathf.Sin(t * 2f) * floatHeight);

        // Rotate around the world up axis (quaternion, frame-rate independent)
        transform.rotation = Quaternion.AngleAxis(spinSpeed * Time.deltaTime, Vector3.up) * transform.rotation;

        // Scale
        transform.localScale = startScale * (1f + Mathf.Sin(t * 4f) * pulse);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        AudioManager.Instance.Play(AudioManager.Instance.pickup);
        GameManager.Instance.CollectFirewood();
        Destroy(gameObject);
    }
}
