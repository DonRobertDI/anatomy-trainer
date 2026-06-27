using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestionSuggestionButtonUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button button;

    private string boundQuestion;
    private Action<string> onPressed;

    public void Bind(string question, Action<string> callback)
    {
        boundQuestion = question;
        onPressed = callback;

        if (label != null)
            label.text = question;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        onPressed?.Invoke(boundQuestion);
    }
}