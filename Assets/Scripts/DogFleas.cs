using UnityEngine;

/// <summary>
/// The dog gets fleas when it touches something tagged "Fleas", or passes within hopRange of it: the fleas jump across.
/// Hydrant water tagged "Water" washes them off. A dog with fleas slows to a walk and cannot jump.
/// </summary>
public class DogFleas : MonoBehaviour
{
    [SerializeField] GameObject fleas;
    [SerializeField] float hopRange = 0.5f;

    public bool HasFleas => fleas.activeSelf;

    void Start()
    {
        fleas.SetActive(false);
    }

    void Update()
    {
        if (HasFleas)
            return;
        foreach (Collider near in Physics.OverlapSphere(transform.position, hopRange, ~0, QueryTriggerInteraction.Collide))
            if (near.CompareTag("Fleas"))
            {
                fleas.SetActive(true);
                return;
            }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.CompareTag("Fleas"))
            fleas.SetActive(true);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water"))
            fleas.SetActive(false);
    }
}
