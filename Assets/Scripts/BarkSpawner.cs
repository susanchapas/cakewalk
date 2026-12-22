using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Press Bark (B, or B on a gamepad) to bark. The burst always sits at the same depth from the camera (fixed Z), on the
/// line from the camera through the dog's mouth, so the dog never hides it and it is always the same size on screen.
/// It is moved toward the side the dog faces on screen so its tail starts at the mouth. Every enemy within range of the
/// dog runs off. Each bark plays a random clip from Sounds, never the same one twice in a row.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BarkSpawner : MonoBehaviour
{
    public static event Action<BarkSpawner> Barked;

    [SerializeField] Transform dog;
    [SerializeField] Sprite[] barks;
    [SerializeField] float lifetime = 0.45f;
    [SerializeField, Range(0.05f, 0.6f)] float screenSize = 0.35f;
    [SerializeField] Vector3 mouth = new(0f, 0.7f, 0.6f);
    [SerializeField] float depth = 2f;
    [SerializeField, Range(0f, 0.5f)] float tail = 0.45f;
    [SerializeField] float range = 8f;
    [SerializeField] AudioClip[] sounds;

    Camera cam;
    AudioSource voice;
    InputAction bark;
    int lastSound = -1;

    void Awake()
    {
        cam = GetComponent<Camera>();
        voice = GetComponent<AudioSource>();
        bark = InputSystem.actions.FindAction("Player/Bark");
    }

    void Update()
    {
        if (!bark.WasPressedThisFrame())
            return;

        Vector3 head = dog.TransformPoint(mouth);
        Vector2 facing = (cam.WorldToScreenPoint(head + dog.forward) - cam.WorldToScreenPoint(head)).normalized;
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        Sprite sprite = barks[(Mathf.RoundToInt(angle / 45f) + 8) % 8];

        Ray ray = cam.ScreenPointToRay(cam.WorldToScreenPoint(head));
        float height = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * screenSize;
        Vector3 point = ray.GetPoint(depth / Vector3.Dot(ray.direction, cam.transform.forward))
            + (cam.transform.right * facing.x + cam.transform.up * facing.y) * (height * tail);

        GameObject burst = new GameObject("Bark");
        burst.AddComponent<SpriteRenderer>().sprite = sprite;
        burst.transform.SetPositionAndRotation(point, cam.transform.rotation);
        burst.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        Destroy(burst, lifetime);

        if (sounds.Length > 0)
        {
            int sound = UnityEngine.Random.Range(0, sounds.Length);
            if (sound == lastSound && sounds.Length > 1)
                sound = (sound + UnityEngine.Random.Range(1, sounds.Length)) % sounds.Length;
            voice.clip = sounds[sound];
            voice.Play();
            lastSound = sound;
        }

        Barked?.Invoke(this);
    }

    public Vector3 Dog => dog.position;

    /// <summary>True when the point is within range of the dog.</summary>
    public bool Hears(Vector3 point) => (point - dog.position).sqrMagnitude <= range * range;
}
