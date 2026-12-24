using System.Collections;
using UnityEngine;

/// <summary>
/// A bird that waits out of sight (inactive) until an EnemyTrigger wakes it. It flies in, circles in front of the dog (where
/// the camera looks) and dives back at the cake in the wagon. A bark reaches it only once it has arrived at its circle, so
/// the player always sees it first. It circles firstDive seconds before the first dive. Each dive that lands knocks off a layer. A bark near it, or the end of stayTime, sends it
/// off for good. Birds steer straight through the air, so they need no NavMesh.
/// </summary>
[RequireComponent(typeof(Animator))]
public class CakeBird : MonoBehaviour
{
    [SerializeField] float speed = 11f;
    [SerializeField] float circleRadius = 1.5f;
    [SerializeField] float circleHeight = 1.4f;
    [SerializeField] float circleAhead = 2.5f;
    [SerializeField] float circleSpeed = 4f;
    [SerializeField] float firstDive = 4f;
    [SerializeField] Vector2 diveEvery = new(2f, 4f);
    [SerializeField] float stayTime = 20f;
    [SerializeField] AudioClip[] calls;

    static readonly int Flying = Animator.StringToHash("flying");
    static readonly int Bank = Animator.StringToHash("flyingDirectionX");

    Animator animator;
    Cake cake;
    Collider wagon;
    bool woken, arrived, leaving;

    /// <summary>True from the wake until the bird leaves.</summary>
    public bool Hunting => woken && !leaving;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        cake = FindAnyObjectByType<Cake>();
        wagon = FindAnyObjectByType<WagonHitch>().GetComponentInChildren<Collider>();
    }

    void OnEnable() => BarkSpawner.Barked += OnBark;

    void OnDisable() => BarkSpawner.Barked -= OnBark;

    public void Wake()
    {
        if (woken)
            return;
        woken = true;
        gameObject.SetActive(true);
        animator.SetBool(Flying, true);
        StartCoroutine(Harass());
    }

    Vector3 CakeTop
    {
        get
        {
            Bounds b = wagon.bounds;
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }
    }

    IEnumerator Harass()
    {
        Call();
        float angle = Random.Range(0f, 360f);
        for (float leaveAt = Time.time + stayTime; Time.time < leaveAt;)
        {
            float wait = arrived ? Random.Range(diveEvery.x, diveEvery.y) : firstDive;
            for (float circled = 0f; circled < wait;)
            {
                angle += circleSpeed / circleRadius * Mathf.Rad2Deg * Time.deltaTime;
                Vector3 centre = cake.transform.position + cake.transform.forward * circleAhead + Vector3.up * circleHeight;
                Vector3 orbit = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * circleRadius;
                Vector3 offset = orbit - transform.position;
                offset.y = 0f;
                Fly(orbit + Vector3.up * Mathf.Clamp(offset.magnitude - circleRadius, 0f, 10f));
                if (offset.magnitude < circleRadius * 1.5f)
                {
                    arrived = true;
                    circled += Time.deltaTime;
                }
                yield return null;
            }
            while ((CakeTop - transform.position).sqrMagnitude > 0.3f * 0.3f)
            {
                Fly(CakeTop);
                yield return null;
            }
            cake.Hit();
        }
        yield return Leave();
    }

    void OnBark(BarkSpawner bark)
    {
        if (leaving || !arrived || !bark.Hears(transform.position))
            return;
        StopAllCoroutines();
        StartCoroutine(Leave());
    }

    IEnumerator Leave()
    {
        leaving = true;
        Call();
        Vector3 away = transform.position - cake.transform.position;
        away.y = 0f;
        Vector3 target = transform.position + away.normalized * 30f + Vector3.up * 20f;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            Fly(target);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    void Fly(Vector3 target)
    {
        Vector3 step = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime) - transform.position;
        if (step.sqrMagnitude < 1e-8f)
            return;
        transform.position += step;
        animator.SetFloat(Bank, 0.5f + 0.5f * Vector3.Dot(Vector3.Cross(transform.forward, step.normalized), Vector3.up), 0.2f, Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step), 1f - Mathf.Exp(-6f * Time.deltaTime));
    }

    void Call()
    {
        if (calls.Length > 0)
            AudioSource.PlayClipAtPoint(calls[Random.Range(0, calls.Length)], transform.position);
    }
}
