using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The "Delivered!" card shown when the dog reaches Emma. One star per cake layer left: the five stars sit in a pyramid and pop in from left to right. Shows the cake meter and the treat count, freezes the game and selects Play again.</summary>
public class WinScreen : MonoBehaviour
{
    [SerializeField] RectTransform card;
    [SerializeField] Image[] stars;
    [SerializeField] Sprite fullStar;
    [SerializeField] Sprite emptyStar;
    [SerializeField] Image[] layers;
    [SerializeField] Sprite fullLayer;
    [SerializeField] Sprite emptyLayer;
    [SerializeField] TMP_Text cakeCount;
    [SerializeField] TMP_Text treatCount;
    [SerializeField] GameObject playAgainButton;
    [SerializeField] float firstStarDelay = 0.35f;
    [SerializeField] float starInterval = 0.18f;
    [SerializeField] float stiffness = 300f;
    [SerializeField] float damping = 15f;

    float cardScale = 1;
    float cardVelocity;
    float shownAt;
    float[] starScale;
    float[] starVelocity;

    public void Show(int layersLeft, int treats)
    {
        gameObject.SetActive(true);
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogError($"{name} has a turned-off parent, so the win card cannot show. Move it to the top of the Hierarchy.", this);
            return;
        }
        cardScale = 0.9f;
        cardVelocity = 0;
        starScale = new float[stars.Length];
        starVelocity = new float[stars.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].sprite = i < layersLeft ? fullStar : emptyStar;
            stars[i].transform.localScale = Vector3.zero;
        }
        for (int i = 0; i < layers.Length; i++)
            layers[i].sprite = i < layersLeft ? fullLayer : emptyLayer;
        cakeCount.text = $"{layersLeft}/{layers.Length}";
        treatCount.text = treats.ToString();
        shownAt = Time.unscaledTime;
        EventSystem.current.SetSelectedGameObject(playAgainButton);
        Time.timeScale = 0;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Spring(ref cardScale, ref cardVelocity, 1, dt);
        card.localScale = Vector3.one * cardScale;

        for (int i = 0; i < stars.Length; i++)
        {
            float target = Time.unscaledTime >= shownAt + firstStarDelay + i * starInterval ? 1 : 0;
            Spring(ref starScale[i], ref starVelocity[i], target, dt);
            stars[i].transform.localScale = Vector3.one * Mathf.Max(0, starScale[i]);
        }
    }

    void Spring(ref float value, ref float velocity, float target, float dt)
    {
        velocity += (-stiffness * (value - target) - damping * velocity) * dt;
        value += velocity * dt;
    }

    public void PlayAgain()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
