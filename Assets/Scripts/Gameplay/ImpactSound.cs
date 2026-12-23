using UnityEngine;

/// <summary>
/// PHYSICS COLLISION EVENT: Unity calls OnCollisionEnter when this Rigidbody hits
/// something. We play a thud – louder when the hit is harder.
/// Used by the thrown pinecones and the wooden crates.
/// </summary>
public class ImpactSound : MonoBehaviour
{
    public float minSpeed = 1.5f;

    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minSpeed) return;

        float volume = Mathf.Clamp01(speed / 8f);
        AudioSource.PlayClipAtPoint(AudioManager.Instance.thud, transform.position, volume);
    }
}
