using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BookmarkItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private Button openButton;
    [SerializeField] private Button deleteButton;

    private Action onOpen;
    private Action onDelete;

    public void Bind(string organName, string sectionName, Action openAction, Action deleteAction)
    {
        onOpen = openAction;
        onDelete = deleteAction;

        if (titleText)
            titleText.text = organName;

        if (subtitleText)
            subtitleText.text = sectionName;

        if (openButton)
        {
            openButton.onClick.RemoveAllListeners();
            openButton.onClick.AddListener(() => onOpen?.Invoke());
        }

        if (deleteButton)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(() => onDelete?.Invoke());
        }
    }
}