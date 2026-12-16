using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Opens the pause card on Esc, gamepad Start or the top-right pause button. Freezes the game, turns off the Player controls, springs the card in from 0.9 scale and selects Resume. Does nothing while the win or Splat card has the game frozen.</summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject menu;
    [SerializeField] RectTransform card;
    [SerializeField] GameObject resumeButton;
    [SerializeField] float stiffness = 300f;
    [SerializeField] float damping = 15f;

    InputAction pause;
    InputActionMap player;
    float scale = 1;
    float scaleVelocity;

    void Awake()
    {
        pause = InputSystem.actions.FindAction("UI/Pause");
        player = InputSystem.actions.FindActionMap("Player");
    }

    void Update()
    {
        if (pause.WasPressedThisFrame())
        {
            if (menu.activeSelf)
                Resume();
            else
                Pause();
        }
        if (!menu.activeSelf)
            return;
        scaleVelocity += (-stiffness * (scale - 1) - damping * scaleVelocity) * Time.unscaledDeltaTime;
        scale += scaleVelocity * Time.unscaledDeltaTime;
        card.localScale = Vector3.one * scale;
    }

    public void Pause()
    {
        if (menu.activeSelf || Time.timeScale == 0)
            return;
        menu.SetActive(true);
        Time.timeScale = 0;
        player.Disable();
        scale = 0.9f;
        scaleVelocity = 0;
        EventSystem.current.SetSelectedGameObject(resumeButton);
    }

    public void Resume()
    {
        menu.SetActive(false);
        Time.timeScale = 1;
        player.Enable();
        EventSystem.current.SetSelectedGameObject(null);
    }

    public void Restart()
    {
        Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
