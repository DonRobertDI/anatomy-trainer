using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class JoinedClassCardUI : MonoBehaviour
{
    [Header("UI")]
    public Button cardButton;
    public TMP_Text classNameText;
    public TMP_Text classCodeText;

    [Header("Scene")]
    public string classQuizSceneName = "ClassQuizScene";

    private string classId;
    private string className;
    private string classCode;

    public void Setup(string newClassId, string newClassName, string newClassCode)
    {
        classId = newClassId;
        className = newClassName;
        classCode = newClassCode;

        Debug.Log("JoinedClassCardUI.Setup -> " + className + " | " + classCode);

        if (classNameText != null)
            classNameText.text = className;

        if (classCodeText != null)
            classCodeText.text = classCode;

        if (cardButton != null)
        {
            cardButton.onClick.RemoveAllListeners();
            cardButton.onClick.AddListener(OpenClassScene);
        }
    }

    private void OpenClassScene()
    {
        PlayerPrefs.SetString("selected_class_id", classId);
        PlayerPrefs.SetString("selected_class_name", className);
        PlayerPrefs.SetString("selected_class_code", classCode);
        PlayerPrefs.Save();

        SceneManager.LoadScene(classQuizSceneName);
    }
}