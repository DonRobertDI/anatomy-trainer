using UnityEngine;
using UnityEngine.SceneManagement;

public class AndroidBackHandler : MonoBehaviour
{
    public DrawerController drawer;
    public string backSceneName = "MainAR"; // set this in Inspector

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return; // Android back / Esc

        // 1) close drawer first
        if (drawer != null && drawer.IsOpen)
        {
            drawer.Close();
            return;
        }

        // 2) drawer closed -> go back to previous scene
        if (!string.IsNullOrEmpty(backSceneName))
            SceneManager.LoadScene(backSceneName);
    }
}