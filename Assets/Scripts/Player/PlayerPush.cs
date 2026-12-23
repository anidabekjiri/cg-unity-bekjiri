using UnityEngine;

/// <summary>
/// A CharacterController is not a Rigidbody, so it cannot push physics objects by itself.
/// Unity calls this function when the controller bumps into a collider; we give the
/// other Rigidbody a horizontal velocity so the crates slide away.
/// </summary>
public class PlayerPush : MonoBehaviour
{
    public float pushStrength = 2f;

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return;   // standing on top of it

        Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        body.linearVelocity = new Vector3(push.x * pushStrength, body.linearVelocity.y, push.z * pushStrength);
    }
}
