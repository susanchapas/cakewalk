using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Orbits the target with the Look action and pulls in when geometry blocks the view.</summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    [SerializeField] float distance = 4f, height = 1f, sensitivity = .15f, minPitch = -20f, maxPitch = 70f;
    [SerializeField] LayerMask obstacles = ~(1 << 2);

    InputAction look;
    float yaw, pitch = 15f;

    void Awake()
    {
        look = InputSystem.actions.FindAction("Player/Look", true);
        yaw = target.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate()
    {
        var delta = look.ReadValue<Vector2>() * sensitivity;
        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);

        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pivot = target.position + Vector3.up * height;
        var back = rot * Vector3.back;
        var dist = Physics.SphereCast(pivot, .2f, back, out var hit, distance, obstacles, QueryTriggerInteraction.Ignore) ? hit.distance : distance;
        transform.SetPositionAndRotation(pivot + back * dist, rot);
    }
}
