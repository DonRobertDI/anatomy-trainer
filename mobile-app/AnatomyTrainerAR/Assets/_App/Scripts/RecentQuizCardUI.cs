using TMPro;
using UnityEngine;
using System;

public class RecentQuizCardUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text organText;
    [SerializeField] private TMP_Text quizModeText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text dateText;

    public void Bind(ProgressDataStore.QuizHistoryItem data)
    {
        if (data == null) return;

        if (organText)
            organText.text = data.organName;

        if (quizModeText)
            quizModeText.text = data.mode;

        if (difficultyText)
            difficultyText.text = data.difficulty;

        if (scoreText)
            scoreText.text = $"{Mathf.RoundToInt(data.scorePercent)}%";

        if (dateText)
        {
            DateTime date = new DateTime(data.dateTicks);
            dateText.text = date.ToString("MMM d");
        }
    }
}