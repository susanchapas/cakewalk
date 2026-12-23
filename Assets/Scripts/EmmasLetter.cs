using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Emma's letter: Mrs. Crumb speaks on a black screen, then Emma reads each page of her letter under its drawing. The screen fades to the bakery, Mrs. Crumb reacts and warns how fragile the cake is while the camera pans a new shot on each line, circling the cake while she describes it. The dog walks through, later walks up and sits, and on her last line it sits looking up at the cake and stands once the camera settles. Then the dog barks once, and the screen fades to black. The TreatLoader shows for at least minLoadSeconds while ButterhillL1 loads in the background. Then the loader fades out and the level opens with its route flyover.</summary>
[RequireComponent(typeof(AudioSource))]
public class EmmasLetter : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        public Sprite drawing;
        [TextArea] public string[] lines;
    }

    [System.Serializable]
    public class Pan
    {
        [Tooltip("Leave empty to keep the previous line's shot.")] public Transform from;
        public Transform to;
        [Tooltip("Optional: the camera arcs around this point and looks at it.")] public Transform orbit;
        public float seconds = 8;
        [Tooltip("Optional: the dog walks these points on this shot and the camera follows it.")] public Transform[] dogWalk;
        [Tooltip("The dog turns to the camera and sits at the end of its walk.")] public bool dogSits;
        [Tooltip("The dog paces its walk back and forth until the next dog shot.")] public bool dogPaces;
        [Tooltip("Optional: the dog cuts to this spot and sits.")] public Transform dogSpot;
        [Tooltip("The dog stands up when the camera settles.")] public bool dogStands;
    }

    [SerializeField] DialogueBox dialogue;
    [SerializeField] Image drawing;
    [SerializeField] Page[] pages;
    [SerializeField] GameObject bakery;
    [SerializeField] Transform bakeryCamera;
    [SerializeField, Tooltip("One shot per Mrs. Crumb line.")] Pan[] pans;
    [SerializeField] BakeryDog dog;
    [SerializeField] float dogLookHeight = .15f;
    [SerializeField] float standHoldSeconds = 1.5f;
    [SerializeField, TextArea] string[] crumbReaction =
    {
        "...Oh. Oh, that sweet, sweet girl.",
        "*sniff* Flour in my eye. Don't look at me, [NAME].",
        "Saturday... that's TOMORROW! Right. One magic cake, coming up!",
        "Five pink layers, cherries on top. Enough for every kid in that orphanage.",
        "Now listen close, [NAME]. A cake like that is fluffier than a cloud, and just as easy to lose.",
        "Every bump knocks a layer off. Lose all five and Emma gets a plate of crumbs.",
        "Every layer you save is one more friend at her table.",
        "So steady paws, no funny business. We're getting that girl her feast. Let's go!"
    };
    [SerializeField] AudioClip bark;
    [SerializeField] CanvasGroup blackout;
    [SerializeField] CanvasGroup loader;
    [SerializeField] float fadeSeconds = .6f;
    [SerializeField] float minLoadSeconds = 5f;

    const string Crumb = "Mrs. Crumb";

    void Start()
    {
        StartCoroutine(ReadLetter());
    }

    IEnumerator ReadLetter()
    {
        yield return StartCoroutine(dialogue.Say(Crumb, "Look, [NAME]! Someone sent in a letter. We got your first order!"));

        drawing.enabled = true;
        foreach (Page page in pages)
        {
            drawing.sprite = page.drawing;
            foreach (string line in page.lines)
                yield return StartCoroutine(dialogue.Say("Emma", line));
        }

        dialogue.Hide();
        yield return StartCoroutine(Fade(blackout, 1));
        drawing.enabled = false;
        bakery.SetActive(true);
        Coroutine shot = null;
        for (int i = 0; i < crumbReaction.Length; i++)
        {
            Pan pan = pans[i];
            if (pan.from)
            {
                if (shot != null)
                    StopCoroutine(shot);
                bool walks = pan.dogWalk.Length > 0;
                if (walks || pan.dogSpot)
                    dog.gameObject.SetActive(true);
                if (pan.dogSpot)
                    dog.SitAt(pan.dogSpot);
                if (walks)
                    dog.WalkPath(pan.dogWalk, pan.dogSits, pan.dogPaces);
                shot = StartCoroutine(PanCamera(pan, walks ? dog.transform : null));
            }
            if (i == 0)
                yield return StartCoroutine(Fade(blackout, 0));
            yield return StartCoroutine(dialogue.Say(Crumb, crumbReaction[i]));
        }
        yield return shot;

        dialogue.Hide();
        GetComponent<AudioSource>().PlayOneShot(bark);
        yield return StartCoroutine(Fade(blackout, 1));

        AsyncOperation load = SceneManager.LoadSceneAsync("ButterhillL1");
        load.allowSceneActivation = false;
        yield return StartCoroutine(Fade(loader, 1));
        float shown = Time.unscaledTime;
        while (load.progress < .9f || Time.unscaledTime - shown < minLoadSeconds)
            yield return null;
        yield return StartCoroutine(Fade(loader, 0));

        RouteFlyover.Pending = true;
        load.allowSceneActivation = true;
    }

    IEnumerator PanCamera(Pan pan, Transform follow)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / pan.seconds)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            if (pan.orbit)
            {
                Vector3 center = pan.orbit.position;
                bakeryCamera.position = center + Vector3.Slerp(pan.from.position - center, pan.to.position - center, k);
                bakeryCamera.rotation = Quaternion.LookRotation(center - bakeryCamera.position);
            }
            else
            {
                bakeryCamera.position = Vector3.Lerp(pan.from.position, pan.to.position, k);
                bakeryCamera.rotation = follow
                    ? Quaternion.LookRotation(follow.position + Vector3.up * dogLookHeight - bakeryCamera.position)
                    : Quaternion.Slerp(pan.from.rotation, pan.to.rotation, k);
            }
            yield return null;
        }
        while (follow && dog.IsWalking)
        {
            bakeryCamera.rotation = Quaternion.Slerp(bakeryCamera.rotation, Quaternion.LookRotation(follow.position + Vector3.up * dogLookHeight - bakeryCamera.position), 4 * Time.deltaTime);
            yield return null;
        }
        if (pan.dogStands)
        {
            dog.Stand();
            yield return new WaitForSeconds(standHoldSeconds);
        }
    }

    IEnumerator Fade(CanvasGroup group, float target)
    {
        while (!Mathf.Approximately(group.alpha, target))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / fadeSeconds);
            yield return null;
        }
    }
}
