using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToPreviousScene : MonoBehaviour
{
    [SerializeField] private string fallbackSceneName = "DashboardScene";

    public void GoBack()
    {
        if (!string.IsNullOrEmpty(SceneReturnData.PreviousSceneName))
        {
            SceneManager.LoadScene(SceneReturnData.PreviousSceneName);
        }
        else
        {
            SceneManager.LoadScene(fallbackSceneName);
        }
    }
}