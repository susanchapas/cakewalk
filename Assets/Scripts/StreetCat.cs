using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A street cat. It wanders near home and naps like an NPC. Its home is ahead of its EnemyTrigger, so when the trigger
/// wakes it, the player sees it coming: it hisses and charges straight at the dog (faster than the dog runs), cuts in
/// front of it, then chases the wagon, leaps (Jump) and swipes at the cake. Each swipe that lands knocks off a layer.
/// It gives up after chaseTime or when the dog is chaseRange away. A bark that covers it makes it flinch and run off
/// for good.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(Animator))]
public class StreetCat : MonoBehaviour
{
    [SerializeField] float walkSpeed = 0.8f;
    [SerializeField] float runSpeed = 9f;
    [SerializeField] float leapSpeed = 4f;
    [SerializeField] float wanderRadius = 1.5f;
    [SerializeField] float chaseRange = 25f;
    [SerializeField] float chaseTime = 8f;
    [SerializeField] float swipeRange = 1.2f;
    [SerializeField] AudioClip hissSound;
    [SerializeField, Range(0f, 1f)] float hissVolume = 0.85f;

    static readonly int Idle = Animator.StringToHash("Idle");
    static readonly int Sit = Animator.StringToHash("Sitting_Idle");
    static readonly int Walk = Animator.StringToHash("Walk");
    static readonly int Run = Animator.StringToHash("Run");
    static readonly int GetHit = Animator.StringToHash("Get_Hit");
    static readonly int Leap = Animator.StringToHash("Jump");
    static readonly int[] Swipes = { Animator.StringToHash("Attack_L"), Animator.StringToHash("Attack_R") };

    NavMeshAgent agent;
    Animator animator;
    AudioSource voice;
    Cake cake;
    CharacterController dog;
    Collider wagon;
    int still = Sit, playing;
    bool acting, awake, fleeing, hunting;

    /// <summary>True while the cat chases the wagon, until it gives up or a bark scares it off.</summary>
    public bool Hunting => hunting && !fleeing;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        voice = GetComponent<AudioSource>();
        if (voice == null)
            voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0.5f;
        voice.minDistance = 10f;
        voice.maxDistance = 35f;
        cake = FindAnyObjectByType<Cake>();
        dog = cake.GetComponent<CharacterController>();
        wagon = FindAnyObjectByType<WagonHitch>().GetComponentInChildren<Collider>();
    }

    void OnEnable() => BarkSpawner.Barked += OnBark;

    void OnDisable() => BarkSpawner.Barked -= OnBark;

    void Start() => StartCoroutine(Wander());

    public void Wake()
    {
        if (awake || fleeing)
            return;
        awake = true;
        StopAllCoroutines();
        StartCoroutine(Hunt());
    }

    /// <summary>Route flyover: stops wandering, runs to the point and sits there until the dog wakes it.</summary>
    public void Dash(Vector3 point)
    {
        StopAllCoroutines();
        agent.speed = runSpeed;
        still = Sit;
        agent.SetDestination(point);
    }

    IEnumerator Wander()
    {
        Vector3 home = transform.position;
        while (true)
        {
            agent.ResetPath();
            still = Random.value < 0.5f ? Sit : Idle;
            yield return new WaitForSeconds(Random.Range(3f, 8f));
            agent.speed = walkSpeed;
            Vector2 step = Random.insideUnitCircle * wanderRadius;
            yield return GoTo(home + new Vector3(step.x, 0f, step.y));
        }
    }

    IEnumerator Hunt()
    {
        hunting = true;
        Speak(hissSound, hissVolume);
        agent.speed = runSpeed;
        for (float end = Time.time + chaseTime; Time.time < end && Flat(dog.transform.position - transform.position).magnitude < chaseRange;)
        {
            if (Near(swipeRange))
            {
                yield return Swipe();
                continue;
            }
            bool ahead = Vector3.Dot(Flat(transform.position - dog.transform.position), dog.transform.forward) > 1f;
            agent.SetDestination(ahead ? dog.transform.position + dog.transform.forward * 1.2f : CakePoint);
            yield return null;
        }
        hunting = false;
        agent.ResetPath();
        still = Sit;
    }

    IEnumerator Swipe()
    {
        agent.ResetPath();
        Vector3 look = Flat(CakePoint - transform.position);
        if (look != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(look);
        Act(Leap);
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            agent.Move(look.normalized * (leapSpeed * Time.deltaTime));
            yield return null;
        }
        Act(Swipes[Random.Range(0, Swipes.Length)]);
        yield return new WaitForSeconds(0.5f);
        if (Near(swipeRange * 1.5f))
            cake.Hit();
        yield return new WaitForSeconds(0.9f);
        acting = false;
    }

    void OnBark(BarkSpawner bark)
    {
        if (fleeing || !bark.Hears(transform.position + Vector3.up * 0.2f))
            return;
        StopAllCoroutines();
        StartCoroutine(Flee(bark.Dog));
    }

    IEnumerator Flee(Vector3 from)
    {
        fleeing = true;
        agent.ResetPath();
        voice.Stop();
        Act(GetHit);
        yield return new WaitForSeconds(0.9f);
        acting = false;
        Vector3 away = transform.position + Flat(transform.position - from).normalized * 15f;
        if (NavMesh.SamplePosition(away, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.speed = runSpeed;
            agent.SetDestination(hit.position);
            yield return new WaitForSeconds(3f);
        }
        gameObject.SetActive(false);
    }

    IEnumerator GoTo(Vector3 point)
    {
        if (!agent.SetDestination(point))
            yield break;
        yield return new WaitUntil(() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f);
    }

    Vector3 CakePoint => wagon.ClosestPoint(transform.position);

    bool Near(float range) => Flat(CakePoint - transform.position).magnitude <= range;

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

    void Speak(AudioClip clip, float volume)
    {
        if (clip == null)
            return;
        voice.Stop();
        voice.clip = clip;
        voice.volume = volume;
        voice.Play();
    }

    void Act(int state)
    {
        acting = true;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(playing = state, 0.1f);
    }

    void Update()
    {
        if (acting)
            return;
        float speed = agent.velocity.magnitude;
        int state = speed < 0.05f ? still : agent.speed > walkSpeed ? Run : Walk;
        if (state != playing)
            animator.CrossFadeInFixedTime(playing = state, 0.15f);
        animator.speed = state == still ? 1f : Mathf.Clamp(speed / agent.speed, 0.5f, 1.5f);
    }
}
