using UnityEngine;

/// <summary>The TreatLoader: the treat turns in springy quarter steps (one turn per 2 s) above the "Fetching" tag, whose three dots hop one after another.</summary>
public class TreatLoader : MonoBehaviour
{
    [SerializeField] RectTransform treat;
    [SerializeField] RectTransform[] dots;
    [SerializeField] float turnSeconds = 2f;
    [SerializeField] float hopSeconds = .9f;
    [SerializeField] float hopDelay = .15f;
    [SerializeField] float hopHeight = 10f;

    float[] restY;

    void Awake()
    {
        restY = new float[dots.Length];
        for (int i = 0; i < dots.Length; i++)
            restY[i] = dots[i].anchoredPosition.y;
    }

    void Update()
    {
        float time = Time.unscaledTime;

        float quarters = time / (turnSeconds / 4);
        float step = Mathf.Floor(quarters);
        treat.localRotation = Quaternion.Euler(0, 0, -90 * (step + BackOut(quarters - step)));

        for (int i = 0; i < dots.Length; i++)
        {
            float t = Mathf.Repeat((time - i * hopDelay) / hopSeconds, 1);
            float lift = t < .4f ? Mathf.SmoothStep(0, 1, t / .4f) : t < .6f ? 1 : Mathf.SmoothStep(1, 0, (t - .6f) / .4f);
            Vector2 position = dots[i].anchoredPosition;
            position.y = restY[i] + lift * hopHeight;
            dots[i].anchoredPosition = position;
        }
    }

    static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
    }
}
