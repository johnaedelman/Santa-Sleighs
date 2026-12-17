using UnityEngine;

// The final object (e.g. the sleigh). Locked until every present is collected.
public class EscapeObjective : Interactable
{
    void Reset() => holdTime = 3f;   // default when you first add it: a longer, tenser hold

    public override string PromptText => "escape";

    public override bool CanInteract(out string reason)
    {
        var m = ObjectiveManager.Instance;
        if (m == null) { reason = "No ObjectiveManager in scene"; return false; }
        if (!m.AllPresentsCollected)
        {
            reason = $"Find all the presents first ({m.Collected}/{m.Total})";
            return false;
        }
        reason = null;
        return true;
    }

    public override void Interact(PlayerInteractor player)
    {
        ObjectiveManager.Instance.CompleteGame();
    }
}
