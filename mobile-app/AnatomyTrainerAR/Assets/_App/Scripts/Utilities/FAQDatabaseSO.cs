using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

[CreateAssetMenu(menuName = "AnatomyTrainer/FAQ Database", fileName = "DB_FAQ")]
public class FAQDatabaseSO : ScriptableObject
{
    [SerializeField] private List<OrganFaqs> organFaqs = new List<OrganFaqs>();

    public IReadOnlyList<OrganFaqs> OrganFaqEntries => organFaqs;
    public IReadOnlyList<OrganFaqs> organs => organFaqs;

    public OrganFaqs FindById(string organId)
    {
        if (string.IsNullOrWhiteSpace(organId)) return null;

        for (int i = 0; i < organFaqs.Count; i++)
        {
            var x = organFaqs[i];
            if (x == null) continue;

            if (string.Equals(x.organId, organId, StringComparison.OrdinalIgnoreCase))
                return x;
        }

        return null;
    }

    public List<FAQItem> GetItemsForOrgan(string organId)
    {
        var result = new List<FAQItem>();

        if (!string.IsNullOrWhiteSpace(organId))
        {
            var organ = FindById(organId);
            if (organ != null && organ.faqs != null)
            {
                for (int i = 0; i < organ.faqs.Count; i++)
                {
                    var item = organ.faqs[i];
                    if (IsValid(item))
                        result.Add(item);
                }
            }

            return result;
        }

        for (int i = 0; i < organFaqs.Count; i++)
        {
            var organ = organFaqs[i];
            if (organ == null || organ.faqs == null) continue;

            for (int j = 0; j < organ.faqs.Count; j++)
            {
                var item = organ.faqs[j];
                if (IsValid(item))
                    result.Add(item);
            }
        }

        return result;
    }

    public bool TryGetBestMatch(string organId, string query, out FAQItem bestItem, out int bestScore)
    {
        bestItem = null;
        bestScore = 0;

        if (string.IsNullOrWhiteSpace(query))
            return false;

        var pool = GetItemsForOrgan(organId);
        if (pool.Count == 0 && !string.IsNullOrWhiteSpace(organId))
            pool = GetItemsForOrgan(null);

        for (int i = 0; i < pool.Count; i++)
        {
            var item = pool[i];
            int score = ScoreItem(item, query, organId);

            if (score > bestScore)
            {
                bestScore = score;
                bestItem = item;
            }
        }

        return bestItem != null && bestScore > 0;
    }

    public List<FAQItem> GetSuggestions(string organId, string query, int maxResults = 5, FAQItem exclude = null)
    {
        var pool = GetItemsForOrgan(organId);
        if (pool.Count == 0 && !string.IsNullOrWhiteSpace(organId))
            pool = GetItemsForOrgan(null);

        if (pool.Count == 0)
            return new List<FAQItem>();

        if (string.IsNullOrWhiteSpace(query))
        {
            return pool
                .Where(x => x != null && x != exclude)
                .Take(maxResults)
                .ToList();
        }

        var scored = pool
            .Where(x => x != null && x != exclude)
            .Select(x => new FAQScoreResult
            {
                item = x,
                score = ScoreItem(x, query, organId)
            })
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score)
            .ThenBy(x => x.item.question)
            .Take(maxResults)
            .Select(x => x.item)
            .ToList();

        if (scored.Count == 0 && !string.IsNullOrWhiteSpace(organId))
        {
            return pool
                .Where(x => x != null && x != exclude)
                .Take(maxResults)
                .ToList();
        }

        return scored;
    }

    private bool IsValid(FAQItem item)
    {
        return item != null && !string.IsNullOrWhiteSpace(item.question);
    }

    private int ScoreItem(FAQItem item, string query, string organId)
    {
        if (item == null || string.IsNullOrWhiteSpace(query))
            return 0;

        string q = Normalize(query);
        string question = Normalize(item.question);
        string answer = Normalize(item.answer);
        string organ = Normalize(organId);

        if (string.IsNullOrWhiteSpace(q))
            return 0;

        int score = 0;

        if (question == q)
            score += 300;

        if (!string.IsNullOrWhiteSpace(question) && question.Contains(q) && q.Length >= 4)
            score += 120;

        if (!string.IsNullOrWhiteSpace(answer) && answer.Contains(q) && q.Length >= 5)
            score += 15;

        if (!string.IsNullOrWhiteSpace(organ))
        {
            if (q == organ)
                score += 15;
            else if (q.Contains(organ))
                score += 8;
        }

        var tokens = Tokenize(q);

        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i];
            if (token.Length < 2) continue;

            if (question.Contains(token)) score += 18;
            if (answer.Contains(token)) score += 4;

            if (item.keywords != null)
            {
                for (int k = 0; k < item.keywords.Count; k++)
                {
                    string keyword = Normalize(item.keywords[k]);
                    if (string.IsNullOrWhiteSpace(keyword)) continue;

                    if (keyword == q) score += 140;
                    else if (keyword.Contains(q) || q.Contains(keyword)) score += 40;

                    if (keyword.Contains(token)) score += 24;
                }
            }
        }

        return score;
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        value = value.ToLowerInvariant();
        value = Regex.Replace(value, @"[^a-z0-9\s]", " ");
        value = Regex.Replace(value, @"\s+", " ").Trim();

        return value;
    }

    private static List<string> Tokenize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return new List<string>();

        return value
            .Split(' ')
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();
    }

    [Serializable]
    public class OrganFaqs
    {
        public string organId;
        public List<FAQItem> faqs = new List<FAQItem>();
        public List<FAQItem> items => faqs;
    }

    private class FAQScoreResult
    {
        public FAQItem item;
        public int score;
    }
}