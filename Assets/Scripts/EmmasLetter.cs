using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Emma's letter: Mrs. Crumb speaks on a black screen, then Emma reads each page of her letter under its drawing. The drawing goes away, Mrs. Crumb reacts and warns how fragile the cake is, the dog barks once, and the screen fades to black. The TreatLoader shows for at least minLoadSeconds while ButterhillL1 loads in the background. Then the loader fades out and the level opens with its route flyover.</summary>
[RequireComponent(typeof(AudioSource))]
public class EmmasLetter : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        public Sprite drawing;
        [TextArea] public string[] lines;
    }

    [SerializeField] DialogueBox dialogue;
    [SerializeField] Image drawing;
    [SerializeField] Page[] pages;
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

        drawing.enabled = false;
        foreach (string line in crumbReaction)
            yield return StartCoroutine(dialogue.Say(Crumb, line));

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

    IEnumerator Fade(CanvasGroup group, float target)
    {
        while (!Mathf.Approximately(group.alpha, target))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / fadeSeconds);
            yield return null;
        }
    }
}
