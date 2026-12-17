using UnityEngine;
using UnityEngine.InputSystem;

public class Flashlight : MonoBehaviour
{
    public Transform cameraTransform;
    public Light spotLight;
    public Vector3 offset = new Vector3(0.25f, -0.2f, 0.3f); // right, down, forward of the camera
    public float followSharpness = 12f;                       // lower = more lag/sway

    InputAction toggleAction;
    Quaternion smoothedRotation;

    void Awake()  => toggleAction = InputSystem.actions.FindAction("Player/Flashlight");
    void Start()  => smoothedRotation = cameraTransform.rotation;

    void LateUpdate()
    {
        if (toggleAction.WasPressedThisFrame())
            spotLight.enabled = !spotLight.enabled;

        transform.position = cameraTransform.TransformPoint(offset);

        // Frame-rate-independent smoothing toward where the camera is looking
        float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        smoothedRotation = Quaternion.Slerp(smoothedRotation, cameraTransform.rotation, t);
        transform.rotation = smoothedRotation;
    }
}