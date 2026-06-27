using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BottomNavController : MonoBehaviour
{
    public Button btnStudy;
    public Button btnQuiz;
    public Button btnProgress;
    public Button btnChat;
    public Button btnSettings;

    // your scene names (must match exactly)
    public string studyScene = "StudyScene";
    public string quizScene = "QuizScene";
    public string progressScene = "ProgressScene";
    public string chatScene = "ChatScene";
    public string settingsScene = "SettingsScene";

    void Start()
    {
        Hook(btnStudy, studyScene);
        Hook(btnQuiz, quizScene);
        Hook(btnProgress, progressScene);
        Hook(btnChat, chatScene);
        Hook(btnSettings, settingsScene);
    }

    void Hook(Button b, string scene)
    {
        if (!b) return;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() =>
        {
            if (Application.CanStreamedLevelBeLoaded(scene))
                SceneManager.LoadScene(scene);
            else
                Debug.LogWarning($"{scene} not in Build Settings yet.");
        });
    }
}