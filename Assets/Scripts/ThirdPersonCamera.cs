using UnityEngine;

/// <summary>Follows behind the target at a fixed pitch and pulls in when geometry blocks the view.</summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    [SerializeField] float distance = 3f;
    [SerializeField] float height = 1f;
    [SerializeField] float followSpeed = 3f;
    [SerializeField] float pitch = 15f;
    [SerializeField] LayerMask obstacles = Physics.DefaultRaycastLayers;

    float yaw;

    void Awake()
    {
        yaw = target.eulerAngles.y;
    }

    void LateUpdate()
    {
        yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, followSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0);

        Vector3 pivot = target.position + Vector3.up * height;
        Vector3 back = -transform.forward;

        float currentDistance = distance;
        if (Physics.Raycast(pivot, back, out RaycastHit hit, distance, obstacles, QueryTriggerInteraction.Ignore))
            currentDistance = hit.distance - 0.2f;

        transform.position = pivot + back * currentDistance;
    }
}
