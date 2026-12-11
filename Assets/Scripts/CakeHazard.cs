using UnityEngine;

/// <summary>A puddle or pothole on the road. When the dog enters it, the cake loses a layer and an optional effect plays at the dog.</summary>
[RequireComponent(typeof(Collider))]
public class CakeHazard : MonoBehaviour
{
    [SerializeField] GameObject effect;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out Cake cake) || !cake.Hit() || effect == null)
            return;

        Destroy(Instantiate(effect, other.transform.position, Quaternion.identity), 3f);
    }
}
