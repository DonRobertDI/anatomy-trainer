using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HistoryItemUI : MonoBehaviour
{
    public Button btnOpen;        // root row button
    public Button btnRename;      // rename icon button
    public Button btnDelete;      // delete icon button
    public TMP_Text titleText;

    string sessionId;
    string currentTitle;
    ChatDrawerUI drawer;

    public void Bind(ChatDrawerUI drawerUI, string id, string title)
    {
        drawer = drawerUI;
        sessionId = id;
        currentTitle = title ?? "";

        if (titleText) titleText.text = string.IsNullOrWhiteSpace(currentTitle) ? "Untitled chat" : currentTitle;

        if (btnOpen)
        {
            btnOpen.onClick.RemoveAllListeners();
            btnOpen.onClick.AddListener(() => drawer.OpenSession(sessionId));
        }

        if (btnRename)
        {
            btnRename.onClick.RemoveAllListeners();
            btnRename.onClick.AddListener(() => drawer.RenameSession(sessionId, currentTitle));
        }

        if (btnDelete)
        {
            btnDelete.onClick.RemoveAllListeners();
            btnDelete.onClick.AddListener(() => drawer.DeleteSession(sessionId));
        }
    }
}