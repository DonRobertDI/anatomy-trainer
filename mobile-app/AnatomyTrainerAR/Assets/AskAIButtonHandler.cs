using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AskAIButtonHandler : MonoBehaviour
{
    [Header("UI")]
    public TMP_InputField askInput;

    [Header("Scene")]
    public string chatSceneName = "ChatScene";

    public void OnAskAIClick()
    {
        if (askInput == null) return;

        string question = askInput.text.Trim();

        // Don't open ChatScene if empty
        if (string.IsNullOrEmpty(question))
        {
            Debug.Log("Ask AI input is empty.");
            return;
        }

        // Save question for ChatScene
        PlayerPrefs.SetString("AskAI_Question", question);
        PlayerPrefs.Save();

        // Load ChatScene
        SceneManager.LoadScene(chatSceneName);
    }
}
