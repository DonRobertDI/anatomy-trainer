using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuizAnswerItemUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text answerText;
    [SerializeField] private Image letterBg;
    [SerializeField] private TMP_Text letterText;
    [SerializeField] private Image rootBg;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(0.92f, 0.96f, 1f, 1f);
    [SerializeField] private Color correctColor = new Color(0.88f, 1f, 0.90f, 1f);
    [SerializeField] private Color wrongColor = new Color(1f, 0.90f, 0.90f, 1f);
    [SerializeField] private Color disabledColor = new Color(0.96f, 0.96f, 0.96f, 1f);

    private int _index;
    private System.Action<int> _onClick;

    public void Setup(int index, string text, System.Action<int> onClick)
    {
        _index = index;
        _onClick = onClick;

        if (answerText) answerText.text = text;
        if (letterText) letterText.text = GetLetter(index);

        SetNormal();

        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => _onClick?.Invoke(_index));
            button.interactable = true;
        }
    }

    public void SetNormal()
    {
        if (rootBg) rootBg.color = normalColor;
    }

    public void SetSelected()
    {
        if (rootBg) rootBg.color = selectedColor;
    }

    public void SetCorrect()
    {
        if (rootBg) rootBg.color = correctColor;
    }

    public void SetWrong()
    {
        if (rootBg) rootBg.color = wrongColor;
    }

    public void SetDisabled()
    {
        if (rootBg) rootBg.color = disabledColor;
        if (button) button.interactable = false;
    }

    private string GetLetter(int i)
    {
        switch (i)
        {
            case 0: return "A";
            case 1: return "B";
            case 2: return "C";
            case 3: return "D";
            default: return "?";
        }
    }
}