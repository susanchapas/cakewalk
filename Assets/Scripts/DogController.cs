using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Moves the player dog relative to the camera, jumps with gravity and drives the dog kit's AnimationID.</summary>
[RequireComponent(typeof(CharacterController))]
public class DogController : MonoBehaviour
{
    [SerializeField] float walkSpeed = 4f, runSpeed = 8f, turnSpeed = 720f, jumpHeight = 1.2f, gravity = -20f, pushForce = 40f;

    static readonly int AnimationID = Animator.StringToHash("AnimationID");
    const int Idle = 0, Walk = 2, Run = 4;

    CharacterController body;
    Animator animator;
    InputAction move, jump, sprint;
    Transform cam;
    float vy;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        move = InputSystem.actions.FindAction("Player/Move", true);
        jump = InputSystem.actions.FindAction("Player/Jump", true);
        sprint = InputSystem.actions.FindAction("Player/Sprint", true);
        cam = Camera.main.transform;
    }

    void Update()
    {
        var input = move.ReadValue<Vector2>();
        var dir = Quaternion.Euler(0, cam.eulerAngles.y, 0) * new Vector3(input.x, 0, input.y);
        bool moving = dir.sqrMagnitude > .01f, running = sprint.IsPressed();

        if (moving)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);

        if (body.isGrounded && vy < 0) vy = -2;
        if (body.isGrounded && jump.WasPressedThisFrame()) vy = Mathf.Sqrt(-2 * gravity * jumpHeight);
        vy += gravity * Time.deltaTime;

        body.Move((dir * (running ? runSpeed : walkSpeed) + Vector3.up * vy) * Time.deltaTime);
        animator.SetInteger(AnimationID, !moving ? Idle : running ? Run : Walk);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var rb = hit.rigidbody;
        if (rb == null || rb.isKinematic || hit.moveDirection.y < -.3f) return;
        rb.AddForceAtPosition(new Vector3(hit.moveDirection.x, .3f, hit.moveDirection.z) * (pushForce * Time.deltaTime), hit.point, ForceMode.Impulse);
    }
}
