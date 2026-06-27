using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class ProgressDataStore
{
    private const string PROGRESS_KEY = "ProgressScene_OrganProgress";
    private const string HISTORY_KEY = "ProgressScene_QuizHistory";

    public const string LatestQuizTitleKey = "Progress_LatestQuizTitle";
    public const string LatestQuizScoreKey = "Progress_LatestQuizScore";
    public const string LatestQuizTotalKey = "Progress_LatestQuizTotal";

    [Serializable]
    public class OrganProgress
    {
        public string organId;
        public string organName;
        public int lessonsCompleted;
        public int totalLessons;
        public float masteryPercent;
        public float bestScorePercent;
        public long lastStudiedTicks;
    }

    [Serializable]
    public class QuizHistoryItem
    {
        public string organId;
        public string organName;
        public string mode;
        public string difficulty;

        // NEW
        public string quizTitle;
        public int rawScore;
        public int totalPossible;
        public string source;

        public float scorePercent;
        public long dateTicks;
    }

    [Serializable]
    private class OrganProgressListWrapper
    {
        public List<OrganProgress> items = new List<OrganProgress>();
    }

    [Serializable]
    private class QuizHistoryListWrapper
    {
        public List<QuizHistoryItem> items = new List<QuizHistoryItem>();
    }

    public static readonly string[] DefaultOrganIds =
    {
        "heart",
        "lungs",
        "kidney",
        "liver",
        "stomach",
        "intestine",
        "pancreas"
    };

    public static readonly string[] DefaultOrganNames =
    {
        "Heart",
        "Lungs",
        "Kidney",
        "Liver",
        "Stomach",
        "Intestines",
        "Pancreas"
    };

    public static readonly StudySection[] AllTrackedSections =
    {
        StudySection.Overview,
        StudySection.Anatomy,
        StudySection.Physiology,
        StudySection.Nursing,
        StudySection.FAQs,
        StudySection.CommonDisorders,
        StudySection.Glossary,
        StudySection.References
    };

    public static readonly StudySection[] CoreMasterySections =
    {
        StudySection.Overview,
        StudySection.Anatomy,
        StudySection.Physiology,
        StudySection.Nursing,
        StudySection.CommonDisorders,
        StudySection.Glossary
    };

    public static List<OrganProgress> LoadOrganProgress()
    {
        List<OrganProgress> items;

        if (!PlayerPrefs.HasKey(PROGRESS_KEY))
        {
            items = CreateDefaultOrgans();
            RefreshAllDerivedProgress(items);
            SaveOrganProgress(items);
            return items;
        }

        string json = PlayerPrefs.GetString(PROGRESS_KEY, "");
        if (string.IsNullOrEmpty(json))
        {
            items = CreateDefaultOrgans();
            RefreshAllDerivedProgress(items);
            SaveOrganProgress(items);
            return items;
        }

        var wrapper = JsonUtility.FromJson<OrganProgressListWrapper>(json);
        if (wrapper == null || wrapper.items == null || wrapper.items.Count == 0)
        {
            items = CreateDefaultOrgans();
            RefreshAllDerivedProgress(items);
            SaveOrganProgress(items);
            return items;
        }

        items = wrapper.items;
        EnsureAllTrackedOrgansExist(items);
        RefreshAllDerivedProgress(items);
        SaveOrganProgress(items);

        return items;
    }

    public static void SaveOrganProgress(List<OrganProgress> items)
    {
        var wrapper = new OrganProgressListWrapper { items = items ?? new List<OrganProgress>() };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(PROGRESS_KEY, json);
        PlayerPrefs.Save();
    }

    public static List<QuizHistoryItem> LoadQuizHistory()
    {
        if (!PlayerPrefs.HasKey(HISTORY_KEY))
            return new List<QuizHistoryItem>();

        string json = PlayerPrefs.GetString(HISTORY_KEY, "");
        if (string.IsNullOrEmpty(json))
            return new List<QuizHistoryItem>();

        var wrapper = JsonUtility.FromJson<QuizHistoryListWrapper>(json);
        return wrapper != null && wrapper.items != null
            ? wrapper.items.OrderByDescending(x => x.dateTicks).ToList()
            : new List<QuizHistoryItem>();
    }

    public static void SaveQuizHistory(List<QuizHistoryItem> items)
    {
        var wrapper = new QuizHistoryListWrapper
        {
            items = (items ?? new List<QuizHistoryItem>())
                .OrderByDescending(x => x.dateTicks)
                .ToList()
        };

        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(HISTORY_KEY, json);
        PlayerPrefs.Save();
    }

    // Legacy/general method kept for compatibility
    public static void RecordQuizResult(
        string organId,
        string organName,
        string mode,
        string difficulty,
        int scoreCorrect,
        int totalQuestions
    )
    {
        if (string.IsNullOrWhiteSpace(organId))
            organId = "general";

        if (totalQuestions <= 0)
            totalQuestions = 1;

        float scorePercent = (scoreCorrect / (float)totalQuestions) * 100f;
        long nowTicks = DateTime.Now.Ticks;

        var history = LoadQuizHistory();
        history.Insert(0, new QuizHistoryItem
        {
            organId = organId,
            organName = string.IsNullOrWhiteSpace(organName) ? GetDefaultOrganName(organId) : organName,
            mode = mode,
            difficulty = difficulty,
            quizTitle = string.IsNullOrWhiteSpace(mode) ? "Quiz" : mode,
            rawScore = scoreCorrect,
            totalPossible = totalQuestions,
            source = "legacy",
            scorePercent = scorePercent,
            dateTicks = nowTicks
        });

        if (history.Count > 30)
            history.RemoveRange(30, history.Count - 30);

        SaveQuizHistory(history);

        // Keep latest summary too
        PlayerPrefs.SetString(LatestQuizTitleKey, string.IsNullOrWhiteSpace(mode) ? "Quiz" : mode);
        PlayerPrefs.SetInt(LatestQuizScoreKey, scoreCorrect);
        PlayerPrefs.SetInt(LatestQuizTotalKey, totalQuestions);
        PlayerPrefs.Save();

        var organs = LoadOrganProgress();
        var organ = GetOrCreateOrgan(organs, organId, organName);
        organ.lastStudiedTicks = nowTicks;

        RefreshAllDerivedProgress(organs, history);
        SaveOrganProgress(organs);
    }

    // NEW: use this for instructor-created quizzes
    public static void RecordInstructorQuizResult(string quizTitle, int scoreCorrect, int totalQuestions)
    {
        if (totalQuestions <= 0)
            totalQuestions = 1;

        float scorePercent = (scoreCorrect / (float)totalQuestions) * 100f;
        long nowTicks = DateTime.Now.Ticks;

        string safeTitle = string.IsNullOrWhiteSpace(quizTitle) ? "Instructor Quiz" : quizTitle.Trim();

        var history = LoadQuizHistory();
        history.Insert(0, new QuizHistoryItem
        {
            organId = "general",
            organName = "Instructor Quiz",
            mode = "instructor_quiz",
            difficulty = "general",
            quizTitle = safeTitle,
            rawScore = scoreCorrect,
            totalPossible = totalQuestions,
            source = "instructor",
            scorePercent = scorePercent,
            dateTicks = nowTicks
        });

        if (history.Count > 30)
            history.RemoveRange(30, history.Count - 30);

        SaveQuizHistory(history);

        PlayerPrefs.SetString(LatestQuizTitleKey, safeTitle);
        PlayerPrefs.SetInt(LatestQuizScoreKey, scoreCorrect);
        PlayerPrefs.SetInt(LatestQuizTotalKey, totalQuestions);
        PlayerPrefs.Save();
    }

    public static QuizHistoryItem GetLatestQuizHistory()
    {
        var history = LoadQuizHistory();
        return history.Count > 0 ? history[0] : null;
    }

    public static float GetAverageQuizScore()
    {
        var history = LoadQuizHistory();
        return history.Count > 0 ? history.Average(x => x.scorePercent) : 0f;
    }

    public static int GetQuizCount()
    {
        return LoadQuizHistory().Count;
    }

    public static float GetLatestQuizScorePercent()
    {
        int raw = PlayerPrefs.GetInt(LatestQuizScoreKey, 0);
        int total = PlayerPrefs.GetInt(LatestQuizTotalKey, 0);

        if (total > 0)
            return (raw / (float)total) * 100f;

        var latest = GetLatestQuizHistory();
        return latest != null ? latest.scorePercent : 0f;
    }

    public static string GetLatestQuizTitle()
    {
        string title = PlayerPrefs.GetString(LatestQuizTitleKey, "").Trim();
        if (!string.IsNullOrWhiteSpace(title))
            return title;

        var latest = GetLatestQuizHistory();
        if (latest != null && !string.IsNullOrWhiteSpace(latest.quizTitle))
            return latest.quizTitle;

        return "No quiz yet";
    }

    public static void MarkLessonStudied(string organId, string organName, int totalLessonsForOrgan = 1)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return;

        long nowTicks = DateTime.Now.Ticks;
        var organs = LoadOrganProgress();
        var organ = GetOrCreateOrgan(organs, organId, organName);

        organ.lastStudiedTicks = nowTicks;
        organ.totalLessons = Mathf.Max(1, AllTrackedSections.Length);

        RefreshAllDerivedProgress(organs);
        SaveOrganProgress(organs);
    }

    public static void RefreshAllDerivedProgress(List<OrganProgress> organs = null, List<QuizHistoryItem> history = null)
    {
        if (organs == null)
            organs = LoadOrganProgress();

        if (history == null)
            history = LoadQuizHistory();

        EnsureAllTrackedOrgansExist(organs);

        foreach (var organ in organs)
        {
            if (organ == null || string.IsNullOrWhiteSpace(organ.organId))
                continue;

            organ.organName = string.IsNullOrWhiteSpace(organ.organName)
                ? GetDefaultOrganName(organ.organId)
                : organ.organName;

            organ.totalLessons = AllTrackedSections.Length;
            organ.lessonsCompleted = GetCompletedSectionCount(organ.organId, AllTrackedSections);
            organ.bestScorePercent = GetBestQuizScoreInternal(history, organ.organId);

            float studyCompletion = GetCompletionPercent(organ.organId, CoreMasterySections);
            float quizAverage = GetRecentQuizAverageInternal(history, organ.organId, 5, 0f);

            organ.masteryPercent = CalculateMasteryPercent(studyCompletion, quizAverage);
        }
    }

    public static bool IsSectionCompleted(string organId, StudySection section)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return false;

        return PlayerPrefs.GetInt(GetSectionKey(organId, section), 0) == 1;
    }

    public static string GetSectionKey(string organId, StudySection section)
    {
        return $"OrganComplete_{organId}_{section}";
    }

    public static int GetCompletedSectionCount(string organId, StudySection[] sections = null)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return 0;

        var source = sections ?? AllTrackedSections;
        int count = 0;

        for (int i = 0; i < source.Length; i++)
        {
            if (IsSectionCompleted(organId, source[i]))
                count++;
        }

        return count;
    }

    public static float GetCompletionPercent(string organId, StudySection[] sections = null)
    {
        var source = sections ?? AllTrackedSections;
        if (source == null || source.Length == 0)
            return 0f;

        int completed = GetCompletedSectionCount(organId, source);
        return (completed / (float)source.Length) * 100f;
    }

    public static float GetRecentQuizAverage(string organId, int takeCount = 5, float defaultValue = 0f)
    {
        return GetRecentQuizAverageInternal(LoadQuizHistory(), organId, takeCount, defaultValue);
    }

    public static bool HasQuizHistory(string organId)
    {
        var history = LoadQuizHistory();
        return history.Any(x => x != null && string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsOrganMastered(string organId)
    {
        return GetCompletedSectionCount(organId, CoreMasterySections) >= CoreMasterySections.Length;
    }

    public static float CalculateMasteryPercent(float studyCompletionPercent, float quizAveragePercent)
    {
        float mastery =
            (Mathf.Clamp(studyCompletionPercent, 0f, 100f) * 0.40f) +
            (Mathf.Clamp(quizAveragePercent, 0f, 100f) * 0.60f);

        return Mathf.Clamp(mastery, 0f, 100f);
    }

    public static void ResetAllProgress()
    {
        PlayerPrefs.DeleteKey(PROGRESS_KEY);
        PlayerPrefs.DeleteKey(HISTORY_KEY);

        PlayerPrefs.DeleteKey(LatestQuizTitleKey);
        PlayerPrefs.DeleteKey(LatestQuizScoreKey);
        PlayerPrefs.DeleteKey(LatestQuizTotalKey);

        foreach (var organ in DefaultOrganIds)
        {
            foreach (var section in AllTrackedSections)
            {
                PlayerPrefs.DeleteKey(GetSectionKey(organ, section));
            }
        }

        PlayerPrefs.Save();
    }

    private static List<OrganProgress> CreateDefaultOrgans()
    {
        var list = new List<OrganProgress>();

        for (int i = 0; i < DefaultOrganIds.Length; i++)
        {
            list.Add(new OrganProgress
            {
                organId = DefaultOrganIds[i],
                organName = DefaultOrganNames[i],
                lessonsCompleted = 0,
                totalLessons = AllTrackedSections.Length,
                masteryPercent = 0f,
                bestScorePercent = 0f,
                lastStudiedTicks = 0
            });
        }

        return list;
    }

    private static void EnsureAllTrackedOrgansExist(List<OrganProgress> list)
    {
        for (int i = 0; i < DefaultOrganIds.Length; i++)
        {
            bool exists = list.Exists(x => x != null && string.Equals(x.organId, DefaultOrganIds[i], StringComparison.OrdinalIgnoreCase));
            if (!exists)
            {
                list.Add(new OrganProgress
                {
                    organId = DefaultOrganIds[i],
                    organName = DefaultOrganNames[i],
                    lessonsCompleted = 0,
                    totalLessons = AllTrackedSections.Length,
                    masteryPercent = 0f,
                    bestScorePercent = 0f,
                    lastStudiedTicks = 0
                });
            }
        }
    }

    private static OrganProgress GetOrCreateOrgan(List<OrganProgress> organs, string organId, string organName)
    {
        var organ = organs.Find(x => x != null && string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase));
        if (organ != null)
        {
            if (!string.IsNullOrWhiteSpace(organName))
                organ.organName = organName;
            return organ;
        }

        organ = new OrganProgress
        {
            organId = organId,
            organName = string.IsNullOrWhiteSpace(organName) ? GetDefaultOrganName(organId) : organName,
            lessonsCompleted = 0,
            totalLessons = AllTrackedSections.Length,
            masteryPercent = 0f,
            bestScorePercent = 0f,
            lastStudiedTicks = 0
        };

        organs.Add(organ);
        return organ;
    }

    private static string GetDefaultOrganName(string organId)
    {
        for (int i = 0; i < DefaultOrganIds.Length; i++)
        {
            if (string.Equals(DefaultOrganIds[i], organId, StringComparison.OrdinalIgnoreCase))
                return DefaultOrganNames[i];
        }

        if (string.IsNullOrWhiteSpace(organId))
            return "Unknown";

        return char.ToUpper(organId[0]) + organId.Substring(1).ToLowerInvariant();
    }

    private static float GetRecentQuizAverageInternal(List<QuizHistoryItem> history, string organId, int takeCount, float defaultValue)
    {
        if (history == null || string.IsNullOrWhiteSpace(organId))
            return defaultValue;

        var matches = history
            .Where(x => x != null && string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.dateTicks)
            .Take(Mathf.Max(1, takeCount))
            .ToList();

        if (matches.Count == 0)
            return defaultValue;

        return matches.Average(x => x.scorePercent);
    }

    private static float GetBestQuizScoreInternal(List<QuizHistoryItem> history, string organId)
    {
        if (history == null || string.IsNullOrWhiteSpace(organId))
            return 0f;

        var matches = history
            .Where(x => x != null && string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
            return 0f;

        return matches.Max(x => x.scorePercent);
    }
}