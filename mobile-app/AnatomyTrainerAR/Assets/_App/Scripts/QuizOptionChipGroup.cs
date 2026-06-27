using UnityEngine;

public class QuizOptionChipGroup : MonoBehaviour
{
    public QuizOptionChip[] chips;

    void Start()
    {
        if (chips == null || chips.Length == 0)
            chips = GetComponentsInChildren<QuizOptionChip>(true);

        QuizOptionChip defaultChip = null;

        for (int i = 0; i < chips.Length; i++)
        {
            if (chips[i] != null && chips[i].selectedOnStart)
            {
                defaultChip = chips[i];
                break;
            }
        }

        if (defaultChip == null && chips.Length > 0)
            defaultChip = chips[0];

        if (defaultChip != null)
            Select(defaultChip);
    }

    public void Select(QuizOptionChip selectedChip)
    {
        if (chips == null) return;

        for (int i = 0; i < chips.Length; i++)
        {
            if (chips[i] != null)
                chips[i].SetSelected(chips[i] == selectedChip);
        }
    }
}