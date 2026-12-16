using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FootprintPool : MonoBehaviour
{
    public DecalProjector footprintPrefab;
    public int maxFootprints = 200;     // oldest print gets recycled past this
    public float lifetime = 30f;        // seconds before a print disappears
    public float fadeDuration = 5f;     // fades out over the last N seconds

    DecalProjector[] prints;
    float[] spawnTimes;
    int next;

    void Awake()
    {
        prints = new DecalProjector[maxFootprints];
        spawnTimes = new float[maxFootprints];
        for (int i = 0; i < maxFootprints; i++)
        {
            prints[i] = Instantiate(footprintPrefab, transform);
            prints[i].gameObject.SetActive(false);
        }
    }

    public void Place(Vector3 position, Quaternion rotation, Vector3 size, bool mirror)
    {
        DecalProjector p = prints[next];
        p.transform.SetPositionAndRotation(position, rotation);
        p.size = size;
        p.pivot = Vector3.zero;   // center the projection box on the ground point
        p.fadeFactor = 1f;

        // Mirror the texture horizontally for the other foot
        p.uvScale = new Vector2(mirror ? -1f : 1f, 1f);
        p.uvBias  = new Vector2(mirror ?  1f : 0f, 0f);

        p.gameObject.SetActive(true);
        spawnTimes[next] = Time.time;
        next = (next + 1) % maxFootprints;   // ring buffer: wraps to the oldest
    }

    void Update()
    {
        for (int i = 0; i < maxFootprints; i++)
        {
            if (!prints[i].gameObject.activeSelf) continue;

            float age = Time.time - spawnTimes[i];
            if (age >= lifetime)
                prints[i].gameObject.SetActive(false);
            else if (age > lifetime - fadeDuration)
                prints[i].fadeFactor = (lifetime - age) / fadeDuration;
        }
    }
}