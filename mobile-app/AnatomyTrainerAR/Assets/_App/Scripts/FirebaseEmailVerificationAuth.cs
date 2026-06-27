using System.Collections;
using System.Collections.Generic;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FirebaseEmailVerificationAuth : MonoBehaviour
{
    [Header("Inputs")]
    public TMP_InputField firstNameInput;
    public TMP_InputField lastNameInput;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmPasswordInput;

    [Header("Buttons")]
    public Button signUpButton;
    public Button verifyEmailButton;
    public Button resendEmailButton;
    public Button cancelVerificationButton;

    [Header("Panels")]
    public GameObject emailVerificationPanel;
    public GameObject dialogPanel;
    public TMP_Text dialogText;
    public TMP_Text verificationInfoText;

    [Header("Scene")]
    public string loginSceneName = "LoginScene";

    [Header("Dialog")]
    public float dialogDuration = 3f;

    [Header("Allowed Email Domain")]
    [SerializeField] private string allowedDomain = "bicol-u.edu.ph";

    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private FirebaseUser pendingUser;
    private Coroutine dialogCoroutine;

    private void Start()
    {
        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(false);

        if (dialogPanel != null)
            dialogPanel.SetActive(false);

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                db = FirebaseFirestore.DefaultInstance;
            }
            else
            {
                ShowDialog("Firebase is not ready.");
            }
        });

        if (signUpButton != null)
        {
            signUpButton.onClick.RemoveAllListeners();
            signUpButton.onClick.AddListener(SignUpAndSendVerification);
        }

        if (verifyEmailButton != null)
        {
            verifyEmailButton.onClick.RemoveAllListeners();
            verifyEmailButton.onClick.AddListener(ConfirmEmailVerified);
        }

        if (resendEmailButton != null)
        {
            resendEmailButton.onClick.RemoveAllListeners();
            resendEmailButton.onClick.AddListener(ResendVerificationEmail);
        }

        if (cancelVerificationButton != null)
        {
            cancelVerificationButton.onClick.RemoveAllListeners();
            cancelVerificationButton.onClick.AddListener(CloseVerificationPanel);
        }
    }

    public void SignUpAndSendVerification()
    {
        if (auth == null || db == null)
        {
            ShowDialog("Firebase is not ready.");
            return;
        }

        string firstName = firstNameInput != null ? firstNameInput.text.Trim() : "";
        string lastName = lastNameInput != null ? lastNameInput.text.Trim() : "";
        string email = emailInput != null ? emailInput.text.Trim() : "";
        string password = passwordInput != null ? passwordInput.text : "";
        string confirmPassword = confirmPasswordInput != null ? confirmPasswordInput.text : "";

        if (string.IsNullOrEmpty(firstName) ||
            string.IsNullOrEmpty(lastName) ||
            string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(confirmPassword))
        {
            ShowDialog("Please fill in all required fields.");
            return;
        }

        if (!email.Contains("@") || !email.Contains("."))
        {
            ShowDialog("Please enter a valid email address.");
            return;
        }

        if (!IsBicolUniversityEmail(email))
        {
            ShowDialog("Please use a Bicol University email.");
            return;
        }

        if (password != confirmPassword)
        {
            ShowDialog("Passwords do not match.");
            return;
        }

        signUpButton.interactable = false;

        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task =>
        {
            signUpButton.interactable = true;

            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError("Sign up failed: " + task.Exception);
                ShowDialog("Sign up failed. Email may already be in use.");
                return;
            }

            pendingUser = task.Result.User;

            Debug.Log("Created user: " + pendingUser.Email);

            UserProfile profile = new UserProfile
            {
                DisplayName = firstName + " " + lastName
            };

            pendingUser.UpdateUserProfileAsync(profile).ContinueWithOnMainThread(_ => { });

            Debug.Log("Sending verification email now...");

            pendingUser.SendEmailVerificationAsync().ContinueWithOnMainThread(sendTask =>
            {
                if (sendTask.IsCanceled)
                {
                    Debug.LogError("Verification email sending was canceled.");
                    ShowDialog("Failed to send verification email.");
                    return;
                }

                if (sendTask.IsFaulted)
                {
                    Debug.LogError("Verification email sending failed: " + sendTask.Exception);
                    ShowDialog("Failed to send verification email.");
                    return;
                }

                Debug.Log("Verification email sent successfully to: " + email);

                if (verificationInfoText != null)
                    verificationInfoText.text = "A verification link was sent to " + email;

                if (emailVerificationPanel != null)
                    emailVerificationPanel.SetActive(true);

                ShowDialog("Verification email sent successfully.");
            });
        });
    }

    private bool IsBicolUniversityEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        email = email.Trim().ToLower();
        return email.EndsWith("@" + allowedDomain.ToLower());
    }

    public void ResendVerificationEmail()
    {
        if (pendingUser == null)
        {
            ShowDialog("No pending account found.");
            return;
        }

        pendingUser.SendEmailVerificationAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError("Failed to resend verification email: " + task.Exception);
                ShowDialog("Failed to resend verification email.");
                return;
            }

            ShowDialog("Verification email sent again.");
        });
    }

    public void ConfirmEmailVerified()
    {
        if (pendingUser == null)
        {
            ShowDialog("No pending account found.");
            return;
        }

        pendingUser.ReloadAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError("Failed to refresh account status: " + task.Exception);
                ShowDialog("Failed to refresh account status.");
                return;
            }

            FirebaseUser refreshedUser = auth.CurrentUser;

            if (refreshedUser != null && refreshedUser.IsEmailVerified)
            {
                CreateUserDocumentAndFinish(refreshedUser);
            }
            else
            {
                ShowDialog("Email is not verified yet. Please check your inbox.");
            }
        });
    }

    private void CreateUserDocumentAndFinish(FirebaseUser user)
    {
        if (db == null)
        {
            ShowDialog("Firestore is not ready.");
            return;
        }

        string firstName = firstNameInput != null ? firstNameInput.text.Trim() : "";
        string lastName = lastNameInput != null ? lastNameInput.text.Trim() : "";
        string email = emailInput != null ? emailInput.text.Trim() : "";

        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "firstName", firstName },
            { "lastName", lastName },
            { "email", email },
            { "role", "student" },
            { "createdAt", Timestamp.GetCurrentTimestamp() }
        };

        db.Collection("users")
          .Document(user.UserId)
          .SetAsync(userData)
          .ContinueWithOnMainThread(saveTask =>
          {
              if (saveTask.IsCanceled || saveTask.IsFaulted)
              {
                  Debug.LogError("Failed to create user document: " + saveTask.Exception);
                  ShowDialog("Email verified, but failed to save user data.");
                  return;
              }

              ShowDialog("Email verified successfully.");

              auth.SignOut();
              SceneManager.LoadScene(loginSceneName);
          });
    }

    public void CloseVerificationPanel()
    {
        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(false);
    }

    private void ShowDialog(string message)
    {
        if (dialogText != null)
            dialogText.text = message;

        if (dialogPanel != null)
            dialogPanel.SetActive(true);

        if (dialogCoroutine != null)
            StopCoroutine(dialogCoroutine);

        dialogCoroutine = StartCoroutine(HideDialogAfterDelay(dialogDuration));
    }

    private IEnumerator HideDialogAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (dialogPanel != null)
            dialogPanel.SetActive(false);

        dialogCoroutine = null;
    }
}