using UnityEngine;
using UnityEngine.SceneManagement;

public class AuthSceneNavigator : MonoBehaviour
{
    public void GoToLogin()
    {
        Debug.Log("GoToLogin clicked");
        SceneManager.LoadScene("LoginScene");
    }

    public void GoToSignUp()
    {
        Debug.Log("GoToSignUp clicked");
        SceneManager.LoadScene("SignUpScene");
    }
}