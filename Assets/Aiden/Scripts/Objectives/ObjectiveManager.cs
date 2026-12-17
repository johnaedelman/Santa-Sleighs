using System;
using System.Collections.Generic;
using UnityEngine;

// Spawns presents at random spawn points and tracks progress toward escaping.
// Put one of these on an empty GameObject in the scene (e.g. "GameManager").
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [Header("Presents")]
    public Present presentPrefab;
    [Tooltip("How many presents to spawn each game.")]
    public int presentsToSpawn = 5;
    [Tooltip("Drop the present onto the ground below its spawn point.")]
    public bool snapToGround = true;
    [Tooltip("Lift above the ground after snapping. Half the present's height (0.25 for a 0.5 m cube, whose pivot is its center).")]
    public float groundOffset = 0.25f;

    // Other scripts (UI, sounds, elves getting angrier...) can listen to these later
    public event Action<int, int> OnPresentCollected;   // (collected, total)
    public event Action OnAllPresentsCollected;
    public event Action OnGameComplete;

    public int Collected { get; private set; }
    public int Total { get; private set; }
    public bool AllPresentsCollected => Total > 0 && Collected >= Total;
    public bool GameComplete { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() => SpawnPresents();

    void SpawnPresents()
    {
        if (presentPrefab == null) { Debug.LogError("ObjectiveManager: no Present Prefab assigned!", this); return; }

        var points = new List<PresentSpawnPoint>(
            FindObjectsByType<PresentSpawnPoint>(FindObjectsSortMode.None));

        if (points.Count < presentsToSpawn)
            Debug.LogWarning($"Only {points.Count} spawn points for {presentsToSpawn} presents. Add more PresentSpawnPoints.");

        // Shuffle (Fisher-Yates) then take the first N = a random pick with no repeats
        for (int i = points.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (points[i], points[j]) = (points[j], points[i]);
        }

        Total = Mathf.Min(presentsToSpawn, points.Count);
        for (int i = 0; i < Total; i++)
        {
            Transform p = points[i].transform;
            Vector3 pos = p.position;

            if (snapToGround && Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out RaycastHit hit,
                                                10f, ~0, QueryTriggerInteraction.Ignore))
                pos = hit.point + Vector3.up * groundOffset;

            var present = Instantiate(presentPrefab, pos, p.rotation);
            present.name = $"Present ({p.name})";
        }

        Debug.Log($"Spawned {Total} presents at: " +
                  string.Join(", ", points.GetRange(0, Total).ConvertAll(sp => sp.name)));
    }

    public void CollectPresent(Present present)
    {
        if (GameComplete) return;
        Collected++;
        Debug.Log($"Present collected! {Collected}/{Total}");
        OnPresentCollected?.Invoke(Collected, Total);

        if (AllPresentsCollected)
        {
            Debug.Log("All presents collected! Get to the escape!");
            OnAllPresentsCollected?.Invoke();
        }
    }

    public void CompleteGame()
    {
        if (GameComplete) return;
        GameComplete = true;
        Debug.Log("=== THE GAME HAS ENDED: you escaped! ===");
        OnGameComplete?.Invoke();
    }
}
