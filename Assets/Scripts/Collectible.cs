using UnityEngine;

/// <summary>Spins and bobs a pickup. The player dog collects it on touch.</summary>
[RequireComponent(typeof(SphereCollider))]
public class Collectible : MonoBehaviour
{
    public static int Count;

    [SerializeField] float spinSpeed = 90f, bobHeight = .15f, bobSpeed = 2f;

    Vector3 start;
    float yaw, phase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCount() => Count = 0;

    void Awake()
    {
        start = transform.localPosition;
        yaw = transform.localEulerAngles.y;
        phase = start.x + start.z;
        GetComponent<SphereCollider>().isTrigger = true;
    }

    void Update() => transform.SetLocalPositionAndRotation(
        start + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight),
        Quaternion.Euler(0, yaw + Time.time * spinSpeed, 0));

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<DogController>(out _)) return;
        Count++;
        Debug.Log($"Treats collected: {Count}");
        Destroy(gameObject);
    }
}
