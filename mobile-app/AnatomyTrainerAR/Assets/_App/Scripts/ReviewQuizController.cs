using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReviewQuizController : MonoBehaviour
{
    [System.Serializable]
    public class ReviewItem
    {
        public int questionNumber;
        public string questionText;
        public string userAnswer;
        public string correctAnswer;
        public string quizType;
    }

    [System.Serializable]
    public class ReviewItemList
    {
        public List<ReviewItem> items = new List<ReviewItem>();
    }

    [Header("Top UI")]
    public TMP_Text quizTitleText;
    public TMP_Text scoreText;

    [Header("Review List")]
    public Transform content;
    public GameObject wrongAnswerTemplate;

    [Header("Messages")]
    public TMP_Text centerMessageText;
    public TMP_Text caseStudyNoteText;

    [Header("Continue")]
    public Button continueBtn;

    [Header("Scene Names")]
    public string classQuizSceneName = "ClassQuizScene";

    private const string ReviewWrongAnswersKey = "review_wrong_answers";
    private const string ReviewQuizTitleKey = "review_quiz_title";
    private const string ReviewQuizIdKey = "review_quiz_id";
    private const string ReviewHasCaseStudyKey = "review_has_case_study";
    private const string ReviewScoreKey = "review_score";
    private const string ReviewTotalKey = "review_total";

    private void Start()
    {
        if (wrongAnswerTemplate != null)
            wrongAnswerTemplate.SetActive(false);

        if (continueBtn != null)
        {
            continueBtn.onClick.RemoveAllListeners();
            continueBtn.onClick.AddListener(OnClickContinue);
        }

        LoadReview();
    }

    private void LoadReview()
    {
        string quizTitle = PlayerPrefs.GetString(ReviewQuizTitleKey, "Quiz Review");
        string json = PlayerPrefs.GetString(ReviewWrongAnswersKey, "");
        int hasCaseStudy = PlayerPrefs.GetInt(ReviewHasCaseStudyKey, 0);
        int score = PlayerPrefs.GetInt(ReviewScoreKey, 0);
        int total = PlayerPrefs.GetInt(ReviewTotalKey, 0);

        if (quizTitleText != null)
            quizTitleText.text = quizTitle;

        if (scoreText != null)
            scoreText.text = $"Score: {score}/{total}";

        if (centerMessageText != null)
            centerMessageText.gameObject.SetActive(false);

        if (caseStudyNoteText != null)
            caseStudyNoteText.gameObject.SetActive(false);

        ReviewItemList data = new ReviewItemList();

        if (!string.IsNullOrEmpty(json))
        {
            ReviewItemList parsed = JsonUtility.FromJson<ReviewItemList>(json);
            if (parsed != null && parsed.items != null)
                data = parsed;
        }

        ClearOldItems();

        for (int i = 0; i < data.items.Count; i++)
            SpawnWrongAnswerItem(data.items[i].questionNumber, data.items[i]);

        if (data.items.Count == 0 && hasCaseStudy == 0 && centerMessageText != null)
        {
            centerMessageText.gameObject.SetActive(true);
            centerMessageText.text = "Perfect score! You got all answers correct.";
        }

        if (hasCaseStudy == 1 && caseStudyNoteText != null)
        {
            caseStudyNoteText.gameObject.SetActive(true);
            caseStudyNoteText.text = "Case study answer submitted. Waiting for instructor grading.";
        }
    }

    private void ClearOldItems()
    {
        if (content == null || wrongAnswerTemplate == null)
            return;

        foreach (Transform child in content)
        {
            if (child.gameObject != wrongAnswerTemplate)
                Destroy(child.gameObject);
        }
    }

    private void SpawnWrongAnswerItem(int number, ReviewItem item)
    {
        if (content == null || wrongAnswerTemplate == null)
            return;

        GameObject obj = Instantiate(wrongAnswerTemplate, content);
        obj.SetActive(true);

        TMP_Text[] texts = obj.GetComponentsInChildren<TMP_Text>(true);

        foreach (TMP_Text t in texts)
        {
            string n = t.name.ToLower().Trim();

            if (n == "questionnumtext" || n == "questionnum" || n == "numbertext")
                t.text = number.ToString();
            else if (n == "questiontext")
                t.text = item.questionText;
            else if (n == "youranswervalue" || n == "youranswertxt" || n == "useranswertxt")
                t.text = item.userAnswer;
            else if (n == "correctanswervalue" || n == "correctanswertxt")
                t.text = item.correctAnswer;
        }
    }

    public void OnClickContinue()
    {
        string classId = PlayerPrefs.GetString("selected_class_id", "");
        string quizId = PlayerPrefs.GetString(ReviewQuizIdKey, PlayerPrefs.GetString("selected_quiz_id", ""));
        string quizTitle = PlayerPrefs.GetString(ReviewQuizTitleKey, PlayerPrefs.GetString("selected_quiz_title", ""));
        int score = PlayerPrefs.GetInt(ReviewScoreKey, 0);
        int total = PlayerPrefs.GetInt(ReviewTotalKey, 0);
        bool hasCaseStudy = PlayerPrefs.GetInt(ReviewHasCaseStudyKey, 0) == 1;

        if (!string.IsNullOrEmpty(classId) && !string.IsNullOrEmpty(quizId))
        {
            string keyPrefix = $"quiz_result_{classId}_{quizId}_";

            PlayerPrefs.SetInt(keyPrefix + "completed", 1);
            PlayerPrefs.SetString(keyPrefix + "title", quizTitle);

            if (hasCaseStudy)
            {
                PlayerPrefs.SetInt(keyPrefix + "pending", 1);
                PlayerPrefs.SetInt(keyPrefix + "score", score);
                PlayerPrefs.SetInt(keyPrefix + "total", total);
            }
            else
            {
                PlayerPrefs.SetInt(keyPrefix + "pending", 0);
                PlayerPrefs.SetInt(keyPrefix + "score", score);
                PlayerPrefs.SetInt(keyPrefix + "total", total);
            }

            PlayerPrefs.Save();
        }

        SceneManager.LoadScene(classQuizSceneName);
    }
}