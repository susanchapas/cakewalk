using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The dialogue box. Types each line on, waits for the continue input, and can ask the player to type an answer.</summary>
public class DialogueBox : MonoBehaviour
{
    [SerializeField] TMP_Text speaker, line;
    [SerializeField] GameObject continuePaw, answerRow;
    [SerializeField] TMP_InputField answerField;
    [SerializeField] Button confirm;
    [SerializeField] float charactersPerSecond = 40;

    public string Answer { get; private set; }

    InputAction submit, click;

    void Awake()
    {
        submit = InputSystem.actions.FindAction("UI/Submit", true);
        click = InputSystem.actions.FindAction("UI/Click", true);
        answerField.onValueChanged.AddListener(text => confirm.interactable = text.Trim().Length > 0);
        answerField.onSubmit.AddListener(_ => Confirm());
        confirm.onClick.AddListener(Confirm);
    }

    public IEnumerator Say(string who, string text)
    {
        yield return Type(who, text);
        continuePaw.SetActive(true);
        yield return new WaitUntil(ContinuePressed);
    }

    public IEnumerator Ask(string who, string question)
    {
        yield return Type(who, question);
        Answer = null;
        answerField.text = "";
        confirm.interactable = false;
        answerRow.SetActive(true);
        answerField.ActivateInputField();
        yield return new WaitUntil(() => Answer != null);
        answerRow.SetActive(false);
    }

    public void Hide() => gameObject.SetActive(false);

    IEnumerator Type(string who, string text)
    {
        gameObject.SetActive(true);
        continuePaw.SetActive(false);
        answerRow.SetActive(false);
        speaker.text = who;
        line.text = text.Replace("[NAME]", PlayerName.Value);
        line.maxVisibleCharacters = 0;
        line.ForceMeshUpdate();
        int total = line.textInfo.characterCount;
        for (float t = 0; line.maxVisibleCharacters < total; t += Time.deltaTime)
        {
            yield return null;
            line.maxVisibleCharacters = ContinuePressed() ? total : (int)(t * charactersPerSecond);
        }
        yield return null;
    }

    bool ContinuePressed() => submit.WasPressedThisFrame() || click.WasPressedThisFrame();

    void Confirm()
    {
        var text = answerField.text.Trim();
        if (text.Length > 0) Answer = text;
    }
}
