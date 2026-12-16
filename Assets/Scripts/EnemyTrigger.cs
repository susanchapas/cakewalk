using UnityEngine;

/// <summary>A box across the street. The first time the dog walks in, it wakes every StreetCat and CakeBird under it.</summary>
[RequireComponent(typeof(BoxCollider))]
public class EnemyTrigger : MonoBehaviour
{
    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (!other.GetComponent<DogController>())
            return;

        foreach (StreetCat cat in GetComponentsInChildren<StreetCat>())
            cat.Wake();
        foreach (CakeBird bird in GetComponentsInChildren<CakeBird>(true))
            bird.Wake();
        GetComponent<BoxCollider>().enabled = false;
    }
}
