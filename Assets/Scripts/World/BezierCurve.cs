using UnityEngine;

/// <summary>
/// BÉZIER CURVE (Lecture 02), our own implementation with De Casteljau's algorithm.
/// The path is a closed loop of cubic segments. Segment i uses the control points
/// P[3i], P[3i+1], P[3i+2], P[3i+3] (the last one wraps back to P[0]).
/// Points are in local space, so moving the GameObject moves the whole path.
/// </summary>
public class BezierCurve : MonoBehaviour
{
    public Vector3[] points = new Vector3[0];

    public int SegmentCount => points.Length / 3;

    /// <summary>
    /// De Casteljau: interpolate between neighbouring points again and again
    /// until only one point is left. That point lies on the curve.
    /// </summary>
    public static Vector3 DeCasteljau(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        Vector3 a = Vector3.Lerp(p0, p1, t);
        Vector3 b = Vector3.Lerp(p1, p2, t);
        Vector3 c = Vector3.Lerp(p2, p3, t);

        Vector3 d = Vector3.Lerp(a, b, t);
        Vector3 e = Vector3.Lerp(b, c, t);

        return Vector3.Lerp(d, e, t);
    }

    /// <summary>Point on the whole loop for u in [0, 1].</summary>
    public Vector3 GetPoint(float u)
    {
        if (SegmentCount == 0) return transform.position;

        u = Mathf.Repeat(u, 1f) * SegmentCount;   // e.g. 2.3 = segment 2, t = 0.3
        int segment = Mathf.Min((int)u, SegmentCount - 1);
        float t = u - segment;
        int i = segment * 3;

        return DeCasteljau(WorldPoint(i), WorldPoint(i + 1), WorldPoint(i + 2), WorldPoint(i + 3), t);
    }

    Vector3 WorldPoint(int index)
    {
        return transform.TransformPoint(points[index % points.Length]);
    }

    // Draw the curve and its control points in the Scene view.
    void OnDrawGizmos()
    {
        if (SegmentCount == 0) return;

        Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
        for (int i = 0; i < points.Length; i++)
        {
            Gizmos.DrawLine(WorldPoint(i), WorldPoint(i + 1));
            Gizmos.DrawSphere(WorldPoint(i), i % 3 == 0 ? 0.35f : 0.2f);
        }

        Gizmos.color = Color.yellow;
        Vector3 previous = GetPoint(0f);
        for (int s = 1; s <= 100; s++)
        {
            Vector3 p = GetPoint(s / 100f);
            Gizmos.DrawLine(previous, p);
            previous = p;
        }
    }
}
