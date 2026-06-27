using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WrongAnswerCardUI : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private Button cardButton;
    [SerializeField] private GameObject explanationPanel;

    [Header("Texts")]
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text myAnswerText;
    [SerializeField] private TMP_Text correctAnswerText;
    [SerializeField] private TMP_Text explanationText;

    [Header("Optional Arrow")]
    [SerializeField] private RectTransform arrowIcon;
    [SerializeField] private Vector3 collapsedArrowRotation = new Vector3(0f, 0f, 0f);
    [SerializeField] private Vector3 expandedArrowRotation = new Vector3(0f, 0f, 180f);

    private bool _expanded = false;

    public void Setup(string question, string myAnswer, string correctAnswer, string explanation)
    {
        if (questionText) questionText.text = question;

        if (myAnswerText)
            myAnswerText.text = $"<color=#E53935>Your answer: {myAnswer}</color>";

        if (correctAnswerText)
            correctAnswerText.text = $"<color=#43A047>Correct answer: {correctAnswer}</color>";

        if (explanationText)
            explanationText.text = explanation;

        _expanded = false;
        RefreshState();

        if (cardButton)
        {
            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(ToggleExplanation);
        }
    }

    private void ToggleExplanation()
    {
        _expanded = !_expanded;
        RefreshState();

        RectTransform rt = transform as RectTransform;
        if (rt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);

        if (transform.parent is RectTransform parentRt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
    }

    private void RefreshState()
    {
        if (explanationPanel)
            explanationPanel.SetActive(_expanded);

        if (arrowIcon)
            arrowIcon.localEulerAngles = _expanded ? expandedArrowRotation : collapsedArrowRotation;
    }
}