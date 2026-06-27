using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum StudySection
{
    Overview,
    Anatomy,
    Physiology,
    Nursing,
    FAQs,
    CommonDisorders,
    Glossary,
    References
}

public static class ProgressStore
{
    [Serializable]
    public class OrganProgress
    {
        public string organId;
        public List<string> completedSections = new(); // keys like "overview","anatomy"...
        public string lastSectionKey;
        public long lastOpenedUnix;

        public int bestQuizScore;
        public int lastQuizScore;
        public int quizzesTaken;
    }

    [Serializable]
    public class QuizHistory
    {
        public string organId;      // "all" allowed
        public string mode;         // "mcq","tf","case"
        public string difficulty;   // "easy","medium","hard"
        public int scorePercent;
        public long unix;
    }

    [Serializable]
    public class SaveData
    {
        public List<OrganProgress> organs = new();
        public string lastOrganId;
        public string lastSectionKey;
        public List<QuizHistory> recentQuizzes = new(); // keep last ~20
    }

    static SaveData _cache;
    static bool _loaded;

    static string SavePath => Path.Combine(Application.persistentDataPath, "anatomy_progress.json");

    public static SaveData Data => Load();

    public static SaveData Load()
    {
        if (_loaded && _cache != null) return _cache;

        _loaded = true;

        if (!File.Exists(SavePath))
        {
            _cache = new SaveData();
            return _cache;
        }

        try
        {
            var json = File.ReadAllText(SavePath);
            _cache = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }
        catch
        {
            _cache = new SaveData();
        }

        return _cache;
    }

    public static void Save()
    {
        if (_cache == null) _cache = new SaveData();

        try
        {
            var json = JsonUtility.ToJson(_cache, true);
            File.WriteAllText(SavePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("ProgressStore save failed: " + e.Message);
        }
    }

    static string Key(StudySection section) => section.ToString().ToLowerInvariant();

    public static OrganProgress GetOrCreateOrgan(string organId)
    {
        if (string.IsNullOrEmpty(organId)) organId = "unknown";

        var d = Data;
        var p = d.organs.Find(x => x.organId == organId);
        if (p != null) return p;

        p = new OrganProgress { organId = organId };
        d.organs.Add(p);
        Save();
        return p;
    }

    public static void SetLastVisited(string organId, StudySection section)
    {
        var d = Data;
        d.lastOrganId = organId;
        d.lastSectionKey = Key(section);

        var p = GetOrCreateOrgan(organId);
        p.lastSectionKey = Key(section);
        p.lastOpenedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        Save();
    }

    public static bool IsSectionComplete(string organId, StudySection section)
    {
        var p = GetOrCreateOrgan(organId);
        return p.completedSections.Contains(Key(section));
    }

    public static void MarkSectionComplete(string organId, StudySection section)
    {
        var p = GetOrCreateOrgan(organId);
        var k = Key(section);
        if (!p.completedSections.Contains(k))
            p.completedSections.Add(k);

        Save();
    }

    public static int CompletionPercent(string organId)
    {
        // 6 tabs = 6 sections
        var p = GetOrCreateOrgan(organId);
        var done = Mathf.Clamp(p.completedSections.Count, 0, 6);
        return Mathf.RoundToInt((done / 6f) * 100f);
    }

    public static bool IsOrganComplete(string organId) => CompletionPercent(organId) >= 100;

    public static void RecordQuiz(string organId, string mode, string difficulty, int scorePercent)
    {
        var d = Data;

        var p = GetOrCreateOrgan(organId);
        p.quizzesTaken += 1;
        p.lastQuizScore = scorePercent;
        p.bestQuizScore = Mathf.Max(p.bestQuizScore, scorePercent);

        d.recentQuizzes.Insert(0, new QuizHistory
        {
            organId = string.IsNullOrEmpty(organId) ? "all" : organId,
            mode = mode,
            difficulty = difficulty,
            scorePercent = scorePercent,
            unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });

        if (d.recentQuizzes.Count > 20) d.recentQuizzes.RemoveRange(20, d.recentQuizzes.Count - 20);

        Save();
    }

    public static void ResetAll()
    {
        _cache = new SaveData();
        _loaded = true;

        try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch { }
    }

    public static string GetLastOrganId()
    {
        return Data != null ? Data.lastOrganId : null;
    }

    public static void MarkCompleted(string organId)
    {
        var p = GetOrCreateOrgan(organId);

        // mark ALL sections complete
        p.completedSections.Clear();
        foreach (StudySection s in (StudySection[])System.Enum.GetValues(typeof(StudySection)))
            p.completedSections.Add(s.ToString().ToLowerInvariant());

        // also update "last visited"
        Data.lastOrganId = organId;
        Data.lastSectionKey = "overview";
        p.lastOpenedUnix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        Save();
    }
}