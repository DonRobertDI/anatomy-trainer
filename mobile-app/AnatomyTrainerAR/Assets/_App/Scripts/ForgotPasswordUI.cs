using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ForgotPasswordUI : MonoBehaviour
{
    [Header("References")]
    public TMP_InputField emailInput;
    public TMP_Text messageText;
    public Button forgotPasswordButton;

    public void SendReset()
    {
        if (emailInput == null)
        {
            Debug.LogWarning("Email input is not assigned.");
            return;
        }

        string email = emailInput.text.Trim();

        if (string.IsNullOrEmpty(email))
        {
            ShowMessage("Please enter your email first.");
            return;
        }

        StartCoroutine(SendResetCoroutine(email));
    }

    private System.Collections.IEnumerator SendResetCoroutine(string email)
    {
        if (forgotPasswordButton != null)
            forgotPasswordButton.interactable = false;

        var auth = Firebase.Auth.FirebaseAuth.DefaultInstance;
        var task = auth.SendPasswordResetEmailAsync(email);

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Exception != null)
        {
            Debug.LogError("Reset password failed: " + task.Exception);
            ShowMessage("Failed to send reset email. Check the email address.");
        }
        else
        {
            ShowMessage("Password reset email sent.");
        }

        if (forgotPasswordButton != null)
            forgotPasswordButton.interactable = true;
    }

    private void ShowMessage(string msg)
    {
        if (messageText != null)
            messageText.text = msg;

        Debug.Log(msg);
    }
}