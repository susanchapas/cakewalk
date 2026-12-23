using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The dialogue box. Types each line on, waits for the continue input, and can ask the player to type an answer.</summary>
public class DialogueBox : MonoBehaviour
{
    [SerializeField] TMP_Text speaker;
    [SerializeField] TMP_Text line;
    [SerializeField] GameObject continuePaw;
    [SerializeField] GameObject answerRow;
    [SerializeField] TMP_InputField answerField;
    [SerializeField] Button confirm;
    [SerializeField] float charactersPerSecond = 40;

    public string Answer;

    InputAction submit;
    InputAction click;

    void Awake()
    {
        submit = InputSystem.actions.FindAction("UI/Submit");
        click = InputSystem.actions.FindAction("UI/Click");
        confirm.onClick.AddListener(Confirm);
    }

    public IEnumerator Say(string who, string text)
    {
        yield return Type(who, text);
        continuePaw.SetActive(true);
        while (!ContinuePressed())
            yield return null;
    }

    public IEnumerator Ask(string who, string question)
    {
        yield return Type(who, question);
        Answer = null;
        answerField.text = "";
        answerRow.SetActive(true);
        answerField.ActivateInputField();
        while (Answer == null)
        {
            confirm.interactable = answerField.text.Trim().Length > 0;
            if (submit.WasPressedThisFrame())
                Confirm();
            yield return null;
        }
        answerRow.SetActive(false);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    IEnumerator Type(string who, string text)
    {
        gameObject.SetActive(true);
        continuePaw.SetActive(false);
        answerRow.SetActive(false);
        string name = PlayerPrefs.GetString("PlayerName", "Pup");
        speaker.text = who.Replace("[NAME]", name);
        line.text = text.Replace("[NAME]", name);
        line.maxVisibleCharacters = 0;

        float timer = 0;
        while (line.maxVisibleCharacters < line.text.Length)
        {
            yield return null;
            timer += Time.deltaTime;
            line.maxVisibleCharacters = (int)(timer * charactersPerSecond);
            if (ContinuePressed())
                line.maxVisibleCharacters = line.text.Length;
        }
        yield return null;
    }

    bool ContinuePressed()
    {
        return submit.WasPressedThisFrame() || click.WasPressedThisFrame();
    }

    void Confirm()
    {
        string text = answerField.text.Trim();
        if (text.Length > 0)
            Answer = text;
    }
}
