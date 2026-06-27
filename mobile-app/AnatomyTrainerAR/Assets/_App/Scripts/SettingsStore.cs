using UnityEngine;

public static class SettingsStore
{
    private const string KEY_DEFAULT_QUESTIONS = "Settings_Default_Questions";

    public enum AIMode
    {
        OfflineFAQ = 0,
        OnlineAI = 1
    }

    // Legacy compatibility only
    public static AIMode GetAIMode()
    {
        return AIMode.OfflineFAQ;
    }

    // Legacy compatibility only
    public static void SetAIMode(AIMode mode)
    {
    }

    // Legacy compatibility only
    public static int GetDefaultDifficulty()
    {
        return 0;
    }

    // Legacy compatibility only
    public static void SetDefaultDifficulty(int value)
    {
    }

    public static int GetDefaultQuestionCount()
    {
        int saved = PlayerPrefs.GetInt(KEY_DEFAULT_QUESTIONS, 3);

        if (saved <= 3) return 3;
        if (saved <= 5) return 5;
        return 10;
    }

    public static void SetDefaultQuestionCount(int value)
    {
        int normalized;

        if (value <= 3) normalized = 3;
        else if (value <= 5) normalized = 5;
        else normalized = 10;

        PlayerPrefs.SetInt(KEY_DEFAULT_QUESTIONS, normalized);
        PlayerPrefs.Save();
    }
}