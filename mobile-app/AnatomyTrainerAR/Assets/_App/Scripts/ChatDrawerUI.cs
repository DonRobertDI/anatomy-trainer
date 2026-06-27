using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatDrawerUI : MonoBehaviour
{
    [Header("Refs")]
    public DrawerController drawer;
    public ChatSceneController chat;

    [Header("Top Controls")]
    public Button btnNewChat;
    public TMP_InputField searchInput;

    [Header("History List")]
    public RectTransform listContent;        // HistoryScroll/Viewport/Content
    public GameObject historyItemPrefab;     // MUST have HistoryItemUI component

    [Header("Rename Popup (Optional)")]
    public GameObject renamePanel;
    public TMP_InputField renameInput;
    public Button btnRenameOK;
    public Button btnRenameCancel;

    [Header("Behavior")]
    public bool closeDrawerAfterSelect = true;
    public bool refreshOnOpen = true;

    string pendingRenameId;

    void Start()
    {
        if (btnNewChat) btnNewChat.onClick.AddListener(() => { chat.NewChat(); Refresh(); if (drawer) drawer.Close(); });
        if (searchInput) searchInput.onValueChanged.AddListener(_ => Refresh());

        if (btnRenameOK) btnRenameOK.onClick.AddListener(ConfirmRename);
        if (btnRenameCancel) btnRenameCancel.onClick.AddListener(CancelRename);

        if (renamePanel) renamePanel.SetActive(false);

        Refresh();
    }

    public void OpenDrawer()
    {
        if (refreshOnOpen) Refresh();
        if (drawer) drawer.Open();
    }

    public void Refresh()
    {
        if (!chat || !listContent || !historyItemPrefab) return;

        // Clear list completely
        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);

        var sessions = chat.GetSessionSummaries(searchInput ? searchInput.text : "");

        foreach (var s in sessions)
        {
            var row = Instantiate(historyItemPrefab, listContent, false);

            var ui = row.GetComponent<HistoryItemUI>();
            if (!ui)
            {
                Debug.LogError("HistoryItem prefab is missing HistoryItemUI component.");
                continue;
            }

            ui.Bind(this, s.id, s.title);
        }

        Canvas.ForceUpdateCanvases();
    }

    // Called by HistoryItemUI
    public void OpenSession(string id)
    {
        chat.LoadChat(id);
        if (closeDrawerAfterSelect && drawer) drawer.Close();
    }

    public void DeleteSession(string id)
    {
        chat.DeleteChat(id);
        Refresh();
    }

    public void RenameSession(string id, string currentTitle)
    {
        // If you don't want rename popup UI, remove the rename button in the prefab.
        if (!renamePanel || !renameInput || !btnRenameOK || !btnRenameCancel)
        {
            Debug.LogWarning("Rename popup UI not assigned. Either assign it or remove rename button.");
            return;
        }

        pendingRenameId = id;
        renameInput.text = currentTitle ?? "";
        renamePanel.SetActive(true);
        StartCoroutine(FocusRename());
    }

    IEnumerator FocusRename()
    {
        yield return null;
        renameInput.Select();
        renameInput.ActivateInputField();
    }

    void ConfirmRename()
    {
        if (string.IsNullOrEmpty(pendingRenameId))
        {
            CancelRename();
            return;
        }

        chat.RenameChat(pendingRenameId, renameInput ? renameInput.text : "");
        CancelRename();
        Refresh();
    }

    void CancelRename()
    {
        pendingRenameId = null;
        if (renamePanel) renamePanel.SetActive(false);
        if (renameInput) renameInput.text = "";
    }
}