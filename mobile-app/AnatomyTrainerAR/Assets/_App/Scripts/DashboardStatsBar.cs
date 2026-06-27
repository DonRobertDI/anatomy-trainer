using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class DashboardStatsBar : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text txtOrgansValue;
    [SerializeField] private TMP_Text txtQuizValue;
    [SerializeField] private TMP_Text txtAIValue;

    private const string AiQuestionCountKey = "Dashboard_AIQuestionsToday_Count";
    private const string AiQuestionDateKey = "Dashboard_AIQuestionsToday_Date";

    private void Start()
    {
        RefreshStats();
    }

    private void OnEnable()
    {
        RefreshStats();
    }

    public void RefreshStats()
    {
        ProgressDataStore.RefreshAllDerivedProgress();
        RefreshOrgansMastered();
        RefreshQuizAccuracy();
        RefreshAIQuestionsToday();
    }

    private void RefreshOrgansMastered()
    {
        int masteredCount = 0;

        for (int i = 0; i < ProgressDataStore.DefaultOrganIds.Length; i++)
        {
            if (ProgressDataStore.IsOrganMastered(ProgressDataStore.DefaultOrganIds[i]))
                masteredCount++;
        }

        if (txtOrgansValue)
            txtOrgansValue.text = $"{masteredCount}/{ProgressDataStore.DefaultOrganIds.Length}";
    }

    private void RefreshQuizAccuracy()
    {
        List<ProgressDataStore.QuizHistoryItem> history = ProgressDataStore.LoadQuizHistory();
        float avgQuizScore = history.Count > 0 ? history.Average(x => x.scorePercent) : 0f;

        if (txtQuizValue)
            txtQuizValue.text = $"{Mathf.RoundToInt(avgQuizScore)}%";
    }

    private void RefreshAIQuestionsToday()
    {
        ResetDailyAICounterIfNeeded();

        int count = PlayerPrefs.GetInt(AiQuestionCountKey, 0);

        if (txtAIValue)
            txtAIValue.text = $"Today: {count}";
    }

    public static void RegisterAIQuestion()
    {
        ResetDailyAICounterIfNeededStatic();

        int count = PlayerPrefs.GetInt(AiQuestionCountKey, 0);
        PlayerPrefs.SetInt(AiQuestionCountKey, count + 1);
        PlayerPrefs.Save();
    }

    private void ResetDailyAICounterIfNeeded()
    {
        ResetDailyAICounterIfNeededStatic();
    }

    private static void ResetDailyAICounterIfNeededStatic()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        string savedDate = PlayerPrefs.GetString(AiQuestionDateKey, "");

        if (savedDate != today)
        {
            PlayerPrefs.SetString(AiQuestionDateKey, today);
            PlayerPrefs.SetInt(AiQuestionCountKey, 0);
            PlayerPrefs.Save();
        }
    }
}