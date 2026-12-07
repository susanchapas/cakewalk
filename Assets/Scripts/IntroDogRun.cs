using System;
using System.Collections;
using UnityEngine;

/// <summary>Intro: the dog runs into frame, runs laps of a circle, walks a curve that ends facing the camera, wags its tail and sits. It only turns while moving.</summary>
public class IntroDogRun : MonoBehaviour
{
    [SerializeField] Vector3 center = new(0, 0, 1.5f), sitSpot = new(0, 0, -1.9f);
    [SerializeField] float radius = 1.8f, runLaps = 1.5f, startX = -7f, runSpeed = 5f, walkSpeed = 1.5f, wagSeconds = 2.5f;

    static readonly int AnimationID = Animator.StringToHash("AnimationID");
    const int Wag = 1, Walk = 2, Run = 4, Sit = 7;

    Animator animator;

    IEnumerator Start()
    {
        animator = GetComponentInChildren<Animator>();
        var entry = center + Vector3.back * radius;
        var start = new Vector3(startX, entry.y, entry.z);
        float from = -Mathf.PI / 2, to = from + runLaps * 2 * Mathf.PI;
        var lapEnd = OnCircle(to);
        var lapHeading = new Vector3(-Mathf.Sin(to), 0, Mathf.Cos(to));
        var bend = Vector3.Distance(lapEnd, sitSpot) / 2;

        yield return Follow(t => Vector3.Lerp(start, entry, t), runSpeed, Run);
        yield return Follow(t => OnCircle(Mathf.Lerp(from, to, t)), runSpeed, Run);
        yield return Follow(t => Bezier(lapEnd, lapEnd + lapHeading * bend, sitSpot + Vector3.forward * bend, sitSpot, t), walkSpeed, Walk);
        animator.SetInteger(AnimationID, Wag);
        yield return new WaitForSeconds(wagSeconds);
        animator.SetInteger(AnimationID, Sit);
    }

    Vector3 OnCircle(float angle) => center + radius * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
        Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t), Vector3.Lerp(Vector3.Lerp(b, c, t), Vector3.Lerp(c, d, t), t), t);

    static Vector3 Tangent(Func<float, Vector3> path, float t) => (path(t + .001f) - path(t)) / .001f;

    IEnumerator Follow(Func<float, Vector3> path, float speed, int animation)
    {
        animator.SetInteger(AnimationID, animation);
        for (float t = 0; t < 1; t += speed * Time.deltaTime / Tangent(path, t).magnitude)
        {
            transform.SetPositionAndRotation(path(t), Quaternion.LookRotation(Tangent(path, t)));
            yield return null;
        }
        transform.position = path(1);
    }
}
