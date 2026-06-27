using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QuizDatabase", menuName = "Anatomy Trainer/Quiz Database")]
public class QuizDatabaseSO : ScriptableObject
{
    public List<QuizQuestion> questions = new List<QuizQuestion>();
}