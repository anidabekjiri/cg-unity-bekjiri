using UnityEngine;

/// <summary>
/// TRANSFORM HIERARCHY (Lecture 01).
///
///   WaterWheel (parent, the wooden frame – does not move)
///     └─ Axle (child – spins around its local X axis)
///          └─ Paddle_0..7 (grandchildren – fixed to the axle, so they spin with it)
///               └─ Bucket (great-grandchild – we keep it hanging straight down)
///
/// The paddles never get their own rotation code: they move because their parent moves
/// (world matrix = parent matrix * local matrix). The buckets show the opposite: we set
/// their WORLD rotation every frame, so they ignore the spinning of their parents.
/// </summary>
public class WaterWheel : MonoBehaviour
{
    public Transform axle;
    public Transform[] buckets;
    public float degreesPerSecond = 40f;

    void Update()
    {
        // Local rotation around the axle's own X axis, frame-rate independent.
        axle.localRotation *= Quaternion.AngleAxis(degreesPerSecond * Time.deltaTime, Vector3.right);

        // Buckets: world-space rotation = always upright, like on a real water wheel / ferris wheel.
        foreach (Transform bucket in buckets)
            bucket.rotation = transform.rotation;
    }
}
