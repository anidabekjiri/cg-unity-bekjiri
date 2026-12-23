using UnityEngine;

/// <summary>Flaps the bird's two wing pivots (children of the bird).</summary>
public class WingFlap : MonoBehaviour
{
    public Transform leftWing;
    public Transform rightWing;
    public float angle = 35f;
    public float speed = 8f;

    void Update()
    {
        float a = Mathf.Sin(Time.time * speed) * angle;
        leftWing.localRotation = Quaternion.Euler(0f, 0f, a);
        rightWing.localRotation = Quaternion.Euler(0f, 0f, -a);
    }
}
