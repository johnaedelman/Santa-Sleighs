using UnityEngine;

// Follows a target's POSITION only, never its rotation.
// Use on the snow/haze emitters: the emit box stays centered on the player,
// but always faces the same world direction, so turning your head doesn't swing the storm around.
public class FollowPositionOnly : MonoBehaviour
{
    [Tooltip("What to follow. Leave empty to find the player automatically.")]
    public Transform target;

    Vector3 offset;
    Quaternion fixedRotation;

    void Start()
    {
        if (target == null)
        {
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) target = player.transform;
        }
        if (target == null) { enabled = false; return; }

        // Keep the offset and rotation exactly as you placed it in the editor
        offset = transform.position - target.position;
        fixedRotation = transform.rotation;

        // Detach at runtime so the player's turning can't rotate it.
        // (It stays a child in the editor, so it's still part of the player prefab.)
        transform.SetParent(null, true);
    }

    void LateUpdate()
    {
        // LateUpdate = after the player has moved this frame, so there's no lag/jitter
        transform.SetPositionAndRotation(target.position + offset, fixedRotation);
    }
}
