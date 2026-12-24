using UnityEngine;

/// <summary>Bakery physics. Run "Add Physics" from this component's menu once: every child with a mesh gets mesh colliders, and a child whose name contains a loose prop's text also gets convex colliders and a Rigidbody of that mass, so the dog can knock it about. Children that match no loose prop (the room, furniture, racks, baskets, plates, the cake) stay fixed. Fixed solid furniture (tables, counters, racks, the oven) gets one box around the whole piece in place of its mesh colliders, so the dog cannot slip through gaps or open faces. The dog is skipped. In play, loose props start asleep, so they wait for the dog instead of settling into each other.</summary>
public class BakeryPhysics : MonoBehaviour
{
    [System.Serializable]
    public class LooseProp
    {
        public string nameContains;
        public float mass;
    }

    [SerializeField, Tooltip("The first entry whose text is in a child's name (any case) sets its mass in kg.")]
    LooseProp[] looseProps =
    {
        new() { nameContains = "armchair", mass = 12 },
        new() { nameContains = "chair", mass = 4 },
        new() { nameContains = "table_circle", mass = 8 },
        new() { nameContains = "trolleycart", mass = 15 },
        new() { nameContains = "flour bag", mass = 10 },
        new() { nameContains = "coffee_machine", mass = 8 },
        new() { nameContains = "cash_register", mass = 6 },
        new() { nameContains = "mixer", mass = 4 },
        new() { nameContains = "flower_pot", mass = 3 },
        new() { nameContains = "welcome_board", mass = 3 },
        new() { nameContains = "scale", mass = 1.5f },
        new() { nameContains = "largebowl", mass = 1 },
        new() { nameContains = "bowl", mass = .8f },
        new() { nameContains = "cuttingboard", mass = .8f },
        new() { nameContains = "rolling", mass = .5f },
        new() { nameContains = "tray", mass = .4f },
        new() { nameContains = "jar", mass = .5f },
        new() { nameContains = "takeaway", mass = .3f },
        new() { nameContains = "cupcake", mass = .08f },
        new() { nameContains = "cup", mass = .3f },
        new() { nameContains = "bundt", mass = .8f },
        new() { nameContains = "cake_", mass = 1 },
        new() { nameContains = "baguette", mass = .25f },
        new() { nameContains = "bread", mass = .4f },
        new() { nameContains = "croissant", mass = .06f },
        new() { nameContains = "donut", mass = .06f },
        new() { nameContains = "muffin", mass = .1f },
        new() { nameContains = "cookie", mass = .03f },
        new() { nameContains = "pastry", mass = .1f },
    };

    [SerializeField, Tooltip("A fixed child whose name contains one of these (any case) gets a single box around the whole piece.")]
    string[] solidFurniture = { "table", "rack", "oven" };

    void Awake()
    {
        foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>())
            body.Sleep();
    }

#if UNITY_EDITOR
    [ContextMenu("Add Physics")]
    void AddPhysics()
    {
        foreach (Transform prop in transform)
        {
            if (prop.GetComponent<CharacterController>())
                continue;
            LooseProp loose = System.Array.Find(looseProps, p => Has(prop, p.nameContains));
            if (loose == null && System.Array.Exists(solidFurniture, n => Has(prop, n)))
            {
                Box(prop);
                continue;
            }
            foreach (MeshFilter mesh in prop.GetComponentsInChildren<MeshFilter>(true))
                if (!mesh.GetComponent<Collider>())
                    UnityEditor.Undo.AddComponent<MeshCollider>(mesh.gameObject);
            if (loose == null || prop.GetComponent<Rigidbody>())
                continue;
            foreach (MeshCollider collider in prop.GetComponentsInChildren<MeshCollider>(true))
            {
                UnityEditor.Undo.RecordObject(collider, "Add Physics");
                collider.convex = true;
            }
            Rigidbody body = UnityEditor.Undo.AddComponent<Rigidbody>(prop.gameObject);
            body.mass = loose.mass;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
    }

    static bool Has(Transform prop, string text) => prop.name.IndexOf(text, System.StringComparison.OrdinalIgnoreCase) >= 0;

    static void Box(Transform prop)
    {
        if (prop.GetComponent<BoxCollider>())
            return;
        Bounds bounds = default;
        bool first = true;
        foreach (MeshFilter mesh in prop.GetComponentsInChildren<MeshFilter>(true))
        {
            Bounds part = GeometryUtility.CalculateBounds(mesh.sharedMesh.vertices, prop.worldToLocalMatrix * mesh.transform.localToWorldMatrix);
            if (first)
                bounds = part;
            else
                bounds.Encapsulate(part);
            first = false;
        }
        foreach (MeshCollider collider in prop.GetComponentsInChildren<MeshCollider>(true))
            UnityEditor.Undo.DestroyObjectImmediate(collider);
        BoxCollider box = UnityEditor.Undo.AddComponent<BoxCollider>(prop.gameObject);
        box.center = bounds.center;
        box.size = bounds.size;
    }
#endif
}
