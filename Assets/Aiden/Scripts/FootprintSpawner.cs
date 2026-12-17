using System;
using UnityEngine;

public class FootprintSpawner : MonoBehaviour
{
    [Header("References")]
    public FootprintPool pool;                    // leave empty to auto-find

    [Header("Trigger")]
    [Tooltip("On: place a print every Step Distance. Off: another script (like FootstepAudio) calls Step().")]
    public bool useDistance = true;
    public float stepDistance = 0.7f;

    [Header("Print")]
    public float footSpacing = 0.12f;
    public Vector3 printSize = new Vector3(0.15f, 0.3f, 0.8f);

    [Header("Ground Check")]
    public LayerMask groundMask = ~0;
    public float rayStartHeight = 0.5f;
    public float maxGroundDistance = 1.5f;

    public event Action<Vector3> OnFootstep;

    Vector3 lastPos;
    Vector3 moveDir;
    float distanceAccum;
    bool leftFoot;

    void Start()
    {
        if (pool == null) pool = FindAnyObjectByType<FootprintPool>();
        lastPos = transform.position;
        moveDir = transform.forward;
    }

    void Update()
    {
        // Always track which way we're moving so Step() can orient the print
        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        lastPos = transform.position;
        if (delta.sqrMagnitude > 1e-6f) moveDir = delta.normalized;

        if (!useDistance) return;

        distanceAccum += delta.magnitude;
        if (distanceAccum >= stepDistance)
        {
            distanceAccum -= stepDistance;
            Step();
        }
    }

    // Call this to place one footprint (alternates left/right automatically)
    public void Step()
    {
        leftFoot = !leftFoot;

        Vector3 right = Vector3.Cross(Vector3.up, moveDir);
        Vector3 footPos = transform.position + right * (leftFoot ? -footSpacing : footSpacing);

        Vector3 rayOrigin = footPos + Vector3.up * rayStartHeight;
        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit,
                             rayStartHeight + maxGroundDistance, groundMask,
                             QueryTriggerInteraction.Ignore))
            return;

        Vector3 forwardOnSlope = Vector3.ProjectOnPlane(moveDir, hit.normal).normalized;
        Quaternion rotation = Quaternion.LookRotation(-hit.normal, forwardOnSlope);

        pool.Place(hit.point, rotation, printSize, leftFoot);
        OnFootstep?.Invoke(hit.point);
    }
}