using System.Collections;
using System.Collections.Generic;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class JoinedClassLoader : MonoBehaviour
{
    [Header("Firebase")]
    private FirebaseAuth auth;
    private FirebaseFirestore db;

    [Header("UI")]
    public Transform classesContent;          // ClassesScrollView/Viewport/Content
    public GameObject classCardTemplate;      // disabled template in scene
    public TMP_Text emptyText;                // optional
    public TMP_Text statusText;               // optional

    [Header("Join Class")]
    public GameObject joinClassPanel;
    public TMP_InputField classCodeInput;
    public Button confirmJoinButton;
    public Button cancelJoinButton;

    [Header("Scene")]
    public string classQuizSceneName = "ClassQuizScene";

    private readonly List<GameObject> spawnedCards = new();

    private void Awake()
    {
        auth = null;
        db = null;
    }

    private void Start()
    {
        if (classCardTemplate != null)
            classCardTemplate.SetActive(false);

        if (emptyText != null)
            emptyText.gameObject.SetActive(false);

        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (joinClassPanel != null)
            joinClassPanel.SetActive(false);

        if (confirmJoinButton != null)
        {
            confirmJoinButton.onClick.RemoveAllListeners();
            confirmJoinButton.onClick.AddListener(OnConfirmJoinClicked);
        }

        if (cancelJoinButton != null)
        {
            cancelJoinButton.onClick.RemoveAllListeners();
            cancelJoinButton.onClick.AddListener(CloseJoinPanel);
        }

        StartCoroutine(WaitForFirebaseThenLoad());
    }

    private IEnumerator WaitForFirebaseThenLoad()
    {
        float timeout = 10f;
        float timer = 0f;

        while (!FirebaseInit.IsReady && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (!FirebaseInit.IsReady)
        {
            ShowStatus("Firebase init timed out.");
            Debug.LogError("FirebaseInit.IsReady is false after timeout.");
            yield break;
        }

        auth = FirebaseInit.Auth;
        db = FirebaseInit.DB;

        Debug.Log("Firebase ready.");
        Debug.Log("Auth assigned: " + (auth != null));
        Debug.Log("DB assigned: " + (db != null));
        Debug.Log("Current user exists: " + (auth != null && auth.CurrentUser != null));

        if (auth == null || db == null)
        {
            ShowStatus("Firebase not ready.");
            yield break;
        }

        if (auth.CurrentUser == null)
        {
            ShowStatus("No logged in user.");
            yield break;
        }

        LoadJoinedClasses();
    }

    public void OpenJoinPanel()
    {
        if (joinClassPanel != null)
            joinClassPanel.SetActive(true);

        if (classCodeInput != null)
            classCodeInput.text = string.Empty;

        HideStatus();
    }

    public void CloseJoinPanel()
    {
        if (joinClassPanel != null)
            joinClassPanel.SetActive(false);

        HideStatus();
    }

    public void LoadJoinedClasses()
    {
        StartCoroutine(LoadJoinedClassesCoroutine());
    }

    private IEnumerator LoadJoinedClassesCoroutine()
    {
        ClearCards();

        if (emptyText != null)
            emptyText.gameObject.SetActive(false);

        ShowStatus("Loading classes...");

        FirebaseUser user = auth != null ? auth.CurrentUser : null;
        if (user == null)
        {
            ShowStatus("No logged in user.");
            Debug.LogError("LoadJoinedClassesCoroutine: auth.CurrentUser is null.");
            yield break;
        }

        Debug.Log("Current User ID: " + user.UserId);

        var task = db.Collection("users")
            .Document(user.UserId)
            .Collection("joinedClasses")
            .GetSnapshotAsync();

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsCanceled || task.IsFaulted)
        {
            Debug.LogError("Failed to load joined classes: " + task.Exception);
            ShowStatus("Failed to load classes.");
            yield break;
        }

        QuerySnapshot snapshot = task.Result;

        Debug.Log("Joined classes count: " + snapshot.Count);

        if (snapshot.Count == 0)
        {
            HideStatus();

            if (emptyText != null)
            {
                emptyText.text = "No joined classes yet.";
                emptyText.gameObject.SetActive(true);
            }

            Debug.Log("No joined class documents found for user.");
            yield break;
        }

        HideStatus();

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            Debug.Log("Loaded class doc: " + doc.Id);

            Dictionary<string, object> data = doc.ToDictionary();

            string classId = data.ContainsKey("classId") ? data["classId"]?.ToString() : doc.Id;
            string className = data.ContainsKey("className") ? data["className"]?.ToString() : "Unnamed Class";
            string classCode = data.ContainsKey("classCode") ? data["classCode"]?.ToString() : "";
            string instructorName = data.ContainsKey("instructorName") ? data["instructorName"]?.ToString() : "";

            Debug.Log("Creating card -> Name: " + className + " | Code: " + classCode + " | Instructor: " + instructorName);

            CreateClassCard(classId, className, classCode, instructorName);
        }
    }

    private void CreateClassCard(string classId, string className, string classCode, string instructorName)
    {
        if (classCardTemplate == null || classesContent == null)
        {
            Debug.LogError("Class card template or classes content is not assigned.");
            return;
        }

        GameObject go = Instantiate(classCardTemplate, classesContent);
        go.SetActive(true);
        spawnedCards.Add(go);

        Debug.Log("Spawned class card object: " + go.name);
        Debug.Log("Incoming className: " + className);
        Debug.Log("Incoming classCode: " + classCode);

        JoinedClassCardUI cardUI = go.GetComponent<JoinedClassCardUI>();
        if (cardUI != null)
        {
            cardUI.Setup(classId, className, classCode);
            Debug.Log("JoinedClassCardUI.Setup called successfully.");
            return;
        }

        Debug.LogWarning("JoinedClassCardUI component not found on spawned class card: " + go.name);
    }

    private void OpenClass(string classId, string className, string classCode)
    {
        PlayerPrefs.SetString("selected_class_id", classId);
        PlayerPrefs.SetString("selected_class_name", className);
        PlayerPrefs.SetString("selected_class_code", classCode);
        PlayerPrefs.Save();

        SceneManager.LoadScene(classQuizSceneName);
    }

    private void OnConfirmJoinClicked()
    {
        string code = classCodeInput != null ? classCodeInput.text.Trim().ToUpper() : "";

        if (string.IsNullOrEmpty(code))
        {
            ShowStatus("Enter a class code.");
            return;
        }

        StartCoroutine(JoinClassCoroutine(code));
    }

    private IEnumerator JoinClassCoroutine(string classCode)
    {
        if (!FirebaseInit.IsReady)
        {
            ShowStatus("Firebase not ready.");
            yield break;
        }

        FirebaseUser user = auth != null ? auth.CurrentUser : null;
        if (user == null)
        {
            ShowStatus("No logged in user.");
            yield break;
        }

        ShowStatus("Joining class...");

        var queryTask = db.Collection("classes")
            .WhereEqualTo("code", classCode)
            .GetSnapshotAsync();

        yield return new WaitUntil(() => queryTask.IsCompleted);

        if (queryTask.IsCanceled || queryTask.IsFaulted)
        {
            Debug.LogError("Failed to validate class code: " + queryTask.Exception);
            ShowStatus("Failed to validate class code.");
            yield break;
        }

        QuerySnapshot classSnapshot = queryTask.Result;

        Debug.Log("Matching classes found for code " + classCode + ": " + classSnapshot.Count);

        if (classSnapshot.Count == 0)
        {
            ShowStatus("Invalid class code.");
            yield break;
        }

        DocumentSnapshot classDoc = null;
        foreach (DocumentSnapshot doc in classSnapshot.Documents)
        {
            classDoc = doc;
            break;
        }

        if (classDoc == null)
        {
            ShowStatus("Invalid class code.");
            yield break;
        }

        Dictionary<string, object> classData = classDoc.ToDictionary();

        string classId = classDoc.Id;
        string className = classData.ContainsKey("name") ? classData["name"]?.ToString() : "Unnamed Class";
        string instructorId = classData.ContainsKey("instructorId") ? classData["instructorId"]?.ToString() : "";
        string instructorName = classData.ContainsKey("instructorName") ? classData["instructorName"]?.ToString() : "";
        string savedCode = classData.ContainsKey("code") ? classData["code"]?.ToString() : classCode;

        DocumentReference joinedRef = db.Collection("users")
            .Document(user.UserId)
            .Collection("joinedClasses")
            .Document(classId);

        Dictionary<string, object> joinedData = new Dictionary<string, object>
        {
            { "classId", classId },
            { "className", className },
            { "classCode", savedCode },
            { "instructorId", instructorId },
            { "instructorName", instructorName },
            { "joinedAt", Timestamp.GetCurrentTimestamp() }
        };

        var saveTask = joinedRef.SetAsync(joinedData);
        yield return new WaitUntil(() => saveTask.IsCompleted);

        if (saveTask.IsCanceled || saveTask.IsFaulted)
        {
            Debug.LogError("Failed to join class: " + saveTask.Exception);
            ShowStatus("Failed to join class.");
            yield break;
        }

        Debug.Log("Joined class saved successfully for user: " + user.UserId + " | classId: " + classId);

        CloseJoinPanel();
        LoadJoinedClasses();
    }

    private void ClearCards()
    {
        foreach (GameObject go in spawnedCards)
        {
            if (go != null)
                Destroy(go);
        }

        spawnedCards.Clear();
    }

    private void ShowStatus(string message)
    {
        if (statusText == null) return;

        statusText.text = message;
        statusText.gameObject.SetActive(true);
    }

    private void HideStatus()
    {
        if (statusText == null) return;

        statusText.gameObject.SetActive(false);
    }
}