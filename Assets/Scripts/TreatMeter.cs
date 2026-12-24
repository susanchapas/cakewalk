using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD treat meter under the cake meter: bone icon and one pill of drifting sprinkles that grows with each treat.
/// When full it turns neon lime, a ZOOMIES tag shows beside the card, the card pulses, and the pill runs down to empty.</summary>
public class TreatMeter : MonoBehaviour
{
    [SerializeField] RectTransform fill;
    [SerializeField] RawImage sprinkles;
    [SerializeField] RectTransform icon;
    [SerializeField] Image zoomiesFace;
    [SerializeField] GameObject zoomiesTag;
    [SerializeField] float sprinkleTile = 64f;
    [SerializeField] float sprinkleSpeed = 0.12f;
    [SerializeField] float zoomiesSprinkleSpeed = 0.6f;
    [SerializeField] float fillSmoothing = 12f;
    [SerializeField] float popScale = 1.15f;
    [SerializeField] float stiffness = 300f;
    [SerializeField] float damping = 15f;
    [SerializeField] float pulseScale = 1.04f;
    [SerializeField] float pulsePeriod = 0.5f;
    [SerializeField] float wiggleAngle = 10f;
    [SerializeField] float wigglePeriod = 0.4f;

    Image fillImage;
    float fullWidth;
    float target, shown;
    bool zoomies;
    float scale = 1;
    float scaleVelocity;

    void Awake()
    {
        fillImage = fill.GetComponent<Image>();
        fullWidth = fill.sizeDelta.x;
        fillImage.color = CakewalkColors.TomatoJam;
    }

    /// <summary>Sets the pill to <paramref name="amount"/> (0 to 1). Pops when zoomies start.</summary>
    public void Show(float amount, bool zoomiesOn)
    {
        if (zoomiesOn && !zoomies)
            scale = popScale;
        target = amount;
        if (zoomiesOn == zoomies)
            return;

        zoomies = zoomiesOn;
        zoomiesTag.SetActive(zoomies);
        fillImage.color = zoomies ? CakewalkColors.NeonLime : CakewalkColors.TomatoJam;
    }

    void Update()
    {
        scaleVelocity += (-stiffness * (scale - 1) - damping * scaleVelocity) * Time.deltaTime;
        scale += scaleVelocity * Time.deltaTime;

        float pulse = zoomies ? (1 - Mathf.Cos(Time.time * 2 * Mathf.PI / pulsePeriod)) / 2 : 0;
        Color face = zoomiesFace.color;
        face.a = pulse;
        zoomiesFace.color = face;
        transform.localScale = Vector3.one * (scale * Mathf.Lerp(1, pulseScale, pulse));

        float angle = zoomies ? Mathf.Sin(Time.time * 2 * Mathf.PI / wigglePeriod) * wiggleAngle : 0;
        icon.localRotation = Quaternion.Euler(0, 0, angle);

        shown = zoomies ? target : Mathf.Lerp(shown, target, 1 - Mathf.Exp(-fillSmoothing * Time.deltaTime));
        float width = Mathf.Max(fill.sizeDelta.y, fullWidth * shown);
        fill.gameObject.SetActive(shown > 0.005f);
        fill.sizeDelta = new Vector2(width, fill.sizeDelta.y);

        Rect uv = sprinkles.uvRect;
        uv.width = width / sprinkleTile;
        uv.x = Mathf.Repeat(uv.x + (zoomies ? zoomiesSprinkleSpeed : sprinkleSpeed) * Time.deltaTime, 1);
        sprinkles.uvRect = uv;
    }
}
