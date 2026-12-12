using UnityEngine;

/// <summary>The spot in front of Emma. When the dog comes within radius (flat distance, height ignored) with cake left, the win screen opens with the layers left and the treats collected.</summary>
public class DeliveryZone : MonoBehaviour
{
    [SerializeField] Cake cake;
    [SerializeField] WinScreen winScreen;
    [SerializeField] float radius = 3f;

    void Update()
    {
        Vector3 offset = cake.transform.position - transform.position;
        offset.y = 0;
        if (cake.LayersLeft == 0 || offset.sqrMagnitude > radius * radius)
            return;

        enabled = false;
        winScreen.Show(cake.LayersLeft, cake.GetComponent<DogController>().treats);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
