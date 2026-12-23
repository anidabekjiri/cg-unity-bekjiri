using UnityEngine;

/// <summary>Base class for things the player can click on (the crate and the campfire).</summary>
public abstract class Interactable : MonoBehaviour
{
    public abstract string GetHint();
    public abstract void Interact();
}
