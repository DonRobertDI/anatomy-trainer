using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;

public static class FAQTxtImporter
{
    [MenuItem("Tools/AnatomyTrainer/Import FAQ TXT (Selected OrganFAQSO)")]
    public static void ImportIntoSelected()
    {
        var faq = Selection.activeObject as OrganFAQSO;
        if (faq == null)
        {
            EditorUtility.DisplayDialog("FAQ Import",
                "Select an OrganFAQSO asset first (e.g., FAQ_Intestine).", "OK");
            return;
        }

        string path = EditorUtility.OpenFilePanel("Select FAQ txt", Application.dataPath, "txt");
        if (string.IsNullOrEmpty(path)) return;

        var lines = File.ReadAllLines(path);

        faq.items.Clear();

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

            var parts = line.Split('|');
            if (parts.Length < 2) continue;

            var item = new FAQItem
            {
                question = parts[0].Trim(),
                answer = parts[1].Trim(),
                keywords = (parts.Length >= 3)
                    ? parts[2]
                        .Split(',')
                        .Select(s => s.Trim())
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToList() // ✅ List<string>
                    : new List<string>() // ✅ List<string>
            };

            faq.items.Add(item);
        }

        EditorUtility.SetDirty(faq);
        AssetDatabase.SaveAssets();
        Debug.Log($"Imported {faq.items.Count} FAQ items into {faq.name}");
    }
}
#endif