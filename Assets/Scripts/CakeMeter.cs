using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD cake meter on one line: icon, one frosted pill per layer with drifting sprinkles, and the count. Pops when a layer is lost. At 2 layers or less the card widens for a WOBBLY tag and pulses peony; at 1 layer the icon rocks.</summary>
public class CakeMeter : MonoBehaviour
{
    [SerializeField] Image[] layers;
    [SerializeField] RawImage[] sprinkles;
    [SerializeField] Sprite fullLayer;
    [SerializeField] Sprite emptyLayer;
    [SerializeField] TMP_Text count;
    [SerializeField] RectTransform icon;
    [SerializeField] Image dangerFace;
    [SerializeField] GameObject warningTag;
    [SerializeField] float warningWidth = 128f;
    [SerializeField] int dangerAt = 2;
    [SerializeField] float sprinkleSpeed = 0.12f;
    [SerializeField] float popScale = 1.15f;
    [SerializeField] float stiffness = 300f;
    [SerializeField] float damping = 15f;
    [SerializeField] float pulseScale = 1.04f;
    [SerializeField] float pulsePeriod = 1.4f;
    [SerializeField] float wobbleAngle = 4f;
    [SerializeField] float wobblePeriod = 0.6f;

    RectTransform card;
    float cardLeft;
    float cardWidth;
    int left;
    float scale = 1;
    float scaleVelocity;

    void Awake()
    {
        card = (RectTransform)transform;
        cardWidth = card.sizeDelta.x;
        cardLeft = card.anchoredPosition.x - cardWidth / 2;
    }

    public void Show(int layersLeft, bool pop)
    {
        left = layersLeft;
        bool danger = left <= dangerAt;
        warningTag.SetActive(danger);
        float width = cardWidth + (danger ? warningWidth : 0);
        card.sizeDelta = new Vector2(width, card.sizeDelta.y);
        card.anchoredPosition = new Vector2(cardLeft + width / 2, card.anchoredPosition.y);
        for (int i = 0; i < layers.Length; i++)
        {
            layers[i].sprite = i < left ? fullLayer : emptyLayer;
            sprinkles[i].enabled = i < left;
        }
        count.text = $"{left}/{layers.Length}";
        if (pop)
            scale = popScale;
    }

    void Update()
    {
        scaleVelocity += (-stiffness * (scale - 1) - damping * scaleVelocity) * Time.deltaTime;
        scale += scaleVelocity * Time.deltaTime;

        float pulse = left <= dangerAt ? (1 - Mathf.Cos(Time.time * 2 * Mathf.PI / pulsePeriod)) / 2 : 0;
        Color face = dangerFace.color;
        face.a = pulse;
        dangerFace.color = face;
        transform.localScale = Vector3.one * (scale * Mathf.Lerp(1, pulseScale, pulse));

        float angle = left == 1 ? Mathf.Sin(Time.time * 2 * Mathf.PI / wobblePeriod) * wobbleAngle : 0;
        icon.localRotation = Quaternion.Euler(0, 0, angle);

        foreach (RawImage s in sprinkles)
        {
            Rect uv = s.uvRect;
            uv.x = Mathf.Repeat(uv.x + sprinkleSpeed * Time.deltaTime, 1);
            s.uvRect = uv;
        }
    }
}
