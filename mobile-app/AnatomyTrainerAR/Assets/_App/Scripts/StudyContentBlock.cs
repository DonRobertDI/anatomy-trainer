using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class StudyContentBlock
{
    public string heading;

    [TextArea(2, 12)]
    public string body;

    public List<string> tags = new List<string>();

    public static string BlocksToPlainText(IReadOnlyList<StudyContentBlock> blocks)
    {
        if (blocks == null || blocks.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        for (int i = 0; i < blocks.Count; i++)
        {
            var b = blocks[i];
            if (b == null) continue;

            if (!string.IsNullOrWhiteSpace(b.heading))
                sb.AppendLine(b.heading.Trim());

            if (!string.IsNullOrWhiteSpace(b.body))
                sb.AppendLine(b.body.Trim());

            if (i < blocks.Count - 1) sb.AppendLine();
        }
        return sb.ToString().Trim();
    }
}