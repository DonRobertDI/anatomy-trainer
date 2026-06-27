using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class QuizSceneController : MonoBehaviour
{
    [Header("Database")]
    [SerializeField] private QuizDatabaseSO quizDatabase;

    [Header("Views")]
    [SerializeField] private GameObject quizSetupView;
    [SerializeField] private GameObject quizQuestionView;
    [SerializeField] private GameObject quizResultView;

    [Header("Setup View - Mode Cards")]
    [SerializeField] private Button modeCardMCQ;
    [SerializeField] private Button modeCardTF;
    [SerializeField] private Image modeCardMCQBg;
    [SerializeField] private Image modeCardTFBg;
    [SerializeField] private Color modeNormalColor = Color.white;
    [SerializeField] private Color modeSelectedColor = new Color(0.90f, 0.91f, 1f, 1f);

    [Header("Setup View - Filters")]
    [SerializeField] private TMP_Dropdown organDropdown;

    [Header("Setup View - Question Chips")]
    [SerializeField] private Button chip3Button;
    [SerializeField] private Button chip5Button;
    [SerializeField] private Button chip10Button;
    [SerializeField] private Image chip3Bg;
    [SerializeField] private Image chip5Bg;
    [SerializeField] private Image chip10Bg;
    [SerializeField] private Color chipNormalColor = Color.white;
    [SerializeField] private Color chipSelectedColor = new Color(0.10f, 0.15f, 0.30f, 1f);

    [Header("Setup View - Timed")]
    [SerializeField] private Toggle timedToggle;
    [SerializeField] private GameObject timerField;
    [SerializeField] private TMP_Dropdown timerDropdown;

    [Header("Setup View - Start")]
    [SerializeField] private Button startQuizButton;

    [Header("Question View")]
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private Transform answerListParent;
    [SerializeField] private QuizAnswerItemUI answerItemPrefab;

    [SerializeField] private GameObject resultCard;
    [SerializeField] private Image resultCardBg;
    [SerializeField] private TMP_Text resultText;

    [SerializeField] private Button rationaleToggleButton;
    [SerializeField] private TMP_Text rationaleToggleText;
    [SerializeField] private GameObject rationaleWrapper;
    [SerializeField] private TMP_Text rationaleText;

    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonText;

    [SerializeField] private Color correctResultColor = new Color(0.88f, 1f, 0.90f, 1f);
    [SerializeField] private Color incorrectResultColor = new Color(1f, 0.90f, 0.90f, 1f);

    [SerializeField] private TMP_Text timerCountdownText;

    [Header("Result View")]
    [SerializeField] private TMP_Text percentValueText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text evaluationText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text selectedOrganText;
    [SerializeField] private TMP_Text quizModeText;
    [SerializeField] private Transform wrongAnswerPanelParent;
    [SerializeField] private WrongAnswerCardUI wrongAnswerCardPrefab;
    [SerializeField] private Button newQuizButton;
    [SerializeField] private Button backToStudyButton;
    [SerializeField] private string studySceneName = "DashboardScene";

    private readonly List<QuizQuestion> _filteredQuestions = new List<QuizQuestion>();
    private readonly List<QuizQuestion> _sessionQuestions = new List<QuizQuestion>();
    private readonly List<QuizAnswerItemUI> _spawnedAnswerItems = new List<QuizAnswerItemUI>();
    private readonly List<WrongAnswerRecord> _wrongAnswers = new List<WrongAnswerRecord>();

    private QuizMode _selectedMode = QuizMode.MCQ;
    private int _selectedQuestionCount = 3;

    private int _currentQuestionIndex;
    private int _score;
    private int _selectedAnswerIndex = -1;
    private bool _answered;
    private bool _showingRationale;

    private float _remainingTime;
    private float _elapsedTime;
    private float _timeSpent;
    private bool _timedQuiz;
    private bool _quizRunning;

    private class WrongAnswerRecord
    {
        public string question;
        public string myAnswer;
        public string correctAnswer;
        public string rationale;
    }

    private void Start()
    {
        SetupInitialUI();
        HookEvents();
        PopulateDropdowns();
        ApplySavedSettings();
        ApplyQuizContextPreselection();
        ShowSetupView();
    }

    private void ApplySavedSettings()
    {
        int questions = SettingsStore.GetDefaultQuestionCount();
        SelectQuestionCount(NormalizeQuestionCount(questions));
    }

    private int NormalizeQuestionCount(int count)
    {
        if (count <= 3) return 3;
        if (count <= 5) return 5;
        return 10;
    }

    private void Update()
    {
        if (!_quizRunning)
            return;

        _elapsedTime += Time.deltaTime;

        if (_timedQuiz)
        {
            _remainingTime -= Time.deltaTime;

            if (_remainingTime < 0f)
                _remainingTime = 0f;

            if (timerCountdownText)
                timerCountdownText.text = "Time Left: " + FormatTime(_remainingTime);

            if (_remainingTime <= 0f)
            {
                _timeSpent = _elapsedTime;
                FinishQuiz();
            }
        }
    }

    private void SetupInitialUI()
    {
        SelectMode(QuizMode.MCQ);
        SelectQuestionCount(3);

        if (timedToggle)
        {
            timedToggle.isOn = false;
            OnTimedToggleChanged(false);
        }

        if (resultCard) resultCard.SetActive(false);
        if (resultText) resultText.text = "";

        if (rationaleToggleButton) rationaleToggleButton.gameObject.SetActive(false);
        if (rationaleWrapper) rationaleWrapper.SetActive(false);
        if (rationaleToggleText) rationaleToggleText.text = "Show Rationale";

        if (timerCountdownText)
            timerCountdownText.gameObject.SetActive(false);
    }

    private void HookEvents()
    {
        if (modeCardMCQ) modeCardMCQ.onClick.AddListener(() => SelectMode(QuizMode.MCQ));
        if (modeCardTF) modeCardTF.onClick.AddListener(() => SelectMode(QuizMode.TrueFalse));

        if (chip3Button) chip3Button.onClick.AddListener(() => SelectQuestionCount(3));
        if (chip5Button) chip5Button.onClick.AddListener(() => SelectQuestionCount(5));
        if (chip10Button) chip10Button.onClick.AddListener(() => SelectQuestionCount(10));

        if (timedToggle) timedToggle.onValueChanged.AddListener(OnTimedToggleChanged);

        if (startQuizButton) startQuizButton.onClick.AddListener(StartQuiz);
        if (rationaleToggleButton) rationaleToggleButton.onClick.AddListener(ToggleRationale);
        if (nextButton) nextButton.onClick.AddListener(OnNextPressed);

        if (newQuizButton) newQuizButton.onClick.AddListener(ShowSetupView);
        if (backToStudyButton) backToStudyButton.onClick.AddListener(BackToStudy);
    }

    private void PopulateDropdowns()
    {
        if (organDropdown)
        {
            organDropdown.ClearOptions();

            var organs = new List<string> { "All Organs" };
            HashSet<string> uniqueOrgans = new HashSet<string>();

            if (quizDatabase != null && quizDatabase.questions != null)
            {
                foreach (var q in quizDatabase.questions)
                {
                    if (!string.IsNullOrWhiteSpace(q.organ) && uniqueOrgans.Add(q.organ))
                        organs.Add(q.organ);
                }
            }

            organDropdown.AddOptions(organs);
        }

        if (timerDropdown)
        {
            timerDropdown.ClearOptions();
            timerDropdown.AddOptions(new List<string>
            {
                "5 min",
                "10 min",
                "15 min"
            });
        }
    }

    private void ApplyQuizContextPreselection()
    {
        if (!QuizContext.OpenWithPreselectedOrgan)
            return;

        if (organDropdown == null)
        {
            QuizContext.OpenWithPreselectedOrgan = false;
            return;
        }

        string selectedOrganId = QuizContext.SelectedOrganId;
        if (string.IsNullOrEmpty(selectedOrganId))
        {
            QuizContext.OpenWithPreselectedOrgan = false;
            return;
        }

        string organDisplayName = GetDisplayNameForOrganId(selectedOrganId);
        if (string.IsNullOrEmpty(organDisplayName))
        {
            QuizContext.OpenWithPreselectedOrgan = false;
            return;
        }

        for (int i = 0; i < organDropdown.options.Count; i++)
        {
            if (string.Equals(organDropdown.options[i].text, organDisplayName, System.StringComparison.OrdinalIgnoreCase))
            {
                organDropdown.value = i;
                organDropdown.RefreshShownValue();
                break;
            }
        }

        QuizContext.OpenWithPreselectedOrgan = false;
    }

    private string GetDisplayNameForOrganId(string organId)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return "";

        switch (organId.Trim().ToLowerInvariant())
        {
            case "heart": return "Heart";
            case "lungs": return "Lungs";
            case "kidney": return "Kidney";
            case "liver": return "Liver";
            case "stomach": return "Stomach";
            case "intestines":
            case "intestine": return "Intestines";
            case "pancreas": return "Pancreas";
            case "general": return "General";
            default: return organId;
        }
    }

    private string GetOrganIdFromDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return "";

        switch (displayName.Trim().ToLowerInvariant())
        {
            case "heart": return "heart";
            case "lungs": return "lungs";
            case "kidney": return "kidney";
            case "liver": return "liver";
            case "stomach": return "stomach";
            case "intestines":
            case "intestine": return "intestine";
            case "pancreas": return "pancreas";
            case "general": return "general";
            default: return displayName.Trim().ToLowerInvariant();
        }
    }

    private void ShowSetupView()
    {
        _quizRunning = false;

        if (quizSetupView) quizSetupView.SetActive(true);
        if (quizQuestionView) quizQuestionView.SetActive(false);
        if (quizResultView) quizResultView.SetActive(false);

        if (timerCountdownText)
            timerCountdownText.gameObject.SetActive(false);

        ClearResultCards();
        ClearAnswerItems();
    }

    private void ShowQuestionView()
    {
        if (quizSetupView) quizSetupView.SetActive(false);
        if (quizQuestionView) quizQuestionView.SetActive(true);
        if (quizResultView) quizResultView.SetActive(false);
    }

    private void ShowResultView()
    {
        if (quizSetupView) quizSetupView.SetActive(false);
        if (quizQuestionView) quizQuestionView.SetActive(false);
        if (quizResultView) quizResultView.SetActive(true);
    }

    private void SelectMode(QuizMode mode)
    {
        _selectedMode = mode;

        if (modeCardMCQBg) modeCardMCQBg.color = mode == QuizMode.MCQ ? modeSelectedColor : modeNormalColor;
        if (modeCardTFBg) modeCardTFBg.color = mode == QuizMode.TrueFalse ? modeSelectedColor : modeNormalColor;
    }

    private void SelectQuestionCount(int count)
    {
        _selectedQuestionCount = count;
        Debug.Log("QUIZ selected question count = " + _selectedQuestionCount);

        if (chip3Bg) chip3Bg.color = count == 3 ? chipSelectedColor : chipNormalColor;
        if (chip5Bg) chip5Bg.color = count == 5 ? chipSelectedColor : chipNormalColor;
        if (chip10Bg) chip10Bg.color = count == 10 ? chipSelectedColor : chipNormalColor;
    }

    private void OnTimedToggleChanged(bool isOn)
    {
        _timedQuiz = isOn;

        if (timerField)
            timerField.SetActive(isOn);

        Canvas.ForceUpdateCanvases();

        RectTransform timerRt = timerField ? timerField.transform as RectTransform : null;
        if (timerRt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(timerRt);

        RectTransform thisRt = transform as RectTransform;
        if (thisRt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(thisRt);
    }

    private void StartQuiz()
    {
        if (quizDatabase == null || quizDatabase.questions == null || quizDatabase.questions.Count == 0)
        {
            Debug.LogWarning("Quiz database is empty.");
            return;
        }

        List<QuizQuestion> matches = GetMatchingQuestions();

        if (matches.Count == 0)
        {
            Debug.LogWarning("No questions matched the selected filters.");
            return;
        }

        if (matches.Count < _selectedQuestionCount)
        {
            Debug.LogWarning($"Only {matches.Count} questions are available for this filter.");
        }

        BuildQuestionSession();

        _currentQuestionIndex = 0;
        _score = 0;
        _wrongAnswers.Clear();
        _selectedAnswerIndex = -1;
        _answered = false;
        _showingRationale = false;

        _elapsedTime = 0f;
        _timeSpent = 0f;
        _quizRunning = true;

        _timedQuiz = timedToggle != null && timedToggle.isOn;
        _remainingTime = _timedQuiz ? GetTimerSecondsFromDropdown() : 0f;

        if (timerCountdownText)
        {
            timerCountdownText.gameObject.SetActive(_timedQuiz);
            if (_timedQuiz)
                timerCountdownText.text = "Time Left: " + FormatTime(_remainingTime);
        }

        ShowQuestionView();
        LoadQuestion();
        Debug.Log("START QUIZ using count = " + _selectedQuestionCount);
    }

    private void BuildQuestionSession()
    {
        _filteredQuestions.Clear();
        _sessionQuestions.Clear();

        _filteredQuestions.AddRange(GetMatchingQuestions());

        Shuffle(_filteredQuestions);

        int countToTake = Mathf.Min(_selectedQuestionCount, _filteredQuestions.Count);

        for (int i = 0; i < countToTake; i++)
            _sessionQuestions.Add(_filteredQuestions[i]);

        Debug.Log($"Requested: {_selectedQuestionCount} | Available: {_filteredQuestions.Count} | Final Session Count: {_sessionQuestions.Count}");
    }

    private void LoadQuestion()
    {
        if (_currentQuestionIndex < 0 || _currentQuestionIndex >= _sessionQuestions.Count)
            return;

        _selectedAnswerIndex = -1;
        _answered = false;
        _showingRationale = false;

        if (resultCard) resultCard.SetActive(false);
        if (resultText) resultText.text = "";

        if (rationaleToggleButton) rationaleToggleButton.gameObject.SetActive(false);
        if (rationaleWrapper) rationaleWrapper.SetActive(false);
        if (rationaleToggleText) rationaleToggleText.text = "Show Rationale";

        if (nextButtonText)
            nextButtonText.text = _currentQuestionIndex == _sessionQuestions.Count - 1 ? "Finish" : "Next";

        QuizQuestion q = _sessionQuestions[_currentQuestionIndex];

        if (progressText) progressText.text = $"{_currentQuestionIndex + 1} / {_sessionQuestions.Count}";
        if (questionText) questionText.text = q.questionText;
        if (rationaleText) rationaleText.text = q.rationale;

        if (timerCountdownText)
        {
            timerCountdownText.gameObject.SetActive(_timedQuiz);
            if (_timedQuiz)
                timerCountdownText.text = "Time Left: " + FormatTime(_remainingTime);
        }

        ClearAnswerItems();

        for (int i = 0; i < q.choices.Count; i++)
        {
            QuizAnswerItemUI item = Instantiate(answerItemPrefab, answerListParent);
            item.Setup(i, q.choices[i], OnAnswerSelected);
            _spawnedAnswerItems.Add(item);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(answerListParent as RectTransform);
    }

    private void OnAnswerSelected(int index)
    {
        if (_answered) return;

        _selectedAnswerIndex = index;
        _answered = true;

        QuizQuestion q = _sessionQuestions[_currentQuestionIndex];
        bool isCorrect = index == q.correctAnswerIndex;

        for (int i = 0; i < _spawnedAnswerItems.Count; i++)
        {
            if (i == q.correctAnswerIndex)
                _spawnedAnswerItems[i].SetCorrect();
            else if (i == index && !isCorrect)
                _spawnedAnswerItems[i].SetWrong();
            else
                _spawnedAnswerItems[i].SetDisabled();
        }

        if (resultCard) resultCard.SetActive(true);
        if (rationaleToggleButton) rationaleToggleButton.gameObject.SetActive(true);
        if (rationaleWrapper) rationaleWrapper.SetActive(false);
        if (rationaleToggleText) rationaleToggleText.text = "Show Rationale";

        if (isCorrect)
        {
            _score++;
            if (resultText) resultText.text = "Correct";
            if (resultCardBg) resultCardBg.color = correctResultColor;
        }
        else
        {
            if (resultText) resultText.text = "Incorrect";
            if (resultCardBg) resultCardBg.color = incorrectResultColor;

            string myAnswer = index >= 0 && index < q.choices.Count ? q.choices[index] : "-";
            string correctAnswer = q.choices[q.correctAnswerIndex];

            _wrongAnswers.Add(new WrongAnswerRecord
            {
                question = q.questionText,
                myAnswer = myAnswer,
                correctAnswer = correctAnswer,
                rationale = q.rationale
            });
        }
    }

    private void ToggleRationale()
    {
        if (!_answered) return;

        _showingRationale = !_showingRationale;

        if (rationaleWrapper) rationaleWrapper.SetActive(_showingRationale);
        if (rationaleToggleText)
            rationaleToggleText.text = _showingRationale ? "Hide Rationale" : "Show Rationale";

        RectTransform rt = transform as RectTransform;
        if (rt != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
    }

    private void OnNextPressed()
    {
        if (!_answered) return;

        if (_currentQuestionIndex >= _sessionQuestions.Count - 1)
        {
            FinishQuiz();
            return;
        }

        _currentQuestionIndex++;
        LoadQuestion();
    }

    private void FinishQuiz()
    {
        if (!_quizRunning)
            return;

        _quizRunning = false;
        _timeSpent = _elapsedTime;

        SaveProgressResult();
        PopulateResultView();
        ShowResultView();
    }

    private void SaveProgressResult()
    {
        string selectedOrgan = organDropdown ? organDropdown.options[organDropdown.value].text : "All Organs";

        string organId = GetOrganIdFromDisplayName(selectedOrgan);
        string organName = selectedOrgan;

        if (selectedOrgan == "All Organs")
        {
            organId = "all";
            organName = "All Organs";
        }

        ProgressDataStore.RecordQuizResult(
            organId,
            organName,
            GetModeText(_selectedMode),
            "Mixed",
            _score,
            _sessionQuestions.Count
        );
    }

    private void PopulateResultView()
    {
        int total = _sessionQuestions.Count;
        float percent = total > 0 ? (_score / (float)total) * 100f : 0f;

        if (percentValueText) percentValueText.text = $"{Mathf.RoundToInt(percent)}%";
        if (scoreText) scoreText.text = $"{_score} / {total}";
        if (evaluationText) evaluationText.text = GetEvaluationText(percent);
        if (timeText) timeText.text = FormatTime(_timeSpent);

        if (organDropdown && selectedOrganText)
            selectedOrganText.text = organDropdown.options[organDropdown.value].text;

        if (quizModeText)
            quizModeText.text = GetModeText(_selectedMode);

        ClearResultCards();

        foreach (var wrong in _wrongAnswers)
        {
            WrongAnswerCardUI card = Instantiate(wrongAnswerCardPrefab, wrongAnswerPanelParent);
            card.Setup(
                wrong.question,
                wrong.myAnswer,
                wrong.correctAnswer,
                wrong.rationale
            );
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(wrongAnswerPanelParent as RectTransform);
    }

    private void ClearAnswerItems()
    {
        foreach (var item in _spawnedAnswerItems)
        {
            if (item != null) Destroy(item.gameObject);
        }
        _spawnedAnswerItems.Clear();
    }

    private void ClearResultCards()
    {
        if (wrongAnswerPanelParent == null) return;

        for (int i = wrongAnswerPanelParent.childCount - 1; i >= 0; i--)
        {
            Destroy(wrongAnswerPanelParent.GetChild(i).gameObject);
        }
    }

    private float GetTimerSecondsFromDropdown()
    {
        if (timerDropdown == null) return 300f;

        switch (timerDropdown.value)
        {
            case 0: return 5 * 60f;
            case 1: return 10 * 60f;
            case 2: return 15 * 60f;
            default: return 5 * 60f;
        }
    }

    private string GetEvaluationText(float percent)
    {
        if (percent >= 80f) return "Excellent";
        if (percent >= 60f) return "Good Job";
        if (percent >= 40f) return "Needs Review";
        return "Keep Practicing";
    }

    private string GetModeText(QuizMode mode)
    {
        switch (mode)
        {
            case QuizMode.MCQ: return "MCQ";
            case QuizMode.TrueFalse: return "True / False";
            default: return "Quiz";
        }
    }

    private string FormatTime(float seconds)
    {
        int mins = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{mins}m {secs}s";
    }

    private void BackToStudy()
    {
        if (!string.IsNullOrEmpty(SceneReturnData.PreviousSceneName))
        {
            SceneManager.LoadScene(SceneReturnData.PreviousSceneName);
        }
        else if (!string.IsNullOrEmpty(studySceneName))
        {
            SceneManager.LoadScene(studySceneName);
        }
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rand = UnityEngine.Random.Range(i, list.Count);
            T temp = list[i];
            list[i] = list[rand];
            list[rand] = temp;
        }
    }

    private string NormalizeOrganName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        value = value.Trim().ToLowerInvariant();

        if (value == "intestine")
            return "intestines";

        return value;
    }

    private List<QuizQuestion> GetMatchingQuestions()
    {
        List<QuizQuestion> matches = new List<QuizQuestion>();

        if (quizDatabase == null || quizDatabase.questions == null)
            return matches;

        string selectedOrgan = organDropdown ? organDropdown.options[organDropdown.value].text : "All Organs";
        string normalizedSelectedOrgan = NormalizeOrganName(selectedOrgan);

        foreach (var q in quizDatabase.questions)
        {
            bool organMatch =
                normalizedSelectedOrgan == "all organs" ||
                NormalizeOrganName(q.organ) == normalizedSelectedOrgan;

            bool modeMatch = q.mode == _selectedMode;

            if (organMatch && modeMatch)
                matches.Add(q);
        }

        return matches;
    }
}