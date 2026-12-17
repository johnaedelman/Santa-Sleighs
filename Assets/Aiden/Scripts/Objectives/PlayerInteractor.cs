using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player look at an Interactable and hold Interact (E) to use it.
// Goes on the Player (next to PlayerMovement).
public class PlayerInteractor : MonoBehaviour
{
    public Transform cameraTransform;          // leave empty to use the Main Camera
    [Tooltip("How far away you can interact from (meters).")]
    public float interactRange = 2.5f;
    public LayerMask interactMask = ~0;
    [Tooltip("Show a simple on-screen prompt (for testing until there's real UI).")]
    public bool showDebugPrompt = true;

    // For a future UI: what we're looking at and how full the hold bar is (0-1)
    public Interactable CurrentTarget { get; private set; }
    public float HoldProgress { get; private set; }
    public string BlockedReason { get; private set; }

    InputAction interactAction;
    float holdTimer;

    void Awake()
    {
        // Find the camera: Inspector slot first, then a camera inside the Player, then one tagged MainCamera
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam != null) cameraTransform = cam.transform;
            else Debug.LogError("PlayerInteractor: no camera found. Drag your camera into Camera Transform.", this);
        }
        interactAction = InputSystem.actions.FindAction("Player/Interact");
    }

    void Update()
    {
        Interactable target = FindTarget();

        // Looked away or at something new: restart the hold
        if (target != CurrentTarget) holdTimer = 0f;
        CurrentTarget = target;
        BlockedReason = null;

        if (target == null) { HoldProgress = 0f; return; }

        bool usable = target.CanInteract(out string reason);
        BlockedReason = usable ? null : reason;

        // IsPressed reads the raw key, so our own hold timer works for any hold length
        if (usable && interactAction.IsPressed())
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= target.holdTime)
            {
                target.Interact(this);
                holdTimer = 0f;
                CurrentTarget = null;
            }
        }
        else
        {
            holdTimer = 0f;
            if (!usable && interactAction.WasPressedThisFrame())
                Debug.Log(reason);
        }

        HoldProgress = target != null && target.holdTime > 0f ? Mathf.Clamp01(holdTimer / target.holdTime) : 0f;
    }

    Interactable FindTarget()
    {
        if (cameraTransform == null) return null;
        if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit,
                             interactRange, interactMask, QueryTriggerInteraction.Ignore))
            return null;
        return hit.collider.GetComponentInParent<Interactable>();
    }

    // Quick temporary prompt in the middle of the screen
    void OnGUI()
    {
        if (!showDebugPrompt || CurrentTarget == null) return;

        string text = BlockedReason ?? $"Hold [E] to {CurrentTarget.PromptText}";
        if (BlockedReason == null && HoldProgress > 0f) text += $"  {Mathf.RoundToInt(HoldProgress * 100)}%";

        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
        GUI.Label(new Rect(0, Screen.height * 0.6f, Screen.width, 40), text, style);
    }
}
