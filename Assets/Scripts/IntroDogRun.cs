using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Intro: the dog runs into frame, runs laps and walks to sit facing the camera while Mrs. Crumb talks. The player names the dog, it wags, then runs off, the screen fades to black and Emma's Drawings loads. It barks while it runs, in singles and doubles, from the first lap.</summary>
[RequireComponent(typeof(AudioSource))]
public class IntroDogRun : MonoBehaviour
{
    [SerializeField] Vector3 center = new Vector3(0, 0, 1.5f);
    [SerializeField] Vector3 sitSpot = new Vector3(0, 0, -1.9f);
    [SerializeField] float radius = 1.8f;
    [SerializeField] float runLaps = 1.5f;
    [SerializeField] float lapDegreesPerSecond = 160f;
    [SerializeField] float exitX = 7f;
    [SerializeField] float runSpeed = 5f;
    [SerializeField] float walkSpeed = 1.5f;
    [SerializeField] float runTurnSpeed = 360f;
    [SerializeField] float walkTurnSpeed = 120f;
    [SerializeField] float fadeSeconds = .6f;
    [SerializeField] DialogueBox dialogue;
    [SerializeField] CanvasGroup fadeToBlack;
    [SerializeField] AudioClip runBark;
    [SerializeField] AudioSource ambiance;
    [SerializeField] float ambianceFadeSeconds = 3f;
    [SerializeField] Vector2 beat = new(0.16f, 0.24f);
    [SerializeField] Vector2 rest = new(1.2f, 2.5f);
    [SerializeField] Vector2 pitch = new(0.92f, 1.12f);

    const string Crumb = "Mrs. Crumb";
    const int Wag = 1, Walk = 2, Run = 4, Sit = 7;

    Animator animator;
    AudioSource voice;
    bool isSitting, barking;
    float nextBark;
    int barksLeft;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        voice = GetComponent<AudioSource>();
        StartCoroutine(PlayIntro());
    }

    void Update()
    {
        if (!barking || Time.time < nextBark)
            return;
        if (barksLeft == 0)
            barksLeft = Random.Range(1, 3);
        voice.pitch = Random.Range(pitch.x, pitch.y);
        voice.PlayOneShot(runBark);
        barksLeft--;
        nextBark = Time.time + (barksLeft > 0 ? Random.Range(beat.x, beat.y) : runBark.length + Random.Range(rest.x, rest.y));
    }

    IEnumerator PlayIntro()
    {
        Vector3 lapStart = center + Vector3.back * radius;
        yield return StartCoroutine(MoveTo(lapStart, runSpeed, runTurnSpeed, Run));

        StartCoroutine(LapsAndSit());
        yield return StartCoroutine(dialogue.Say(Crumb, "Oh! Hello there, little one."));
        yield return StartCoroutine(dialogue.Say(Crumb, "You look like you could use a job. And a name."));

        while (!isSitting)
            yield return null;

        yield return StartCoroutine(dialogue.Ask(Crumb, "What should we call you?"));
        PlayerPrefs.SetString("PlayerName", dialogue.Answer);
        PlayerPrefs.Save();

        Play(Wag);
        yield return StartCoroutine(dialogue.Say(Crumb, "[NAME]! A perfect name for a perfect pup."));
        yield return StartCoroutine(dialogue.Say(Crumb, "Come along, [NAME]. The cakes won't deliver themselves."));

        dialogue.Hide();
        barking = true;
        Coroutine quiet = StartCoroutine(FadeAmbiance());
        Vector3 exit = new Vector3(exitX, sitSpot.y, sitSpot.z);
        yield return StartCoroutine(MoveTo(exit, runSpeed, runTurnSpeed, Run));

        while (fadeToBlack.alpha < 1)
        {
            fadeToBlack.alpha += Time.deltaTime / fadeSeconds;
            yield return null;
        }
        yield return quiet;
        SceneManager.LoadScene("Emma's Drawings");
    }

    IEnumerator FadeAmbiance()
    {
        float start = ambiance.volume;
        for (float t = 0; t < 1; t += Time.deltaTime / ambianceFadeSeconds)
        {
            ambiance.volume = start * (1 - Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        ambiance.volume = 0;
    }

    IEnumerator LapsAndSit()
    {
        float lapDegrees = runLaps * 360;
        float turned = 0;
        barking = true;
        while (turned < lapDegrees)
        {
            float step = lapDegreesPerSecond * Time.deltaTime;
            transform.RotateAround(center, Vector3.up, -step);
            turned += step;
            yield return null;
        }

        barking = false;
        yield return StartCoroutine(MoveTo(sitSpot, walkSpeed, walkTurnSpeed, Walk));
        transform.rotation = Quaternion.LookRotation(Vector3.back);
        Play(Sit);
        isSitting = true;
    }

    IEnumerator MoveTo(Vector3 target, float speed, float turnSpeed, int animation)
    {
        Play(animation);
        while (Vector3.Distance(transform.position, target) > speed * Time.deltaTime)
        {
            Quaternion faceTarget = Quaternion.LookRotation(target - transform.position);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, faceTarget, turnSpeed * Time.deltaTime);
            transform.position += transform.forward * speed * Time.deltaTime;
            yield return null;
        }
        transform.position = target;
    }

    void Play(int animation)
    {
        animator.SetInteger("AnimationID", animation);
    }
}
