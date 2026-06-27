using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ClassQuizSceneUI : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text titleText;
    public TMP_Text classCodeText;
    public Button unenrollButton;
    public TMP_Text statusText;

    [Header("Quiz List")]
    public Transform quizContent;
    public GameObject quizButtonTemplate;
    public TMP_Text emptyText;

    [Header("Confirm Panel")]
    public GameObject leaveClassConfirmPanel;
    public Button cancelLeaveButton;
    public Button confirmLeaveButton;

    [Header("Scene")]
    public string quizSceneName = "QuizScene_new";
    public string takeQuizSceneName = "TakeQuizScene";

    private FirebaseFirestore db;
    private FirebaseAuth auth;

    private string classId;
    private string className;
    private string classCode;
    private string studentId;

    private readonly List<GameObject> spawnedQuizItems = new();

    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;
    }

    private void Start()
    {
        classId = PlayerPrefs.GetString("selected_class_id", "");
        className = PlayerPrefs.GetString("selected_class_name", "No Class");
        classCode = PlayerPrefs.GetString("selected_class_code", "No Code");
        studentId = GetCurrentStudentId();

        Debug.Log($"[ClassQuizSceneUI] Current studentId = {studentId}");
        Debug.Log($"[ClassQuizSceneUI] Current classId = {classId}");

        if (titleText != null)
            titleText.text = className;

        if (classCodeText != null)
            classCodeText.text = classCode;

        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (emptyText != null)
            emptyText.gameObject.SetActive(false);

        if (leaveClassConfirmPanel != null)
            leaveClassConfirmPanel.SetActive(false);

        if (quizButtonTemplate != null)
            quizButtonTemplate.SetActive(false);

        if (unenrollButton != null)
        {
            unenrollButton.onClick.RemoveAllListeners();
            unenrollButton.onClick.AddListener(OpenLeaveClassConfirmPanel);
        }

        if (cancelLeaveButton != null)
        {
            cancelLeaveButton.onClick.RemoveAllListeners();
            cancelLeaveButton.onClick.AddListener(CloseLeaveClassConfirmPanel);
        }

        if (confirmLeaveButton != null)
        {
            confirmLeaveButton.onClick.RemoveAllListeners();
            confirmLeaveButton.onClick.AddListener(UnenrollFromClass);
        }

        if (string.IsNullOrEmpty(classId))
        {
            ShowStatus("No class selected.");
            return;
        }

        StartCoroutine(ValidateEnrollmentAndLoad());
    }

    private string GetCurrentStudentId()
    {
        if (auth != null && auth.CurrentUser != null)
            return auth.CurrentUser.UserId;

        return PlayerPrefs.GetString("student_id", "");
    }

    private string GetCurrentStudentEmail()
    {
        if (auth != null && auth.CurrentUser != null && !string.IsNullOrEmpty(auth.CurrentUser.Email))
            return auth.CurrentUser.Email;

        return PlayerPrefs.GetString("student_email", "");
    }

    public void OpenLeaveClassConfirmPanel()
    {
        if (leaveClassConfirmPanel != null)
            leaveClassConfirmPanel.SetActive(true);
    }

    public void CloseLeaveClassConfirmPanel()
    {
        if (leaveClassConfirmPanel != null)
            leaveClassConfirmPanel.SetActive(false);
    }

    private IEnumerator ValidateEnrollmentAndLoad()
    {
        if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(classId))
        {
            ShowStatus("Missing student or class data.");
            yield break;
        }

        ShowStatus("Checking enrollment...");

        var task = db.Collection("users")
            .Document(studentId)
            .Collection("joinedClasses")
            .Document(classId)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted)
        {
            Debug.LogError("Failed to validate enrollment: " + task.Exception);
            ShowStatus("Failed to verify enrollment.");
            yield break;
        }

        DocumentSnapshot joinedDoc = task.Result;

        if (joinedDoc == null || !joinedDoc.Exists)
        {
            Debug.Log("Enrollment no longer exists. Clearing selected class.");

            PlayerPrefs.DeleteKey("selected_class_id");
            PlayerPrefs.DeleteKey("selected_class_name");
            PlayerPrefs.DeleteKey("selected_class_code");
            PlayerPrefs.Save();

            ShowStatus("You are no longer enrolled in this class.");
            yield return new WaitForSeconds(1.5f);

            SceneManager.LoadScene(quizSceneName);
            yield break;
        }

        LoadPublishedQuizzes();
    }

    public void UnenrollFromClass()
    {
        if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(classId))
        {
            ShowStatus("Missing student or class data.");
            return;
        }

        string studentEmail = GetCurrentStudentEmail().Trim().ToLowerInvariant();
        ShowStatus("Removing class...");

        db.Collection("users")
            .Document(studentId)
            .Collection("joinedClasses")
            .Document(classId)
            .DeleteAsync()
            .ContinueWithOnMainThread(userDeleteTask =>
            {
                if (userDeleteTask.IsCanceled || userDeleteTask.IsFaulted)
                {
                    Debug.LogError("Failed to delete user joinedClasses doc: " + userDeleteTask.Exception);
                    ShowStatus("Failed to leave class.");
                    return;
                }

                db.Collection("classes")
                    .Document(classId)
                    .Collection("students")
                    .GetSnapshotAsync()
                    .ContinueWithOnMainThread(rosterTask =>
                    {
                        if (rosterTask.IsCanceled || rosterTask.IsFaulted)
                        {
                            Debug.LogError("Failed to load class roster: " + rosterTask.Exception);
                            ShowStatus("Failed to update class roster.");
                            return;
                        }

                        QuerySnapshot rosterSnap = rosterTask.Result;
                        List<DocumentReference> docsToDelete = new List<DocumentReference>();

                        foreach (DocumentSnapshot rosterDoc in rosterSnap.Documents)
                        {
                            Dictionary<string, object> data = rosterDoc.ToDictionary();

                            string dataStudentId = data.ContainsKey("studentId")
                                ? data["studentId"]?.ToString()
                                : "";

                            string dataEmail = data.ContainsKey("email")
                                ? data["email"]?.ToString()
                                : "";

                            dataEmail = string.IsNullOrEmpty(dataEmail)
                                ? ""
                                : dataEmail.Trim().ToLowerInvariant();

                            if (dataStudentId == studentId || (!string.IsNullOrEmpty(studentEmail) && dataEmail == studentEmail))
                            {
                                docsToDelete.Add(rosterDoc.Reference);
                            }
                        }

                        if (docsToDelete.Count == 0)
                        {
                            SyncStudentCountAndExit();
                            return;
                        }

                        int remainingDeletes = docsToDelete.Count;
                        bool anyDeleteFailed = false;

                        foreach (DocumentReference docRef in docsToDelete)
                        {
                            docRef.DeleteAsync().ContinueWithOnMainThread(deleteTask =>
                            {
                                if (deleteTask.IsCanceled || deleteTask.IsFaulted)
                                {
                                    anyDeleteFailed = true;
                                    Debug.LogError("Failed to delete roster doc: " + deleteTask.Exception);
                                }

                                remainingDeletes--;

                                if (remainingDeletes <= 0)
                                {
                                    if (anyDeleteFailed)
                                    {
                                        ShowStatus("Partially removed. Please check again.");
                                        return;
                                    }

                                    SyncStudentCountAndExit();
                                }
                            });
                        }
                    });
            });
    }

    private void SyncStudentCountAndExit()
    {
        db.Collection("classes")
            .Document(classId)
            .Collection("students")
            .GetSnapshotAsync()
            .ContinueWithOnMainThread(rosterTask =>
            {
                if (rosterTask.IsCanceled || rosterTask.IsFaulted)
                {
                    Debug.LogError("Failed to reload roster for student count sync: " + rosterTask.Exception);
                    ShowStatus("Left class, but failed to sync count.");
                    return;
                }

                int actualCount = rosterTask.Result.Count;

                db.Collection("classes")
                    .Document(classId)
                    .UpdateAsync("studentCount", actualCount)
                    .ContinueWithOnMainThread(updateTask =>
                    {
                        if (updateTask.IsCanceled || updateTask.IsFaulted)
                        {
                            Debug.LogError("Failed to update studentCount: " + updateTask.Exception);
                            ShowStatus("Left class, but failed to sync count.");
                            return;
                        }

                        PlayerPrefs.DeleteKey("selected_class_id");
                        PlayerPrefs.DeleteKey("selected_class_name");
                        PlayerPrefs.DeleteKey("selected_class_code");
                        PlayerPrefs.Save();

                        SceneManager.LoadScene(quizSceneName);
                    });
            });
    }

    public void LoadPublishedQuizzes()
    {
        StartCoroutine(LoadPublishedQuizzesCoroutine());
    }

    private IEnumerator LoadPublishedQuizzesCoroutine()
    {
        ClearQuizItems();

        if (emptyText != null)
            emptyText.gameObject.SetActive(false);

        ShowStatus("Loading quizzes...");

        // IMPORTANT:
        // Do not add OrderBy here. Sorting is done in Unity to avoid Firestore index errors.
        Query query = db.Collection("classes")
            .Document(classId)
            .Collection("quizzes")
            .WhereEqualTo("status", "published");

        var task = query.GetSnapshotAsync();
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted)
        {
            Debug.LogError("Failed to load quizzes: " + task.Exception);
            ShowStatus("Failed to load quizzes.");
            yield break;
        }

        QuerySnapshot snapshot = task.Result;

        if (snapshot.Count == 0)
        {
            if (statusText != null)
                statusText.gameObject.SetActive(false);

            if (emptyText != null)
            {
                emptyText.text = "No published quizzes yet.";
                emptyText.gameObject.SetActive(true);
            }

            yield break;
        }

        if (statusText != null)
            statusText.gameObject.SetActive(false);

        List<DocumentSnapshot> sortedDocs = new List<DocumentSnapshot>(snapshot.Documents);

        sortedDocs.Sort((a, b) =>
        {
            Dictionary<string, object> dataA = a.ToDictionary();
            Dictionary<string, object> dataB = b.ToDictionary();

            DateTime dateA = GetCreatedAtDate(dataA);
            DateTime dateB = GetCreatedAtDate(dataB);

            int dateCompare = dateA.CompareTo(dateB);
            if (dateCompare != 0)
                return dateCompare;

            string titleA = dataA.ContainsKey("title") ? dataA["title"]?.ToString() : "";
            string titleB = dataB.ContainsKey("title") ? dataB["title"]?.ToString() : "";

            return NaturalCompare(titleA, titleB);
        });

        foreach (DocumentSnapshot doc in sortedDocs)
        {
            Dictionary<string, object> data = doc.ToDictionary();

            string quizId = doc.Id;
            string quizTitle = data.ContainsKey("title") ? data["title"]?.ToString() : "Untitled Quiz";
            string quizDescription = data.ContainsKey("description") ? data["description"]?.ToString() : "";
            bool isTimed = data.ContainsKey("isTimed") && data["isTimed"] is bool b && b;

            int duration = 0;
            int questionCount = 0;

            if (data.ContainsKey("duration"))
                int.TryParse(data["duration"]?.ToString(), out duration);

            if (data.ContainsKey("questionCount"))
                int.TryParse(data["questionCount"]?.ToString(), out questionCount);

            DateTime? deadlineLocal = null;
            if (data.ContainsKey("deadlineAt") && data["deadlineAt"] is Timestamp ts)
                deadlineLocal = ts.ToDateTime().ToLocalTime();

            yield return StartCoroutine(SyncQuizStateFromFirestore(quizId));

            CreateQuizItem(quizId, quizTitle, quizDescription, isTimed, duration, questionCount, deadlineLocal);
        }
    }

    private DateTime GetCreatedAtDate(Dictionary<string, object> data)
    {
        if (data == null)
            return DateTime.MaxValue;

        if (data.ContainsKey("createdAt") && data["createdAt"] is Timestamp ts)
            return ts.ToDateTime();

        if (data.ContainsKey("createdAt") && data["createdAt"] != null)
        {
            DateTime parsed;
            if (DateTime.TryParse(data["createdAt"].ToString(), out parsed))
                return parsed;
        }

        // Missing createdAt goes after quizzes with valid createdAt.
        return DateTime.MaxValue;
    }

    private int NaturalCompare(string a, string b)
    {
        a = a ?? "";
        b = b ?? "";

        string pattern = @"\d+|\D+";
        MatchCollection aParts = Regex.Matches(a, pattern);
        MatchCollection bParts = Regex.Matches(b, pattern);

        int count = Mathf.Min(aParts.Count, bParts.Count);

        for (int i = 0; i < count; i++)
        {
            string partA = aParts[i].Value;
            string partB = bParts[i].Value;

            bool aIsNumber = int.TryParse(partA, out int numberA);
            bool bIsNumber = int.TryParse(partB, out int numberB);

            if (aIsNumber && bIsNumber)
            {
                int numberCompare = numberA.CompareTo(numberB);
                if (numberCompare != 0)
                    return numberCompare;
            }
            else
            {
                int textCompare = string.Compare(partA, partB, StringComparison.OrdinalIgnoreCase);
                if (textCompare != 0)
                    return textCompare;
            }
        }

        return aParts.Count.CompareTo(bParts.Count);
    }

    private IEnumerator SyncQuizStateFromFirestore(string quizId)
    {
        if (string.IsNullOrEmpty(classId) || string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(quizId))
        {
            Debug.LogWarning($"[ClassQuizSceneUI] Missing data. classId={classId}, studentId={studentId}, quizId={quizId}");
            yield break;
        }

        string keyPrefix = $"quiz_result_{classId}_{quizId}_";

        Debug.Log($"[ClassQuizSceneUI] Checking submission for class={classId}, quiz={quizId}, student={studentId}");

        var task = db.Collection("classes")
            .Document(classId)
            .Collection("quizzes")
            .Document(quizId)
            .Collection("submissions")
            .Document(studentId)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted)
        {
            Debug.LogError("[ClassQuizSceneUI] Failed to load submission state: " + task.Exception);
            yield break;
        }

        DocumentSnapshot subDoc = task.Result;

        if (subDoc == null || !subDoc.Exists)
        {
            Debug.LogWarning($"[ClassQuizSceneUI] No submission found for quiz={quizId}, student={studentId}");

            PlayerPrefs.SetInt(keyPrefix + "completed", 0);
            PlayerPrefs.SetInt(keyPrefix + "pending", 0);
            PlayerPrefs.DeleteKey(keyPrefix + "score");
            PlayerPrefs.DeleteKey(keyPrefix + "total");
            PlayerPrefs.Save();
            yield break;
        }

        Dictionary<string, object> subData = subDoc.ToDictionary();

        string status = subData.ContainsKey("status") && subData["status"] != null
            ? subData["status"].ToString().Trim().ToLowerInvariant()
            : "";

        int score = ReadInt(subData, "score", "autoScore");
        int total = ReadInt(subData, "totalPossible", "total", "questionCount");

        bool hasCaseStudy = false;
        if (subData.ContainsKey("hasCaseStudy") && subData["hasCaseStudy"] is bool caseBool)
            hasCaseStudy = caseBool;
        else if (subData.ContainsKey("caseStudyMaxPoints"))
            hasCaseStudy = ReadInt(subData, "caseStudyMaxPoints") > 0;

        Debug.Log($"[ClassQuizSceneUI] Submission found for quiz={quizId} | status={status} | score={score} | total={total} | hasCaseStudy={hasCaseStudy}");

        PlayerPrefs.SetInt(keyPrefix + "completed", 1);
        PlayerPrefs.SetInt(keyPrefix + "score", score);
        PlayerPrefs.SetInt(keyPrefix + "total", total);

        if (status == "pending")
        {
            PlayerPrefs.SetInt(keyPrefix + "pending", 1);
        }
        else if (status == "graded" || status == "reviewed")
        {
            PlayerPrefs.SetInt(keyPrefix + "pending", 0);
        }
        else
        {
            PlayerPrefs.SetInt(keyPrefix + "pending", hasCaseStudy ? 1 : 0);
        }

        PlayerPrefs.Save();

        Debug.Log($"[ClassQuizSceneUI] PlayerPrefs updated -> completed={PlayerPrefs.GetInt(keyPrefix + "completed", 0)}, pending={PlayerPrefs.GetInt(keyPrefix + "pending", 0)}, score={PlayerPrefs.GetInt(keyPrefix + "score", 0)}, total={PlayerPrefs.GetInt(keyPrefix + "total", 0)}");
    }

    private int ReadInt(Dictionary<string, object> data, params string[] keys)
    {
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

        return 0;
    }

    private void CreateQuizItem(
        string quizId,
        string quizTitle,
        string quizDescription,
        bool isTimed,
        int duration,
        int questionCount,
        DateTime? deadlineLocal
    )
    {
        if (quizButtonTemplate == null || quizContent == null)
        {
            Debug.LogError("Quiz button template or quiz content is not assigned.");
            return;
        }

        GameObject go = Instantiate(quizButtonTemplate, quizContent);
        go.SetActive(true);
        spawnedQuizItems.Add(go);

        QuizItemUI itemUI = go.GetComponent<QuizItemUI>();
        if (itemUI != null)
        {
            itemUI.Setup(
                classId,
                quizId,
                quizTitle,
                quizDescription,
                questionCount,
                isTimed,
                duration,
                deadlineLocal,
                () => OpenQuiz(quizId, quizTitle)
            );

            Debug.Log("QuizItemUI.Setup called for: " + quizTitle);
            return;
        }

        Debug.LogWarning("QuizItemUI not found on quiz template: " + go.name);
    }

    private void OpenQuiz(string quizId, string quizTitle)
    {
        string keyPrefix = $"quiz_result_{classId}_{quizId}_";
        bool completed = PlayerPrefs.GetInt(keyPrefix + "completed", 0) == 1;

        if (completed)
        {
            Debug.Log("Quiz already submitted. Opening disabled.");
            return;
        }

        StartCoroutine(CheckDeadlineAndOpen(quizId, quizTitle));
    }

    private IEnumerator CheckDeadlineAndOpen(string quizId, string quizTitle)
    {
        var task = db.Collection("classes")
            .Document(classId)
            .Collection("quizzes")
            .Document(quizId)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted || task.Result == null || !task.Result.Exists)
        {
            Debug.LogWarning("Could not verify quiz deadline.");
            yield break;
        }

        Dictionary<string, object> data = task.Result.ToDictionary();

        if (data.ContainsKey("deadlineAt") && data["deadlineAt"] is Timestamp ts)
        {
            DateTime deadlineLocal = ts.ToDateTime().ToLocalTime();

            if (DateTime.Now > deadlineLocal)
            {
                Debug.Log("Quiz is closed. Deadline passed.");
                yield break;
            }
        }

        PlayerPrefs.SetString("selected_quiz_id", quizId);
        PlayerPrefs.SetString("selected_quiz_title", quizTitle);
        PlayerPrefs.Save();

        SceneManager.LoadScene(takeQuizSceneName);
    }

    private void ClearQuizItems()
    {
        foreach (GameObject go in spawnedQuizItems)
        {
            if (go != null)
                Destroy(go);
        }

        spawnedQuizItems.Clear();
    }

    private void ShowStatus(string message)
    {
        if (statusText == null) return;

        statusText.text = message;
        statusText.gameObject.SetActive(true);
    }
}