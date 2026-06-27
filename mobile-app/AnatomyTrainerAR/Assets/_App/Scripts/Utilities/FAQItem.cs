using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FAQItem
{
    public string question;

    [TextArea(2, 6)]
    public string answer;

    public List<string> keywords = new List<string>();
}