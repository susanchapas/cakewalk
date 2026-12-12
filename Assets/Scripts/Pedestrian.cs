using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Walks a route on the NavMesh, back and forth. A walker pauses only at the ends of its stretch of sidewalk.
/// A crosser pauses at each curb and steps out only when no moving car is near. Cars stop for anyone in their path.
/// Each trip uses a random walk or run state the animator has, at the speed that clip is made for; each rest a random idle.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(Animator))]
public class Pedestrian : MonoBehaviour
{
    public static readonly List<Pedestrian> All = new();

    static readonly Dictionary<string, float> Walks = new()
    {
        ["locom_m_basicWalk_30f"] = 1.3f, ["locom_f_basicWalk_30f"] = 1.3f,
        ["locom_m_slowWalk_40f"] = 0.9f, ["locom_f_slowWalk_40f"] = 0.9f,
        ["locom_m_phoneWalking_40f"] = 1f, ["locom_f_phoneWalking_40f"] = 1f,
        ["forward"] = 1.1f
    };
    static readonly Dictionary<string, float> Runs = new()
    {
        ["locom_m_jogging_30f"] = 2.6f, ["locom_f_jogging_30f"] = 2.6f,
        ["locom_m_running_20f"] = 4f, ["locom_f_running_20f"] = 4f
    };
    static readonly string[] Idles =
    {
        "idle_m_1_200f", "idle_m_2_220f", "idle_f_1_150f", "idle_f_2_190f",
        "idle_phoneTalking_180f", "idle_selfcheck_1_300f", "idle", "talking"
    };

    const float Clearance = 15f;
    const float RunChance = 0.25f;

    NavMeshAgent agent;
    Animator animator;
    (int state, float speed)[] walks, runs;
    int[] idles;
    int move, idle, playing;

    void OnEnable() => All.Add(this);

    void OnDisable() => All.Remove(this);

    public void Walk(Vector3[] route, bool crosses)
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        walks = Gaits(Walks);
        runs = Gaits(Runs);
        idles = Idles.Select(Animator.StringToHash).Where(Has).ToArray();
        idle = Pick(idles);
        StartCoroutine(Loop(route, crosses));
    }

    (int, float)[] Gaits(Dictionary<string, float> gaits) =>
        gaits.Select(g => (Animator.StringToHash(g.Key), g.Value)).Where(g => Has(g.Item1)).ToArray();

    bool Has(int state) => animator.HasState(0, state);

    static T Pick<T>(T[] options) => options[Random.Range(0, options.Length)];

    IEnumerator Loop(Vector3[] route, bool crosses)
    {
        for (int i = 0, step = 1; ; i += step)
        {
            bool end = i + step < 0 || i + step >= route.Length;
            if (end) step = -step;
            if (end || crosses || i == 0)
            {
                idle = Pick(idles);
                yield return new WaitForSeconds(Random.Range(2f, 5f));
                (move, agent.speed) = runs.Length > 0 && Random.value < RunChance ? Pick(runs) : Pick(walks);
            }
            if (crosses)
            {
                Vector3 middle = (route[i] + route[i + step]) * 0.5f;
                yield return new WaitWhile(() => CarDriver.CarComing(middle, Clearance));
            }
            agent.SetDestination(route[i + step]);
            yield return new WaitUntil(() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f);
            agent.ResetPath();
        }
    }

    void Update()
    {
        if (!agent) return;
        float speed = agent.velocity.magnitude;
        int state = speed > 0.1f ? move : idle;
        if (state != playing) animator.CrossFadeInFixedTime(playing = state, 0.25f);
        animator.speed = state == move ? Mathf.Clamp(speed / agent.speed, 0.5f, 1.2f) : 1f;
    }
}
