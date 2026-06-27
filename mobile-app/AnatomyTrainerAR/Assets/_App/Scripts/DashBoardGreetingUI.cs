using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using TMPro;
using UnityEngine;

public class DashboardGreetingUI : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text helloText;

    [Header("Fallback")]
    public string fallbackGreeting = "Hello!";

    private FirebaseAuth auth;
    private FirebaseFirestore db;

    private void Start()
    {
        if (helloText != null)
            helloText.text = fallbackGreeting;

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result != DependencyStatus.Available)
            {
                Debug.LogError("Firebase not ready: " + task.Result);
                return;
            }

            auth = FirebaseAuth.DefaultInstance;
            db = FirebaseFirestore.DefaultInstance;

            LoadGreeting();
        });
    }

    private void LoadGreeting()
    {
        if (auth == null || db == null)
            return;

        FirebaseUser user = auth.CurrentUser;

        if (user == null)
        {
            Debug.LogWarning("No logged in user found.");
            return;
        }

        db.Collection("users")
          .Document(user.UserId)
          .GetSnapshotAsync()
          .ContinueWithOnMainThread(task =>
          {
              if (task.IsCanceled || task.IsFaulted)
              {
                  Debug.LogError("Failed to load user document: " + task.Exception);
                  return;
              }

              DocumentSnapshot doc = task.Result;

              if (doc == null || !doc.Exists)
              {
                  Debug.LogWarning("User document not found.");
                  return;
              }

              string firstName = doc.ContainsField("firstName")
                  ? doc.GetValue<string>("firstName")
                  : "";

              if (helloText != null)
              {
                  if (!string.IsNullOrEmpty(firstName))
                      helloText.text = "Hello, " + firstName + "!";
                  else
                      helloText.text = fallbackGreeting;
              }
          });
    }
}