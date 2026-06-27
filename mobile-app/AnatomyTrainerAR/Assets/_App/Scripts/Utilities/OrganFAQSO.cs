    using System.Collections.Generic;
    using UnityEngine;

    [CreateAssetMenu(menuName = "AnatomyTrainer/Organ FAQ", fileName = "FAQ_")]
    public class OrganFAQSO : ScriptableObject
    {
        [Header("Must match OrganId / reference image name")]
        public string organId = "heart";

        public List<FAQItem> items = new();
    }
