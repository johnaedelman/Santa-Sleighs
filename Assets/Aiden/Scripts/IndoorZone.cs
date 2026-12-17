using UnityEngine;

// Marks an area as "indoors" so the wind ambience gets quieter and muffled.
// Add to a GameObject with a Box Collider set to "Is Trigger" that covers the room's inside.
[RequireComponent(typeof(Collider))]
public class IndoorZone : MonoBehaviour
{
    AmbientWind wind;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        wind = FindAnyObjectByType<AmbientWind>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (wind != null && other.GetComponent<PlayerMovement>() != null)
            wind.EnterIndoors();
    }

    void OnTriggerExit(Collider other)
    {
        if (wind != null && other.GetComponent<PlayerMovement>() != null)
            wind.ExitIndoors();
    }
}
