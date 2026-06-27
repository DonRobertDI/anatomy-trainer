using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChipButtonUI : MonoBehaviour
{
    public Button button;
    public TMP_Text label;
    public Image bg;

    public Color selectedColor = new Color(0.05f, 0.08f, 0.12f, 1f);
    public Color normalColor = Color.white;

    string _id;
    Action<string> _onClick;

    public void Bind(string id, string text, Action<string> onClick)
    {
        _id = id;
        _onClick = onClick;

        if (label) label.text = text;

        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => _onClick?.Invoke(_id));
        }
    }

    public void SetSelected(bool selected)
    {
        if (bg) bg.color = selected ? selectedColor : normalColor;
    }
}