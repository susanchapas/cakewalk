using UnityEngine;

/// <summary>Follows behind the target at a fixed pitch and pulls in when geometry blocks the view.</summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    [SerializeField] float distance = 3f, height = 1f, followSpeed = 3f, pitch = 15f;
    [SerializeField] LayerMask obstacles = ~(1 << 2);

    float yaw;

    void Awake() => yaw = target.eulerAngles.y;

    void LateUpdate()
    {
        yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, followSpeed * Time.deltaTime);
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pivot = target.position + Vector3.up * height;
        var back = rot * Vector3.back;
        var dist = Physics.SphereCast(pivot, .2f, back, out var hit, distance, obstacles, QueryTriggerInteraction.Ignore) ? hit.distance : distance;
        transform.SetPositionAndRotation(pivot + back * dist, rot);
    }
}
