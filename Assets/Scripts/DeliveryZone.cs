using UnityEngine;

/// <summary>The trigger in front of Emma. When the dog walks in with cake left, the win screen opens with the layers left and the treats collected.</summary>
[RequireComponent(typeof(Collider))]
public class DeliveryZone : MonoBehaviour
{
    [SerializeField] WinScreen winScreen;

    bool delivered;

    void Awake() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        Cake cake = other.GetComponent<Cake>();
        DogController dog = other.GetComponent<DogController>();
        if (delivered || cake == null || dog == null || cake.LayersLeft == 0)
            return;

        delivered = true;
        winScreen.Show(cake.LayersLeft, dog.treats);
    }
}
