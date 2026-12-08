using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Attack spawns a primitive where the cursor ray hits; Interact spawns one at a fixed depth in front of the camera.</summary>
[RequireComponent(typeof(Camera))]
public class PrimitiveSpawner : MonoBehaviour
{
    [SerializeField] PrimitiveType rayShape = PrimitiveType.Sphere;
    [SerializeField] PrimitiveType depthShape = PrimitiveType.Cube;
    [SerializeField] float size = .5f;
    [SerializeField] float depth = 5f;
    [SerializeField] float maxDistance = 100f;
    [SerializeField] LayerMask surfaces = Physics.DefaultRaycastLayers;

    Camera cam;
    InputAction attack;
    InputAction interact;

    void Awake()
    {
        cam = GetComponent<Camera>();
        attack = InputSystem.actions.FindAction("Player/Attack");
        interact = InputSystem.actions.FindAction("Player/Interact");
    }

    void Update()
    {
        if (attack.WasPressedThisFrame())
        {
            Ray ray = cam.ScreenPointToRay(Pointer.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, surfaces, QueryTriggerInteraction.Ignore))
                Spawn(rayShape, hit.point + hit.normal * size / 2, CakewalkColors.DeepIndigo);
        }

        if (interact.WasPressedThisFrame())
            Spawn(depthShape, transform.position + transform.forward * depth, CakewalkColors.AirplaneView);
    }

    void Spawn(PrimitiveType type, Vector3 position, Color color)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.transform.position = position;
        shape.transform.localScale = Vector3.one * size;
        shape.GetComponent<Renderer>().material.color = color;
    }
}
