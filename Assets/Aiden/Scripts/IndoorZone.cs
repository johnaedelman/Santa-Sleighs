using UnityEngine;

// Marks an area as "indoors":
//  - the wind ambience gets quieter and muffled while the player is inside
//  - any storm snow/haze particle that enters this area is deleted, so nothing blows or falls inside
//    (the storm keeps going outside, so you still see it through doors and windows)
// Add to a GameObject with a Box Collider (Is Trigger) covering the inside of the building.
[RequireComponent(typeof(Collider))]
public class IndoorZone : MonoBehaviour
{
    [Tooltip("Delete storm particles that enter this zone.")]
    public bool blockSnow = true;

    AmbientWind wind;
    SnowStorm storm;
    Collider zone;

    void Awake()
    {
        zone = GetComponent<Collider>();
        zone.isTrigger = true;
        wind = FindAnyObjectByType<AmbientWind>();
        storm = FindAnyObjectByType<SnowStorm>();
    }

    void Start()
    {
        if (!blockSnow || storm == null) return;
        RegisterWith(storm.fallingSnow);
        RegisterWith(storm.snowHaze);
    }

    // Turn on the particle system's Triggers module and add this zone: particles inside it get killed
    void RegisterWith(ParticleSystem ps)
    {
        if (ps == null) return;
        var trigger = ps.trigger;
        trigger.enabled = true;
        trigger.AddCollider(zone);
        trigger.enter = ParticleSystemOverlapAction.Kill;
        trigger.inside = ParticleSystemOverlapAction.Kill;
        trigger.exit = ParticleSystemOverlapAction.Ignore;
        trigger.outside = ParticleSystemOverlapAction.Ignore;
    }

    void OnDestroy()
    {
        if (storm == null) return;
        if (storm.fallingSnow != null) storm.fallingSnow.trigger.RemoveCollider(zone);
        if (storm.snowHaze != null) storm.snowHaze.trigger.RemoveCollider(zone);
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
