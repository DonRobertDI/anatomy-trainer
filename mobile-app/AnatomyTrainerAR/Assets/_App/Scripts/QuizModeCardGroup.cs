using UnityEngine;

public class QuizModeCardGroup : MonoBehaviour
{
    public QuizModeCard[] cards;

    void Start()
    {
        if (cards == null || cards.Length == 0)
            cards = GetComponentsInChildren<QuizModeCard>(true);

        QuizModeCard defaultCard = null;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null && cards[i].selectedOnStart)
            {
                defaultCard = cards[i];
                break;
            }
        }

        if (defaultCard == null && cards.Length > 0)
            defaultCard = cards[0];

        if (defaultCard != null)
            Select(defaultCard);
    }

    public void Select(QuizModeCard selectedCard)
    {
        if (cards == null) return;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null)
                cards[i].SetSelected(cards[i] == selectedCard);
        }
    }
}