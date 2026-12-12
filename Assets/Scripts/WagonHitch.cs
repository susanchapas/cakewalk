using UnityEngine;

/// <summary>Hitches the wagon to the dog with a ball joint at their starting distance. The wagon keeps its own physics.</summary>
[RequireComponent(typeof(Rigidbody), typeof(ConfigurableJoint))]
public class WagonHitch : MonoBehaviour
{
    [SerializeField] Transform dog;

    ConfigurableJoint hitch;

    void Start()
    {
        hitch = GetComponent<ConfigurableJoint>();
        hitch.autoConfigureConnectedAnchor = false;
        hitch.anchor = transform.InverseTransformPoint(dog.position);
        hitch.xMotion = hitch.zMotion = ConfigurableJointMotion.Locked;
        hitch.yMotion = ConfigurableJointMotion.Limited;
        hitch.linearLimit = new SoftJointLimit { limit = 0.2f };
        hitch.angularXMotion = hitch.angularYMotion = hitch.angularZMotion = ConfigurableJointMotion.Free;
        GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        Collider dogCollider = dog.GetComponent<Collider>();
        foreach (Collider part in GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(dogCollider, part);
    }

    void FixedUpdate()
    {
        hitch.connectedAnchor = dog.position;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<CarDriver>() && dog.TryGetComponent(out Cake cake))
            cake.HitByCar();
    }
}
