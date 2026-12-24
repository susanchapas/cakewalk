using UnityEngine;

/// <summary>
/// Tows the wagon behind the dog like a trailer. The hitch point stays on the dog, so the wagon can never come loose,
/// and the wagon body swings around it on turns. The wagon is kinematic: it rides the ground below it (curbs, ramps,
/// slopes) and lifts as high as the dog jumps. It pushes loose props aside and never snags. A car that touches the wagon knocks off cake layers and shoves the dog.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class WagonHitch : MonoBehaviour
{
    [SerializeField] Transform dog;
    [SerializeField] float groundFollow = 12f;
    [SerializeField] float tiltFollow = 8f;

    readonly RaycastHit[] hits = new RaycastHit[8];
    readonly Collider[] touching = new Collider[8];
    Rigidbody body;
    Collider[] parts;
    Cake cake;
    DogController dogController;
    Vector3 hitch;
    float hitchYaw, rideHeight, dogHeight, rideY;
    bool touchingCar;

    void Start()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        parts = GetComponentsInChildren<Collider>();
        cake = dog.GetComponent<Cake>();
        dogController = dog.GetComponent<DogController>();
        Collider dogCollider = dog.GetComponent<Collider>();
        foreach (Collider part in parts)
            Physics.IgnoreCollision(dogCollider, part);

        hitch = Quaternion.Inverse(transform.rotation) * (dog.position - transform.position);
        hitch.y = 0;
        hitchYaw = Mathf.Atan2(hitch.x, hitch.z) * Mathf.Rad2Deg;
        rideHeight = Ground(transform.position, out _) is float y ? transform.position.y - y : 0;
        dogHeight = Ground(dog.position, out _) is float d ? dog.position.y - d : 0;
        rideY = transform.position.y;
    }

    void FixedUpdate()
    {
        Vector3 toDog = dog.position - body.position;
        toDog.y = 0;
        Quaternion yaw = Quaternion.Euler(0, Mathf.Atan2(toDog.x, toDog.z) * Mathf.Rad2Deg - hitchYaw, 0);
        Vector3 position = dog.position - yaw * hitch;

        Vector3 normal = Vector3.up;
        if (Ground(new Vector3(position.x, rideY, position.z), out Vector3 n) is float ground)
        {
            normal = n;
            rideY = Mathf.Lerp(rideY, ground + rideHeight, 1 - Mathf.Exp(-groundFollow * Time.fixedDeltaTime));
        }
        float jump = Ground(dog.position, out _) is float d ? Mathf.Max(0, dog.position.y - d - dogHeight) : 0;
        position.y = rideY + jump;
        Quaternion tilt = Quaternion.Slerp(body.rotation * Quaternion.Inverse(Quaternion.Euler(0, body.rotation.eulerAngles.y, 0)),
            Quaternion.FromToRotation(Vector3.up, normal), 1 - Mathf.Exp(-tiltFollow * Time.fixedDeltaTime));

        body.MovePosition(position);
        body.MoveRotation(tilt * yaw);
        CheckCars();
    }

    float? Ground(Vector3 at, out Vector3 normal)
    {
        normal = Vector3.up;
        float? best = null;
        int count = Physics.RaycastNonAlloc(at + Vector3.up * 0.5f, Vector3.down, hits, 3f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider.attachedRigidbody || hit.collider.transform.IsChildOf(dog) || (best is float y && hit.point.y < y))
                continue;
            best = hit.point.y;
            normal = hit.normal;
        }
        return best;
    }

    void CheckCars()
    {
        Collider car = null;
        foreach (Collider part in parts)
        {
            Bounds b = part.bounds;
            int count = Physics.OverlapBoxNonAlloc(b.center, b.extents, touching, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count && !car; i++)
                if (touching[i].GetComponentInParent<CarDriver>())
                    car = touching[i];
        }
        if (car)
        {
            if (!touchingCar)
                cake.HitByCar(car);
            dogController.Knockback(car.bounds.center);
        }
        touchingCar = car;
    }
}
