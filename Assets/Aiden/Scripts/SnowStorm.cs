using System.Collections;
using UnityEngine;

// Drives the snowstorm: when a wind howl plays, a gust hits ~1 s later and the snow goes into overdrive
// (more flakes, faster, more turbulent, thicker fog), then settles back down as the howl fades.
// Also stops new snow from spawning while the player is indoors.
// Put this on the Ambience GameObject, next to AmbientWind.
public class SnowStorm : MonoBehaviour
{
    [Header("References")]
    public ParticleSystem fallingSnow;
    public ParticleSystem snowHaze;
    [Tooltip("Optional. If set, the gust also strengthens it (moves trees and particles using External Forces).")]
    public WindZone windZone;
    [Tooltip("Leave empty to find it automatically.")]
    public AmbientWind ambientWind;

    [Header("Gust Timing")]
    [Tooltip("Seconds after the howl starts before the gust arrives.")]
    public float delayAfterHowl = 1f;
    [Tooltip("Seconds for the gust to build to full strength.")]
    public float riseTime = 2f;
    [Tooltip("Seconds for the gust to die back down (lines up with the howl fading out).")]
    public float fallTime = 4f;
    [Tooltip("Each gust gets a random strength in this range (1 = full boost).")]
    [Range(0f, 1f)] public float minGustStrength = 0.7f;
    [Range(0f, 1f)] public float maxGustStrength = 1f;

    [Header("Overdrive (multipliers at full gust)")]
    public float snowAmountBoost = 2.5f;
    public float hazeAmountBoost = 3f;
    [Tooltip("How much faster the snow blows (scales Velocity over Lifetime).")]
    public float windSpeedBoost = 2.5f;
    [Tooltip("How much more the snow swirls (scales Noise strength).")]
    public float turbulenceBoost = 2f;
    public float fogDensityBoost = 1.8f;
    public float windZoneBoost = 3f;
    [Tooltip("Haze puffs get this much bigger at full gust.")]
    public float hazeSizeBoost = 1.3f;
    [Tooltip("Shorten particle lifetime as they speed up, so they don't fly far past the player " +
             "and so grow/fade-over-lifetime effects still happen near you.")]
    public bool shortenLifetimeWithSpeed = true;

    [Header("Indoors")]
    public bool stopSnowIndoors = true;
    public float indoorFadeTime = 1f;

    // Normal (non-gust) values, captured at start
    struct Base { public float rate, speed, noise, lifetime, size; public int max; }
    Base snowBase, hazeBase;
    float baseFog, baseWindMain, baseWindTurb;

    float gust;              // 0 = calm, 1 = full gust (times the gust's strength)
    float outdoorFactor = 1f;
    Coroutine gustRoutine;
    bool captured;           // base values read yet?

    public float CurrentGust => gust;

    void Awake()
    {
        if (ambientWind == null) ambientWind = GetComponent<AmbientWind>();
        if (ambientWind == null) ambientWind = FindAnyObjectByType<AmbientWind>();

        // Fall back to finding the particle systems by name if the slots weren't filled in
        if (fallingSnow == null) fallingSnow = FindParticles("FallingSnow");
        if (snowHaze == null) snowHaze = FindParticles("BlowingSnowHaze");
        if (fallingSnow == null || snowHaze == null)
            Debug.LogWarning("SnowStorm: assign Falling Snow and Snow Haze in the Inspector " +
                             "(gusts and indoor snow blocking need them).", this);
    }

    static ParticleSystem FindParticles(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        return go != null ? go.GetComponent<ParticleSystem>() : null;
    }

    void OnEnable()  { if (ambientWind != null) ambientWind.OnHowl += HandleHowl; }
    void OnDisable()
    {
        if (ambientWind != null) ambientWind.OnHowl -= HandleHowl;
        if (captured) { gust = 0f; outdoorFactor = 1f; Apply(); }   // put everything back to normal
    }

    void Start()
    {
        snowBase = Capture(fallingSnow);
        hazeBase = Capture(snowHaze);
        baseFog = RenderSettings.fogDensity;
        if (windZone != null) { baseWindMain = windZone.windMain; baseWindTurb = windZone.windTurbulence; }
        captured = true;
    }

    static Base Capture(ParticleSystem ps)
    {
        if (ps == null) return default;
        return new Base
        {
            rate  = ps.emission.rateOverTimeMultiplier,
            speed = ps.velocityOverLifetime.speedModifierMultiplier,
            noise = ps.noise.strengthMultiplier,
            lifetime = ps.main.startLifetimeMultiplier,
            size  = ps.main.startSizeMultiplier,
            max   = ps.main.maxParticles
        };
    }

    void HandleHowl(float howlLength, float pan) => TriggerGust(howlLength);

    public void TriggerGust(float howlLength)
    {
        if (gustRoutine != null) StopCoroutine(gustRoutine);
        gustRoutine = StartCoroutine(GustRoutine(howlLength));
    }

    // Right-click the component header in Play mode -> "Test Gust"
    [ContextMenu("Test Gust")]
    void TestGust() { if (Application.isPlaying) TriggerGust(12f); }

    IEnumerator GustRoutine(float howlLength)
    {
        yield return new WaitForSeconds(delayAfterHowl);

        float peak = Random.Range(minGustStrength, maxGustStrength);
        float hold = Mathf.Max(0.5f, howlLength - delayAfterHowl - riseTime - fallTime);

        float start = gust, t = 0f;
        while (t < riseTime)
        {
            t += Time.deltaTime;
            gust = Mathf.Lerp(start, peak, Mathf.SmoothStep(0f, 1f, t / riseTime));
            yield return null;
        }

        yield return new WaitForSeconds(hold);

        t = 0f;
        while (t < fallTime)
        {
            t += Time.deltaTime;
            gust = Mathf.Lerp(peak, 0f, Mathf.SmoothStep(0f, 1f, t / fallTime));
            yield return null;
        }
        gust = 0f;
        gustRoutine = null;
    }

    void Update()
    {
        bool indoors = stopSnowIndoors && ambientWind != null && ambientWind.IsIndoors;
        outdoorFactor = Mathf.MoveTowards(outdoorFactor, indoors ? 0f : 1f,
                                          Time.deltaTime / Mathf.Max(indoorFadeTime, 0.01f));
        Apply();
    }

    void Apply()
    {
        ApplyTo(fallingSnow, snowBase, snowAmountBoost, 1f);
        ApplyTo(snowHaze, hazeBase, hazeAmountBoost, hazeSizeBoost);

        if (baseFog > 0f) RenderSettings.fogDensity = baseFog * Mathf.Lerp(1f, fogDensityBoost, gust);

        if (windZone != null)
        {
            windZone.windMain = baseWindMain * Mathf.Lerp(1f, windZoneBoost, gust);
            windZone.windTurbulence = baseWindTurb * Mathf.Lerp(1f, windZoneBoost, gust);
        }
    }

    void ApplyTo(ParticleSystem ps, Base b, float amountBoost, float sizeBoost)
    {
        if (ps == null) return;
        float amount = Mathf.Lerp(1f, amountBoost, gust);
        float speed = Mathf.Lerp(1f, windSpeedBoost, gust);

        var emission = ps.emission;
        emission.rateOverTimeMultiplier = b.rate * amount * outdoorFactor;   // no new snow indoors

        var main = ps.main;
        main.maxParticles = Mathf.CeilToInt(b.max * amount);                // room for the extra flakes
        // 2.5x faster -> live 1/2.5 as long: they travel the same distance, and the
        // size/color-over-lifetime curves play out while they're still near the player
        main.startLifetimeMultiplier = shortenLifetimeWithSpeed ? b.lifetime / speed : b.lifetime;
        main.startSizeMultiplier = b.size * Mathf.Lerp(1f, sizeBoost, gust);

        var vel = ps.velocityOverLifetime;
        vel.speedModifierMultiplier = b.speed * speed;

        var noise = ps.noise;
        noise.strengthMultiplier = b.noise * Mathf.Lerp(1f, turbulenceBoost, gust);
    }
}
