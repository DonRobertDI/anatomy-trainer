using UnityEngine;
using UnityEngine.SceneManagement;

public class AskAIButton : MonoBehaviour
{
    [SerializeField] private string chatSceneName = "ChatScene";

    public void OpenChatScene()
    {
        SceneManager.LoadScene(chatSceneName);
    }
}
