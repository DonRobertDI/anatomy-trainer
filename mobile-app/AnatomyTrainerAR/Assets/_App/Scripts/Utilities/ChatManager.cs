using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChatManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform content;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private GameObject bubblePrefab;

    private GameObject offlineHintBubble; // keep one instance

    public void AddBotMessage(string text)
    {
        SpawnBubble(text);
        ForceLayoutToBottom();
    }

    public void ShowOrUpdateOfflineHint(string text)
    {
        if (offlineHintBubble == null)
        {
            offlineHintBubble = SpawnBubble(text);
        }
        else
        {
            offlineHintBubble.GetComponentInChildren<TMP_Text>(true).text = text;
        }

        ForceLayoutToBottom();
    }

    private GameObject SpawnBubble(string text)
    {
        var go = Instantiate(bubblePrefab, content, false);   // IMPORTANT: parent = Content
        var tmp = go.GetComponentInChildren<TMP_Text>(true);
        tmp.text = text;
        return go;
    }

    private void ForceLayoutToBottom()
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();

        // snap to bottom after rebuild
        scrollRect.verticalNormalizedPosition = 0f;
    }
}
