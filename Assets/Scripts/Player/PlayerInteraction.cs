using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// RAY CASTING (Lecture 05). Lives on the camera.
/// A ray goes from the camera through the mouse cursor. If it hits something
/// Interactable that is close enough to the player, the hint is shown and a
/// LEFT CLICK uses it. A left click on anything else throws a pinecone.
/// </summary>
[RequireComponent(typeof(Camera))]
public class PlayerInteraction : MonoBehaviour
{
    public Transform player;
    public float interactDistance = 4f;     // how close the player must be
    public Rigidbody pineconePrefab;
    public float throwForce = 4f;

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !GameManager.Instance.IsPlaying) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        // The player is on the "Ignore Raycast" layer, triggers are ignored.
        Interactable target = null;
        bool hit = Physics.Raycast(ray, out RaycastHit info, 100f,
                                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (hit)
        {
            Interactable found = info.collider.GetComponentInParent<Interactable>();
            if (found != null && Vector3.Distance(player.position, found.transform.position) <= interactDistance)
                target = found;
        }

        GameManager.Instance.ShowHint(target != null ? target.GetHint() : "");

        // Clicks on UI buttons should not throw pinecones.
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (!mouse.leftButton.wasPressedThisFrame || overUI) return;

        if (target != null)
            target.Interact();
        else
            ThrowPinecone(hit ? info.point : ray.GetPoint(30f));
    }

    void ThrowPinecone(Vector3 aimPoint)
    {
        Vector3 start = player.position + Vector3.up * 1.4f + player.forward * 0.5f;
        Vector3 direction = (aimPoint - start).normalized + Vector3.up * 0.25f;

        Rigidbody pinecone = Instantiate(pineconePrefab, start, Random.rotation);
        pinecone.AddForce(direction.normalized * throwForce, ForceMode.Impulse);   // instant push
        AudioManager.Instance.Play(AudioManager.Instance.whoosh, 0.5f);
        Destroy(pinecone.gameObject, 15f);
    }
}
