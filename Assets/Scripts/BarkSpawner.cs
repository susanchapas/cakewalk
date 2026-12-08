using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Click to spawn a bark where the cursor ray hits. The bark points from the dog toward the click.</summary>
public class BarkSpawner : MonoBehaviour
{
    [SerializeField] Transform dog;
    [SerializeField] Sprite[] barks;
    [SerializeField] float lifetime = 1f;

    Camera cam;
    InputAction attack;

    void Awake()
    {
        cam = GetComponent<Camera>();
        attack = InputSystem.actions.FindAction("Player/Attack");
    }

    void Update()
    {
        if (!attack.WasPressedThisFrame())
            return;

        Vector2 mouse = Pointer.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(mouse);
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        Vector2 dogOnScreen = cam.WorldToScreenPoint(dog.position);
        Vector2 direction = mouse - dogOnScreen;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        int index = (Mathf.RoundToInt(angle / 45f) + 8) % 8;

        GameObject bark = new GameObject("Bark");
        bark.AddComponent<SpriteRenderer>().sprite = barks[index];
        bark.transform.position = hit.point - ray.direction * 0.5f;
        bark.transform.rotation = cam.transform.rotation;
        Destroy(bark, lifetime);
    }
}
