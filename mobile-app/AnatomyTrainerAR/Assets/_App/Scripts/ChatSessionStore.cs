using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[Serializable]
public class ChatMessageData
{
    public string role;   // "user" / "assistant" / "system"
    public string content;
}

[Serializable]
public class ChatSessionData
{
    public string id;
    public string organId;
    public string organName;
    public string title;
    public long createdUnix;
    public long updatedUnix;
    public List<ChatMessageData> messages = new();
}

public static class ChatSessionsStore
{
    [Serializable]
    class Wrapper
    {
        public string activeSessionId;
        public List<ChatSessionData> sessions = new();
    }

    static bool loaded;
    static Wrapper data = new Wrapper();

    static string FilePath => Path.Combine(Application.persistentDataPath, "chat_sessions.json");

    public static void Load()
    {
        if (loaded) return;
        loaded = true;

        if (!File.Exists(FilePath)) return;

        try
        {
            string json = File.ReadAllText(FilePath);
            var w = JsonUtility.FromJson<Wrapper>(json);
            if (w != null)
                data = w;
        }
        catch { /* ignore corrupted file */ }
    }

    public static void Save()
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(FilePath, json);
        }
        catch { }
    }

    public static List<ChatSessionData> GetAll(string organId = null)
    {
        Load();
        var list = data.sessions;
        if (!string.IsNullOrEmpty(organId))
            list = list.Where(s => s.organId == organId).ToList();

        return list
            .OrderByDescending(s => s.updatedUnix)
            .ToList();
    }

    public static ChatSessionData Get(string id)
    {
        Load();
        return data.sessions.FirstOrDefault(s => s.id == id);
    }

    public static string ActiveSessionId
    {
        get { Load(); return data.activeSessionId; }
        set { Load(); data.activeSessionId = value; Save(); }
    }

    public static ChatSessionData CreateNew(string organId, string organName)
    {
        Load();

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var s = new ChatSessionData
        {
            id = Guid.NewGuid().ToString("N"),
            organId = organId ?? "",
            organName = organName ?? "Ask AI",
            title = $"{(string.IsNullOrEmpty(organName) ? "Ask AI" : organName)} — New chat",
            createdUnix = now,
            updatedUnix = now,
            messages = new List<ChatMessageData>()
        };

        data.sessions.Insert(0, s);
        data.activeSessionId = s.id;
        Save();
        return s;
    }

    public static void Touch(ChatSessionData s)
    {
        if (s == null) return;
        s.updatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        Save();
    }
}