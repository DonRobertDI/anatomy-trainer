using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToQuizScene : MonoBehaviour
{
    public void GoBack()
    {
        SceneManager.LoadScene("QuizScene_new");
    }
}