using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChatSceneController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text header;
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private GameObject bubbleAIPrefab;
    [SerializeField] private GameObject bubbleUserPrefab;
    [SerializeField] private TMP_InputField input;
    [SerializeField] private TMP_Text modeLabel;
    [SerializeField] private string mainSceneName = "MainAR";

    [Header("Offline FAQ")]
    [SerializeField] private FAQDatabaseSO faqDatabase;

    [TextArea(2, 5)]
    [SerializeField]
    private string welcomeMessage =
        "Hello! I am your offline anatomy assistant. Type a keyword or tap one of the suggested questions below.";

    [Header("Suggestions")]
    [SerializeField] private RectTransform suggestionRoot;
    [SerializeField] private QuestionSuggestionButtonUI suggestionButtonPrefab;
    [SerializeField, Range(1, 10)] private int maxLiveSuggestions = 5;
    [SerializeField, Range(1, 10)] private int maxRelatedAfterAnswer = 4;

    [Header("Bubble Layout")]
    [SerializeField] private float bubblePaddingY = 28f;
    [SerializeField, Range(0.4f, 0.95f)] private float bubbleMaxWidthPercent = 0.72f;
    [SerializeField] private float bubbleMinWidth = 180f;
    [SerializeField] private float bubbleExtraPaddingX = 0f;

    [Header("Chat History (Drawer)")]
    [SerializeField] private bool enableHistory = true;
    [SerializeField] private bool historyPerOrgan = true;
    [SerializeField, Range(10, 200)] private int maxStoredSessions = 50;

    [Serializable]
    private class Message
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class StoredMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class StoredSession
    {
        public string id;
        public string organId;
        public string organName;
        public string title;
        public long createdUnix;
        public long updatedUnix;
        public List<StoredMessage> messages = new List<StoredMessage>();
    }

    [Serializable]
    private class StoreWrapper
    {
        public string activeSessionId;
        public List<StoredSession> sessions = new List<StoredSession>();
    }

    private static class SessionStore
    {
        private static bool loaded;
        private static StoreWrapper data = new StoreWrapper();

        private static string FilePath =>
            Path.Combine(Application.persistentDataPath, "chat_sessions.json");

        public static void Load()
        {
            if (loaded) return;
            loaded = true;

            if (!File.Exists(FilePath)) return;

            try
            {
                var json = File.ReadAllText(FilePath);
                var wrapper = JsonUtility.FromJson<StoreWrapper>(json);

                if (wrapper != null)
                {
                    if (wrapper.sessions == null)
                        wrapper.sessions = new List<StoredSession>();

                    data = wrapper;
                }
            }
            catch
            {
                data = new StoreWrapper();
            }
        }

        public static void Save()
        {
            try
            {
                var json = JsonUtility.ToJson(data, true);
                File.WriteAllText(FilePath, json);
            }
            catch { }
        }

        public static StoredSession Get(string id)
        {
            Load();

            if (string.IsNullOrWhiteSpace(id)) return null;
            return data.sessions.FirstOrDefault(x => x != null && x.id == id);
        }

        public static StoredSession GetActive()
        {
            return Get(data.activeSessionId);
        }

        public static void SetActive(string id)
        {
            Load();
            data.activeSessionId = id;
            Save();
        }

        public static List<StoredSession> GetAll(string organIdOrNull = null)
        {
            Load();

            var list = data.sessions.Where(x => x != null).ToList();

            if (!string.IsNullOrWhiteSpace(organIdOrNull))
            {
                list = list
                    .Where(x => string.Equals(x.organId ?? "", organIdOrNull, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return list.OrderByDescending(x => x.updatedUnix).ToList();
        }

        public static StoredSession CreateNew(string organId, string organName, int maxSessions)
        {
            Load();

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var session = new StoredSession
            {
                id = Guid.NewGuid().ToString("N"),
                organId = organId ?? "",
                organName = string.IsNullOrWhiteSpace(organName) ? "Anatomy Assistant" : organName,
                title = $"{(string.IsNullOrWhiteSpace(organName) ? "Anatomy Assistant" : organName)} - New chat",
                createdUnix = now,
                updatedUnix = now,
                messages = new List<StoredMessage>()
            };

            data.sessions.Insert(0, session);

            if (data.sessions.Count > maxSessions)
                data.sessions.RemoveRange(maxSessions, data.sessions.Count - maxSessions);

            data.activeSessionId = session.id;
            Save();

            return session;
        }

        public static void Upsert(StoredSession session, int maxSessions)
        {
            Load();
            if (session == null) return;

            data.sessions.RemoveAll(x => x != null && x.id == session.id);
            data.sessions.Insert(0, session);

            if (data.sessions.Count > maxSessions)
                data.sessions.RemoveRange(maxSessions, data.sessions.Count - maxSessions);

            data.activeSessionId = session.id;
            Save();
        }

        public static void Delete(string id)
        {
            Load();

            data.sessions.RemoveAll(x => x != null && x.id == id);

            if (data.activeSessionId == id)
                data.activeSessionId = data.sessions.FirstOrDefault()?.id;

            Save();
        }

        public static void Rename(string id, string newTitle)
        {
            Load();

            var s = Get(id);
            if (s == null) return;

            if (!string.IsNullOrWhiteSpace(newTitle))
                s.title = newTitle.Trim();

            s.updatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Save();
        }
    }

    public struct SessionSummary
    {
        public string id;
        public string title;
        public long updatedUnix;
    }

    private readonly List<Message> history = new List<Message>();
    private readonly List<QuestionSuggestionButtonUI> spawnedSuggestionButtons = new List<QuestionSuggestionButtonUI>();

    private StoredSession currentSession;

    private string OrganId => ChatContext.OrganId ?? "";
    private string OrganName => string.IsNullOrWhiteSpace(ChatContext.DisplayName) ? "Anatomy Assistant" : ChatContext.DisplayName;

    private void Awake()
    {
        if (input != null)
            input.onValueChanged.AddListener(HandleInputChanged);
    }

    private void OnDestroy()
    {
        if (input != null)
            input.onValueChanged.RemoveListener(HandleInputChanged);
    }

    private IEnumerator Start()
    {
        if (header != null)
        {
            header.text = string.IsNullOrWhiteSpace(ChatContext.DisplayName)
                ? "Offline Anatomy Assistant"
                : $"Ask about: {ChatContext.DisplayName}";
        }

        SetModeUI("Offline FAQ Bot");

        yield return null; // wait 1 frame so layout gets real size

        Canvas.ForceUpdateCanvases();

        if (scrollRect != null && scrollRect.viewport != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.viewport);

        if (contentRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);

        LoadInitialState();
    }

    private float GetBubbleMaxWidth()
    {
        Canvas.ForceUpdateCanvases();

        if (scrollRect != null && scrollRect.viewport != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.viewport);

        if (contentRoot != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);

        float width = 0f;

        if (scrollRect != null && scrollRect.viewport != null)
            width = scrollRect.viewport.rect.width;

        if (width < 200f && contentRoot != null)
            width = contentRoot.rect.width;

        if (width < 200f)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                width = ((RectTransform)canvas.transform).rect.width;
        }

        if (width < 200f)
            width = Screen.width;

        return Mathf.Max(260f, width * bubbleMaxWidthPercent);
    }

    private void LoadInitialState()
    {
        if (enableHistory)
        {
            SessionStore.Load();

            var active = SessionStore.GetActive();
            if (active != null && (!historyPerOrgan || string.Equals(active.organId ?? "", OrganId, StringComparison.OrdinalIgnoreCase)))
                currentSession = active;
            else
                currentSession = SessionStore.CreateNew(OrganId, OrganName, maxStoredSessions);

            history.Clear();

            if (currentSession.messages != null)
            {
                for (int i = 0; i < currentSession.messages.Count; i++)
                {
                    var m = currentSession.messages[i];
                    if (m == null || string.IsNullOrWhiteSpace(m.content)) continue;

                    history.Add(new Message
                    {
                        role = m.role,
                        content = m.content
                    });
                }
            }
        }
        else
        {
            history.Clear();
        }

        ClearBubbles();

        for (int i = 0; i < history.Count; i++)
        {
            var m = history[i];
            if (m == null) continue;

            if (m.role == "user")
                AddBubble(m.content, true);
            else if (m.role == "assistant")
                AddBubble(m.content, false);
        }

        bool hasVisibleMessages = history.Any(x => x.role == "user" || x.role == "assistant");

        if (!hasVisibleMessages)
        {
            AddAssistantMessage(welcomeMessage, true);
        }

        ShowDefaultSuggestions();
        RebuildAndScrollToBottom();
    }

    public void OnBack()
    {
        SceneManager.LoadScene(mainSceneName);
    }

    public void OnSend()
    {
        string text = input != null ? input.text.Trim() : "";
        if (string.IsNullOrWhiteSpace(text))
        {
            ShowDefaultSuggestions();
            return;
        }

        if (input != null)
        {
            input.text = "";
            input.ActivateInputField();
        }

        AddUserMessage(text, true);
        ProcessUserQuery(text);
    }

    public void OnSuggestionPicked(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return;

        if (input != null)
        {
            input.text = "";
            input.ActivateInputField();
        }

        AddUserMessage(question, true);

        FAQItem bestItem = null;
        int bestScore = 0;

        bool found = faqDatabase != null &&
                     faqDatabase.TryGetBestMatch(OrganId, question, out bestItem, out bestScore);

        if (!found && faqDatabase != null)
            found = faqDatabase.TryGetBestMatch(null, question, out bestItem, out bestScore);

        if (found && bestItem != null)
        {
            AnswerItem(bestItem);
        }
        else
        {
            AddAssistantMessage("Sorry, I could not open that question.", true);
            ShowDefaultSuggestions();
        }
    }

    private void HandleInputChanged(string value)
    {
        if (faqDatabase == null)
        {
            ClearSuggestions();
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            ShowDefaultSuggestions();
            return;
        }

        var suggestions = faqDatabase.GetSuggestions(OrganId, value, maxLiveSuggestions);

        if (suggestions.Count == 0)
            suggestions = faqDatabase.GetSuggestions(null, value, maxLiveSuggestions);

        PopulateSuggestions(suggestions);
    }

    private void ProcessUserQuery(string userText)
    {
        if (faqDatabase == null)
        {
            AddAssistantMessage("FAQ database is not assigned yet.", true);
            return;
        }

        FAQItem bestItem = null;
        int bestScore = 0;

        bool found = faqDatabase.TryGetBestMatch(OrganId, userText, out bestItem, out bestScore);

        if (!found)
            found = faqDatabase.TryGetBestMatch(null, userText, out bestItem, out bestScore);

        if (!found || bestItem == null)
        {
            AddAssistantMessage("I could not find an exact offline answer. Please tap one of the suggested questions below.", true);
            ShowDefaultSuggestions();
            return;
        }

        if (ShouldAutoAnswer(userText, bestItem, bestScore))
        {
            AnswerItem(bestItem);
        }
        else
        {
            AddAssistantMessage("I found related questions below. Tap one.", true);

            var suggestions = faqDatabase.GetSuggestions(OrganId, userText, maxLiveSuggestions);
            if (suggestions.Count == 0)
                suggestions = faqDatabase.GetSuggestions(null, userText, maxLiveSuggestions);

            PopulateSuggestions(suggestions);
        }
    }

    private bool ShouldAutoAnswer(string query, FAQItem item, int score)
    {
        if (item == null || string.IsNullOrWhiteSpace(query))
            return false;

        string trimmed = query.Trim();
        int wordCount = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;

        if (string.Equals(trimmed, item.question, StringComparison.OrdinalIgnoreCase))
            return true;

        if (trimmed.Contains("?") && score >= 60)
            return true;

        if (wordCount >= 4 && score >= 80)
            return true;

        return false;
    }

    private void AnswerItem(FAQItem item)
    {
        if (item == null)
            return;

        AddAssistantMessage(item.answer, true);

        var related = faqDatabase.GetSuggestions(OrganId, item.question, maxRelatedAfterAnswer + 1, item);

        if (related.Count == 0)
            related = faqDatabase.GetSuggestions(null, item.question, maxRelatedAfterAnswer + 1, item);

        if (related.Count > 0)
            PopulateSuggestions(related);
        else
            ShowDefaultSuggestions();
    }

    private void ShowDefaultSuggestions()
    {
        if (faqDatabase == null)
        {
            ClearSuggestions();
            return;
        }

        var suggestions = faqDatabase.GetSuggestions(OrganId, "", maxLiveSuggestions);

        if (suggestions.Count == 0)
            suggestions = faqDatabase.GetSuggestions(null, "", maxLiveSuggestions);

        PopulateSuggestions(suggestions);
    }

    private void PopulateSuggestions(List<FAQItem> items)
    {
        ClearSuggestions();

        if (suggestionRoot == null || suggestionButtonPrefab == null || items == null)
            return;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null || string.IsNullOrWhiteSpace(item.question)) continue;

            var button = Instantiate(suggestionButtonPrefab, suggestionRoot);
            button.Bind(item.question, OnSuggestionPicked);
            spawnedSuggestionButtons.Add(button);
        }
    }

    private void ClearSuggestions()
    {
        for (int i = 0; i < spawnedSuggestionButtons.Count; i++)
        {
            if (spawnedSuggestionButtons[i] != null)
                Destroy(spawnedSuggestionButtons[i].gameObject);
        }

        spawnedSuggestionButtons.Clear();
    }

    private void AddUserMessage(string text, bool save)
    {
        history.Add(new Message
        {
            role = "user",
            content = text
        });

        AddBubble(text, true);

        if (save)
            SaveSession();
    }

    private void AddAssistantMessage(string text, bool save)
    {
        history.Add(new Message
        {
            role = "assistant",
            content = text
        });

        AddBubble(text, false);

        if (save)
            SaveSession();
    }

    public void NewChat()
    {
        ClearSuggestions();

        if (enableHistory)
            currentSession = SessionStore.CreateNew(OrganId, OrganName, maxStoredSessions);

        history.Clear();
        ClearBubbles();

        AddAssistantMessage(welcomeMessage, true);
        ShowDefaultSuggestions();
    }

    public List<SessionSummary> GetSessionSummaries(string search = "")
    {
        if (!enableHistory)
            return new List<SessionSummary>();

        string q = (search ?? "").Trim().ToLowerInvariant();
        var sessions = SessionStore.GetAll(historyPerOrgan ? OrganId : null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            sessions = sessions
                .Where(x => (x.title ?? "").ToLowerInvariant().Contains(q))
                .ToList();
        }

        return sessions.Select(x => new SessionSummary
        {
            id = x.id,
            title = x.title,
            updatedUnix = x.updatedUnix
        }).ToList();
    }

    public void LoadChat(string sessionId)
    {
        if (!enableHistory) return;

        var session = SessionStore.Get(sessionId);
        if (session == null) return;

        if (historyPerOrgan && !string.Equals(session.organId ?? "", OrganId, StringComparison.OrdinalIgnoreCase))
            return;

        currentSession = session;
        SessionStore.SetActive(session.id);

        history.Clear();

        if (session.messages != null)
        {
            for (int i = 0; i < session.messages.Count; i++)
            {
                var m = session.messages[i];
                if (m == null || string.IsNullOrWhiteSpace(m.content)) continue;

                history.Add(new Message
                {
                    role = m.role,
                    content = m.content
                });
            }
        }

        ClearBubbles();

        for (int i = 0; i < history.Count; i++)
        {
            var m = history[i];
            if (m.role == "user")
                AddBubble(m.content, true);
            else if (m.role == "assistant")
                AddBubble(m.content, false);
        }

        ShowDefaultSuggestions();
        RebuildAndScrollToBottom();
    }

    public void DeleteChat(string sessionId)
    {
        if (!enableHistory) return;

        SessionStore.Delete(sessionId);

        if (currentSession != null && currentSession.id == sessionId)
            NewChat();
    }

    public void RenameChat(string sessionId, string newTitle)
    {
        if (!enableHistory) return;
        SessionStore.Rename(sessionId, newTitle);
    }

    private void SaveSession()
    {
        if (!enableHistory) return;

        if (currentSession == null)
            currentSession = SessionStore.CreateNew(OrganId, OrganName, maxStoredSessions);

        currentSession.organId = OrganId;
        currentSession.organName = OrganName;
        currentSession.updatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (currentSession.createdUnix == 0)
            currentSession.createdUnix = currentSession.updatedUnix;

        currentSession.messages = history
            .Where(x => x != null && !string.IsNullOrWhiteSpace(x.content))
            .Select(x => new StoredMessage
            {
                role = x.role,
                content = x.content
            })
            .ToList();

        if (string.IsNullOrWhiteSpace(currentSession.title) || currentSession.title.EndsWith("- New chat"))
        {
            string firstUser = history.FirstOrDefault(x => x.role == "user")?.content;

            if (!string.IsNullOrWhiteSpace(firstUser))
            {
                string t = firstUser.Trim();
                if (t.Length > 42) t = t.Substring(0, 42).Trim() + "...";
                currentSession.title = $"{OrganName}: {t}";
            }
        }

        SessionStore.Upsert(currentSession, maxStoredSessions);
    }

    private void ClearBubbles()
    {
        if (contentRoot == null) return;

        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);
    }

    private GameObject AddBubble(string text, bool isUser)
    {
        GameObject prefab = isUser ? bubbleUserPrefab : bubbleAIPrefab;

        if (prefab == null || contentRoot == null)
            return null;

        GameObject go = Instantiate(prefab, contentRoot, false);

        Transform bgT = FindDeepChild(go.transform, "Bubble_BG");
        Transform txtT = FindDeepChild(go.transform, "Txt_Message");

        if (bgT == null || txtT == null)
        {
            Debug.LogWarning("Bubble_BG or Txt_Message not found in bubble prefab.");
            return go;
        }

        RectTransform bgRT = bgT as RectTransform;
        TMP_Text tmp = txtT.GetComponent<TMP_Text>();

        if (tmp == null || bgRT == null)
        {
            Debug.LogWarning("TMP_Text or Bubble_BG RectTransform missing.");
            return go;
        }

        RectTransform textRT = tmp.rectTransform;

        // Force text to stretch inside bubble
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.pivot = new Vector2(0.5f, 0.5f);
        textRT.offsetMin = new Vector2(30f, 20f);    // left, bottom
        textRT.offsetMax = new Vector2(-30f, -20f);  // right, top

        tmp.enableWordWrapping = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.text = text;

        LayoutElement txtLE = tmp.GetComponent<LayoutElement>();
        if (txtLE != null) txtLE.enabled = false;

        ContentSizeFitter txtCSF = tmp.GetComponent<ContentSizeFitter>();
        if (txtCSF != null) txtCSF.enabled = false;

        LayoutElement rootLE = go.GetComponent<LayoutElement>();
        if (rootLE == null)
            rootLE = go.AddComponent<LayoutElement>();

        LayoutElement bgLE = bgT.GetComponent<LayoutElement>();
        if (bgLE == null)
            bgLE = bgT.gameObject.AddComponent<LayoutElement>();

        bgLE.flexibleWidth = 0;
        bgLE.flexibleHeight = 0;



        float maxBubbleW = GetBubbleMaxWidth();
        float minBubbleW = Mathf.Max(0f, bubbleMinWidth);

        float padLeft = 30f;
        float padRight = 30f;
        float padTop = 20f;
        float padBottom = 20f;

        float paddingX = padLeft + padRight;
        float paddingY = padTop + padBottom;

        float maxTextW = Mathf.Max(120f, maxBubbleW - paddingX);

        Vector2 pref = tmp.GetPreferredValues(tmp.text, maxTextW, 0f);
        float textW = Mathf.Clamp(pref.x, Mathf.Max(40f, minBubbleW - paddingX), maxTextW);

        Vector2 pref2 = tmp.GetPreferredValues(tmp.text, textW, 0f);

        float bubbleW = textW + paddingX;
        float bubbleH = pref2.y + paddingY;

        bgLE.preferredWidth = Mathf.Ceil(bubbleW);
        bgLE.preferredHeight = Mathf.Ceil(bubbleH);
        bgLE.minHeight = bgLE.preferredHeight;

        // Force actual rect size too
        bgRT.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, bubbleW);
        bgRT.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bubbleH);

        rootLE.preferredHeight = Mathf.Ceil(bubbleH);
        rootLE.minHeight = rootLE.preferredHeight;

        RebuildAndScrollToBottom();
        return go;
    }

    private Transform FindDeepChild(Transform parent, string childName)
    {
        if (parent == null) return null;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            if (child.name == childName)
                return child;

            Transform result = FindDeepChild(child, childName);
            if (result != null)
                return result;
        }

        return null;
    }

    private void RebuildAndScrollToBottom()
    {
        if (contentRoot == null) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        Canvas.ForceUpdateCanvases();

        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;
    }

    private void SetModeUI(string text)
    {
        if (modeLabel != null)
            modeLabel.text = "Mode: " + text;
    }
}