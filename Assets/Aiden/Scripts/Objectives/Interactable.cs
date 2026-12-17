using UnityEngine;

// Base class for anything the player can look at and hold Interact (E) on.
// Presents and the escape objective both build on this.
public abstract class Interactable : MonoBehaviour
{
    [Tooltip("Seconds the player must hold Interact to use this.")]
    public float holdTime = 1f;

    // Text shown in the prompt, e.g. "pick up present"
    public abstract string PromptText { get; }

    // Return false (with a reason) when it can't be used yet
    public virtual bool CanInteract(out string reason) { reason = null; return true; }

    // Called once the hold finishes
    public abstract void Interact(PlayerInteractor player);
}
