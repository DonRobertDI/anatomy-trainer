using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TabPill : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _bg;              // optional
    [SerializeField] private TMP_Text _label;        // optional

    [Header("Visuals (optional)")]
    [SerializeField] private Color normalBg = Color.white;
    [SerializeField] private Color selectedBg = new Color(0.05f, 0.08f, 0.12f, 1f);
    [SerializeField] private Color normalText = Color.black;
    [SerializeField] private Color selectedText = Color.white;

    // StudySceneController expects to assign this directly:
    public Action onClick;

    void Awake()
    {
        if (!_button) _button = GetComponent<Button>();

        if (_button)
        {
            _button.onClick.RemoveListener(HandleClick);
            _button.onClick.AddListener(HandleClick);
        }
    }

    void OnDestroy()
    {
        if (_button) _button.onClick.RemoveListener(HandleClick);
    }

    void HandleClick()
    {
        onClick?.Invoke();
    }

    public void SetSelected(bool selected)
    {
        if (_bg) _bg.color = selected ? selectedBg : normalBg;
        if (_label) _label.color = selected ? selectedText : normalText;

        // optional UX: disable clicking the already-selected tab
        if (_button) _button.interactable = !selected;
    }

#if UNITY_EDITOR
    void Reset()
    {
        if (!_button) _button = GetComponent<Button>();
        if (!_bg) _bg = GetComponent<Image>();
        if (!_label) _label = GetComponentInChildren<TMP_Text>(true);
    }
#endif
}