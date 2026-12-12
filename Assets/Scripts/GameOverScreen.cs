using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>The "Splat!" card shown when the cake has no layers left. Freezes the game, springs the card in from 0.9 scale and selects Retry for gamepad players.</summary>
public class GameOverScreen : MonoBehaviour
{
    [SerializeField] RectTransform card;
    [SerializeField] GameObject retryButton;
    [SerializeField] string menuScene = "Intro Scene";
    [SerializeField] float stiffness = 300f;
    [SerializeField] float damping = 15f;

    float scale = 1;
    float scaleVelocity;

    public void Show()
    {
        gameObject.SetActive(true);
        Time.timeScale = 0;
        scale = 0.9f;
        scaleVelocity = 0;
        EventSystem.current.SetSelectedGameObject(retryButton);
    }

    void Update()
    {
        scaleVelocity += (-stiffness * (scale - 1) - damping * scaleVelocity) * Time.unscaledDeltaTime;
        scale += scaleVelocity * Time.unscaledDeltaTime;
        card.localScale = Vector3.one * scale;
    }

    public void Retry() => Load(SceneManager.GetActiveScene().name);

    public void MainMenu() => Load(menuScene);

    static void Load(string scene)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(scene);
    }
}
