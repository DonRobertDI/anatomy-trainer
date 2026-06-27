using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "AnatomyTrainer/Organ Data", fileName = "Organ_")]
public class OrganDataSO : ScriptableObject
{
    // ---------------------------
    // Identity / UI (legacy + new)
    // ---------------------------

    [Header("Identity / UI")]
    [FormerlySerializedAs("organId")]
    [SerializeField] private string _organId = "heart";

    [FormerlySerializedAs("displayName")]
    [SerializeField] private string _displayName = "Heart";

    [FormerlySerializedAs("icon")]
    [SerializeField] private Sprite _icon;

    [FormerlySerializedAs("shortDescription")]
    [TextArea(2, 4)]
    [SerializeField] private string _shortDescription;

    [FormerlySerializedAs("overviewDescription")]
    [TextArea(3, 8)]
    [SerializeField] private string _overviewDescription;

    [FormerlySerializedAs("learningObjectives")]
    [SerializeField] private List<string> _learningObjectives = new List<string>();

    [FormerlySerializedAs("keyFunctions")]
    [SerializeField] private List<string> _keyFunctions = new List<string>();

    // ---------------------------
    // Legacy text fields (some of your older scripts use these)
    // ---------------------------

    [Header("Legacy Text (optional)")]
    [FormerlySerializedAs("anatomyInfo")]
    [TextArea(3, 12)]
    [SerializeField] private string _anatomyInfo;

    [FormerlySerializedAs("nursingNotes")]
    [TextArea(3, 12)]
    [SerializeField] private string _nursingNotes;

    // ---------------------------
    // AR prefab + placement
    // ---------------------------

    [Header("AR Placement")]
    [FormerlySerializedAs("organPrefab")]
    [SerializeField] private GameObject _organPrefab;

    [SerializeField] private GameObject _dissectedPrefab;

    [FormerlySerializedAs("localPosition")]
    [SerializeField] private Vector3 _localPosition = Vector3.zero;

    [FormerlySerializedAs("localEulerAngles")]
    [SerializeField] private Vector3 _localEulerAngles = Vector3.zero;

    [FormerlySerializedAs("localScale")]
    [SerializeField] private Vector3 _localScale = Vector3.one;

    [FormerlySerializedAs("minScaleMultiplier")]
    [SerializeField] private float _minScaleMultiplier = 0.6f;

    [FormerlySerializedAs("maxScaleMultiplier")]
    [SerializeField] private float _maxScaleMultiplier = 1.6f;

    [FormerlySerializedAs("defaultScaleMultiplier")]
    [SerializeField] private float _defaultScaleMultiplier = 1.0f;

    // ---------------------------
    // Structured study content
    // ---------------------------

    [Header("Structured Study Content (optional)")]
    [SerializeField] private DataView _data = new DataView();

    // ---------------------------
    // Public properties
    // ---------------------------

    public string OrganId => _organId;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;

    public string ShortDescription => _shortDescription;
    public string OverviewDescription => _overviewDescription;

    public IReadOnlyList<string> LearningObjectives => _learningObjectives;
    public IReadOnlyList<string> KeyFunctions => _keyFunctions;

    public GameObject OrganPrefab => _organPrefab;
    public GameObject DissectedPrefab => _dissectedPrefab;

    public Vector3 LocalPosition => _localPosition;
    public Vector3 LocalEulerAngles => _localEulerAngles;
    public Vector3 LocalScale => _localScale;

    public float MinScaleMultiplier => _minScaleMultiplier;
    public float MaxScaleMultiplier => _maxScaleMultiplier;
    public float DefaultScaleMultiplier => _defaultScaleMultiplier;

    public DataView Data => _data;

    // ---------------------------
    // Safe fallback helpers
    // ---------------------------

    public string AnatomyInfo
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_anatomyInfo))
                return _anatomyInfo;

            if (_data != null && _data.anatomyInfo != null && _data.anatomyInfo.Count > 0)
                return BlocksToPlainText(_data.anatomyInfo);

            if (_data != null && _data.anatomyBlocks != null && _data.anatomyBlocks.Count > 0)
                return BlocksToPlainText(_data.anatomyBlocks);

            return string.Empty;
        }
    }

    public string NursingNotes
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_nursingNotes))
                return _nursingNotes;

            if (_data != null && _data.nursingNotes != null && _data.nursingNotes.Count > 0)
                return string.Join("\n", _data.nursingNotes);

            return string.Empty;
        }
    }

    // ---------------------------
    // Lowercase aliases for older scripts
    // ---------------------------

    public string organId => _organId;
    public string displayName => _displayName;
    public Sprite icon => _icon;

    public string shortDescription => _shortDescription;
    public string overviewDescription => _overviewDescription;

    public List<string> learningObjectives => _learningObjectives;
    public List<string> keyFunctions => _keyFunctions;

    public string anatomyInfo => _anatomyInfo;
    public string nursingNotes => _nursingNotes;

    public GameObject organPrefab => _organPrefab;
    public GameObject dissectedPrefab => _dissectedPrefab;

    public Vector3 localPosition => _localPosition;
    public Vector3 localEulerAngles => _localEulerAngles;
    public Vector3 localScale => _localScale;

    public float minScaleMultiplier => _minScaleMultiplier;
    public float maxScaleMultiplier => _maxScaleMultiplier;
    public float defaultScaleMultiplier => _defaultScaleMultiplier;

    public DataView data => _data;

    // ---------------------------
    // Nested study content data
    // ---------------------------

    [Serializable]
    public class DataView
    {
        [Header("Anatomy / Physiology Blocks")]
        public List<StudyContentBlock> anatomyBlocks = new List<StudyContentBlock>();
        public List<StudyContentBlock> physiologyBlocks = new List<StudyContentBlock>();

        // older compatibility
        public List<StudyContentBlock> anatomyInfo = new List<StudyContentBlock>();

        [Header("Nursing")]
        public List<string> nursingAssessment = new List<string>();
        public List<string> nursingInterventions = new List<string>();
        public List<string> nursingNotes = new List<string>();
        public List<string> nursingRedFlags = new List<string>();

        [Header("Common Disorders")]
        public List<StudyContentBlock> commonDisordersBlocks = new List<StudyContentBlock>();

        [Header("Glossary")]
        public List<GlossaryEntry> glossary = new List<GlossaryEntry>();

        [Header("References (APA lines)")]
        public List<string> referencesApa = new List<string>();
    }

    [Serializable]
    public class GlossaryEntry
    {
        public string term;

        [TextArea(2, 6)]
        public string definition;
    }

    // ---------------------------
    // Local helper
    // ---------------------------

    private static string BlocksToPlainText(List<StudyContentBlock> blocks)
    {
        if (blocks == null || blocks.Count == 0)
            return string.Empty;

        var sb = new StringBuilder(512);

        for (int i = 0; i < blocks.Count; i++)
        {
            var b = blocks[i];
            if (b == null) continue;

            if (!string.IsNullOrWhiteSpace(b.heading))
                sb.AppendLine(b.heading.Trim());

            if (!string.IsNullOrWhiteSpace(b.body))
                sb.AppendLine(b.body.Trim());

            if (i < blocks.Count - 1)
                sb.AppendLine();
        }

        return sb.ToString().Trim();
    }
}