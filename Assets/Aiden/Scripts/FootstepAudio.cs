using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip snowWalk;
    public AudioClip snowRun;
    public AudioClip concreteWalk;
    public AudioClip concreteRun;

    [Header("Volume")]
    public float walkVolume = 0.6f;
    public float runVolume = 0.9f;
    public float crouchVolume = 0.3f;
    public float crouchPitch = 0.85f;     // crouch-walking sounds slower/softer
    public float fadeSpeed = 6f;          // how fast sound fades in/out when starting/stopping
    [Tooltip("Seconds the old clip takes to fade out when switching surface or walk/run.")]
    public float crossfadeTime = 0.3f;

    [Header("Detection")]
    public float minMoveSpeed = 0.2f;     // below this counts as standing still (keep below crouch speed)
    public LayerMask groundMask = ~0;

    [Header("Step Sync")]
    public FootprintSpawner footprintSpawner;     // auto-found on this object if empty
    [Tooltip("How loud (0-1, relative to the loudest moment) a sound must get to count as a step.")]
    [Range(0.05f, 0.95f)] public float stepThreshold = 0.4f;
    [Tooltip("Minimum seconds between detected steps in the walk clips.")]
    public float walkStepGap = 0.5f;
    [Tooltip("Minimum seconds between detected steps in the run clips.")]
    public float runStepGap = 0.22f;
    public bool logDetectedSteps = true;

    PlayerMovement movement;
    CharacterController controller;
    AudioSource source;        // the clip currently playing (drives footprints)
    AudioSource fadingSource;  // the previous clip, fading out during a switch
    readonly Dictionary<AudioClip, float[]> stepTimes = new();
    float prevTime;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        source = GetComponent<AudioSource>();
        if (footprintSpawner == null) footprintSpawner = GetComponent<FootprintSpawner>();

        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;

        // Second Audio Source (same settings) so two clips can overlap during a crossfade
        fadingSource = gameObject.AddComponent<AudioSource>();
        fadingSource.outputAudioMixerGroup = source.outputAudioMixerGroup;
        fadingSource.spatialBlend = source.spatialBlend;
        fadingSource.priority = source.priority;
        fadingSource.loop = true;
        fadingSource.playOnAwake = false;
        fadingSource.volume = 0f;

        // Scan each clip once at startup to find where the steps are
        foreach (AudioClip clip in new[] { snowWalk, snowRun, concreteWalk, concreteRun })
        {
            if (clip == null || stepTimes.ContainsKey(clip)) continue;

            bool isRun = clip == snowRun || clip == concreteRun;
            float[] times = DetectSteps(clip, isRun ? runStepGap : walkStepGap);
            stepTimes[clip] = times;

            if (logDetectedSteps)
                Debug.Log($"{clip.name}: {times.Length} steps at " +
                          string.Join(", ", System.Array.ConvertAll(times, t => t.ToString("0.00"))) + " s");
        }
    }

    void Update()
    {
        bool moving = movement.IsGrounded && movement.HorizontalSpeed > minMoveSpeed;
        float targetVolume = 0f;

        if (moving)
        {
            bool running = movement.IsSprinting;
            SurfaceType surface = DetectSurface();

            AudioClip clip = surface == SurfaceType.Snow
                ? (running ? snowRun : snowWalk)
                : (running ? concreteRun : concreteWalk);

            // Switch clips when surface or walk/run changes: crossfade instead of cutting
            if (source.clip != clip)
            {
                if (source.clip != null)
                {
                    // The current clip becomes the one fading out; the other source takes the new clip
                    (source, fadingSource) = (fadingSource, source);
                    source.volume = 0f;
                }
                source.clip = clip;
                source.time = Random.Range(0f, clip.length); // random start so it doesn't sound identical every time
                source.Play();
                prevTime = source.time;
            }
            else if (!source.isPlaying)
            {
                source.Play();
                prevTime = source.time;
            }

            targetVolume = movement.IsCrouching ? crouchVolume
                         : running ? runVolume
                         : walkVolume;
            source.pitch = movement.IsCrouching ? crouchPitch : 1f;

            CheckForSteps();
        }
        else if (source.clip != null)
        {
            prevTime = source.time;   // ignore steps in the audio while standing still
        }

        // Smooth fade instead of hard cut (avoids pops/clicks)
        source.volume = Mathf.MoveTowards(source.volume, targetVolume, fadeSpeed * Time.deltaTime);

        // Fade out the previous clip, then stop it once silent
        if (fadingSource.isPlaying)
        {
            fadingSource.volume = Mathf.MoveTowards(fadingSource.volume, 0f,
                                                    Time.deltaTime / Mathf.Max(crossfadeTime, 0.01f));
            if (fadingSource.volume <= 0f) fadingSource.Stop();
        }
    }

    // Did playback pass a step moment since last frame? If so, place a footprint.
    void CheckForSteps()
    {
        if (footprintSpawner == null) return;
        if (!stepTimes.TryGetValue(source.clip, out float[] times) || times.Length == 0) return;

        float now = source.time;
        bool looped = now < prevTime;

        foreach (float t in times)
        {
            bool crossed = looped
                ? (t > prevTime || t <= now)   // wrapped around the end of the clip
                : (t > prevTime && t <= now);
            if (crossed) footprintSpawner.Step();
        }
        prevTime = now;
    }

    // Finds moments where the volume suddenly rises above the threshold (heel strikes)
    float[] DetectSteps(AudioClip clip, float minGap)
    {
        int channels = clip.channels;
        float[] data = new float[clip.samples * channels];
        if (!clip.GetData(data, 0))
        {
            Debug.LogWarning($"Couldn't read {clip.name}. Set its Load Type to 'Decompress On Load'.");
            return new float[0];
        }

        // Volume envelope in 10 ms windows
        int window = Mathf.Max(1, clip.frequency / 100);
        int windowCount = clip.samples / window;
        float[] envelope = new float[windowCount];
        float loudest = 0f;

        for (int w = 0; w < windowCount; w++)
        {
            float sum = 0f;
            int start = w * window * channels;
            int count = window * channels;
            for (int i = 0; i < count; i++)
                sum += data[start + i] * data[start + i];

            envelope[w] = Mathf.Sqrt(sum / count);
            loudest = Mathf.Max(loudest, envelope[w]);
        }

        // A step = the envelope crossing the threshold going UP
        var steps = new List<float>();
        float cutoff = loudest * stepThreshold;
        float lastStep = -minGap;

        for (int w = 1; w < windowCount; w++)
        {
            if (envelope[w] > cutoff && envelope[w - 1] <= cutoff)
            {
                float t = (float)(w * window) / clip.frequency;
                if (t - lastStep >= minGap)
                {
                    steps.Add(t);
                    lastStep = t;
                }
            }
        }
        return steps.ToArray();
    }

    public SurfaceType DetectSurface()
    {
        // Start from the controller's center: always inside our own collider (even crouched),
        // so the ray never hits the player's own capsule
        Vector3 origin = transform.TransformPoint(controller.center);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2.5f,
                            groundMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.TryGetComponent(out GroundSurface gs)) return gs.surface;
            if (hit.collider is TerrainCollider) return SurfaceType.Snow;
        }
        return SurfaceType.Concrete; // anything else defaults to concrete
    }
}
