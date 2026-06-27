using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LogoutUI : MonoBehaviour
{
    [Header("UI")]
    public Button logoutBtn;
    public GameObject logoutConfirmPanel;
    public Button cancelLogoutBtn;
    public Button confirmLogoutBtn;
    public TMP_Text statusText;

    [Header("Scene")]
    public string loginSceneName = "LoginScene";

    private void Start()
    {
        if (logoutConfirmPanel != null)
            logoutConfirmPanel.SetActive(false);

        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (logoutBtn != null)
        {
            logoutBtn.onClick.RemoveAllListeners();
            logoutBtn.onClick.AddListener(OpenLogoutConfirmPanel);
        }

        if (cancelLogoutBtn != null)
        {
            cancelLogoutBtn.onClick.RemoveAllListeners();
            cancelLogoutBtn.onClick.AddListener(CloseLogoutConfirmPanel);
        }

        if (confirmLogoutBtn != null)
        {
            confirmLogoutBtn.onClick.RemoveAllListeners();
            confirmLogoutBtn.onClick.AddListener(ConfirmLogout);
        }
    }

    public void OpenLogoutConfirmPanel()
    {
        if (logoutConfirmPanel != null)
            logoutConfirmPanel.SetActive(true);
    }

    public void CloseLogoutConfirmPanel()
    {
        if (logoutConfirmPanel != null)
            logoutConfirmPanel.SetActive(false);
    }

    public void ConfirmLogout()
    {
        // 1. Firebase sign out
        FirebaseAuth auth = FirebaseAuth.DefaultInstance;
        if (auth != null)
            auth.SignOut();

        // 2. Clear session manager
        if (UserSessionManager.Instance != null)
        {
            UserSessionManager.Instance.UserId = "";
            UserSessionManager.Instance.UserRole = "";
        }

        // 3. Clear remembered login / auto login flags
        PlayerPrefs.DeleteKey("remember_me");
        PlayerPrefs.DeleteKey("remembered_email");
        PlayerPrefs.DeleteKey("remembered_password");
        PlayerPrefs.DeleteKey("student_id");
        PlayerPrefs.DeleteKey("user_id");
        PlayerPrefs.DeleteKey("user_role");

        // 4. Clear selected class / quiz temp data
        PlayerPrefs.DeleteKey("selected_class_id");
        PlayerPrefs.DeleteKey("selected_class_name");
        PlayerPrefs.DeleteKey("selected_class_code");
        PlayerPrefs.DeleteKey("selected_quiz_id");
        PlayerPrefs.DeleteKey("selected_quiz_title");

        PlayerPrefs.Save();

        SceneManager.LoadScene(loginSceneName);
    }
}