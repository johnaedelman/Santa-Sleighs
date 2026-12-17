using UnityEngine;

// Outdoor wind ambience: a constant light-wind loop plus occasional howls.
// Put this on an empty GameObject in the scene (e.g. "Ambience").
// IndoorZone triggers tell it when the player is inside, which muffles and lowers the wind.
public class AmbientWind : MonoBehaviour
{
    [Header("Constant Wind")]
    public AudioClip bedLoop;
    [Range(0f, 1f)] public float bedVolume = 0.35f;
    [Tooltip("How much the bed volume slowly drifts up and down (0 = perfectly steady).")]
    [Range(0f, 0.5f)] public float bedVariation = 0.15f;
    [Tooltip("Seconds for one slow drift cycle.")]
    public float bedVariationSpeed = 20f;

    [Header("Occasional Howls")]
    public AudioClip[] howls;
    [Range(0f, 1f)] public float howlVolumeMin = 0.4f;
    [Range(0f, 1f)] public float howlVolumeMax = 0.7f;
    [Tooltip("Seconds between howls (random in this range).")]
    public float minTimeBetweenHowls = 25f;
    public float maxTimeBetweenHowls = 70f;
    [Tooltip("How far left/right a howl can come from (0 = centered, 1 = fully one side).")]
    [Range(0f, 1f)] public float howlPanRange = 0.6f;

    [Header("Indoors")]
    [Tooltip("Wind volume multiplier while inside.")]
    [Range(0f, 1f)] public float indoorVolume = 0.3f;
    [Tooltip("Low-pass cutoff (Hz) while inside: lower = more muffled.")]
    public float indoorCutoff = 700f;
    [Tooltip("Seconds to fade between outdoor and indoor sound.")]
    public float indoorFadeTime = 1.2f;

    AudioSource bedSource, howlSource;
    AudioLowPassFilter bedFilter, howlFilter;
    float nextHowlTime;
    int lastHowl = -1;
    float howlBaseVolume;
    int indoorZones;          // how many IndoorZones the player is currently inside
    float outdoorAmount = 1f; // 1 = fully outside, 0 = fully inside
    float noiseSeed;

    public bool IsIndoors => indoorZones > 0;

    // Fired when a howl starts: (howl length in seconds, stereo pan -1..1). SnowStorm listens to this.
    public event System.Action<float, float> OnHowl;

    void Awake()
    {
        // Separate child objects so each sound gets its own low-pass filter
        bedSource = CreateSource("Wind Bed", out bedFilter);
        howlSource = CreateSource("Wind Howl", out howlFilter);

        bedSource.clip = bedLoop;
        bedSource.loop = true;
        noiseSeed = Random.value * 100f;
        ScheduleNextHowl();
    }

    void Start()
    {
        if (bedLoop == null) return;
        bedSource.time = Random.Range(0f, bedLoop.length); // don't always start at the same spot
        bedSource.Play();
    }

    AudioSource CreateSource(string name, out AudioLowPassFilter filter)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;   // 2D: wind is all around you
        src.priority = 64;       // keep ambience from being culled by other sounds
        filter = go.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 22000f;
        return src;
    }

    void Update()
    {
        // Fade between outside and inside
        float target = IsIndoors ? 0f : 1f;
        outdoorAmount = Mathf.MoveTowards(outdoorAmount, target,
                                          Time.deltaTime / Mathf.Max(indoorFadeTime, 0.01f));

        float roomVolume = Mathf.Lerp(indoorVolume, 1f, outdoorAmount);
        // Exponential blend sounds more natural for filter sweeps than a straight line
        float cutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(indoorCutoff), Mathf.Log(22000f), outdoorAmount));
        bedFilter.cutoffFrequency = cutoff;
        howlFilter.cutoffFrequency = cutoff;

        // Constant wind with a slow, natural-feeling swell
        float drift = (Mathf.PerlinNoise(noiseSeed, Time.time / Mathf.Max(bedVariationSpeed, 0.1f)) - 0.5f) * 2f;
        bedSource.volume = bedVolume * (1f + drift * bedVariation) * roomVolume;

        // Keep a playing howl's volume in step with going inside/outside
        if (howlSource.isPlaying) howlSource.volume = howlBaseVolume * roomVolume;

        // Occasional howl
        if (Time.time >= nextHowlTime && howls != null && howls.Length > 0 && !howlSource.isPlaying)
        {
            PlayHowl(roomVolume);
            ScheduleNextHowl();
        }
    }

    void PlayHowl(float roomVolume)
    {
        // Pick a random howl, avoiding the same one twice in a row
        int i = Random.Range(0, howls.Length);
        if (howls.Length > 1 && i == lastHowl) i = (i + 1) % howls.Length;
        lastHowl = i;
        if (howls[i] == null) return;

        howlSource.panStereo = Random.Range(-howlPanRange, howlPanRange);
        howlSource.pitch = Random.Range(0.92f, 1.05f);
        howlBaseVolume = Random.Range(howlVolumeMin, howlVolumeMax);
        howlSource.clip = howls[i];
        howlSource.volume = howlBaseVolume * roomVolume;
        howlSource.Play();

        OnHowl?.Invoke(howls[i].length / howlSource.pitch, howlSource.panStereo);
    }

    // Right-click the component header in Play mode -> "Play Howl Now" to test without waiting
    [ContextMenu("Play Howl Now")]
    void PlayHowlNow()
    {
        if (!Application.isPlaying || howls == null || howls.Length == 0) return;
        howlSource.Stop();
        PlayHowl(Mathf.Lerp(indoorVolume, 1f, outdoorAmount));
        ScheduleNextHowl();
    }

    void ScheduleNextHowl() =>
        nextHowlTime = Time.time + Random.Range(minTimeBetweenHowls, maxTimeBetweenHowls);

    // Called by IndoorZone
    public void EnterIndoors() => indoorZones++;
    public void ExitIndoors() => indoorZones = Mathf.Max(0, indoorZones - 1);
}
