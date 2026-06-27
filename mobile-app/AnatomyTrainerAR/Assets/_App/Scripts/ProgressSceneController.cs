using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ProgressSceneController : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private TMP_Text organsCompletedValueText;   // repurposed: Latest Quiz Title
    [SerializeField] private TMP_Text avgQuizScoreValueText;      // Avg Quiz Score
    [SerializeField] private TMP_Text overallMasteryValueText;    // repurposed: Last Quiz Score
    [SerializeField] private TMP_Text quizzesTakenValueText;      // Quizzes Taken

    [Header("Suggested Reading")]
    [SerializeField] private TMP_Text suggestedTopicText;
    [SerializeField] private TMP_Text suggestedReasonText;
    [SerializeField] private Button suggestedReadingButton;
    [SerializeField] private string studySceneName = "StudyScene";

    [Header("Optional Legacy UI")]
    [SerializeField] private Transform tableRowsParent;
    [SerializeField] private ProgressOrganRowUI progressOrganRowPrefab;

    [Header("Recent Quizzes")]
    [SerializeField] private Transform recentQuizListParent;
    [SerializeField] private RecentQuizCardUI recentQuizCardPrefab;
    [SerializeField] private int maxRecentQuizCards = 5;

    [Header("Debug")]
    [SerializeField] private bool resetProgressOnStart = false;

    private const string WeakTopicTextKey = "SuggestedReading_TopicText";
    private const string WeakTopicSourceKey = "SuggestedReading_Source";
    private const string WeakTopicQuizIdKey = "SuggestedReading_QuizId";
    private const string WeakTopicQuizTitleKey = "SuggestedReading_QuizTitle";
    private const string StudySuggestedTopicTextKey = "StudyScene_SuggestedTopicText";

    private string _suggestedTopic = "";

    private void Start()
    {
        if (resetProgressOnStart)
        {
            ProgressDataStore.ResetAllProgress();

            PlayerPrefs.DeleteKey(WeakTopicTextKey);
            PlayerPrefs.DeleteKey(WeakTopicSourceKey);
            PlayerPrefs.DeleteKey(WeakTopicQuizIdKey);
            PlayerPrefs.DeleteKey(WeakTopicQuizTitleKey);
            PlayerPrefs.DeleteKey(StudySuggestedTopicTextKey);
            PlayerPrefs.Save();
        }

        if (suggestedReadingButton != null)
        {
            suggestedReadingButton.onClick.RemoveAllListeners();
            suggestedReadingButton.onClick.AddListener(OpenSuggestedReading);
        }

        RefreshUI();
    }

    public void RefreshUI()
    {
        List<ProgressDataStore.QuizHistoryItem> history = ProgressDataStore.LoadQuizHistory();

        FillStats(history);
        FillRecentQuizList(history);
        HideLegacyPerOrganTable();
        BuildSuggestedReadingFromQuiz(history);
    }

    private void FillStats(List<ProgressDataStore.QuizHistoryItem> history)
    {
        float avgQuizScore = history.Count > 0 ? history.Average(x => x.scorePercent) : 0f;
        int quizzesTaken = history.Count;
        string latestQuizTitle = ProgressDataStore.GetLatestQuizTitle();
        float latestQuizScorePercent = ProgressDataStore.GetLatestQuizScorePercent();

        if (organsCompletedValueText)
            organsCompletedValueText.text = latestQuizTitle;

        if (avgQuizScoreValueText)
            avgQuizScoreValueText.text = $"{Mathf.RoundToInt(avgQuizScore)}%";

        if (overallMasteryValueText)
            overallMasteryValueText.text = history.Count > 0 ? $"{Mathf.RoundToInt(latestQuizScorePercent)}%" : "--";

        if (quizzesTakenValueText)
            quizzesTakenValueText.text = $"{quizzesTaken}";
    }

    private void FillRecentQuizList(List<ProgressDataStore.QuizHistoryItem> history)
    {
        ClearChildren(recentQuizListParent);

        if (recentQuizListParent == null || recentQuizCardPrefab == null)
            return;

        var recent = history
            .OrderByDescending(x => x.dateTicks)
            .Take(maxRecentQuizCards)
            .ToList();

        foreach (var item in recent)
        {
            var card = Instantiate(recentQuizCardPrefab, recentQuizListParent);
            card.Bind(item);
        }
    }

    private void HideLegacyPerOrganTable()
    {
        if (tableRowsParent == null)
            return;

        ClearChildren(tableRowsParent);

        if (tableRowsParent.gameObject.activeSelf)
            tableRowsParent.gameObject.SetActive(false);
    }

    private void BuildSuggestedReadingFromQuiz(List<ProgressDataStore.QuizHistoryItem> history)
    {
        _suggestedTopic = PlayerPrefs.GetString(WeakTopicTextKey, "").Trim();
        string suggestionSource = PlayerPrefs.GetString(WeakTopicSourceKey, "").Trim();
        string sourceQuizTitle = PlayerPrefs.GetString(WeakTopicQuizTitleKey, "").Trim();

        if (string.IsNullOrWhiteSpace(_suggestedTopic))
        {
            if (suggestedTopicText)
                suggestedTopicText.text = "No suggested reading yet.";

            if (suggestedReasonText)
            {
                if (history.Count > 0)
                    suggestedReasonText.text = "Take more instructor quizzes to identify your weakest topic.";
                else
                    suggestedReasonText.text = "Complete an instructor quiz to generate a topic recommendation.";
            }

            if (suggestedReadingButton)
                suggestedReadingButton.gameObject.SetActive(false);

            return;
        }

        if (suggestedTopicText)
            suggestedTopicText.text = $"Suggested topic to read: {_suggestedTopic}";

        if (suggestedReasonText)
        {
            if (!string.IsNullOrWhiteSpace(sourceQuizTitle))
            {
                suggestedReasonText.text =
                    $"Reason: This was the topic with the most incorrect answers in your recent instructor quiz, \"{sourceQuizTitle}\".";
            }
            else if (suggestionSource == "quiz")
            {
                suggestedReasonText.text =
                    "Reason: This was the topic with the most incorrect answers in your recent instructor quiz.";
            }
            else
            {
                suggestedReasonText.text =
                    "Reason: This topic needs more review based on your recent quiz performance.";
            }
        }

        if (suggestedReadingButton)
            suggestedReadingButton.gameObject.SetActive(true);
    }

    private void OpenSuggestedReading()
    {
        if (string.IsNullOrWhiteSpace(_suggestedTopic))
            return;

        PlayerPrefs.SetString(StudySuggestedTopicTextKey, _suggestedTopic);
        PlayerPrefs.Save();

        SceneManager.LoadScene(studySceneName);
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }
}