using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Firebase.Auth;

public class BootLoader : MonoBehaviour
{
    [Header("UI (optional)")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform spinner;
    [SerializeField] private TMP_Text statusText;

    [Header("Scenes")]
    [SerializeField] private string loginSceneName = "LoginScene";
    [SerializeField] private string dashboardSceneName = "DashboardScene";

    [Header("Timing")]
    [SerializeField] private float minShowTimeSeconds = 5f;
    [SerializeField] private float fadeInSeconds = 0.3f;
    [SerializeField] private float fadeOutSeconds = 0.25f;
    [SerializeField] private float firebaseTimeoutSeconds = 10f;

    [Header("Spinner (optional)")]
    [SerializeField] private bool rotateSpinner = true;
    [SerializeField] private float spinnerDegreesPerSecond = 180f;

    [Header("Permissions (optional)")]
    [SerializeField] private bool requestCameraPermission = false;

    private void Start()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (progressFill != null) progressFill.fillAmount = 0f;

        StartCoroutine(BootSequence());
    }

    private void Update()
    {
        if (rotateSpinner && spinner != null)
            spinner.Rotate(0f, 0f, -spinnerDegreesPerSecond * Time.deltaTime);
    }

    private IEnumerator BootSequence()
    {
        yield return FadeCanvas(0f, 1f, fadeInSeconds);

        if (statusText != null) statusText.text = "Initializing...";

        if (requestCameraPermission)
            yield return RequestCameraPermissionIfNeeded();

        float elapsed = 0f;

        while (elapsed < minShowTimeSeconds)
        {
            elapsed += Time.deltaTime;
            UpdateProgress(elapsed / minShowTimeSeconds);
            yield return null;
        }

        if (statusText != null) statusText.text = "Preparing Firebase...";

        float firebaseTimer = 0f;
        while (!FirebaseInit.IsReady && firebaseTimer < firebaseTimeoutSeconds)
        {
            firebaseTimer += Time.deltaTime;
            UpdateProgress(Mathf.Lerp(0.85f, 1f, firebaseTimer / firebaseTimeoutSeconds));
            yield return null;
        }

        if (!FirebaseInit.IsReady)
        {
            Debug.LogError("[BootLoader] FirebaseInit.IsReady is false after timeout.");
            if (statusText != null) statusText.text = "Firebase failed to initialize.";
            yield break;
        }

        Debug.Log("[BootLoader] Firebase is ready.");

        string targetScene = GetNextSceneName();

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"[BootLoader] Scene '{targetScene}' is not in Build Settings.");
            if (statusText != null) statusText.text = $"Scene not found: {targetScene}";
            yield break;
        }

        if (progressFill != null)
            progressFill.fillAmount = 1f;

        yield return FadeCanvas(1f, 0f, fadeOutSeconds);
        SceneManager.LoadScene(targetScene);
    }

    private void UpdateProgress(float value)
    {
        if (progressFill != null)
            progressFill.fillAmount = Mathf.Clamp01(value);
    }

    private string GetNextSceneName()
    {
        bool rememberMe = PlayerPrefs.GetInt("RememberMe", 0) == 1;
        FirebaseUser currentUser = FirebaseInit.Auth != null ? FirebaseInit.Auth.CurrentUser : null;

        if (rememberMe && currentUser != null)
        {
            Debug.Log("[BootLoader] Remembered user found. Going to Dashboard.");
            return dashboardSceneName;
        }

        Debug.Log("[BootLoader] No remembered user. Going to Login.");
        return loginSceneName;
    }

    private IEnumerator FadeCanvas(float from, float to, float seconds)
    {
        if (canvasGroup == null || seconds <= 0f)
        {
            if (canvasGroup != null) canvasGroup.alpha = to;
            yield break;
        }

        float t = 0f;
        canvasGroup.alpha = from;

        while (t < seconds)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private IEnumerator RequestCameraPermissionIfNeeded()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (Application.HasUserAuthorization(UserAuthorization.WebCam))
            yield break;

        if (statusText != null) statusText.text = "Requesting camera permission...";

        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);

        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            Debug.LogWarning("[BootLoader] Camera permission denied. AR may not work.");
            if (statusText != null) statusText.text = "Camera permission denied";
        }
#else
        yield break;
#endif
    }
}