using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseInit : MonoBehaviour
{
    public static bool IsReady { get; private set; }
    public static FirebaseAuth Auth { get; private set; }
    public static FirebaseFirestore DB { get; private set; }

    private static bool isInitializing = false;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (IsReady || isInitializing)
            return;

        isInitializing = true;

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            isInitializing = false;

            if (task.Result == DependencyStatus.Available)
            {
                Auth = FirebaseAuth.DefaultInstance;
                DB = FirebaseFirestore.DefaultInstance;
                IsReady = true;
                Debug.Log("Firebase initialized successfully.");
            }
            else
            {
                Debug.LogError("Firebase dependency error: " + task.Result);
                IsReady = false;
            }
        });
    }
}