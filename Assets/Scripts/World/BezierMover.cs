using UnityEngine;

/// <summary>
/// Moves an object (the bird) around a BezierCurve and turns it to face
/// the direction it is flying (the tangent of the curve).
/// </summary>
public class BezierMover : MonoBehaviour
{
    public BezierCurve curve;
    public float secondsPerLoop = 30f;

    float u;   // position on the curve, 0..1

    void Update()
    {
        if (curve == null) return;

        u += Time.deltaTime / secondsPerLoop;

        Vector3 position = curve.GetPoint(u);
        Vector3 ahead = curve.GetPoint(u + 0.005f);   // a point a little further along
        Vector3 direction = ahead - position;

        transform.position = position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 5f * Time.deltaTime);
        }
    }
}
