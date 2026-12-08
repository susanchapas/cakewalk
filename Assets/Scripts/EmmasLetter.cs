using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Emma's letter: Mrs. Crumb speaks on a black screen, then Emma reads each page of her letter under its drawing. Then the first level loads.</summary>
public class EmmasLetter : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        public Sprite drawing;
        [TextArea] public string[] lines;
    }

    [SerializeField] DialogueBox dialogue;
    [SerializeField] Image drawing;
    [SerializeField] Page[] pages;

    void Start()
    {
        StartCoroutine(ReadLetter());
    }

    IEnumerator ReadLetter()
    {
        yield return StartCoroutine(dialogue.Say("Mrs. Crumb", "Look, [NAME]! Someone sent in a letter. We got your first order!"));

        drawing.enabled = true;
        foreach (Page page in pages)
        {
            drawing.sprite = page.drawing;
            foreach (string line in page.lines)
                yield return StartCoroutine(dialogue.Say("Emma", line));
        }
        SceneManager.LoadScene("ButterhillL1");
    }
}
