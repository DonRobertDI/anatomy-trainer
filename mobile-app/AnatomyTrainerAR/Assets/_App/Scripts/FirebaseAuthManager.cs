using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class FirebaseAuthManager : MonoBehaviour
{
    private FirebaseAuth auth;
    private FirebaseFirestore db;

    [Header("Sign Up Inputs")]
    public TMP_InputField txtFldFirstName;
    public TMP_InputField txtFldLastName;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField comfirmPassInput;

    [Header("Login Inputs")]
    public TMP_InputField loginEmailInput;
    public TMP_InputField loginPasswordInput;

    [Header("Remember Me")]
    public Toggle rememberMeToggle;

    [Header("Message Text")]
    public TMP_Text loginMessageText;
    public TMP_Text signUpMessageText;

    void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        db = FirebaseFirestore.DefaultInstance;
    }

    void Start()
    {
        if (loginMessageText != null) loginMessageText.text = "";
        if (signUpMessageText != null) signUpMessageText.text = "";

        if (rememberMeToggle != null)
            rememberMeToggle.isOn = PlayerPrefs.GetInt("RememberMe", 0) == 1;
    }

    void ShowTemporaryMessage(TMP_Text targetText, string message)
    {
        if (targetText == null) return;

        StopAllCoroutines();
        targetText.text = message;
        StartCoroutine(ClearMessageAfterDelay(targetText, 3f));
    }

    IEnumerator ClearMessageAfterDelay(TMP_Text targetText, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (targetText != null)
            targetText.text = "";
    }

    void ClearSignUpFields()
    {
        if (txtFldFirstName != null) txtFldFirstName.text = "";
        if (txtFldLastName != null) txtFldLastName.text = "";
        if (emailInput != null) emailInput.text = "";
        if (passwordInput != null) passwordInput.text = "";
        if (comfirmPassInput != null) comfirmPassInput.text = "";
    }

    public void SignUpUser()
    {
        Debug.Log("SignUpUser clicked");

        string firstName = txtFldFirstName.text.Trim();
        string lastName = txtFldLastName.text.Trim();
        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = comfirmPassInput.text;

        if (string.IsNullOrEmpty(firstName) ||
            string.IsNullOrEmpty(lastName) ||
            string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(confirmPassword))
        {
            ShowTemporaryMessage(signUpMessageText, "Please fill in all fields.");
            return;
        }

        if (password != confirmPassword)
        {
            ShowTemporaryMessage(signUpMessageText, "Passwords do not match.");
            return;
        }

        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string errorMessage = "Sign up failed.";

                if (task.Exception != null)
                    errorMessage = task.Exception.Flatten().InnerExceptions[0].Message;

                Debug.Log("Sign up failed: " + errorMessage);
                ShowTemporaryMessage(signUpMessageText, errorMessage);
                return;
            }

            FirebaseUser newUser = task.Result.User;

            Dictionary<string, object> userData = new Dictionary<string, object>
            {
                { "firstName", firstName },
                { "lastName", lastName },
                { "email", email },
                { "role", "student" }
            };

            db.Collection("users").Document(newUser.UserId).SetAsync(userData).ContinueWithOnMainThread(saveTask =>
            {
                if (saveTask.IsCanceled || saveTask.IsFaulted)
                {
                    string errorMessage = "Profile save failed.";

                    if (saveTask.Exception != null)
                        errorMessage = saveTask.Exception.Flatten().InnerExceptions[0].Message;

                    Debug.Log("Firestore save failed: " + errorMessage);
                    ShowTemporaryMessage(signUpMessageText, errorMessage);
                    return;
                }

                Debug.Log("Sign up successful and user profile saved.");
                ShowTemporaryMessage(signUpMessageText, "Sign up successful.");
                ClearSignUpFields();
            });
        });
    }

    public void LoginUser()
    {
        Debug.Log("LoginUser clicked");

        string email = loginEmailInput.text.Trim();
        string password = loginPasswordInput.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowTemporaryMessage(loginMessageText, "Enter email and password.");
            return;
        }

        auth.SignInWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string errorMessage = "Login failed.";

                if (task.Exception != null)
                    errorMessage = task.Exception.Flatten().InnerExceptions[0].Message;

                Debug.Log("Login failed: " + errorMessage);
                ShowTemporaryMessage(loginMessageText, errorMessage);
                return;
            }

            FirebaseUser user = task.Result.User;
            UserSessionManager.Instance.UserId = user.UserId;

            if (rememberMeToggle != null)
            {
                PlayerPrefs.SetInt("RememberMe", rememberMeToggle.isOn ? 1 : 0);
                PlayerPrefs.Save();
            }

            ShowTemporaryMessage(loginMessageText, "Login successful.");
            Debug.Log("Login successful.");
            LoadUserRole(user.UserId);
        });
    }

    public void LoadUserRole(string userId)
    {
        db.Collection("users").Document(userId).GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.Log("Failed to load user role: " + task.Exception);
                return;
            }

            DocumentSnapshot snapshot = task.Result;

            if (snapshot.Exists)
            {
                string role = snapshot.GetValue<string>("role");
                UserSessionManager.Instance.UserRole = role;
                Debug.Log("User role: " + role);
                SceneManager.LoadScene("DashboardScene");
            }
            else
            {
                Debug.Log("User document does not exist.");
                ShowTemporaryMessage(loginMessageText, "User profile not found.");
            }
        });
    }
}