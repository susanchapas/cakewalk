using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>Moves the player dog relative to the camera, jumps with gravity and drives the dog kit's AnimationID.
/// Every zoomiesTreats treats start zoomies: for zoomiesDuration the dog runs zoomiesSpeed times faster, ignores hits and knockback, fleas do not slow it, the music speeds up and the glitter film (global _Zoomies, 0 to 1) fades in over everything but the dog.
/// The dog's renderers go on the Dog layer, which the renderer draws again on top of the film.
/// zoomiesPasses (the film and dog redraw features) run only from the full meter until the film has faded out.</summary>
[RequireComponent(typeof(CharacterController))]
public class DogController : MonoBehaviour
{
    public int treats;

    [SerializeField] float runSpeed = 7.5f;
    [SerializeField] float fleaSpeed = 4f;
    [SerializeField] float turnSmoothing = 4f;
    [SerializeField] float jumpSpeed = 7f;
    [SerializeField] float gravity = -20f;
    [SerializeField] float pushForce = 40f;
    [SerializeField] float knockbackSpeed = 10f;
    [SerializeField] float knockbackRecovery = 4f;
    [SerializeField] TreatMeter treatMeter;
    [SerializeField] int zoomiesTreats = 10;
    [SerializeField] float zoomiesDuration = 15f;
    [SerializeField] float zoomiesSpeed = 1.25f;
    [SerializeField] AudioSource music;
    [SerializeField] float zoomiesMusicSpeed = 1.5f;
    [SerializeField] float musicRamp = 4f;
    [SerializeField] float filmFade = 0.4f;
    [SerializeField] ScriptableRendererFeature[] zoomiesPasses;
    [SerializeField, Tooltip("Moves are relative to this camera. Leave empty to use the main camera.")] Camera view;

    public bool Zoomies => Time.time < zoomiesEnd;

    const int Idle = 0, Walk = 2, Run = 4;
    static readonly int ZoomiesId = Shader.PropertyToID("_Zoomies");

    CharacterController body;
    DogFleas dogFleas;
    Animator animator;
    InputAction move;
    InputAction jump;
    Transform cam;
    float verticalSpeed;
    Vector3 knockback;
    int charge;
    float zoomiesEnd = -Mathf.Infinity;
    float musicPitch;
    float film;
    bool passesOn;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        dogFleas = GetComponent<DogFleas>();
        animator = GetComponentInChildren<Animator>();
        move = InputSystem.actions.FindAction("Player/Move");
        jump = InputSystem.actions.FindAction("Player/Jump");
        cam = (view ? view : Camera.main).transform;
        if (music)
            musicPitch = music.pitch;
        int dogLayer = LayerMask.NameToLayer("Dog");
        if (dogLayer >= 0)
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
                part.gameObject.layer = dogLayer;
    }

    void Update()
    {
        bool stunned = knockback.sqrMagnitude > 1f;
        Vector2 input = stunned ? Vector2.zero : move.ReadValue<Vector2>();

        Vector3 camForward = cam.forward;
        camForward.y = 0;
        camForward.Normalize();
        Vector3 direction = camForward * input.y + cam.right * input.x;

        bool moving = direction.magnitude > 0.1f;

        if (moving)
        {
            Quaternion faceDirection = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, faceDirection, 1 - Mathf.Exp(-turnSmoothing * Time.deltaTime));
        }

        if (body.isGrounded && verticalSpeed < 0)
            verticalSpeed = -2;
        bool itchy = dogFleas && dogFleas.HasFleas && !Zoomies;
        if (body.isGrounded && !itchy && jump.WasPressedThisFrame())
            verticalSpeed = jumpSpeed;
        verticalSpeed += gravity * Time.deltaTime;

        float speed = (itchy ? fleaSpeed : runSpeed) * (Zoomies ? zoomiesSpeed : 1);

        Vector3 velocity = transform.forward * (Mathf.Min(direction.magnitude, 1) * speed) + Vector3.up * verticalSpeed + knockback;
        body.Move(velocity * Time.deltaTime);
        knockback = Vector3.Lerp(knockback, Vector3.zero, 1 - Mathf.Exp(-knockbackRecovery * Time.deltaTime));

        int animation = Idle;
        if (moving)
            animation = itchy ? Walk : Run;
        animator.SetInteger("AnimationID", animation);

        if (treatMeter)
            treatMeter.Show(Zoomies ? (zoomiesEnd - Time.time) / zoomiesDuration : (float)charge / zoomiesTreats, Zoomies);
        if (music)
            music.pitch = Mathf.Lerp(music.pitch, musicPitch * (Zoomies ? zoomiesMusicSpeed : 1), 1 - Mathf.Exp(-musicRamp * Time.deltaTime));
        film = Mathf.MoveTowards(film, Zoomies ? 1 : 0, Time.deltaTime / filmFade);
        Shader.SetGlobalFloat(ZoomiesId, film);
        if (film > 0 != passesOn)
            SetPasses(film > 0);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(ZoomiesId, 0);
        SetPasses(false);
    }

    void SetPasses(bool on)
    {
        passesOn = on;
        foreach (ScriptableRendererFeature pass in zoomiesPasses)
            pass.SetActive(on);
    }

    /// <summary>Counts a treat. Treats eaten during zoomies count for the total only.</summary>
    public void CollectTreat()
    {
        treats++;
        if (Zoomies || ++charge < zoomiesTreats)
            return;
        charge = 0;
        zoomiesEnd = Time.time + zoomiesDuration;
    }

    /// <summary>Shoves the dog away from a heavy hit at <paramref name="from"/>. The dog loses control until it slows down.</summary>
    public void Knockback(Vector3 from)
    {
        if (Zoomies)
            return;
        Vector3 away = transform.position - from;
        away.y = 0;
        knockback = away.normalized * knockbackSpeed;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.TryGetComponent(out Hydrant hydrant))
            hydrant.Spout();

        Rigidbody rb = hit.rigidbody;
        if (rb == null || rb.isKinematic)
            return;
        if (hit.moveDirection.y < -0.3f)
            return;

        Vector3 push = new Vector3(hit.moveDirection.x, 0.3f, hit.moveDirection.z);
        rb.AddForceAtPosition(push * pushForce * Time.deltaTime, hit.point, ForceMode.Impulse);
    }
}
