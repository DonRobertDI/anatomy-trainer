using TMPro;
using UnityEngine;

public class ProgressOrganRowUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text organText;
    [SerializeField] private TMP_Text lessonText;
    [SerializeField] private TMP_Text masteryText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text lastStudiedText;

    public void Bind(ProgressDataStore.OrganProgress data, int completedSections, int totalSections)
    {
        if (organText) organText.text = data.organName;
        if (lessonText) lessonText.text = $"{completedSections}/{Mathf.Max(1, totalSections)}";
        if (masteryText) masteryText.text = $"{Mathf.RoundToInt(data.masteryPercent)}%";
        if (bestScoreText) bestScoreText.text = $"{Mathf.RoundToInt(data.bestScorePercent)}%";
        if (lastStudiedText) lastStudiedText.text = FormatLastStudied(data.lastStudiedTicks);
    }

    private string FormatLastStudied(long ticks)
    {
        if (ticks <= 0) return "—";

        var date = new System.DateTime(ticks);
        var now = System.DateTime.Now;
        var diff = now.Date - date.Date;

        if (diff.Days <= 0) return "Today";
        if (diff.Days == 1) return "Yesterday";
        if (diff.Days < 7) return $"{diff.Days}d ago";

        return date.ToString("MMM d");
    }
}