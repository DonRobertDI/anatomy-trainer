using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigator : MonoBehaviour
{
    public void LoadSceneByName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Scene name is empty.");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void LoadDashboard()
    {
        SceneManager.LoadScene("DashboardScene");
    }

    public void QuitApp()
    {
        Application.Quit();
    }
}