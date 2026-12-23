using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawns each person prefab Copies times along the road once CarDriver has built it, spread evenly from end to end.
/// Each person gets the next colour palette from a shuffled list, so copies look like different people.
/// Police keep the prefab's own palette, so every officer wears the same blue uniform.
/// Every second person crosses the street; the others walk the sidewalk. Little kids never cross alone.
/// The dog and the wagon get a NavMesh Obstacle, even while the route flyover hides them, so people step around them. Every knockable prop (cones, trash bags) carves
/// a hole in the NavMesh when it stands still, so people walk around it wherever the dog knocks it.
/// </summary>
public class PedestrianSpawner : MonoBehaviour
{
    [SerializeField] GameObject[] people;
    [SerializeField] Material[] palettes;
    [SerializeField] int copies = 9;
    [SerializeField] float sidewalkLateral = 5.5f;
    [SerializeField] float endMargin = 15f;
    [SerializeField] float routeStep = 5f;

    IEnumerator Start()
    {
        yield return new WaitUntil(() => CarDriver.RoadReady);
        AvoidDog();
        AvoidProps();
        SpawnCrowd();
    }

    /// <summary>Removes everyone and spawns the crowd again at the start of their routes. The route flyover calls it when it ends.</summary>
    public void Respawn()
    {
        if (!CarDriver.RoadReady) return;
        foreach (Transform person in transform)
            Destroy(person.gameObject);
        SpawnCrowd();
    }

    void SpawnCrowd()
    {
        GameObject[] crowd = Enumerable.Repeat(people, copies).SelectMany(p => p).ToArray();
        Material[] colours = palettes.OrderBy(_ => Random.value).ToArray();
        float spacing = (CarDriver.RoadLength - endMargin * 2f) / crowd.Length;
        for (int n = 0; n < crowd.Length; n++)
        {
            float station = endMargin + spacing * (n + 0.5f);
            float side = n % 4 < 2 ? sidewalkLateral : -sidewalkLateral;
            bool crosses = n % 2 == 1 && !crowd[n].name.StartsWith("little_");
            int stops = crosses ? 0 : Mathf.Max(1, Mathf.FloorToInt(spacing * 0.8f / routeStep));
            Vector3[] route = crosses
                ? new[] { OnMesh(station, side), OnMesh(station, -side) }
                : Enumerable.Range(0, stops + 1).Select(k => OnMesh(station + (k - stops * 0.5f) * routeStep, side)).ToArray();
            route = route.Where(p => !float.IsNaN(p.x)).ToArray();
            if (route.Length < 2)
            {
                Debug.LogWarning($"No NavMesh for {crowd[n].name} at station {station:F0}. Bake the NavMesh.", this);
                continue;
            }
            Spawn(crowd[n], route, crosses, colours.Length > 0 ? colours[n % colours.Length] : null);
        }
    }

    void Spawn(GameObject prefab, Vector3[] route, bool crosses, Material palette)
    {
        GameObject person = Instantiate(prefab, route[0], Quaternion.LookRotation(route[1] - route[0]), transform);
        person.tag = "NPC";
        if (person.TryGetComponent(out CityPeople.CityPeople look))
        {
            look.enabled = false;
            if (!prefab.name.StartsWith("police_")) look.SetPalette(palette);
        }

        CapsuleCollider body = person.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * 0.85f;
        body.radius = 0.3f;
        body.height = 1.7f;

        NavMeshAgent agent = person.AddComponent<NavMeshAgent>();
        agent.angularSpeed = 360f;
        agent.radius = 0.35f;
        agent.height = 1.8f;
        agent.stoppingDistance = 0.2f;
        agent.avoidancePriority = Random.Range(40, 60);

        person.AddComponent<Pedestrian>().Walk(route, crosses);
    }

    static Vector3 OnMesh(float station, float lateral) =>
        NavMesh.SamplePosition(CarDriver.Position(station, lateral), out NavMeshHit hit, 3f, NavMesh.AllAreas)
            ? hit.position
            : Vector3.one * float.NaN;

    static void AvoidProps()
    {
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsInactive.Include))
        {
            if (body.isKinematic || body.GetComponent<NavMeshObstacle>() || body.GetComponentInParent<CarDriver>())
                continue;
            Collider[] parts = body.GetComponentsInChildren<Collider>();
            if (parts.Length == 0)
                continue;
            Bounds bounds = parts[0].bounds;
            foreach (Collider part in parts)
                bounds.Encapsulate(part.bounds);
            NavMeshObstacle obstacle = body.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.center = body.transform.InverseTransformPoint(bounds.center);
            Vector3 size = body.transform.InverseTransformVector(bounds.size);
            obstacle.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            obstacle.carving = !body.GetComponent<WagonHitch>();
            obstacle.carveOnlyStationary = true;
        }
    }

    static void AvoidDog()
    {
        DogController dog = FindAnyObjectByType<DogController>(FindObjectsInactive.Include);
        if (!dog) return;
        CharacterController body = dog.GetComponent<CharacterController>();
        NavMeshObstacle obstacle = dog.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.center = body.center;
        obstacle.radius = body.radius;
        obstacle.height = body.height;
    }
}
