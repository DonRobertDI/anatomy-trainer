using UnityEngine;

public class WebcamTest : MonoBehaviour
{
    void Start()
    {
        foreach (var cam in WebCamTexture.devices)
        {
            Debug.Log("Camera: " + cam.name);
        }
    }
}
