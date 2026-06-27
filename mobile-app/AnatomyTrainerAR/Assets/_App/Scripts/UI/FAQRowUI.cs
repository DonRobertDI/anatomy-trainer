using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class FAQRowUI : MonoBehaviour
{
    public Button headerButton;
    public TMP_Text questionText;
    public TMP_Text answerText;
    public GameObject answerRoot;

    bool _open;

    void Awake()
    {
        if (headerButton)
            headerButton.onClick.AddListener(Toggle);
    }

    public void Bind(string q, string a)
    {
        if (questionText) questionText.text = q;
        if (answerText) answerText.text = a;

        _open = false;
        if (answerRoot) answerRoot.SetActive(false);
    }

    public void Toggle()
    {
        _open = !_open;
        if (answerRoot) answerRoot.SetActive(_open);

        // force layout rebuild so scroll height updates
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }
}