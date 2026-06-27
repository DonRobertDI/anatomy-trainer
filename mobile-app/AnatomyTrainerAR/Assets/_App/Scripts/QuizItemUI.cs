using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuizItemUI : MonoBehaviour
{
    [Header("Optional manual wiring")]
    public Button button;
    public TMP_Text titleText;
    public TMP_Text completedText;
    public TMP_Text scoreText;
    public TMP_Text deadlineText;

    private string classId;
    private string quizId;
    private string quizTitle;

    public void Setup(
        string newClassId,
        string newQuizId,
        string newQuizTitle,
        string quizDescription,
        int questionCount,
        bool isTimed,
        int duration,
        DateTime? deadlineLocal,
        Action onClick
    )
    {
        classId = newClassId;
        quizId = newQuizId;
        quizTitle = newQuizTitle;

        if (titleText != null)
            titleText.text = quizTitle;

        RefreshCompletionUI(deadlineLocal);

        if (button != null)
        {
            button.onClick.RemoveAllListeners();

            string keyPrefix = $"quiz_result_{classId}_{quizId}_";
            bool completed = PlayerPrefs.GetInt(keyPrefix + "completed", 0) == 1;
            bool isClosed = !completed && deadlineLocal.HasValue && DateTime.Now > deadlineLocal.Value;

            button.interactable = !completed && !isClosed;

            if (!completed && !isClosed)
                button.onClick.AddListener(() => onClick?.Invoke());
        }
    }

    public void RefreshCompletionUI(DateTime? deadlineLocal)
    {
        string keyPrefix = $"quiz_result_{classId}_{quizId}_";

        bool completed = PlayerPrefs.GetInt(keyPrefix + "completed", 0) == 1;
        bool pending = PlayerPrefs.GetInt(keyPrefix + "pending", 0) == 1;
        int score = PlayerPrefs.GetInt(keyPrefix + "score", 0);
        int total = PlayerPrefs.GetInt(keyPrefix + "total", 0);

        bool isClosed = !completed && deadlineLocal.HasValue && DateTime.Now > deadlineLocal.Value;

        if (completedText != null)
        {
            completedText.gameObject.SetActive(completed || isClosed);

            if (isClosed)
                completedText.text = "Closed";
            else if (!completed)
                completedText.text = "";
            else if (pending)
                completedText.text = "Pending";
            else
                completedText.text = "Completed";
        }

        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(completed || isClosed);

            if (isClosed)
            {
                scoreText.text = "Deadline passed";
            }
            else if (!completed)
            {
                scoreText.text = "";
            }
            else if (pending)
            {
                scoreText.text = total > 0
                    ? $"Awaiting grade • Score: {score}/{total}"
                    : "Awaiting grade";
            }
            else
            {
                scoreText.text = $"Score: {score}/{total}";
            }
        }

        if (deadlineText != null)
        {
            if (deadlineLocal.HasValue)
            {
                deadlineText.gameObject.SetActive(true);
                deadlineText.text = isClosed
                    ? "Closed"
                    : "Due: " + deadlineLocal.Value.ToString("MMM d, h:mm tt");
            }
            else
            {
                deadlineText.text = "";
                deadlineText.gameObject.SetActive(false);
            }
        }

        if (button != null)
            button.interactable = !completed && !isClosed;
    }
}