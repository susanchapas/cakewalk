using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Attack spawns a primitive where the cursor ray hits; Interact spawns one at a fixed depth in front of the camera.</summary>
[RequireComponent(typeof(Camera))]
public class PrimitiveSpawner : MonoBehaviour
{
    [SerializeField] PrimitiveType rayShape = PrimitiveType.Sphere, depthShape = PrimitiveType.Cube;
    [SerializeField] float size = .5f, depth = 5f, maxDistance = 100f;
    [SerializeField] LayerMask surfaces = ~(1 << 2);

    Camera cam;
    InputAction attack, interact;

    Vector3 Center => new(Screen.width / 2f, Screen.height / 2f);

    void Awake()
    {
        cam = GetComponent<Camera>();
        attack = InputSystem.actions.FindAction("Player/Attack", true);
        interact = InputSystem.actions.FindAction("Player/Interact", true);
    }

    void Update()
    {
        if (attack.WasPressedThisFrame() &&
            Physics.Raycast(cam.ScreenPointToRay(Pointer.current.position.ReadValue()), out var hit, maxDistance, surfaces, QueryTriggerInteraction.Ignore))
            Spawn(rayShape, hit.point + hit.normal * size / 2, CakewalkColors.DeepIndigo);

        if (interact.WasPressedThisFrame())
            Spawn(depthShape, cam.ScreenToWorldPoint(Center + Vector3.forward * depth), CakewalkColors.AirplaneView);
    }

    void Spawn(PrimitiveType type, Vector3 position, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetPositionAndRotation(position, Quaternion.identity);
        go.transform.localScale = Vector3.one * size;
        go.GetComponent<Renderer>().material.color = color;
    }
}
