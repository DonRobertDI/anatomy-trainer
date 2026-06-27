using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuizMode
{
    MCQ,
    TrueFalse,
    CaseBased
}

public enum QuizDifficulty
{
    Easy,
    Medium,
    Hard
}

[Serializable]
public class QuizQuestion
{
    public string id;
    public string organ;
    public QuizMode mode;
    public QuizDifficulty difficulty;

    [TextArea(2, 6)]
    public string questionText;

    [TextArea(2, 8)]
    public string rationale;

    public List<string> choices = new List<string>();
    public int correctAnswerIndex = 0;
}