using UnityEngine;

public class UserSessionManager : MonoBehaviour
{
    public static UserSessionManager Instance;

    public string UserId;
    public string UserRole;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}