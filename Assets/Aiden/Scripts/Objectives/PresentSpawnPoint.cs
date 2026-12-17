using UnityEngine;

// Marks a possible present location. Put this on empty GameObjects around the map (e.g. 20 of them).
// The ObjectiveManager picks a random few of these each game.
public class PresentSpawnPoint : MonoBehaviour
{
    // Draws a red box in the Scene view so you can see where the spawn points are
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.25f, Vector3.one * 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
    }
}
