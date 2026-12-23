using System.Collections;
using UnityEngine;

/// <summary>Bakery dog: walks a path when told, then paces it back and forth, or turns to face faceToward and sits. It can also cut straight to a sitting spot and stand up again.</summary>
public class BakeryDog : MonoBehaviour
{
    [SerializeField] Transform faceToward;
    [SerializeField] float walkSpeed = 1.1f;
    [SerializeField] float turnSpeed = 240f;
    [SerializeField] float paceRestSeconds = 1.5f;

    const int Idle = 0, Walk = 2, Sit = 7;

    public bool IsWalking { get; private set; }

    public void WalkPath(Transform[] path, bool sitAtEnd, bool pace)
    {
        StopAllCoroutines();
        StartCoroutine(Walking((Transform[])path.Clone(), sitAtEnd, pace));
    }

    public void SitAt(Transform spot)
    {
        StopAllCoroutines();
        IsWalking = false;
        transform.SetPositionAndRotation(spot.position, spot.rotation);
        Play(Sit);
    }

    public void Stand()
    {
        Play(Idle);
    }

    IEnumerator Walking(Transform[] path, bool sitAtEnd, bool pace)
    {
        IsWalking = true;
        yield return Through(path);
        while (pace)
        {
            Play(Idle);
            yield return new WaitForSeconds(paceRestSeconds);
            System.Array.Reverse(path);
            yield return Through(path);
        }

        if (sitAtEnd)
        {
            Vector3 look = faceToward.position - transform.position;
            look.y = 0;
            Quaternion face = Quaternion.LookRotation(look);
            while (Quaternion.Angle(transform.rotation, face) > 1)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, turnSpeed * Time.deltaTime);
                yield return null;
            }
        }
        Play(sitAtEnd ? Sit : Idle);
        IsWalking = false;
    }

    IEnumerator Through(Transform[] path)
    {
        Play(Walk);
        foreach (Transform point in path)
        {
            Vector3 target = point.position;
            while (transform.position != target && Quaternion.Angle(transform.rotation, Quaternion.LookRotation(target - transform.position)) > 30)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(target - transform.position), turnSpeed * Time.deltaTime);
                yield return null;
            }
            while (Vector3.Distance(transform.position, target) > walkSpeed * Time.deltaTime)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(target - transform.position), turnSpeed * Time.deltaTime);
                transform.position += transform.forward * walkSpeed * Time.deltaTime;
                yield return null;
            }
            transform.position = target;
        }
    }

    void Play(int animation)
    {
        GetComponentInChildren<Animator>().SetInteger("AnimationID", animation);
    }
}
