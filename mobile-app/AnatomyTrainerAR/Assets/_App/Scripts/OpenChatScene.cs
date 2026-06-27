using UnityEngine;
using UnityEngine.SceneManagement;

public class OpenChatScene : MonoBehaviour
{
    [SerializeField] private string chatSceneName = "ChatScene";

    public void OpenChat()
    {
        PlayerPrefs.SetString("PreviousScene", SceneManager.GetActiveScene().name);
        SceneManager.LoadScene(chatSceneName);
    }
}