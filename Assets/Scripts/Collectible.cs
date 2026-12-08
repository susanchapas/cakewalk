using UnityEngine;

/// <summary>Spins and bobs a pickup. The player dog collects it on touch.</summary>
[RequireComponent(typeof(SphereCollider))]
public class Collectible : MonoBehaviour
{
    [SerializeField] float spinSpeed = 90f;
    [SerializeField] float bobHeight = .15f;
    [SerializeField] float bobSpeed = 2f;

    Vector3 startPosition;
    float timeOffset;

    void Awake()
    {
        startPosition = transform.localPosition;
        timeOffset = Random.Range(0f, 10f);
        GetComponent<SphereCollider>().isTrigger = true;
    }

    void Update()
    {
        float bob = Mathf.Sin((Time.time + timeOffset) * bobSpeed) * bobHeight;
        transform.localPosition = startPosition + Vector3.up * bob;
        transform.Rotate(0, spinSpeed * Time.deltaTime, 0);
    }

    void OnTriggerEnter(Collider other)
    {
        DogController dog = other.GetComponent<DogController>();
        if (dog == null)
            return;

        dog.treats++;
        Debug.Log("Treats collected: " + dog.treats);
        Destroy(gameObject);
    }
}
