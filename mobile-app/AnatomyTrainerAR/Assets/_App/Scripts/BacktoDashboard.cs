using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToDashboardButton : MonoBehaviour
{
    [SerializeField] private string sceneName = "DashboardScene";

    public void GoBack()
    {
        SceneManager.LoadScene(sceneName);
    }
}