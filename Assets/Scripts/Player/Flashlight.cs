using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>A SPOT light the explorer carries. F turns it on and off.</summary>
[RequireComponent(typeof(Light))]
public class Flashlight : MonoBehaviour
{
    Light spot;

    void Awake()
    {
        spot = GetComponent<Light>();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.fKey.wasPressedThisFrame && GameManager.Instance.IsPlaying)
        {
            spot.enabled = !spot.enabled;
            AudioManager.Instance.Play(AudioManager.Instance.click, 0.6f);
        }
    }
}
