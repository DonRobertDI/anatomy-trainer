using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Firebase.Auth;
using Firebase.Firestore;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TakeQuizController : MonoBehaviour
{
    public enum QuizType
    {
        MultipleChoice,
        TrueFalse,
        Identification,
        CaseStudy
    }

    [System.Serializable]
    public class QuizQuestion
    {
        public string questionId;
        public string typeRaw;
        public QuizType quizType;
        public string questionText;

        [Header("Correct Answer")]
        public string correctAnswer;
        public int correctChoiceIndex = -1;

        [Header("Points")]
        public int points = 1;

        [Header("MCQ Choices")]
        public string choiceA;
        public string choiceB;
        public string choiceC;
        public string choiceD;

        [Header("Case Study")]
        public string caseTitle;
        [TextArea(3, 8)] public string caseDescription;

        [Header("Topic Metadata")]
        public string topicTag;
        public string customTopic;
    }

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
    public TMP_Text quizTypeText;
    public TMP_Text questionProgressText;
    public TMP_Text timerText;
    public TMP_Text totalPointsText;
    public TMP_Text currentQuestionPointsText;

    [Header("Question UI")]
    public GameObject questionPanel;
    public TMP_Text questionText;

    [Header("Panels")]
    public GameObject choicesPanel;
    public GameObject trueFalsePanel;
    public GameObject identificationPanel;
    public GameObject caseStudyPanel;

    [Header("MCQ UI")]
    public Button choice1Btn;
    public Button choice2Btn;
    public Button choice3Btn;
    public Button choice4Btn;
    public TMP_Text choice1Text;
    public TMP_Text choice2Text;
    public TMP_Text choice3Text;
    public TMP_Text choice4Text;

    [Header("True/False UI")]
    public Button trueBtn;
    public Button falseBtn;

    [Header("Identification UI")]
    public TMP_InputField identificationInputField;

    [Header("Case Study UI")]
    public TMP_Text caseTitleText;
    public TMP_Text caseDescriptionText;
    public TMP_Text casePointsText;
    public TMP_InputField essayAnswerInputField;

    [Header("Bottom UI")]
    public TMP_Text statusText;
    public Button previousBtn;
    public Button submitBtn;
    public Button backBtn;

    [Header("Scene Names")]
    public string classQuizSceneName = "ClassQuizScene";
    public string reviewQuizSceneName = "ReviewQuizScene";

    [Header("Fallback / Testing")]
    public string sampleQuizTitle = "Human Anatomy Quiz";
    public string sampleQuizId = "quiz_001";
    public bool timedQuiz = false;
    public string sampleTimeText = "05:00";
    public QuizQuestion[] sampleQuestions;

    [Header("Attempt / Anti-Cheating")]
    [Tooltip("If true, each student receives one saved shuffled question order per quiz attempt.")]
    public bool shuffleQuestionsPerStudent = true;

    [Tooltip("If true, submitted answers are locked and cannot be edited after interruption/resume.")]
    public bool lockAnswersAfterSubmit = true;

    private readonly List<QuizQuestion> loadedQuestions = new List<QuizQuestion>();

    private int currentQuestionIndex = 0;
    private string[] selectedAnswers;
    private bool[] isAnswered;

    private string currentClassId;
    private string currentQuizId;
    private string currentQuizTitle;

    private string quizDefaultTopicTag = "";
    private string quizDefaultCustomTopic = "";

    private FirebaseFirestore db;
    private FirebaseAuth auth;
    private string studentId = "";
    private string studentEmail = "";
    private string studentName = "";

    private bool hasFirestoreAttempt = false;
    private bool isSavingAnswer = false;
    private bool timerExpired = false;
    private bool timerDirty = false;
    private bool isQuittingOrClosing = false;
    private bool deadlineExpired = false;
    private bool deadlineDirty = false;

    private float remainingTimeSeconds = 0f;
    private Coroutine timerCoroutine;
    private Coroutine deadlineCoroutine;
    private DateTime? deadlineLocal = null;

    private const string ReviewWrongAnswersKey = "review_wrong_answers";
    private const string ReviewQuizTitleKey = "review_quiz_title";
    private const string ReviewQuizIdKey = "review_quiz_id";
    private const string ReviewHasCaseStudyKey = "review_has_case_study";
    private const string ReviewScoreKey = "review_score";
    private const string ReviewTotalKey = "review_total";

    private const string WeakTopicTextKey = "SuggestedReading_TopicText";
    private const string WeakTopicSourceKey = "SuggestedReading_Source";
    private const string WeakTopicQuizIdKey = "SuggestedReading_QuizId";
    private const string WeakTopicQuizTitleKey = "SuggestedReading_QuizTitle";

    private void Start()
    {
        db = FirebaseInit.DB;
        auth = FirebaseInit.Auth;

        if (previousBtn != null)
        {
            previousBtn.onClick.RemoveAllListeners();
            previousBtn.onClick.AddListener(PreviousQuestion);
        }

        if (submitBtn != null)
        {
            submitBtn.onClick.RemoveAllListeners();
            submitBtn.onClick.AddListener(SubmitCurrentAnswer);
        }

        if (backBtn != null)
        {
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(GoBackToClassQuizScene);
        }

        SetupStaticButtons();

        currentClassId = PlayerPrefs.GetString("selected_class_id", "");
        currentQuizId = PlayerPrefs.GetString("selected_quiz_id", sampleQuizId);
        currentQuizTitle = PlayerPrefs.GetString("selected_quiz_title", sampleQuizTitle);

        if (quizTitleText != null)
            quizTitleText.text = currentQuizTitle;

        if (timerText != null)
            timerText.gameObject.SetActive(false);

        StartCoroutine(LoadQuizFromFirestore());
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            PauseAndSaveTimer();
        }
        else
        {
            ResumeTimerIfNeeded();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            PauseAndSaveTimer();
        }
        else
        {
            ResumeTimerIfNeeded();
        }
    }

    private void OnDisable()
    {
        PauseAndSaveTimer();
        StopDeadlineWatcher();
    }

    private void OnApplicationQuit()
    {
        isQuittingOrClosing = true;
        PauseAndSaveTimer();
        StopDeadlineWatcher();
    }

    private IEnumerator LoadQuizFromFirestore()
    {
        if (statusText != null)
            statusText.text = "Loading quiz...";

        float timeout = 10f;
        float timer = 0f;

        while (!FirebaseInit.IsReady && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (!FirebaseInit.IsReady || FirebaseInit.DB == null)
        {
            Debug.LogWarning("Firebase not ready. Falling back to sample questions.");
            BuildFromFallbackQuestions();
            yield break;
        }

        db = FirebaseInit.DB;
        auth = FirebaseInit.Auth;

        if (auth != null && auth.CurrentUser != null)
        {
            studentId = auth.CurrentUser.UserId;
            studentEmail = auth.CurrentUser.Email ?? "";
        }

        if (string.IsNullOrEmpty(currentClassId) || string.IsNullOrEmpty(currentQuizId) || string.IsNullOrEmpty(studentId))
        {
            Debug.LogWarning("Missing class, quiz, or student id. Falling back to sample questions.");
            BuildFromFallbackQuestions();
            yield break;
        }

        yield return StartCoroutine(LoadStudentName());

        var existingSubmissionTask = GetSubmissionRef().GetSnapshotAsync();
        yield return new WaitUntil(() => existingSubmissionTask.IsCompleted);

        if (!existingSubmissionTask.IsCanceled && !existingSubmissionTask.IsFaulted && existingSubmissionTask.Result != null && existingSubmissionTask.Result.Exists)
        {
            Debug.Log("Quiz already submitted. Returning to class quiz scene.");
            if (statusText != null)
                statusText.text = "You already submitted this quiz.";
            yield return new WaitForSeconds(1.0f);
            SceneManager.LoadScene(classQuizSceneName);
            yield break;
        }

        var quizDocTask = db.Collection("classes")
            .Document(currentClassId)
            .Collection("quizzes")
            .Document(currentQuizId)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => quizDocTask.IsCompleted);

        if (!quizDocTask.IsCanceled && !quizDocTask.IsFaulted && quizDocTask.Result != null && quizDocTask.Result.Exists)
        {
            var quizData = quizDocTask.Result.ToDictionary();
            quizDefaultTopicTag = GetString(quizData, "defaultTopicTag");
            quizDefaultCustomTopic = GetString(quizData, "defaultCustomTopic");

            timedQuiz = GetBool(quizData, false, "isTimed");
            int durationMinutes = GetInt(quizData, 30, "duration");
            durationMinutes = Mathf.Max(1, durationMinutes);
            sampleTimeText = $"{durationMinutes:00}:00";

            if (quizData.ContainsKey("deadlineAt") && quizData["deadlineAt"] is Timestamp ts)
                deadlineLocal = ts.ToDateTime().ToLocalTime();
            else
                deadlineLocal = null;

            if (timerText != null)
                timerText.gameObject.SetActive(timedQuiz);

            if (deadlineLocal.HasValue && DateTime.Now > deadlineLocal.Value)
            {
                if (statusText != null)
                    statusText.text = "Quiz is already closed. Deadline passed.";
                yield return new WaitForSeconds(1.0f);
                SceneManager.LoadScene(classQuizSceneName);
                yield break;
            }
        }
        else
        {
            quizDefaultTopicTag = "";
            quizDefaultCustomTopic = "";
            deadlineLocal = null;
        }

        var questionTask = db.Collection("classes")
            .Document(currentClassId)
            .Collection("quizzes")
            .Document(currentQuizId)
            .Collection("questions")
            .OrderBy("order")
            .GetSnapshotAsync();

        yield return new WaitUntil(() => questionTask.IsCompleted);

        if (questionTask.IsCanceled || questionTask.IsFaulted)
        {
            Debug.LogError("Failed to load Firestore questions: " + questionTask.Exception);
            BuildFromFallbackQuestions();
            yield break;
        }

        QuerySnapshot snapshot = questionTask.Result;
        loadedQuestions.Clear();

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            Dictionary<string, object> data = doc.ToDictionary();
            QuizQuestion question = ParseQuestion(doc.Id, data);

            if (question != null)
                loadedQuestions.Add(question);
        }

        if (loadedQuestions.Count == 0)
        {
            Debug.LogWarning("No Firestore questions found. Falling back to sample questions.");
            BuildFromFallbackQuestions();
            yield break;
        }

        yield return StartCoroutine(LoadOrCreateAttemptAndInitialize());

        if (!deadlineExpired)
            StartDeadlineWatcher();
    }

    private IEnumerator LoadStudentName()
    {
        studentName = "";
        if (db == null || string.IsNullOrEmpty(studentId))
        {
            studentName = GetStudentNameFallback(studentEmail);
            yield break;
        }

        var userTask = db.Collection("users")
            .Document(studentId)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => userTask.IsCompleted);

        if (!userTask.IsCanceled && !userTask.IsFaulted && userTask.Result != null && userTask.Result.Exists)
        {
            Dictionary<string, object> userData = userTask.Result.ToDictionary();
            string firstName = userData.ContainsKey("firstName") ? userData["firstName"]?.ToString() : "";
            string lastName = userData.ContainsKey("lastName") ? userData["lastName"]?.ToString() : "";
            studentName = (firstName + " " + lastName).Trim();
        }

        if (string.IsNullOrWhiteSpace(studentName))
            studentName = GetStudentNameFallback(studentEmail);
    }

    private IEnumerator LoadOrCreateAttemptAndInitialize()
    {
        if (statusText != null)
            statusText.text = "Preparing your attempt...";

        DocumentReference attemptRef = GetAttemptRef();
        var attemptTask = attemptRef.GetSnapshotAsync();
        yield return new WaitUntil(() => attemptTask.IsCompleted);

        List<string> questionOrder = null;
        Dictionary<string, string> savedAnswersByQuestionId = new Dictionary<string, string>();
        bool submittedAttempt = false;

        if (!attemptTask.IsCanceled && !attemptTask.IsFaulted && attemptTask.Result != null && attemptTask.Result.Exists)
        {
            hasFirestoreAttempt = true;
            Dictionary<string, object> attemptData = attemptTask.Result.ToDictionary();
            string status = GetString(attemptData, "status").Trim().ToLowerInvariant();
            submittedAttempt = status == "submitted";

            questionOrder = ExtractStringList(attemptData, "questionOrder");
            savedAnswersByQuestionId = ExtractSavedAnswers(attemptData);

            if (timedQuiz)
                remainingTimeSeconds = GetFloat(attemptData, ParseTimeToSeconds(sampleTimeText), "remainingTimeSeconds");
        }

        if (submittedAttempt)
        {
            if (statusText != null)
                statusText.text = "You already submitted this quiz.";
            yield return new WaitForSeconds(1.0f);
            SceneManager.LoadScene(classQuizSceneName);
            yield break;
        }

        if (questionOrder == null || questionOrder.Count == 0)
        {
            questionOrder = loadedQuestions.Select(q => q.questionId).Where(id => !string.IsNullOrEmpty(id)).ToList();

            if (shuffleQuestionsPerStudent)
                questionOrder = ShuffleQuestionIds(questionOrder, studentId + "_" + currentQuizId);

            if (timedQuiz)
                remainingTimeSeconds = ParseTimeToSeconds(sampleTimeText);

            Dictionary<string, object> attemptData = new Dictionary<string, object>
            {
                { "studentId", studentId },
                { "studentName", studentName },
                { "studentEmail", studentEmail },
                { "classId", currentClassId },
                { "quizId", currentQuizId },
                { "quizTitle", currentQuizTitle },
                { "questionOrder", questionOrder },
                { "currentQuestionIndex", 0 },
                { "status", "in_progress" },
                { "startedAt", Timestamp.GetCurrentTimestamp() },
                { "updatedAt", Timestamp.GetCurrentTimestamp() }
            };

            if (timedQuiz)
                attemptData["remainingTimeSeconds"] = remainingTimeSeconds;

            if (deadlineLocal.HasValue)
                attemptData["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

            var createTask = attemptRef.SetAsync(attemptData, SetOptions.MergeAll);
            yield return new WaitUntil(() => createTask.IsCompleted);

            if (createTask.IsCanceled || createTask.IsFaulted)
            {
                Debug.LogError("Failed to create quiz attempt: " + createTask.Exception);
                if (statusText != null)
                    statusText.text = "Could not start attempt. Check your internet connection.";
                yield break;
            }

            hasFirestoreAttempt = true;
        }

        if (timedQuiz)
            UpdateTimerUI();

        List<QuizQuestion> orderedQuestions = OrderQuestionsBySavedOrder(loadedQuestions, questionOrder);
        InitializeQuizRuntime(orderedQuestions.ToArray(), savedAnswersByQuestionId);

        if (timedQuiz)
        {
            if (remainingTimeSeconds <= 0f)
                OnTimerExpired();
            else
                StartQuizTimer();
        }
    }

    private QuizQuestion ParseQuestion(string docId, Dictionary<string, object> data)
    {
        if (data == null)
            return null;

        QuizQuestion q = new QuizQuestion();
        q.questionId = docId;

        string typeRaw = GetString(data, "type", "quizType", "questionType", "mode").ToLowerInvariant();
        q.typeRaw = typeRaw;

        if (typeRaw.Contains("ident"))
            q.quizType = QuizType.Identification;
        else if (typeRaw.Contains("true") || typeRaw == "tf" || typeRaw == "t/f")
            q.quizType = QuizType.TrueFalse;
        else if (typeRaw.Contains("case"))
            q.quizType = QuizType.CaseStudy;
        else
            q.quizType = QuizType.MultipleChoice;

        q.questionText = GetString(data, "questionText", "question", "text", "prompt");
        q.correctAnswer = GetString(data, "correctAnswer", "answer", "correct");

        q.choiceA = GetString(data, "choiceA", "optionA", "option1", "a");
        q.choiceB = GetString(data, "choiceB", "optionB", "option2", "b");
        q.choiceC = GetString(data, "choiceC", "optionC", "option3", "c");
        q.choiceD = GetString(data, "choiceD", "optionD", "option4", "d");

        if (string.IsNullOrEmpty(q.choiceA) || string.IsNullOrEmpty(q.choiceB))
        {
            List<string> options = ExtractOptions(data);
            if (options.Count > 0) q.choiceA = options[0];
            if (options.Count > 1) q.choiceB = options[1];
            if (options.Count > 2) q.choiceC = options[2];
            if (options.Count > 3) q.choiceD = options[3];
        }

        q.correctChoiceIndex = GetInt(data, -1, "correctChoiceIndex", "correctIndex", "answerIndex");

        if (string.IsNullOrWhiteSpace(q.correctAnswer) && q.correctChoiceIndex >= 0)
        {
            List<string> choices = GetChoices(q);
            if (q.correctChoiceIndex < choices.Count)
                q.correctAnswer = choices[q.correctChoiceIndex];
        }

        if (string.IsNullOrWhiteSpace(q.correctAnswer))
        {
            string correctLetter = GetString(data, "correctChoiceLetter", "correctLetter").Trim().ToUpperInvariant();
            int letterIndex = LetterToIndex(correctLetter);
            if (letterIndex >= 0)
            {
                List<string> choices = GetChoices(q);
                if (letterIndex < choices.Count)
                {
                    q.correctChoiceIndex = letterIndex;
                    q.correctAnswer = choices[letterIndex];
                }
            }
        }

        q.caseTitle = GetString(data, "caseTitle", "title");
        q.caseDescription = GetString(data, "caseDescription", "description", "caseText", "scenario");

        q.points = GetInt(data, 1, "points", "maxPoints", "totalPoints");
        if (q.points <= 0)
            q.points = 1;

        if (q.quizType == QuizType.Identification)
            q.points = 1;

        q.topicTag = GetString(data, "topicTag");
        q.customTopic = GetString(data, "customTopic");

        if (string.IsNullOrEmpty(q.questionText) && q.quizType != QuizType.CaseStudy)
            q.questionText = "Untitled Question";

        if (q.quizType == QuizType.CaseStudy)
        {
            if (string.IsNullOrEmpty(q.caseTitle))
                q.caseTitle = "Case Study";

            if (string.IsNullOrEmpty(q.questionText))
                q.questionText = !string.IsNullOrEmpty(GetString(data, "prompt"))
                    ? GetString(data, "prompt")
                    : q.caseTitle;
        }

        return q;
    }

    private List<string> ExtractOptions(Dictionary<string, object> data)
    {
        string[] keys = { "choices", "options", "answers", "selections" };

        foreach (string key in keys)
        {
            if (!data.ContainsKey(key) || data[key] == null)
                continue;

            if (data[key] is IList rawList)
            {
                List<string> result = new List<string>();

                foreach (object item in rawList)
                {
                    if (item == null)
                        continue;

                    if (item is string s)
                    {
                        result.Add(s);
                        continue;
                    }

                    if (item is Dictionary<string, object> dict)
                    {
                        string text = GetString(dict, "text", "option", "value", "label");
                        if (!string.IsNullOrEmpty(text))
                            result.Add(text);
                        continue;
                    }

                    result.Add(item.ToString());
                }

                if (result.Count > 0)
                    return result;
            }
        }

        return new List<string>();
    }

    private string GetString(Dictionary<string, object> data, params string[] keys)
    {
        if (data == null)
            return "";

        foreach (string key in keys)
        {
            if (data.ContainsKey(key) && data[key] != null)
                return data[key].ToString();
        }
        return "";
    }

    private bool GetBool(Dictionary<string, object> data, bool fallback, params string[] keys)
    {
        if (data == null)
            return fallback;

        foreach (string key in keys)
        {
            if (!data.ContainsKey(key) || data[key] == null)
                continue;

            object value = data[key];

            if (value is bool b)
                return b;

            if (bool.TryParse(value.ToString(), out bool parsed))
                return parsed;
        }

        return fallback;
    }

    private int GetInt(Dictionary<string, object> data, int fallback, params string[] keys)
    {
        if (data == null)
            return fallback;

        foreach (string key in keys)
        {
            if (!data.ContainsKey(key) || data[key] == null)
                continue;

            object value = data[key];

            if (value is int i)
                return i;

            if (value is long l)
                return (int)l;

            if (value is double d)
                return Mathf.RoundToInt((float)d);

            if (int.TryParse(value.ToString(), out int parsed))
                return parsed;
        }

        return fallback;
    }

    private float GetFloat(Dictionary<string, object> data, float fallback, params string[] keys)
    {
        if (data == null)
            return fallback;

        foreach (string key in keys)
        {
            if (!data.ContainsKey(key) || data[key] == null)
                continue;

            object value = data[key];

            if (value is float f)
                return f;

            if (value is double d)
                return (float)d;

            if (value is int i)
                return i;

            if (value is long l)
                return l;

            if (float.TryParse(value.ToString(), out float parsed))
                return parsed;
        }

        return fallback;
    }

    private void BuildFromFallbackQuestions()
    {
        PrepareSampleDataIfEmpty();
        quizDefaultTopicTag = "Anatomy";
        quizDefaultCustomTopic = "";
        deadlineLocal = null;

        if (timedQuiz)
        {
            remainingTimeSeconds = ParseTimeToSeconds(sampleTimeText);
            if (timerText != null)
                timerText.gameObject.SetActive(true);
        }

        InitializeQuizRuntime(sampleQuestions, null);

        if (timedQuiz)
            StartQuizTimer();
    }

    private void InitializeQuizRuntime(QuizQuestion[] questions, Dictionary<string, string> savedAnswersByQuestionId)
    {
        if (questions == null || questions.Length == 0)
        {
            Debug.LogWarning("No quiz questions found.");
            if (statusText != null)
                statusText.text = "No quiz questions found.";
            return;
        }

        sampleQuestions = questions;
        selectedAnswers = new string[sampleQuestions.Length];
        isAnswered = new bool[sampleQuestions.Length];

        if (savedAnswersByQuestionId != null)
        {
            for (int i = 0; i < sampleQuestions.Length; i++)
            {
                string qid = sampleQuestions[i].questionId ?? "";
                if (!string.IsNullOrEmpty(qid) && savedAnswersByQuestionId.TryGetValue(qid, out string savedAnswer))
                {
                    selectedAnswers[i] = savedAnswer;
                    isAnswered[i] = true;
                }
            }
        }

        currentQuestionIndex = GetFirstUnansweredIndex();

        if (statusText != null)
            statusText.text = "";

        UpdateTopScoreTexts();
        ShowQuestion(currentQuestionIndex);
    }

    private void SetupStaticButtons()
    {
        if (trueBtn != null)
        {
            trueBtn.onClick.RemoveAllListeners();
            trueBtn.onClick.AddListener(() => SelectAnswer("True"));
        }

        if (falseBtn != null)
        {
            falseBtn.onClick.RemoveAllListeners();
            falseBtn.onClick.AddListener(() => SelectAnswer("False"));
        }
    }

    private void ShowQuestion(int index)
    {
        if (sampleQuestions == null || index < 0 || index >= sampleQuestions.Length)
            return;

        QuizQuestion q = sampleQuestions[index];
        bool locked = lockAnswersAfterSubmit && isAnswered != null && isAnswered[index];

        if (questionProgressText != null)
            questionProgressText.text = $"Question {index + 1} of {sampleQuestions.Length}";

        if (questionText != null)
            questionText.text = q.questionText;

        if (quizTypeText != null)
            quizTypeText.text = GetQuizTypeLabel(q.quizType);

        UpdateTopScoreTexts();

        if (currentQuestionPointsText != null)
            currentQuestionPointsText.text = $"Question Score: {GetCurrentQuestionPoints()}";

        HideAllAnswerPanels();
        SetAnswerControlsInteractable(!locked);

        if (questionPanel != null)
            questionPanel.SetActive(true);

        switch (q.quizType)
        {
            case QuizType.MultipleChoice:
                ShowMultipleChoice(q);
                break;

            case QuizType.TrueFalse:
                ShowTrueFalse();
                break;

            case QuizType.Identification:
                ShowIdentification(q);
                break;

            case QuizType.CaseStudy:
                if (questionPanel != null)
                    questionPanel.SetActive(false);
                ShowCaseStudy(q);
                break;
        }

        SetAnswerControlsInteractable(!locked);

        if (previousBtn != null)
            previousBtn.gameObject.SetActive(index > 0);

        UpdateSubmitButtonLabel();

        if (statusText != null)
        {
            if (locked)
                statusText.text = "Answer already submitted and locked. Press Next to continue.";
            else
                statusText.text = "";
        }
    }

    private void UpdateSubmitButtonLabel()
    {
        if (submitBtn == null || sampleQuestions == null || sampleQuestions.Length == 0)
            return;

        TMP_Text btnText = submitBtn.GetComponentInChildren<TMP_Text>(true);
        if (btnText != null)
            btnText.text = currentQuestionIndex == sampleQuestions.Length - 1 ? "Submit" : "Next";
    }

    private void UpdateTopScoreTexts()
    {
        if (totalPointsText != null)
            totalPointsText.text = $"Total Quiz Score: {GetTotalQuizPoints()}";
    }

    private int GetTotalQuizPoints()
    {
        if (sampleQuestions == null || sampleQuestions.Length == 0)
            return 0;

        int total = 0;

        for (int i = 0; i < sampleQuestions.Length; i++)
            total += Mathf.Max(1, sampleQuestions[i].points);

        return total;
    }

    private int GetCurrentQuestionPoints()
    {
        if (sampleQuestions == null || currentQuestionIndex < 0 || currentQuestionIndex >= sampleQuestions.Length)
            return 0;

        return Mathf.Max(1, sampleQuestions[currentQuestionIndex].points);
    }

    private void HideAllAnswerPanels()
    {
        if (choicesPanel != null) choicesPanel.SetActive(false);
        if (trueFalsePanel != null) trueFalsePanel.SetActive(false);
        if (identificationPanel != null) identificationPanel.SetActive(false);
        if (caseStudyPanel != null) caseStudyPanel.SetActive(false);
    }

    private void ShowMultipleChoice(QuizQuestion q)
    {
        if (choicesPanel != null)
            choicesPanel.SetActive(true);

        string a = string.IsNullOrEmpty(q.choiceA) ? "[Missing A]" : q.choiceA;
        string b = string.IsNullOrEmpty(q.choiceB) ? "[Missing B]" : q.choiceB;
        string c = string.IsNullOrEmpty(q.choiceC) ? "[Missing C]" : q.choiceC;
        string d = string.IsNullOrEmpty(q.choiceD) ? "[Missing D]" : q.choiceD;

        if (choice1Text != null) choice1Text.text = a;
        if (choice2Text != null) choice2Text.text = b;
        if (choice3Text != null) choice3Text.text = c;
        if (choice4Text != null) choice4Text.text = d;

        if (choice1Btn != null)
        {
            choice1Btn.onClick.RemoveAllListeners();
            choice1Btn.onClick.AddListener(() => SelectAnswer(a));
        }

        if (choice2Btn != null)
        {
            choice2Btn.onClick.RemoveAllListeners();
            choice2Btn.onClick.AddListener(() => SelectAnswer(b));
        }

        if (choice3Btn != null)
        {
            choice3Btn.onClick.RemoveAllListeners();
            choice3Btn.onClick.AddListener(() => SelectAnswer(c));
        }

        if (choice4Btn != null)
        {
            choice4Btn.onClick.RemoveAllListeners();
            choice4Btn.onClick.AddListener(() => SelectAnswer(d));
        }
    }

    private void ShowTrueFalse()
    {
        if (trueFalsePanel != null)
            trueFalsePanel.SetActive(true);
    }

    private void ShowIdentification(QuizQuestion q)
    {
        if (identificationPanel != null)
            identificationPanel.SetActive(true);

        if (questionText != null)
            questionText.text = q.questionText;

        if (identificationInputField != null)
            identificationInputField.text = selectedAnswers[currentQuestionIndex] ?? "";
    }

    private void ShowCaseStudy(QuizQuestion q)
    {
        if (caseStudyPanel != null)
            caseStudyPanel.SetActive(true);

        if (caseTitleText != null)
            caseTitleText.text = q.caseTitle;

        if (caseDescriptionText != null)
            caseDescriptionText.text = q.caseDescription;

        if (casePointsText != null)
            casePointsText.text = $"Points: {Mathf.Max(1, q.points)}";

        if (essayAnswerInputField != null)
            essayAnswerInputField.text = selectedAnswers[currentQuestionIndex] ?? "";
    }

    private void SelectAnswer(string answer)
    {
        if (timerExpired || deadlineExpired)
        {
            if (statusText != null)
                statusText.text = timerExpired ? "Time is up. Submitting quiz..." : "Deadline reached. Submitting quiz...";
            return;
        }

        if (isAnswered != null && currentQuestionIndex >= 0 && currentQuestionIndex < isAnswered.Length && isAnswered[currentQuestionIndex] && lockAnswersAfterSubmit)
        {
            if (statusText != null)
                statusText.text = "This answer is already submitted and locked.";
            return;
        }

        selectedAnswers[currentQuestionIndex] = answer;

        if (statusText != null)
            statusText.text = "Answer selected.";
    }

    private void SubmitCurrentAnswer()
    {
        if (timerExpired || deadlineExpired || isSavingAnswer)
            return;

        if (sampleQuestions == null || currentQuestionIndex < 0 || currentQuestionIndex >= sampleQuestions.Length)
            return;

        if (isAnswered[currentQuestionIndex] && lockAnswersAfterSubmit)
        {
            MoveToNextOrFinish();
            return;
        }

        QuizQuestion current = sampleQuestions[currentQuestionIndex];
        string answerToSave = "";

        if (current.quizType == QuizType.CaseStudy)
        {
            string essayText = essayAnswerInputField != null ? essayAnswerInputField.text.Trim() : "";

            if (string.IsNullOrEmpty(essayText))
            {
                if (statusText != null)
                    statusText.text = "Please type your answer before submitting.";
                return;
            }

            answerToSave = essayText;
        }
        else if (current.quizType == QuizType.Identification)
        {
            string typedAnswer = identificationInputField != null ? identificationInputField.text.Trim() : "";

            if (string.IsNullOrEmpty(typedAnswer))
            {
                if (statusText != null)
                    statusText.text = "Please type your answer before submitting.";
                return;
            }

            answerToSave = typedAnswer;
        }
        else
        {
            string selected = selectedAnswers[currentQuestionIndex];

            if (string.IsNullOrEmpty(selected) || selected.StartsWith("[Missing"))
            {
                if (statusText != null)
                    statusText.text = "Please select an answer before submitting.";
                return;
            }

            answerToSave = selected;
        }

        selectedAnswers[currentQuestionIndex] = answerToSave;

        if (hasFirestoreAttempt)
            StartCoroutine(SaveAnswerThenMoveNext(currentQuestionIndex, answerToSave));
        else
        {
            isAnswered[currentQuestionIndex] = true;
            MoveToNextOrFinish();
        }
    }

    private IEnumerator SaveAnswerThenMoveNext(int questionIndex, string answer)
    {
        isSavingAnswer = true;

        if (submitBtn != null)
            submitBtn.interactable = false;

        if (statusText != null)
            statusText.text = "Saving answer...";

        QuizQuestion q = sampleQuestions[questionIndex];
        string questionId = SanitizeFirestoreMapKey(q.questionId);

        Dictionary<string, object> answerData = BuildAttemptAnswerData(q, questionIndex, answer);

        Dictionary<string, object> answersMap = new Dictionary<string, object>
        {
            { questionId, answerData }
        };

        Dictionary<string, object> update = new Dictionary<string, object>
        {
            { "answers", answersMap },
            { "currentQuestionIndex", Mathf.Min(questionIndex + 1, sampleQuestions.Length - 1) },
            { "updatedAt", Timestamp.GetCurrentTimestamp() },
            { "status", "in_progress" }
        };

        if (timedQuiz)
            update["remainingTimeSeconds"] = remainingTimeSeconds;

        if (deadlineLocal.HasValue)
            update["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

        var task = GetAttemptRef().SetAsync(update, SetOptions.MergeAll);
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted)
        {
            Debug.LogError("Failed to save answer: " + task.Exception);

            if (statusText != null)
                statusText.text = "Answer was not saved. Check your internet connection and try again.";

            isSavingAnswer = false;

            if (submitBtn != null)
                submitBtn.interactable = true;

            yield break;
        }

        isAnswered[questionIndex] = true;
        selectedAnswers[questionIndex] = answer;

        isSavingAnswer = false;

        if (submitBtn != null)
            submitBtn.interactable = true;

        MoveToNextOrFinish();
    }

    private void MoveToNextOrFinish()
    {
        if (AllQuestionsAnswered())
        {
            FinishQuizAndOpenReview();
            return;
        }

        int nextIndex = GetFirstUnansweredIndex();

        currentQuestionIndex = nextIndex;
        ShowQuestion(currentQuestionIndex);
    }

    private bool AllQuestionsAnswered()
    {
        if (isAnswered == null || isAnswered.Length == 0)
            return false;

        for (int i = 0; i < isAnswered.Length; i++)
        {
            if (!isAnswered[i])
                return false;
        }

        return true;
    }

    private int GetFirstUnansweredIndex()
    {
        if (isAnswered == null || isAnswered.Length == 0)
            return 0;

        for (int i = 0; i < isAnswered.Length; i++)
        {
            if (!isAnswered[i])
                return i;
        }

        return Mathf.Max(0, isAnswered.Length - 1);
    }

    private void FinishQuizAndOpenReview()
    {
        StopQuizTimer();
        StopDeadlineWatcher();

        SaveWeakTopicFromQuiz();
        SaveReviewData();
        SaveQuizCompletionData();
        StartCoroutine(SaveSubmissionAndOpenReview());
    }

    private IEnumerator SaveSubmissionAndOpenReview()
    {
        float timeout = 10f;
        float timer = 0f;

        while ((!FirebaseInit.IsReady || db == null || auth == null) && timer < timeout)
        {
            timer += Time.deltaTime;
            db = FirebaseInit.DB;
            auth = FirebaseInit.Auth;
            yield return null;
        }

        if (!FirebaseInit.IsReady || db == null || auth == null || auth.CurrentUser == null)
        {
            Debug.LogWarning("Submission not saved to Firestore. Firebase/auth not ready.");
            SceneManager.LoadScene(reviewQuizSceneName);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(studentId))
            studentId = auth.CurrentUser.UserId;

        if (string.IsNullOrWhiteSpace(studentEmail))
            studentEmail = auth.CurrentUser.Email ?? "";

        if (string.IsNullOrWhiteSpace(studentName))
            yield return StartCoroutine(LoadStudentName());

        int autoScore = 0;
        int totalPossible = 0;
        int caseStudyMaxPoints = 0;
        bool hasCaseStudy = false;

        List<Dictionary<string, object>> answers = new List<Dictionary<string, object>>();
        List<Dictionary<string, object>> caseStudyAnswers = new List<Dictionary<string, object>>();

        for (int i = 0; i < sampleQuestions.Length; i++)
        {
            QuizQuestion q = sampleQuestions[i];
            string userAnswer = selectedAnswers[i] ?? "";
            int points = Mathf.Max(1, q.points);

            totalPossible += points;

            bool isCorrect = false;
            int awardedPoints = 0;

            if (q.quizType == QuizType.CaseStudy)
            {
                hasCaseStudy = true;
                caseStudyMaxPoints += points;

                caseStudyAnswers.Add(new Dictionary<string, object>
                {
                    { "questionId", q.questionId ?? "" },
                    { "questionIndex", i },
                    { "caseTitle", q.caseTitle ?? "" },
                    { "questionText", q.questionText ?? "" },
                    { "caseDescription", q.caseDescription ?? "" },
                    { "userAnswer", userAnswer },
                    { "points", points },
                    { "topicTag", q.topicTag ?? "" },
                    { "customTopic", q.customTopic ?? "" },
                    { "displayTopic", GetEffectiveDisplayTopic(q) }
                });
            }
            else
            {
                isCorrect = IsAnswerCorrect(q, userAnswer);
                awardedPoints = isCorrect ? points : 0;
                autoScore += awardedPoints;
            }

            answers.Add(new Dictionary<string, object>
            {
                { "questionId", q.questionId ?? "" },
                { "questionIndex", i },
                { "questionText", q.questionText ?? "" },
                { "quizType", GetQuizTypeStorageValue(q.quizType) },
                { "userAnswer", userAnswer },
                { "correctAnswer", q.correctAnswer ?? "" },
                { "isCorrect", isCorrect },
                { "points", points },
                { "awardedPoints", awardedPoints },
                { "topicTag", q.topicTag ?? "" },
                { "customTopic", q.customTopic ?? "" },
                { "displayTopic", GetEffectiveDisplayTopic(q) },
                { "caseTitle", q.caseTitle ?? "" },
                { "caseDescription", q.caseDescription ?? "" }
            });
        }

        Dictionary<string, object> submissionData = new Dictionary<string, object>
        {
            { "studentId", studentId },
            { "studentName", studentName },
            { "studentEmail", studentEmail },
            { "classId", currentClassId },
            { "quizId", currentQuizId },
            { "quizTitle", currentQuizTitle },
            { "questionCount", sampleQuestions.Length },
            { "score", autoScore },
            { "autoScore", autoScore },
            { "total", totalPossible },
            { "totalPossible", totalPossible },
            { "caseStudyMaxPoints", caseStudyMaxPoints },
            { "caseStudyScore", 0 },
            { "hasCaseStudy", hasCaseStudy },
            { "caseStudyAnswers", caseStudyAnswers },
            { "caseStudyAnswerCount", caseStudyAnswers.Count },
            { "status", hasCaseStudy ? "pending" : "graded" },
            { "submittedAt", Timestamp.GetCurrentTimestamp() },
            { "answers", answers },
            { "defaultTopicTag", quizDefaultTopicTag ?? "" },
            { "defaultCustomTopic", quizDefaultCustomTopic ?? "" }
        };

        if (timedQuiz)
            submissionData["remainingTimeSeconds"] = remainingTimeSeconds;

        if (deadlineLocal.HasValue)
            submissionData["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

        var submissionTask = GetSubmissionRef().SetAsync(submissionData);
        yield return new WaitUntil(() => submissionTask.IsCompleted);

        if (submissionTask.IsFaulted || submissionTask.IsCanceled)
        {
            Debug.LogError("Failed to save submission: " + submissionTask.Exception);
            if (statusText != null)
                statusText.text = "Final submission failed. Please try again.";
            yield break;
        }

        if (hasFirestoreAttempt)
        {
            Dictionary<string, object> attemptUpdate = new Dictionary<string, object>
            {
                { "status", "submitted" },
                { "submittedAt", Timestamp.GetCurrentTimestamp() },
                { "updatedAt", Timestamp.GetCurrentTimestamp() }
            };

            if (timedQuiz)
                attemptUpdate["remainingTimeSeconds"] = remainingTimeSeconds;

            if (deadlineLocal.HasValue)
                attemptUpdate["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

            var attemptTask = GetAttemptRef().SetAsync(attemptUpdate, SetOptions.MergeAll);
            yield return new WaitUntil(() => attemptTask.IsCompleted);

            if (attemptTask.IsFaulted || attemptTask.IsCanceled)
                Debug.LogWarning("Submission saved, but attempt status update failed: " + attemptTask.Exception);
        }

        SceneManager.LoadScene(reviewQuizSceneName);
    }

    private void SaveWeakTopicFromQuiz()
    {
        Dictionary<string, int> wrongTopicCounts = new Dictionary<string, int>();

        for (int i = 0; i < sampleQuestions.Length; i++)
        {
            QuizQuestion q = sampleQuestions[i];
            string userAnswer = selectedAnswers[i] ?? "";

            if (q.quizType == QuizType.CaseStudy)
                continue;

            bool isCorrect = IsAnswerCorrect(q, userAnswer);
            if (isCorrect)
                continue;

            string displayTopic = GetEffectiveDisplayTopic(q);
            if (string.IsNullOrWhiteSpace(displayTopic))
                continue;

            if (!wrongTopicCounts.ContainsKey(displayTopic))
                wrongTopicCounts[displayTopic] = 0;

            wrongTopicCounts[displayTopic]++;
        }

        if (wrongTopicCounts.Count == 0)
        {
            PlayerPrefs.DeleteKey(WeakTopicTextKey);
            PlayerPrefs.DeleteKey(WeakTopicSourceKey);
            PlayerPrefs.DeleteKey(WeakTopicQuizIdKey);
            PlayerPrefs.DeleteKey(WeakTopicQuizTitleKey);
            PlayerPrefs.Save();
            return;
        }

        string weakestTopic = wrongTopicCounts
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Key)
            .First()
            .Key;

        PlayerPrefs.SetString(WeakTopicTextKey, weakestTopic);
        PlayerPrefs.SetString(WeakTopicSourceKey, "quiz");
        PlayerPrefs.SetString(WeakTopicQuizIdKey, currentQuizId ?? "");
        PlayerPrefs.SetString(WeakTopicQuizTitleKey, currentQuizTitle ?? "");
        PlayerPrefs.Save();
    }

    private string GetEffectiveDisplayTopic(QuizQuestion question)
    {
        if (question == null)
            return GetDisplayTopicFromRaw(quizDefaultTopicTag, quizDefaultCustomTopic);

        if (!string.IsNullOrWhiteSpace(question.topicTag))
            return GetDisplayTopicFromRaw(question.topicTag, question.customTopic);

        return GetDisplayTopicFromRaw(quizDefaultTopicTag, quizDefaultCustomTopic);
    }

    private string GetDisplayTopicFromRaw(string topicTag, string customTopic)
    {
        topicTag = (topicTag ?? "").Trim();
        customTopic = (customTopic ?? "").Trim();

        if (string.IsNullOrWhiteSpace(topicTag))
            return "";

        if (string.Equals(topicTag, "Other", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(customTopic))
                return customTopic;

            return "Custom Topic";
        }

        switch (topicTag)
        {
            case "BloodSupply":
                return "Blood Supply";
            case "SignsAndSymptoms":
                return "Signs and Symptoms";
            case "ClinicalSignificance":
                return "Clinical Significance";
            default:
                return topicTag;
        }
    }

    private string GetStudentNameFallback(string email)
    {
        string cachedName = PlayerPrefs.GetString("student_name", "");
        if (!string.IsNullOrEmpty(cachedName))
            return cachedName;

        if (!string.IsNullOrEmpty(email))
        {
            int atIndex = email.IndexOf("@");
            if (atIndex > 0)
                return email.Substring(0, atIndex);

            return email;
        }

        return "Student";
    }

    private void SaveReviewData()
    {
        ReviewItemList wrongItems = new ReviewItemList();
        bool hasCaseStudy = false;

        for (int i = 0; i < sampleQuestions.Length; i++)
        {
            QuizQuestion q = sampleQuestions[i];
            string userAnswer = selectedAnswers[i] ?? "";

            if (q.quizType == QuizType.CaseStudy)
            {
                if (!string.IsNullOrEmpty(userAnswer))
                    hasCaseStudy = true;
                continue;
            }

            if (!IsAnswerCorrect(q, userAnswer))
            {
                wrongItems.items.Add(new ReviewItem
                {
                    questionNumber = i + 1,
                    questionText = q.questionText,
                    userAnswer = string.IsNullOrEmpty(userAnswer) ? "No answer" : userAnswer,
                    correctAnswer = GetDisplayAnswer(q.correctAnswer, q.quizType),
                    quizType = GetQuizTypeLabel(q.quizType)
                });
            }
        }

        string json = JsonUtility.ToJson(wrongItems);

        PlayerPrefs.SetString(ReviewWrongAnswersKey, json);
        PlayerPrefs.SetString(ReviewQuizTitleKey, currentQuizTitle);
        PlayerPrefs.SetString(ReviewQuizIdKey, currentQuizId);
        PlayerPrefs.SetInt(ReviewHasCaseStudyKey, hasCaseStudy ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void SaveQuizCompletionData()
    {
        int totalPossible = 0;
        int autoScore = 0;
        bool hasCaseStudy = false;

        for (int i = 0; i < sampleQuestions.Length; i++)
        {
            QuizQuestion q = sampleQuestions[i];
            string userAnswer = selectedAnswers[i] ?? "";
            int points = Mathf.Max(1, q.points);

            totalPossible += points;

            if (q.quizType == QuizType.CaseStudy)
            {
                if (!string.IsNullOrEmpty(userAnswer))
                    hasCaseStudy = true;
                continue;
            }

            if (IsAnswerCorrect(q, userAnswer))
                autoScore += points;
        }

        PlayerPrefs.SetInt(ReviewScoreKey, autoScore);
        PlayerPrefs.SetInt(ReviewTotalKey, totalPossible);
        ProgressDataStore.RecordInstructorQuizResult(currentQuizTitle, autoScore, totalPossible);

        string keyPrefix = $"quiz_result_{currentClassId}_{currentQuizId}_";
        PlayerPrefs.SetInt(keyPrefix + "completed", 1);
        PlayerPrefs.SetInt(keyPrefix + "pending", hasCaseStudy ? 1 : 0);
        PlayerPrefs.SetInt(keyPrefix + "score", autoScore);
        PlayerPrefs.SetInt(keyPrefix + "total", totalPossible);

        PlayerPrefs.SetInt("completed_quiz_" + currentQuizId, 1);
        PlayerPrefs.SetString("quiz_score_" + currentQuizId, $"{autoScore}/{totalPossible}");
        PlayerPrefs.SetInt("quiz_pending_case_" + currentQuizId, hasCaseStudy ? 1 : 0);

        PlayerPrefs.Save();
    }

    private bool IsAnswerCorrect(QuizQuestion question, string userAnswer)
    {
        if (question == null || question.quizType == QuizType.CaseStudy)
            return false;

        return NormalizeAnswer(userAnswer) == NormalizeAnswer(question.correctAnswer);
    }

    private string NormalizeAnswer(string value)
    {
        return (value ?? "").Trim().ToLowerInvariant();
    }

    private string GetDisplayAnswer(string value, QuizType type)
    {
        string normalized = NormalizeAnswer(value);

        if (type == QuizType.TrueFalse)
        {
            if (normalized == "true") return "True";
            if (normalized == "false") return "False";
        }

        return value ?? "";
    }

    private void SetAnswerControlsInteractable(bool value)
    {
        if (choice1Btn != null) choice1Btn.interactable = value;
        if (choice2Btn != null) choice2Btn.interactable = value;
        if (choice3Btn != null) choice3Btn.interactable = value;
        if (choice4Btn != null) choice4Btn.interactable = value;
        if (trueBtn != null) trueBtn.interactable = value;
        if (falseBtn != null) falseBtn.interactable = value;
        if (identificationInputField != null) identificationInputField.interactable = value;
        if (essayAnswerInputField != null) essayAnswerInputField.interactable = value;
    }

    private void PreviousQuestion()
    {
        if (timerExpired || deadlineExpired)
            return;

        if (currentQuestionIndex <= 0)
            return;

        currentQuestionIndex--;
        ShowQuestion(currentQuestionIndex);
    }

    private void GoBackToClassQuizScene()
    {
        SceneManager.LoadScene(classQuizSceneName);
    }

    private string GetQuizTypeLabel(QuizType type)
    {
        switch (type)
        {
            case QuizType.MultipleChoice:
                return "Multiple Choice";
            case QuizType.TrueFalse:
                return "True or False";
            case QuizType.Identification:
                return "Identification";
            case QuizType.CaseStudy:
                return "Case Study";
            default:
                return "Quiz";
        }
    }

    private string GetQuizTypeStorageValue(QuizType type)
    {
        switch (type)
        {
            case QuizType.MultipleChoice:
                return "mcq";
            case QuizType.TrueFalse:
                return "truefalse";
            case QuizType.Identification:
                return "identification";
            case QuizType.CaseStudy:
                return "case_study";
            default:
                return "unknown";
        }
    }

    private DocumentReference GetAttemptRef()
    {
        return db.Collection("classes")
            .Document(currentClassId)
            .Collection("quizzes")
            .Document(currentQuizId)
            .Collection("attempts")
            .Document(studentId);
    }

    private DocumentReference GetSubmissionRef()
    {
        return db.Collection("classes")
            .Document(currentClassId)
            .Collection("quizzes")
            .Document(currentQuizId)
            .Collection("submissions")
            .Document(studentId);
    }

    private List<string> ExtractStringList(Dictionary<string, object> data, string key)
    {
        List<string> result = new List<string>();

        if (data == null || !data.ContainsKey(key) || data[key] == null)
            return result;

        if (data[key] is IList rawList)
        {
            foreach (object item in rawList)
            {
                if (item != null)
                    result.Add(item.ToString());
            }
        }

        return result;
    }

    private Dictionary<string, string> ExtractSavedAnswers(Dictionary<string, object> attemptData)
    {
        Dictionary<string, string> result = new Dictionary<string, string>();

        if (attemptData == null || !attemptData.ContainsKey("answers") || attemptData["answers"] == null)
            return result;

        IDictionary<string, object> answersMap = attemptData["answers"] as IDictionary<string, object>;

        if (answersMap == null)
            return result;

        foreach (var pair in answersMap)
        {
            IDictionary<string, object> answerDict = pair.Value as IDictionary<string, object>;

            if (answerDict == null)
                continue;

            string questionId = "";

            if (answerDict.ContainsKey("questionId") && answerDict["questionId"] != null)
                questionId = answerDict["questionId"].ToString();

            string userAnswer = "";

            if (answerDict.ContainsKey("userAnswer") && answerDict["userAnswer"] != null)
                userAnswer = answerDict["userAnswer"].ToString();
            else if (answerDict.ContainsKey("answer") && answerDict["answer"] != null)
                userAnswer = answerDict["answer"].ToString();
            else if (answerDict.ContainsKey("studentAnswer") && answerDict["studentAnswer"] != null)
                userAnswer = answerDict["studentAnswer"].ToString();

            if (string.IsNullOrWhiteSpace(questionId))
                questionId = pair.Key;

            if (!string.IsNullOrWhiteSpace(questionId))
                result[questionId] = userAnswer;
        }

        Debug.Log($"[TakeQuizController] Loaded saved answers count: {result.Count}");

        return result;
    }

    private List<string> ShuffleQuestionIds(List<string> source, string seedSource)
    {
        List<string> result = new List<string>(source);
        int seed = string.IsNullOrEmpty(seedSource) ? Environment.TickCount : seedSource.GetHashCode();
        System.Random random = new System.Random(seed);

        for (int i = result.Count - 1; i > 0; i--)
        {
            int j = random.Next(0, i + 1);
            string temp = result[i];
            result[i] = result[j];
            result[j] = temp;
        }

        return result;
    }

    private List<QuizQuestion> OrderQuestionsBySavedOrder(List<QuizQuestion> questions, List<string> order)
    {
        Dictionary<string, QuizQuestion> byId = questions
            .Where(q => q != null && !string.IsNullOrEmpty(q.questionId))
            .ToDictionary(q => q.questionId, q => q);

        List<QuizQuestion> ordered = new List<QuizQuestion>();

        foreach (string id in order)
        {
            if (byId.TryGetValue(id, out QuizQuestion q))
                ordered.Add(q);
        }

        foreach (QuizQuestion q in questions)
        {
            if (q != null && !ordered.Contains(q))
                ordered.Add(q);
        }

        return ordered;
    }

    private Dictionary<string, object> BuildAttemptAnswerData(QuizQuestion q, int questionIndex, string userAnswer)
    {
        bool isCorrect = q.quizType != QuizType.CaseStudy && IsAnswerCorrect(q, userAnswer);
        int points = Mathf.Max(1, q.points);

        return new Dictionary<string, object>
        {
            { "questionId", q.questionId ?? "" },
            { "questionIndex", questionIndex },
            { "questionText", q.questionText ?? "" },
            { "quizType", GetQuizTypeStorageValue(q.quizType) },
            { "userAnswer", userAnswer ?? "" },
            { "correctAnswer", q.correctAnswer ?? "" },
            { "isCorrect", isCorrect },
            { "points", points },
            { "awardedPoints", isCorrect ? points : 0 },
            { "locked", true },
            { "submittedAt", Timestamp.GetCurrentTimestamp() },
            { "topicTag", q.topicTag ?? "" },
            { "customTopic", q.customTopic ?? "" },
            { "displayTopic", GetEffectiveDisplayTopic(q) },
            { "caseTitle", q.caseTitle ?? "" },
            { "caseDescription", q.caseDescription ?? "" }
        };
    }

    private string SanitizeFirestoreMapKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "unknown_question";

        return key.Replace(".", "_").Replace("/", "_");
    }

    private List<string> GetChoices(QuizQuestion q)
    {
        List<string> choices = new List<string>();
        if (!string.IsNullOrEmpty(q.choiceA)) choices.Add(q.choiceA);
        if (!string.IsNullOrEmpty(q.choiceB)) choices.Add(q.choiceB);
        if (!string.IsNullOrEmpty(q.choiceC)) choices.Add(q.choiceC);
        if (!string.IsNullOrEmpty(q.choiceD)) choices.Add(q.choiceD);
        return choices;
    }

    private int LetterToIndex(string letter)
    {
        switch ((letter ?? "").Trim().ToUpperInvariant())
        {
            case "A": return 0;
            case "B": return 1;
            case "C": return 2;
            case "D": return 3;
            default: return -1;
        }
    }

    private float ParseTimeToSeconds(string timeText)
    {
        if (string.IsNullOrWhiteSpace(timeText))
            return 0f;

        string[] parts = timeText.Split(':');
        if (parts.Length != 2)
            return 0f;

        int minutes = 0;
        int seconds = 0;

        int.TryParse(parts[0], out minutes);
        int.TryParse(parts[1], out seconds);

        return (minutes * 60f) + seconds;
    }

    private void UpdateTimerUI()
    {
        if (timerText == null)
            return;

        if (!timedQuiz)
        {
            timerText.text = "";
            return;
        }

        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingTimeSeconds));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    private void StartQuizTimer()
    {
        StopQuizTimer();

        if (!timedQuiz || timerExpired || deadlineExpired)
            return;

        timerCoroutine = StartCoroutine(RunQuizTimer());
    }

    private void StopQuizTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
    }

    private IEnumerator RunQuizTimer()
    {
        while (!timerExpired && !deadlineExpired && remainingTimeSeconds > 0f)
        {
            UpdateTimerUI();
            yield return new WaitForSeconds(1f);
            remainingTimeSeconds -= 1f;
            timerDirty = true;
        }

        remainingTimeSeconds = Mathf.Max(0f, remainingTimeSeconds);
        UpdateTimerUI();

        if (!timerExpired && !deadlineExpired && remainingTimeSeconds <= 0f)
            OnTimerExpired();
    }

    private void PauseAndSaveTimer()
    {
        if ((!timedQuiz && !deadlineLocal.HasValue) || timerExpired || deadlineExpired)
            return;

        StopQuizTimer();

        if (remainingTimeSeconds < 0f)
            remainingTimeSeconds = 0f;

        UpdateTimerUI();

        if (hasFirestoreAttempt && !isSavingAnswer && !isQuittingOrClosing)
            StartCoroutine(SaveRemainingTimeCoroutine());

        if (hasFirestoreAttempt && isQuittingOrClosing)
        {
            Dictionary<string, object> update = new Dictionary<string, object>
            {
                { "updatedAt", Timestamp.GetCurrentTimestamp() },
                { "status", "in_progress" }
            };

            if (timedQuiz)
                update["remainingTimeSeconds"] = remainingTimeSeconds;

            if (deadlineLocal.HasValue)
                update["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

            GetAttemptRef().SetAsync(update, SetOptions.MergeAll);
        }
    }

    private void ResumeTimerIfNeeded()
    {
        if (deadlineExpired || timerExpired)
            return;

        if (deadlineLocal.HasValue && DateTime.Now > deadlineLocal.Value)
        {
            OnDeadlineExpired();
            return;
        }

        if (timedQuiz)
        {
            if (remainingTimeSeconds <= 0f)
            {
                OnTimerExpired();
                return;
            }

            if (timerCoroutine == null)
                StartQuizTimer();
        }

        if (deadlineLocal.HasValue && deadlineCoroutine == null)
            StartDeadlineWatcher();
    }

    private IEnumerator SaveRemainingTimeCoroutine()
    {
        if (!timerDirty && !deadlineDirty)
            yield break;

        timerDirty = false;
        deadlineDirty = false;

        Dictionary<string, object> update = new Dictionary<string, object>
        {
            { "updatedAt", Timestamp.GetCurrentTimestamp() },
            { "status", "in_progress" }
        };

        if (timedQuiz)
            update["remainingTimeSeconds"] = remainingTimeSeconds;

        if (deadlineLocal.HasValue)
            update["deadlineAt"] = Timestamp.FromDateTime(deadlineLocal.Value.ToUniversalTime());

        var task = GetAttemptRef().SetAsync(update, SetOptions.MergeAll);
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsFaulted || task.IsCanceled)
            Debug.LogWarning("Failed to save remaining timer/deadline state: " + task.Exception);
    }

    private void StartDeadlineWatcher()
    {
        StopDeadlineWatcher();

        if (!deadlineLocal.HasValue || deadlineExpired)
            return;

        deadlineCoroutine = StartCoroutine(RunDeadlineWatcher());
    }

    private void StopDeadlineWatcher()
    {
        if (deadlineCoroutine != null)
        {
            StopCoroutine(deadlineCoroutine);
            deadlineCoroutine = null;
        }
    }

    private IEnumerator RunDeadlineWatcher()
    {
        while (!deadlineExpired && deadlineLocal.HasValue)
        {
            if (DateTime.Now > deadlineLocal.Value)
            {
                OnDeadlineExpired();
                yield break;
            }

            yield return new WaitForSeconds(1f);
        }
    }

    private void OnTimerExpired()
    {
        if (timerExpired || deadlineExpired)
            return;

        timerExpired = true;
        remainingTimeSeconds = 0f;
        UpdateTimerUI();
        StopQuizTimer();
        StopDeadlineWatcher();

        SetAnswerControlsInteractable(false);

        if (submitBtn != null)
            submitBtn.interactable = false;

        if (previousBtn != null)
            previousBtn.interactable = false;

        if (statusText != null)
            statusText.text = "Time is up. Submitting quiz...";

        FinishQuizAndOpenReview();
    }

    private void OnDeadlineExpired()
    {
        if (deadlineExpired)
            return;

        deadlineExpired = true;
        deadlineDirty = true;

        StopQuizTimer();
        StopDeadlineWatcher();

        SetAnswerControlsInteractable(false);

        if (submitBtn != null)
            submitBtn.interactable = false;

        if (previousBtn != null)
            previousBtn.interactable = false;

        if (statusText != null)
            statusText.text = "Deadline reached. Submitting quiz...";

        FinishQuizAndOpenReview();
    }

    private void PrepareSampleDataIfEmpty()
    {
        if (sampleQuestions != null && sampleQuestions.Length > 0)
            return;

        sampleQuestions = new QuizQuestion[4];

        sampleQuestions[0] = new QuizQuestion
        {
            questionId = "sample_001",
            quizType = QuizType.MultipleChoice,
            questionText = "Which organ is responsible for pumping blood throughout the body?",
            choiceA = "Heart",
            choiceB = "Lungs",
            choiceC = "Liver",
            choiceD = "Kidney",
            correctAnswer = "Heart",
            correctChoiceIndex = 0,
            points = 1
        };

        sampleQuestions[1] = new QuizQuestion
        {
            questionId = "sample_002",
            quizType = QuizType.TrueFalse,
            questionText = "The liver is part of the digestive system.",
            correctAnswer = "True",
            points = 1
        };

        sampleQuestions[2] = new QuizQuestion
        {
            questionId = "sample_003",
            quizType = QuizType.Identification,
            questionText = "What bone is known as the collarbone?",
            correctAnswer = "Clavicle",
            points = 1
        };

        sampleQuestions[3] = new QuizQuestion
        {
            questionId = "sample_004",
            quizType = QuizType.CaseStudy,
            caseTitle = "Case Study",
            questionText = "Based on the scenario, what is the most likely cause of the patient’s condition? Explain your answer.",
            caseDescription = "A 54-year-old patient arrives at the clinic complaining of persistent chest pain, shortness of breath, and unusual fatigue after mild physical activity. The physician suspects a disorder affecting blood circulation.",
            points = 5
        };
    }
}