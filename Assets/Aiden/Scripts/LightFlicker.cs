using System.Collections.Generic;
using UnityEngine;

// Makes lights flicker a little: a gentle, uneven wobble in brightness, plus the occasional
// quick stutter/blink like a failing bulb. Every light flickers on its own, never in sync.
// Put this on the warehouse (the parent of the spotlights) to flicker all of them at once,
// or on a single light with "Include Children" off.
public class LightFlicker : MonoBehaviour
{
    [Header("Which Lights")]
    [Tooltip("On: flicker every Light under this object. Off: only a Light on this same object.")]
    public bool includeChildren = true;
    [Tooltip("Only flicker lights that are switched on when the game starts (turned-off lights stay off).")]
    public bool onlyEnabledLights = true;

    [Header("Gentle Flicker")]
    [Tooltip("How much brightness wobbles (0.15 = up to 15% brighter or dimmer).")]
    [Range(0f, 1f)] public float flickerAmount = 0.15f;
    [Tooltip("How fast the wobble changes.")]
    public float flickerSpeed = 6f;

    [Header("Occasional Stutter")]
    [Tooltip("Average number of stutters per minute, per light. 0 = never.")]
    public float stuttersPerMinute = 3f;
    [Tooltip("Brightness during a stutter (0 = fully off for a moment).")]
    [Range(0f, 1f)] public float stutterBrightness = 0.25f;
    public float minStutterTime = 0.04f;
    public float maxStutterTime = 0.18f;
    [Tooltip("Chance a stutter is a quick double-blink.")]
    [Range(0f, 1f)] public float doubleBlinkChance = 0.4f;

    class FlickerLight
    {
        public Light light;
        public float baseIntensity, seed;
        public float blinkEnd, secondBlinkStart, secondBlinkEnd;
    }
    readonly List<FlickerLight> lights = new();

    void Start()
    {
        Light[] found = includeChildren ? GetComponentsInChildren<Light>(true) : GetComponents<Light>();
        foreach (Light l in found)
        {
            if (onlyEnabledLights && !(l.enabled && l.gameObject.activeInHierarchy)) continue;

            // Fully baked lights are frozen into the lighting and can't change while playing
            if (l.bakingOutput.isBaked && l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked) continue;

            lights.Add(new FlickerLight { light = l, baseIntensity = l.intensity, seed = Random.value * 1000f });
        }
    }

    void Update()
    {
        float t = Time.time;
        float stutterChance = stuttersPerMinute / 60f * Time.deltaTime;

        foreach (FlickerLight f in lights)
        {
            if (f.light == null || !f.light.enabled) continue;

            // Gentle wobble: a slow noise layer plus a faster, smaller one so it isn't smooth and regular
            float n = Mathf.PerlinNoise(f.seed, t * flickerSpeed) * 0.7f
                    + Mathf.PerlinNoise(f.seed + 50f, t * flickerSpeed * 3f) * 0.3f;
            float level = 1f + (n - 0.5f) * 2f * flickerAmount;

            // Maybe start a stutter (only if not already in one)
            if (t >= f.blinkEnd && t >= f.secondBlinkEnd && Random.value < stutterChance)
            {
                f.blinkEnd = t + Random.Range(minStutterTime, maxStutterTime);
                if (Random.value < doubleBlinkChance)
                {
                    f.secondBlinkStart = f.blinkEnd + Random.Range(0.05f, 0.12f);
                    f.secondBlinkEnd = f.secondBlinkStart + Random.Range(minStutterTime, maxStutterTime);
                }
            }

            bool blinking = t < f.blinkEnd || (t >= f.secondBlinkStart && t < f.secondBlinkEnd);
            if (blinking) level = stutterBrightness;

            f.light.intensity = f.baseIntensity * level;
        }
    }

    // Put lights back to their normal brightness if this is turned off
    void OnDisable()
    {
        foreach (FlickerLight f in lights)
            if (f.light != null) f.light.intensity = f.baseIntensity;
    }
}
