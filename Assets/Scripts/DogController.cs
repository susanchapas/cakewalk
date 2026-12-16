using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Moves the player dog relative to the camera, jumps with gravity and drives the dog kit's AnimationID.</summary>
[RequireComponent(typeof(CharacterController))]
public class DogController : MonoBehaviour
{
    public int treats;

    [SerializeField] float walkSpeed = 4f;
    [SerializeField] float runSpeed = 8f;
    [SerializeField] float turnSmoothing = 6f;
    [SerializeField] float jumpSpeed = 7f;
    [SerializeField] float gravity = -20f;
    [SerializeField] float pushForce = 40f;
    [SerializeField] float knockbackSpeed = 10f;
    [SerializeField] float knockbackRecovery = 4f;

    const int Idle = 0, Walk = 2, Run = 4;

    CharacterController body;
    DogFleas dogFleas;
    Animator animator;
    InputAction move;
    InputAction jump;
    InputAction sprint;
    Transform cam;
    float verticalSpeed;
    Vector3 knockback;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        dogFleas = GetComponent<DogFleas>();
        animator = GetComponentInChildren<Animator>();
        move = InputSystem.actions.FindAction("Player/Move");
        jump = InputSystem.actions.FindAction("Player/Jump");
        sprint = InputSystem.actions.FindAction("Player/Sprint");
        cam = Camera.main.transform;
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
        bool running = sprint.IsPressed() && !dogFleas.HasFleas;

        if (moving)
        {
            Quaternion faceDirection = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, faceDirection, 1 - Mathf.Exp(-turnSmoothing * Time.deltaTime));
        }

        if (body.isGrounded && verticalSpeed < 0)
            verticalSpeed = -2;
        if (body.isGrounded && !dogFleas.HasFleas && jump.WasPressedThisFrame())
            verticalSpeed = jumpSpeed;
        verticalSpeed += gravity * Time.deltaTime;

        float speed = walkSpeed;
        if (running)
            speed = runSpeed;

        Vector3 velocity = transform.forward * (Mathf.Min(direction.magnitude, 1) * speed) + Vector3.up * verticalSpeed + knockback;
        body.Move(velocity * Time.deltaTime);
        knockback = Vector3.Lerp(knockback, Vector3.zero, 1 - Mathf.Exp(-knockbackRecovery * Time.deltaTime));

        int animation = Idle;
        if (moving && running)
            animation = Run;
        else if (moving)
            animation = Walk;
        animator.SetInteger("AnimationID", animation);
    }

    /// <summary>Shoves the dog away from a heavy hit at <paramref name="from"/>. The dog loses control until it slows down.</summary>
    public void Knockback(Vector3 from)
    {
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
