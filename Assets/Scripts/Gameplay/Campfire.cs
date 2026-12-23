using UnityEngine;

/// <summary>
/// The campfire in the middle of the camp. When the player has 5 pieces of firewood
/// and the matches, clicking it lights the fire: particles start, the light turns on
/// and the crackling sound plays.
/// </summary>
public class Campfire : Interactable
{
    public ParticleSystem[] fireEffects;   // flames, smoke, sparks
    public Light fireLight;
    public AudioSource crackleSound;
    public GameObject firewoodPile;        // the logs appear when you bring the wood

    bool lit;

    void Start()
    {
        foreach (ParticleSystem effect in fireEffects) effect.Stop();
        fireLight.enabled = false;
        firewoodPile.SetActive(false);
    }

    public override string GetHint()
    {
        if (lit) return "The fire is burning";
        GameManager gm = GameManager.Instance;
        if (gm.Firewood < gm.firewoodNeeded) return "Bring " + gm.firewoodNeeded + " pieces of firewood";
        if (!gm.HasMatches) return "You need matches – look in the supply crate";
        return "Click to light the campfire";
    }

    public override void Interact()
    {
        GameManager gm = GameManager.Instance;
        if (lit || gm.Firewood < gm.firewoodNeeded || !gm.HasMatches) return;
        lit = true;

        firewoodPile.SetActive(true);
        foreach (ParticleSystem effect in fireEffects) effect.Play();
        fireLight.enabled = true;
        crackleSound.Play();
        AudioManager.Instance.Play(AudioManager.Instance.fireIgnite);
        gm.CampfireLit();
    }

    /// <summary>Show the wood pile as soon as the player has collected all of it.</summary>
    public void ShowWood()
    {
        firewoodPile.SetActive(true);
    }
}
