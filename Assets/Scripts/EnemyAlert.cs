using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Edge warnings for enemies on their way in. While a hunting StreetCat or CakeBird is off screen, its bubble rides the
/// left or right screen edge where the line from the dog to the enemy meets it, and the spout points along that line.
/// Each side shows the nearest enemy of each kind. A bubble fades out when its enemy comes on screen, gives up or is
/// barked away, and does not come back for that enemy. While any cat or bird hunts, on screen or off, the bark hint
/// (Shift, Bark!) pulses top center with a ripple growing out of it, and it fades out once none is left hunting.
/// </summary>
public class EnemyAlert : MonoBehaviour
{
    [Serializable]
    class Bubble
    {
        public CanvasGroup group;
        public RectTransform tail;
        [NonSerialized] public bool right;
        [NonSerialized] public float nearest;
        [NonSerialized] public Vector2 direction;
    }

    [SerializeField] Bubble catLeft, catRight, birdLeft, birdRight;
    [SerializeField] float edgeInset = 128f;
    [SerializeField] float topInset = 348f;
    [SerializeField] float bottomInset = 128f;
    [SerializeField] float fadeTime = 0.25f;
    [SerializeField] CanvasGroup barkHint;
    [SerializeField] float pulseScale = 1.08f;
    [SerializeField] float pulsePeriod = 1.2f;
    [SerializeField] float rippleScale = 1.15f;

    readonly HashSet<Component> seen = new();
    Bubble[] bubbles;
    StreetCat[] cats;
    CakeBird[] birds;
    Transform dog;
    RectTransform area;
    Camera cam;
    CanvasGroup ripple;

    void Start()
    {
        cats = FindObjectsByType<StreetCat>(FindObjectsInactive.Include);
        birds = FindObjectsByType<CakeBird>(FindObjectsInactive.Include);
        dog = FindAnyObjectByType<DogController>().transform;
        area = (RectTransform)transform;
        cam = Camera.main;
        catRight.right = birdRight.right = true;
        bubbles = new[] { catLeft, catRight, birdLeft, birdRight };
        foreach (Bubble bubble in bubbles)
            bubble.group.alpha = 0f;
        barkHint.alpha = 0f;
        ripple = Instantiate(barkHint, barkHint.transform.parent);
        ripple.transform.SetSiblingIndex(barkHint.transform.GetSiblingIndex());
    }

    void Update()
    {
        Vector2 size = area.rect.size;
        Vector2 from = Vector2.Scale(cam.WorldToViewportPoint(dog.position), size);
        foreach (Bubble bubble in bubbles)
            bubble.nearest = float.MaxValue;
        foreach (StreetCat cat in cats)
            Consider(cat, cat.Hunting, catLeft, catRight, from, size);
        foreach (CakeBird bird in birds)
            Consider(bird, bird.Hunting, birdLeft, birdRight, from, size);

        float step = Time.deltaTime / fadeTime;
        foreach (Bubble bubble in bubbles)
            Show(bubble, from, size, step);

        bool threat = Array.Exists(cats, c => c.Hunting) || Array.Exists(birds, b => b.Hunting);
        barkHint.alpha = Mathf.MoveTowards(barkHint.alpha, threat ? 1f : 0f, step);
        float pulse = 1f + (pulseScale - 1f) * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * Time.time / pulsePeriod));
        barkHint.transform.localScale = Vector3.one * (Pop(barkHint.alpha) * pulse);
        float wave = Mathf.Repeat(Time.time / pulsePeriod - 0.5f, 1f);
        ripple.alpha = barkHint.alpha * 0.4f * (1f - wave);
        ripple.transform.localScale = barkHint.transform.localScale * Mathf.Lerp(1f, rippleScale, wave);
    }

    void Consider(Component enemy, bool hunting, Bubble left, Bubble right, Vector2 from, Vector2 size)
    {
        if (!hunting || seen.Contains(enemy))
            return;
        Vector3 view = cam.WorldToViewportPoint(enemy.transform.position);
        if (view.z > 0f && view.x is > 0f and < 1f && view.y is > 0f and < 1f)
        {
            seen.Add(enemy);
            return;
        }
        if (view.z < 0f)
            view = new Vector3(1f - view.x, 1f - view.y);
        Vector2 direction = Vector2.Scale(view, size) - from;
        Bubble bubble = direction.x < 0f ? left : right;
        float distance = (enemy.transform.position - dog.position).sqrMagnitude;
        if (distance < bubble.nearest)
        {
            bubble.nearest = distance;
            bubble.direction = direction.normalized;
        }
    }

    void Show(Bubble bubble, Vector2 from, Vector2 size, float step)
    {
        bool on = bubble.nearest < float.MaxValue;
        bubble.group.alpha = Mathf.MoveTowards(bubble.group.alpha, on ? 1f : 0f, step);
        if (on)
        {
            Vector2 d = bubble.direction;
            float x = bubble.right ? size.x - edgeInset : edgeInset;
            float y = Mathf.Abs(d.x) > 1e-4f ? from.y + (x - from.x) / d.x * d.y : d.y * size.y;
            ((RectTransform)bubble.group.transform).anchoredPosition = new Vector2(x, Mathf.Clamp(y, bottomInset, size.y - topInset));
            bubble.tail.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
        bubble.group.transform.localScale = Vector3.one * Pop(bubble.group.alpha);
    }

    static float Pop(float alpha)
    {
        float t = alpha - 1f;
        return 0.85f + 0.15f * (1f + 2.70158f * t * t * t + 1.70158f * t * t);
    }
}
