using UnityEngine;

// Plays a landing sound (and leaves both footprints) when the player hits the ground after a fall.
// Sits on the Player next to PlayerMovement, FootstepAudio and FootprintSpawner.
public class LandingAudio : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip snowLandHeavy;
    public AudioClip snowLandLight;
    [Tooltip("Optional. Leave empty to use the snow clips on concrete too.")]
    public AudioClip concreteLandHeavy;
    public AudioClip concreteLandLight;

    [Header("When To Play")]
    [Tooltip("Must be in the air at least this long. Filters out tiny bumps walking downhill.")]
    public float minAirTime = 0.2f;
    [Tooltip("Downward speed (m/s) needed to make any landing sound. 3.5 is roughly a 0.6 m drop.")]
    public float minFallSpeed = 3.5f;
    [Tooltip("Downward speed (m/s) at or above which the heavy clip plays. 7 is roughly a 2.5 m drop.")]
    public float heavyFallSpeed = 7f;

    [Header("Volume")]
    public float minVolume = 0.4f;
    public float maxVolume = 1f;
    [Tooltip("Fall speed (m/s) that reaches max volume.")]
    public float maxVolumeFallSpeed = 12f;

    [Header("Extras")]
    public bool leaveFootprints = true;

    PlayerMovement movement;
    CharacterController controller;
    FootstepAudio footstepAudio;
    FootprintSpawner footprintSpawner;
    AudioSource source;

    bool wasGrounded = true;
    float airTime;
    float maxFallSpeed;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        footstepAudio = GetComponent<FootstepAudio>();
        footprintSpawner = GetComponent<FootprintSpawner>();

        // Own Audio Source so landings never cut off the footstep loop
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D: it's your own body
    }

    void Update()
    {
        bool grounded = movement.IsGrounded;

        if (!grounded)
        {
            // Track how long we've been falling and the fastest downward speed reached
            airTime += Time.deltaTime;
            maxFallSpeed = Mathf.Max(maxFallSpeed, -controller.velocity.y);
        }
        else if (!wasGrounded)
        {
            // Just touched down
            if (airTime >= minAirTime && maxFallSpeed >= minFallSpeed)
                Land(maxFallSpeed);

            airTime = 0f;
            maxFallSpeed = 0f;
        }

        wasGrounded = grounded;
    }

    void Land(float fallSpeed)
    {
        bool heavy = fallSpeed >= heavyFallSpeed;
        bool onSnow = footstepAudio == null || footstepAudio.DetectSurface() == SurfaceType.Snow;

        AudioClip clip = onSnow
            ? (heavy ? snowLandHeavy : snowLandLight)
            : (heavy ? Pick(concreteLandHeavy, snowLandHeavy) : Pick(concreteLandLight, snowLandLight));
        if (clip == null) return;

        // Harder falls are louder; slight random pitch so repeated landings don't sound identical
        float t = Mathf.InverseLerp(minFallSpeed, maxVolumeFallSpeed, fallSpeed);
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(clip, Mathf.Lerp(minVolume, maxVolume, t));

        // Both feet hit the snow at once
        if (leaveFootprints && footprintSpawner != null)
        {
            footprintSpawner.Step();
            footprintSpawner.Step();
        }
    }

    static AudioClip Pick(AudioClip preferred, AudioClip fallback) =>
        preferred != null ? preferred : fallback;
}
