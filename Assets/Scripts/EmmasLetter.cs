using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Emma's letter: Mrs. Crumb speaks on a black screen, then Emma reads each page of her letter under its drawing while the music fades in. As the screen fades to black, her music fades out, then the bakery music fades in. The screen fades to the bakery with the controls top left, and nobody speaks until the player moves the dog. Then Mrs. Crumb reacts and warns how fragile the cake is while the player walks the dog around the bakery. The follow camera stays on the dog for her first followLines lines; after that the camera pans a new shot on each line by itself, circling the cake while she describes it. After her last line the follow camera comes back and "Ready?" asks for a bark: Bark (Shift) or the "Let's Go!" button barks, and the screen fades to black. The TreatLoader shows for at least minLoadSeconds while ButterhillL1 loads in the background, and the bakery music fades out. Then the loader fades out and the level opens with its route flyover.</summary>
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
    }

    [SerializeField] DialogueBox dialogue;
    [SerializeField] Image drawing;
    [SerializeField] Page[] pages;
    [SerializeField] GameObject bakery;
    [SerializeField] Transform bakeryCamera;
    [SerializeField, Tooltip("One shot per Mrs. Crumb line. The follow lines ignore theirs.")] Pan[] pans;
    [SerializeField] DogController dog;
    [SerializeField] ThirdPersonCamera followCamera;
    [SerializeField, Tooltip("Mrs. Crumb's first lines where the camera follows the dog.")] int followLines = 5;
    [SerializeField] CanvasGroup controls;
    [SerializeField] CanvasGroup ready;
    [SerializeField] Button letsGo;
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
    [SerializeField] AudioClip music;
    [SerializeField] float musicVolume = .12f;
    [SerializeField] float musicFadeSeconds = 5f;
    [SerializeField] AudioClip bakeryMusic;
    [SerializeField] float bakeryMusicVolume = .03f;
    [SerializeField] float bakeryMusicFadeSeconds = 15f;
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

        AudioSource musicSource = PlayMusic(music, musicVolume);

        drawing.enabled = true;
        foreach (Page page in pages)
        {
            drawing.sprite = page.drawing;
            foreach (string line in page.lines)
                yield return StartCoroutine(dialogue.Say("Emma", line));
        }

        dialogue.Hide();
        AudioSource bakerySource = gameObject.AddComponent<AudioSource>();
        StartCoroutine(FadeOutThenPlay(musicSource, bakerySource, bakeryMusic, bakeryMusicVolume));
        yield return StartCoroutine(Fade(blackout, 1));
        drawing.enabled = false;
        bakery.SetActive(true);
        dog.gameObject.SetActive(true);
        dog.enabled = true;
        followCamera.enabled = true;
        StartCoroutine(Fade(controls, 1));
        yield return StartCoroutine(Fade(blackout, 0));
        InputAction move = InputSystem.actions.FindAction("Player/Move");
        while (move.ReadValue<Vector2>() == Vector2.zero)
            yield return null;
        Coroutine shot = null;
        for (int i = 0; i < crumbReaction.Length; i++)
        {
            Pan pan = pans[i];
            if (i >= followLines && pan.from)
            {
                followCamera.enabled = false;
                if (shot != null)
                    StopCoroutine(shot);
                shot = StartCoroutine(PanCamera(pan));
            }
            yield return StartCoroutine(dialogue.Say(Crumb, crumbReaction[i]));
        }
        yield return shot;

        dialogue.Hide();
        followCamera.enabled = true;
        StartCoroutine(Fade(controls, 0));
        bool go = false;
        letsGo.onClick.AddListener(() => go = true);
        InputAction barkAction = InputSystem.actions.FindAction("Player/Bark");
        ready.interactable = ready.blocksRaycasts = true;
        StartCoroutine(Fade(ready, 1));
        while (!go && !barkAction.WasPressedThisFrame())
            yield return null;
        ready.interactable = ready.blocksRaycasts = false;
        dog.enabled = false;
        GetComponent<AudioSource>().PlayOneShot(bark);
        StartCoroutine(Fade(ready, 0));
        yield return StartCoroutine(Fade(blackout, 1));

        AsyncOperation load = SceneManager.LoadSceneAsync("ButterhillL1");
        load.allowSceneActivation = false;
        StartCoroutine(FadeMusic(bakerySource, 0, musicFadeSeconds));
        yield return StartCoroutine(Fade(loader, 1));
        float shown = Time.unscaledTime;
        while (load.progress < .9f || Time.unscaledTime - shown < minLoadSeconds)
            yield return null;
        yield return StartCoroutine(Fade(loader, 0));

        RouteFlyover.Pending = true;
        load.allowSceneActivation = true;
    }

    IEnumerator PanCamera(Pan pan)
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
                bakeryCamera.rotation = Quaternion.Slerp(pan.from.rotation, pan.to.rotation, k);
            }
            yield return null;
        }
    }

    AudioSource PlayMusic(AudioClip clip, float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        StartCoroutine(PlayMusic(source, clip, volume, musicFadeSeconds));
        return source;
    }

    IEnumerator PlayMusic(AudioSource source, AudioClip clip, float volume, float seconds)
    {
        source.clip = clip;
        source.loop = true;
        source.volume = 0;
        source.Play();
        yield return FadeMusic(source, volume, seconds);
    }

    IEnumerator FadeOutThenPlay(AudioSource from, AudioSource to, AudioClip clip, float volume)
    {
        yield return FadeMusic(from, 0, musicFadeSeconds);
        yield return PlayMusic(to, clip, volume, bakeryMusicFadeSeconds);
    }

    IEnumerator FadeMusic(AudioSource source, float target, float seconds)
    {
        float start = source.volume;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
        {
            float k = Mathf.SmoothStep(0, 1, t);
            source.volume = Mathf.Lerp(start, target, target > start ? k * k : 1 - (1 - k) * (1 - k));
            yield return null;
        }
        source.volume = target;
        if (target == 0)
            source.Stop();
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
