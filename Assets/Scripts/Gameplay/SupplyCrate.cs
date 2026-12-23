using UnityEngine;

/// <summary>
/// The supply crate with the matches.
/// Clicking it plays the KEYFRAME animation "Crate_Open" (the lid swings open with
/// ease-in / ease-out) through the Animator, and gives the player the matches.
/// </summary>
[RequireComponent(typeof(Animator))]
public class SupplyCrate : Interactable
{
    public ParticleSystem sparkle;

    bool opened;

    public override string GetHint()
    {
        return opened ? "The crate is empty" : "Click to open the supply crate";
    }

    public override void Interact()
    {
        if (opened) return;
        opened = true;

        GetComponent<Animator>().SetTrigger("Open");
        if (sparkle != null) sparkle.Play();
        AudioManager.Instance.Play(AudioManager.Instance.crateOpen);
        GameManager.Instance.FoundMatches();
    }
}
