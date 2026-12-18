using UnityEngine;

// A collectible present. Hold Interact on it to pick it up; it then disappears.
public class Present : Interactable
{
    public override string PromptText => "pick up present";

    public override void Interact(PlayerInteractor player)
    {
        ObjectiveManager.Instance?.CollectPresent(this);
        ItemCounter.PresentInstance.Add();
        gameObject.SetActive(false);   // disappear
    }
}
