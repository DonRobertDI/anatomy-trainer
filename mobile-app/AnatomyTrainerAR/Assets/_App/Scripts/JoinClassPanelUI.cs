using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

public class JoinClassPanelUI : MonoBehaviour
{
    [Header("UI")]
    public GameObject joinClassPanel;
    public TMP_InputField classCodeInput;
    public TMP_Text statusText;

    [Header("Status Colors")]
    public Color successColor = Color.green;
    public Color errorColor = Color.red;
    public Color loadingColor = Color.white;

    [Header("Optional")]
    public JoinedClassLoader joinedClassLoader;

    [Header("Testing / Temporary")]
    public string fallbackStudentId = "";

    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private Coroutine statusCoroutine;
    private bool isProcessing;

    private void Awake()
    {
        auth = null;
        db = null;
    }

    private IEnumerator Start()
    {
        if (joinClassPanel != null)
            joinClassPanel.SetActive(false);

        HideStatusImmediate();

        float timeout = 10f;
        float timer = 0f;

        while (!FirebaseInit.IsReady && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (!FirebaseInit.IsReady)
        {
            Debug.LogError("JoinClassPanelUI: Firebase init timed out.");
            ShowStatus("Firebase is not ready.", errorColor, 3f);
            yield break;
        }

        auth = FirebaseInit.Auth;
        db = FirebaseInit.DB;

        Debug.Log("JoinClassPanelUI ready. Auth assigned: " + (auth != null) + " | DB assigned: " + (db != null));
    }

    public void OpenJoinClassPanel()
    {
        if (joinClassPanel != null)
            joinClassPanel.SetActive(true);

        if (classCodeInput != null)
            classCodeInput.text = "";

        HideStatusImmediate();
    }

    public void CloseJoinClassPanel()
    {
        if (joinClassPanel != null)
            joinClassPanel.SetActive(false);

        HideStatusImmediate();
    }

    public void ConfirmJoinClass()
    {
        Debug.Log("JOIN DEBUG: ConfirmJoinClass called");

        if (isProcessing)
            return;

        if (!FirebaseInit.IsReady || db == null)
        {
            ShowStatus("Firebase is not ready.", errorColor, 3f);
            return;
        }

        string enteredCode = NormalizeCode(classCodeInput != null ? classCodeInput.text : "");
        Debug.Log("JOIN DEBUG: enteredCode = " + enteredCode);

        if (string.IsNullOrEmpty(enteredCode))
        {
            ShowStatus("Please enter a class code.", errorColor, 3f);
            return;
        }

        string studentId = GetStudentId();
        Debug.Log("JOIN DEBUG: studentId = " + studentId);

        if (string.IsNullOrEmpty(studentId))
        {
            ShowStatus("Student ID not found.", errorColor, 3f);
            return;
        }

        isProcessing = true;
        ShowStatus("Checking class code...", loadingColor, 10f);

        db.Collection("classes")
            .WhereEqualTo("code", enteredCode)
            .GetSnapshotAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    isProcessing = false;
                    Debug.LogError("Class query failed: " + task.Exception);
                    ShowStatus("Failed to check class code.", errorColor, 3f);
                    return;
                }

                QuerySnapshot snapshot = task.Result;
                Debug.Log("JOIN DEBUG: Matching classes found for code " + enteredCode + ": " + snapshot.Count);

                if (snapshot == null || snapshot.Count == 0)
                {
                    isProcessing = false;
                    ShowStatus("Invalid class code.", errorColor, 3f);
                    return;
                }

                DocumentSnapshot classDoc = null;
                foreach (DocumentSnapshot doc in snapshot.Documents)
                {
                    classDoc = doc;
                    break;
                }

                if (classDoc == null)
                {
                    isProcessing = false;
                    ShowStatus("Invalid class code.", errorColor, 3f);
                    return;
                }

                string classId = classDoc.Id;
                Dictionary<string, object> classData = classDoc.ToDictionary();

                string className = classData.ContainsKey("name")
                    ? classData["name"]?.ToString()
                    : "Unnamed Class";

                string classCode = classData.ContainsKey("code")
                    ? NormalizeCode(classData["code"]?.ToString())
                    : enteredCode;

                string instructorId = classData.ContainsKey("instructorId")
                    ? classData["instructorId"]?.ToString()
                    : "";

                string instructorName = classData.ContainsKey("instructorName")
                    ? classData["instructorName"]?.ToString()
                    : "";

                Debug.Log("JOIN DEBUG: classId = " + classId + " | className = " + className);

                CheckAlreadyJoined(studentId, classId, className, classCode, instructorId, instructorName);
            });
    }

    private void CheckAlreadyJoined(string studentId, string classId, string className, string classCode, string instructorId, string instructorName)
    {
        Debug.Log("JOIN DEBUG: CheckAlreadyJoined called for classId = " + classId);

        db.Collection("users")
            .Document(studentId)
            .Collection("joinedClasses")
            .Document(classId)
            .GetSnapshotAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    isProcessing = false;
                    Debug.LogError("Joined-class check failed: " + task.Exception);
                    ShowStatus("Failed to verify enrollment.", errorColor, 3f);
                    return;
                }

                DocumentSnapshot joinedDoc = task.Result;

                if (joinedDoc != null && joinedDoc.Exists)
                {
                    Debug.Log("JOIN DEBUG: User already has joinedClasses doc. Repairing class roster if needed.");
                    EnsureClassRosterAndCount(studentId, classId, className, classCode, instructorId, instructorName, true);
                    return;
                }

                SaveJoinedClass(studentId, classId, className, classCode, instructorId, instructorName);
            });
    }

    private void SaveJoinedClass(string studentId, string classId, string className, string classCode, string instructorId, string instructorName)
    {
        Debug.Log("JOIN DEBUG: SaveJoinedClass called for classId = " + classId);

        Dictionary<string, object> joinedData = new Dictionary<string, object>
        {
            { "classId", classId },
            { "className", className },
            { "classCode", classCode },
            { "instructorId", instructorId },
            { "instructorName", instructorName },
            { "joinedAt", Timestamp.GetCurrentTimestamp() }
        };

        DocumentReference userJoinRef = db.Collection("users")
            .Document(studentId)
            .Collection("joinedClasses")
            .Document(classId);

        Debug.Log("JOIN DEBUG: Writing user joinedClasses doc");

        userJoinRef.SetAsync(joinedData).ContinueWithOnMainThread(userTask =>
        {
            if (userTask.IsFaulted || userTask.IsCanceled)
            {
                isProcessing = false;
                Debug.LogError("Save joined class failed: " + userTask.Exception);
                ShowStatus("Failed to join class.", errorColor, 3f);
                return;
            }

            EnsureClassRosterAndCount(studentId, classId, className, classCode, instructorId, instructorName, false);
        });
    }

    private void EnsureClassRosterAndCount(string studentId, string classId, string className, string classCode, string instructorId, string instructorName, bool wasAlreadyJoined)
    {
        Debug.Log("JOIN DEBUG: EnsureClassRosterAndCount called for classId = " + classId);

        string studentEmail = GetStudentEmail();

        GetStudentFullName(studentId, studentEmail, studentName =>
        {
            DocumentReference classStudentRef = db.Collection("classes")
                .Document(classId)
                .Collection("students")
                .Document(studentId);

            Debug.Log("JOIN DEBUG: Checking class student doc existence");

            classStudentRef.GetSnapshotAsync().ContinueWithOnMainThread(studentDocTask =>
            {
                if (studentDocTask.IsFaulted || studentDocTask.IsCanceled)
                {
                    isProcessing = false;
                    Debug.LogError("Failed to check class student doc: " + studentDocTask.Exception);
                    ShowStatus("Failed to verify class roster.", errorColor, 4f);
                    return;
                }

                DocumentSnapshot classStudentDoc = studentDocTask.Result;

                Dictionary<string, object> classStudentData = new Dictionary<string, object>
                {
                    { "studentId", studentId },
                    { "studentName", studentName },
                    { "email", studentEmail },
                    { "joinedAt", classStudentDoc != null && classStudentDoc.Exists && classStudentDoc.ContainsField("joinedAt")
                        ? classStudentDoc.GetValue<Timestamp>("joinedAt")
                        : Timestamp.GetCurrentTimestamp() }
                };

                Debug.Log("JOIN DEBUG: Writing/updating class student doc");

                classStudentRef.SetAsync(classStudentData).ContinueWithOnMainThread(classTask =>
                {
                    if (classTask.IsFaulted || classTask.IsCanceled)
                    {
                        isProcessing = false;
                        Debug.LogError("Save class student failed: " + classTask.Exception);
                        ShowStatus("Joined class, but failed to update class roster.", errorColor, 4f);
                        return;
                    }

                    Debug.Log("JOIN DEBUG: Class student doc saved. Syncing studentCount from actual roster.");
                    SyncStudentCountFromRoster(classId, wasAlreadyJoined);
                });
            });
        });
    }

    private void SyncStudentCountFromRoster(string classId, bool wasAlreadyJoined)
    {
        Debug.Log("JOIN DEBUG: SyncStudentCountFromRoster called for classId = " + classId);

        db.Collection("classes")
            .Document(classId)
            .Collection("students")
            .GetSnapshotAsync()
            .ContinueWithOnMainThread(rosterTask =>
            {
                if (rosterTask.IsFaulted || rosterTask.IsCanceled)
                {
                    isProcessing = false;
                    Debug.LogError("Failed to load roster for count sync: " + rosterTask.Exception);
                    ShowStatus("Failed to sync class count.", errorColor, 4f);
                    return;
                }

                int actualCount = rosterTask.Result.Count;
                Debug.Log("JOIN DEBUG: actual roster count = " + actualCount);

                db.Collection("classes")
                    .Document(classId)
                    .UpdateAsync("studentCount", actualCount)
                    .ContinueWithOnMainThread(countTask =>
                    {
                        isProcessing = false;

                        if (countTask.IsFaulted || countTask.IsCanceled)
                        {
                            Debug.LogError("Student count update failed: " + countTask.Exception);
                            ShowStatus("Joined class, but failed to update class count.", errorColor, 4f);
                            return;
                        }

                        Debug.Log("JOIN DEBUG: studentCount synced to " + actualCount);

                        if (wasAlreadyJoined)
                            ShowStatus("Class roster repaired and synced.", successColor, 2f);
                        else
                            ShowStatus("Joined successfully.", successColor, 1.5f);

                        if (joinedClassLoader != null)
                            joinedClassLoader.LoadJoinedClasses();

                        StartCoroutine(ClosePanelAfterDelay(wasAlreadyJoined ? 2f : 1.5f));
                    });
            });
    }

    private void GetStudentFullName(string studentId, string fallbackEmail, System.Action<string> onDone)
    {
        db.Collection("users")
            .Document(studentId)
            .GetSnapshotAsync()
            .ContinueWithOnMainThread(task =>
            {
                string resultName = "";

                if (!task.IsFaulted && !task.IsCanceled && task.Result != null && task.Result.Exists)
                {
                    Dictionary<string, object> userData = task.Result.ToDictionary();

                    string firstName = userData.ContainsKey("firstName") ? userData["firstName"]?.ToString() : "";
                    string lastName = userData.ContainsKey("lastName") ? userData["lastName"]?.ToString() : "";

                    resultName = (firstName + " " + lastName).Trim();
                    Debug.Log("JOIN DEBUG: Loaded full name from users doc = " + resultName);
                }

                if (string.IsNullOrEmpty(resultName))
                    resultName = GetStudentNameFallback(fallbackEmail);

                onDone?.Invoke(resultName);
            });
    }

    private string GetStudentId()
    {
        if (auth != null && auth.CurrentUser != null)
            return auth.CurrentUser.UserId;

        string id = PlayerPrefs.GetString("student_id", "");

        if (string.IsNullOrEmpty(id))
            id = fallbackStudentId;

        return id;
    }

    private string GetStudentEmail()
    {
        if (auth != null && auth.CurrentUser != null && !string.IsNullOrEmpty(auth.CurrentUser.Email))
            return auth.CurrentUser.Email;

        return PlayerPrefs.GetString("student_email", "");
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

    private string NormalizeCode(string code)
    {
        if (string.IsNullOrEmpty(code))
            return "";

        return code.Trim().ToUpperInvariant();
    }

    private void ShowStatus(string message, Color color, float duration)
    {
        Debug.Log("JOIN DEBUG STATUS: " + message);

        if (statusText == null)
            return;

        statusText.text = message;
        statusText.color = color;
        statusText.gameObject.SetActive(true);

        if (statusCoroutine != null)
            StopCoroutine(statusCoroutine);

        statusCoroutine = StartCoroutine(HideStatusAfterDelay(duration));
    }

    private IEnumerator HideStatusAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideStatusImmediate();
    }

    private IEnumerator ClosePanelAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (joinClassPanel != null)
            joinClassPanel.SetActive(false);

        if (classCodeInput != null)
            classCodeInput.text = "";

        HideStatusImmediate();
    }

    private void HideStatusImmediate()
    {
        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
            statusCoroutine = null;
        }

        if (statusText != null)
        {
            statusText.text = "";
            statusText.gameObject.SetActive(false);
        }
    }
}