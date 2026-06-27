using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EmailVerificationUI : MonoBehaviour
{
    [Header("Main Sign Up UI")]
    public GameObject signUpFormRoot;
    public TMP_InputField firstNameInput;
    public TMP_InputField lastNameInput;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmPasswordInput;
    public Button signUpButton;

    [Header("Verification Panel")]
    public GameObject emailVerificationPanel;
    public TMP_Text verificationInfoText;
    public TMP_InputField verificationCodeInput;
    public Button verifyCodeButton;
    public Button resendCodeButton;
    public Button cancelVerificationButton;

    [Header("Dialog Panel")]
    public GameObject dialogPanel;
    public TMP_Text dialogText;

    [Header("Dialog Settings")]
    public float dialogDuration = 3f;

    private string generatedCode = "";
    private string pendingEmail = "";
    private string pendingFirstName = "";
    private string pendingLastName = "";
    private string pendingPassword = "";

    private Coroutine dialogCoroutine;
    private bool isVerified = false;

    private void Start()
    {
        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(false);

        if (dialogPanel != null)
            dialogPanel.SetActive(false);

        if (signUpButton != null)
        {
            signUpButton.onClick.RemoveAllListeners();
            signUpButton.onClick.AddListener(OnClickSignUp);
        }

        if (verifyCodeButton != null)
        {
            verifyCodeButton.onClick.RemoveAllListeners();
            verifyCodeButton.onClick.AddListener(VerifyCode);
        }

        if (resendCodeButton != null)
        {
            resendCodeButton.onClick.RemoveAllListeners();
            resendCodeButton.onClick.AddListener(ResendCode);
        }

        if (cancelVerificationButton != null)
        {
            cancelVerificationButton.onClick.RemoveAllListeners();
            cancelVerificationButton.onClick.AddListener(CloseVerificationPanel);
        }
    }

    private void OnClickSignUp()
    {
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

        if (password != confirmPassword)
        {
            ShowDialog("Passwords do not match.");
            return;
        }

        // Store temporarily only. DO NOT create account yet.
        pendingFirstName = firstName;
        pendingLastName = lastName;
        pendingEmail = email;
        pendingPassword = password;
        isVerified = false;

        GenerateNewCode();

        if (verificationInfoText != null)
            verificationInfoText.text = "We sent a 6-digit verification code to " + pendingEmail;

        if (verificationCodeInput != null)
            verificationCodeInput.text = "";

        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(true);

        ShowDialog("Verification code sent successfully.");
    }

    private void VerifyCode()
    {
        string enteredCode = verificationCodeInput != null ? verificationCodeInput.text.Trim() : "";

        if (string.IsNullOrEmpty(enteredCode))
        {
            ShowDialog("Please enter the verification code.");
            return;
        }

        if (enteredCode != generatedCode)
        {
            ShowDialog("Invalid verification code. Please try again.");
            return;
        }

        isVerified = true;
        ShowDialog("Email verified successfully.");

        // Only create/register the account here after correct code.
        RegisterVerifiedAccount();
    }

    private void ResendCode()
    {
        if (string.IsNullOrEmpty(pendingEmail))
        {
            ShowDialog("No pending email found.");
            return;
        }

        GenerateNewCode();
        ShowDialog("A new verification code has been sent.");
    }

    private void CloseVerificationPanel()
    {
        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(false);

        if (verificationCodeInput != null)
            verificationCodeInput.text = "";

        generatedCode = "";
        isVerified = false;
    }

    private void GenerateNewCode()
    {
        generatedCode = Random.Range(100000, 999999).ToString();
        Debug.Log("Verification code for testing: " + generatedCode);
    }

    private void RegisterVerifiedAccount()
    {
        if (!isVerified)
        {
            ShowDialog("Please verify your email first.");
            return;
        }

        // TEMPORARY:
        // Put your actual Firebase Auth + Firestore account creation here.
        Debug.Log("REGISTER ACCOUNT NOW:");
        Debug.Log("First Name: " + pendingFirstName);
        Debug.Log("Last Name: " + pendingLastName);
        Debug.Log("Email: " + pendingEmail);
        Debug.Log("Password: " + pendingPassword);

        ShowDialog("Account created successfully.");

        if (emailVerificationPanel != null)
            emailVerificationPanel.SetActive(false);

        ClearPendingData();

        // Optional later:
        // SceneManager.LoadScene("LoginScene");
    }

    private void ClearPendingData()
    {
        generatedCode = "";
        pendingEmail = "";
        pendingFirstName = "";
        pendingLastName = "";
        pendingPassword = "";
        isVerified = false;

        if (verificationCodeInput != null)
            verificationCodeInput.text = "";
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