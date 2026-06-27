using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsSceneController : MonoBehaviour
{
    [Header("Learning Settings")]
    [SerializeField] private Button chip3;
    [SerializeField] private Button chip5;
    [SerializeField] private Button chip10;

    [Header("Buttons")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button resetProgressButton;
    [SerializeField] private TMP_Text resetButtonText;
    [SerializeField] private TMP_Text saveButtonText;

    private Color originalSaveColor;
    private Color originalResetColor;

    private int selectedQuestions = 3;

    private void Start()
    {
        LoadSettings();

        if (chip3) chip3.onClick.AddListener(() => SelectQuestions(3));
        if (chip5) chip5.onClick.AddListener(() => SelectQuestions(5));
        if (chip10) chip10.onClick.AddListener(() => SelectQuestions(10));

        if (saveButton) saveButton.onClick.AddListener(SaveSettings);
        if (resetProgressButton) resetProgressButton.onClick.AddListener(ResetProgress);

        if (resetProgressButton)
        {
            Image resetImg = resetProgressButton.GetComponent<Image>();
            if (resetImg != null)
                originalResetColor = resetImg.color;
        }

        if (saveButton)
        {
            Image saveImg = saveButton.GetComponent<Image>();
            if (saveImg != null)
                originalSaveColor = saveImg.color;
        }
    }

    private void LoadSettings()
    {
        SelectQuestions(SettingsStore.GetDefaultQuestionCount());
    }

    private void SelectQuestions(int count)
    {
        if (count != 3 && count != 5 && count != 10)
            count = 3;

        selectedQuestions = count;
    }

    private void SaveSettings()
    {
        SettingsStore.SetDefaultQuestionCount(selectedQuestions);
        StartCoroutine(SaveButtonFeedback());
    }

    private void ResetProgress()
    {
        ProgressDataStore.ResetAllProgress();

        DashboardStatsBar stats = FindFirstObjectByType<DashboardStatsBar>();
        if (stats != null)
            stats.RefreshStats();

        StartCoroutine(ResetButtonFeedback());
    }

    private IEnumerator ResetButtonFeedback()
    {
        Image img = resetProgressButton ? resetProgressButton.GetComponent<Image>() : null;

        if (img != null)
            img.color = new Color(0.35f, 0.75f, 0.40f);

        if (resetButtonText != null)
            resetButtonText.text = "Progress Reset ✓";

        yield return new WaitForSeconds(2.5f);

        if (img != null)
            img.color = originalResetColor;

        if (resetButtonText != null)
            resetButtonText.text = "Reset All Progress";
    }

    private IEnumerator SaveButtonFeedback()
    {
        Image img = saveButton ? saveButton.GetComponent<Image>() : null;

        if (img != null)
            img.color = new Color(0.35f, 0.75f, 0.40f);

        if (saveButtonText != null)
            saveButtonText.text = "Settings Saved ✓";

        yield return new WaitForSeconds(2.5f);

        if (img != null)
            img.color = originalSaveColor;

        if (saveButtonText != null)
            saveButtonText.text = "Save Settings";
    }
}