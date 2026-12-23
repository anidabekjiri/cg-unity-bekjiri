using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person camera written by hand with vectors (no Cinemachine, no LookAt).
///  - Hold the RIGHT mouse button and move the mouse to orbit around the explorer.
///  - Mouse wheel: change the field of view (zoom).
///  - M: switch between PERSPECTIVE and ORTHOGRAPHIC (top-down map) projection.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public Transform target;

    [Header("Orbit")]
    public float distance = 6f;
    public float height = 2.2f;
    public float lookHeight = 1.4f;
    public float mouseSensitivity = 0.15f;
    public float followSmoothness = 8f;

    [Header("Zoom")]
    public float minFov = 35f;
    public float maxFov = 75f;

    [Header("Map view")]
    public float mapHeight = 35f;
    public float mapSize = 30f;

    Camera cam;
    float yaw;             // angle around the player (degrees)
    float targetFov;
    bool mapView;

    void Awake()
    {
        cam = GetComponent<Camera>();
        targetFov = cam.fieldOfView;
    }

    void Start()
    {
        if (target != null) yaw = target.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;

        // --- input ---
        if (kb != null && kb.mKey.wasPressedThisFrame)
        {
            mapView = !mapView;
            cam.orthographic = mapView;          // swaps the projection matrix
            cam.orthographicSize = mapSize;
        }
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
                yaw += mouse.delta.ReadValue().x * mouseSensitivity;

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f) targetFov = Mathf.Clamp(targetFov - Mathf.Sign(scroll) * 4f, minFov, maxFov);
        }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 10f * Time.deltaTime);

        // --- position ---
        Vector3 desiredPosition;
        if (mapView)
        {
            desiredPosition = target.position + Vector3.up * mapHeight;
        }
        else
        {
            // Direction from the player to the camera, built from the yaw angle (unit circle).
            float radians = yaw * Mathf.Deg2Rad;
            Vector3 back = -new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
            desiredPosition = target.position + back * distance + Vector3.up * height;
        }
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSmoothness * Time.deltaTime);

        // --- rotation, built from vectors ---
        Vector3 focus = target.position + Vector3.up * lookHeight;
        Vector3 forwardDir = mapView ? Vector3.down : (focus - transform.position).normalized;
        Vector3 worldUp = mapView ? Vector3.forward : Vector3.up;

        // right = up x forward, then the real up = forward x right (both perpendicular).
        Vector3 rightDir = Vector3.Cross(worldUp, forwardDir).normalized;
        Vector3 upDir = Vector3.Cross(forwardDir, rightDir);
        transform.rotation = Quaternion.LookRotation(forwardDir, upDir);
    }
}
