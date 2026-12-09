using UnityEngine;

/// <summary>The dog gets fleas when it touches something tagged "Fleas". Hydrant water tagged "Water" washes them off. A dog with fleas cannot sprint or jump.</summary>
public class DogFleas : MonoBehaviour
{
    [SerializeField] GameObject fleas;

    public bool HasFleas => fleas.activeSelf;

    void Start()
    {
        fleas.SetActive(false);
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
