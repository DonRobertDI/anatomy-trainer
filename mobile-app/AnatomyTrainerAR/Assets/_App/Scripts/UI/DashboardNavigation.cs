using UnityEngine;
using UnityEngine.SceneManagement;

public class DashboardNavigation : MonoBehaviour
{
    public void OpenAR()
    {
        SceneManager.LoadScene("MainAR");
    }

    public void OpenStudy()
    {
        SceneManager.LoadScene("StudyScene");
    }

    public void OpenQuiz()
    {
        SceneManager.LoadScene("QuizScene_new");
    }

    public void OpenAI()
    {
        SceneManager.LoadScene("ChatScene");
    }

    public void OpenProgress()
    {
        SceneManager.LoadScene("ProgressScene");
    }

    public void OpenSettings()
    {
        SceneManager.LoadScene("SettingsScene");
    }
}