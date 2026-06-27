using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OrganCardUI : MonoBehaviour
{
    [Header("UI")]
    public Image icon;
    public TMP_Text title;
    public TMP_Text subtitle;
    public TMP_Text percentBadge;  // optional (can be null)

    [Header("Buttons")]
    public Button btnOpen;
    public Button btnQuiz;

    string _organId;
    Action<string> _onOpen;
    Action<string> _onQuiz;

    // ✅ StudySceneController expects this
    public string OrganId => _organId;

    public void Bind(string organId, Sprite organIcon, string organName, string shortDesc, int percent,
                     Action<string> onOpen, Action<string> onQuiz)
    {
        _organId = organId;
        _onOpen = onOpen;
        _onQuiz = onQuiz;

        if (icon) icon.sprite = organIcon;
        if (title) title.text = organName;
        if (subtitle) subtitle.text = shortDesc;

        if (percentBadge)
        {
            percentBadge.gameObject.SetActive(percent > 0);
            percentBadge.text = percent + "%";
        }

        if (btnOpen)
        {
            btnOpen.onClick.RemoveAllListeners();
            btnOpen.onClick.AddListener(() => _onOpen?.Invoke(_organId));
        }

        if (btnQuiz)
        {
            btnQuiz.onClick.RemoveAllListeners();
            btnQuiz.onClick.AddListener(() => _onQuiz?.Invoke(_organId));
        }
    }
}