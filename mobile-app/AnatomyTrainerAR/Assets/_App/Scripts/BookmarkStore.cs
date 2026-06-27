using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class BookmarkStore
{
    [Serializable]
    public class BookmarkItem
    {
        public string organId;
        public string organName;
        public string sectionKey;
        public long savedUnix;
    }

    [Serializable]
    private class BookmarkWrapper
    {
        public List<BookmarkItem> items = new List<BookmarkItem>();
    }

    private const string BOOKMARKS_KEY = "StudyScene_Bookmarks";

    public static List<BookmarkItem> Load()
    {
        if (!PlayerPrefs.HasKey(BOOKMARKS_KEY))
            return new List<BookmarkItem>();

        string json = PlayerPrefs.GetString(BOOKMARKS_KEY, "");
        if (string.IsNullOrWhiteSpace(json))
            return new List<BookmarkItem>();

        var wrapper = JsonUtility.FromJson<BookmarkWrapper>(json);
        if (wrapper == null || wrapper.items == null)
            return new List<BookmarkItem>();

        return wrapper.items
            .OrderByDescending(x => x.savedUnix)
            .ToList();
    }

    public static void Save(List<BookmarkItem> items)
    {
        var wrapper = new BookmarkWrapper { items = items ?? new List<BookmarkItem>() };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(BOOKMARKS_KEY, json);
        PlayerPrefs.Save();
    }

    public static bool IsBookmarked(string organId, StudySection section)
    {
        string key = SectionToKey(section);
        var items = Load();

        return items.Any(x =>
            string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.sectionKey, key, StringComparison.OrdinalIgnoreCase));
    }

    public static void ToggleBookmark(string organId, string organName, StudySection section)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return;

        string key = SectionToKey(section);
        var items = Load();

        var existing = items.FirstOrDefault(x =>
            string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.sectionKey, key, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            items.Remove(existing);
        }
        else
        {
            items.Add(new BookmarkItem
            {
                organId = organId,
                organName = organName,
                sectionKey = key,
                savedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        Save(items);
    }

    public static void RemoveBookmark(string organId, StudySection section)
    {
        string key = SectionToKey(section);
        var items = Load();

        items.RemoveAll(x =>
            string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(x.sectionKey, key, StringComparison.OrdinalIgnoreCase));

        Save(items);
    }

    public static string SectionToKey(StudySection section)
    {
        return section.ToString();
    }

    public static StudySection KeyToSection(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return StudySection.Overview;

        if (Enum.TryParse(key, true, out StudySection section))
            return section;

        return StudySection.Overview;
    }
}