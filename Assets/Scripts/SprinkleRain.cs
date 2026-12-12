using UnityEngine;
using UnityEngine.UI;

/// <summary>Sprinkles that fall over the whole screen, spinning and swaying. They start above the screen, so a shower falls in when the object turns on, then loop. Uses unscaled time, so they fall while the game is frozen.</summary>
[RequireComponent(typeof(RectTransform))]
public class SprinkleRain : MonoBehaviour
{
    [SerializeField] Sprite[] sprinkles;
    [SerializeField] int count = 140;
    [SerializeField] Vector2 sizeRange = new(0.8f, 1.4f);
    [SerializeField] Vector2 fallSpeed = new(0.12f, 0.24f);
    [SerializeField] Vector2 spinSpeed = new(90f, 300f);
    [SerializeField] float swayWidth = 24f;
    [SerializeField] float swaySpeed = 1.5f;

    RectTransform area;
    RectTransform[] pieces;
    Vector2[] spots;
    float[] speed;
    float[] spin;
    float[] phase;

    void Awake()
    {
        area = (RectTransform)transform;
        pieces = new RectTransform[count];
        spots = new Vector2[count];
        speed = new float[count];
        spin = new float[count];
        phase = new float[count];
        for (int i = 0; i < count; i++)
        {
            Image image = new GameObject("Sprinkle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.sprite = sprinkles[Random.Range(0, sprinkles.Length)];
            image.raycastTarget = false;
            pieces[i] = image.rectTransform;
            pieces[i].SetParent(area, false);
            pieces[i].sizeDelta = image.sprite.rect.size / 2 * Random.Range(sizeRange.x, sizeRange.y);
            pieces[i].localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            spots[i] = new Vector2(Random.value, Random.Range(1.05f, 2.2f));
            speed[i] = Random.Range(fallSpeed.x, fallSpeed.y);
            spin[i] = Random.Range(spinSpeed.x, spinSpeed.y) * (Random.value < 0.5f ? -1 : 1);
            phase[i] = Random.Range(0f, 2 * Mathf.PI);
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Rect rect = area.rect;
        for (int i = 0; i < count; i++)
        {
            spots[i].y -= speed[i] * dt;
            if (spots[i].y < -0.05f)
                spots[i] = new Vector2(Random.value, 1.05f);
            float sway = Mathf.Sin(Time.unscaledTime * swaySpeed + phase[i]) * swayWidth;
            pieces[i].anchoredPosition = new Vector2((spots[i].x - 0.5f) * rect.width + sway, (spots[i].y - 0.5f) * rect.height);
            pieces[i].Rotate(0, 0, spin[i] * dt);
        }
    }
}
