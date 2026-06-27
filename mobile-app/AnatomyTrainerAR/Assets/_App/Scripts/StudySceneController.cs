using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StudySceneController : MonoBehaviour
{
    [Header("Data")]
    public OrganDatabaseSO organDb;
    public FAQDatabaseSO faqDb;

    [Header("Scene Names")]
    public string quizSceneName = "QuizScene";
    public string chatSceneName = "ChatScene";

    [Header("List UI")]
    public GameObject listRoot;
    public RectTransform organListContent;
    public OrganCardUI OrganCardPrefab;

    [Header("Continue Card")]
    public GameObject continueCardRoot;
    public TMP_Text txtContinueOrgan;
    public TMP_Text txtContinueMeta;
    public Button btnContinue;

    [Header("Search")]
    public TMP_InputField searchInput;

    [Header("Chips (filters)")]
    public TabPill chipAll;
    public TabPill chipHeart;
    public TabPill chipLungs;
    public TabPill chipKidney;
    public TabPill chipLiver;
    public TabPill chipIntestine;
    public TabPill chipStomach;
    public TabPill chipPancreas;

    [Header("Detail UI")]
    public GameObject detailPanel;
    public Button btnBack;
    public Image detailIcon;
    public TMP_Text detailTitle;
    public TMP_Text detailSubtitle;

    [Header("Objectives accordion")]
    public Button btnObjectivesHeader;
    public TMP_Text txtObjectivesHeader;
    public TMP_Text objectivesText;
    public GameObject objectivesBody;
    public Image objectivesChevron;
    public Sprite chevronDown;
    public Sprite chevronUp;

    [Header("Tabs")]
    public TabPill tabOverview;
    public TabPill tabAnatomy;
    public TabPill tabPhysiology;
    public TabPill tabNursing;
    public TabPill tabFaqs;
    public TabPill tabCommonDisorders;
    public TabPill tabGlossary;
    public TabPill tabReferences;

    public GameObject panelOverview;
    public GameObject panelAnatomy;
    public GameObject panelPhysiology;
    public GameObject panelNursing;
    public GameObject panelFaqs;
    public GameObject panelCommonDisorders;
    public GameObject panelGlossary;
    public GameObject panelReferences;

    [Header("Overview Panel")]
    public TMP_Text overviewDescriptionText;
    public TMP_Text keyFunctionsText;

    [Header("Anatomy Panel")]
    public TMP_Text anatomyText;

    [Header("Physiology Panel")]
    public TMP_Text physiologyText;

    [Header("Nursing Panel")]
    public TMP_Text nursingAssessmentText;
    public TMP_Text nursingInterventionsText;
    public TMP_Text nursingRedFlagsText;

    [Header("FAQ Panel")]
    public RectTransform faqListRoot;
    public FAQRowUI faqRowPrefab;

    [Header("Common Disorders Panel")]
    public TMP_Text commonDisordersText;

    [Header("Glossary Panel")]
    public TMP_Text glossaryText;

    [Header("References Panel")]
    public TMP_Text referencesText;

    [Header("Actions")]
    public Button btnMarkComplete;
    public Button btnAskAI;
    public Button btnTakeQuiz;

    [Header("Mark Complete Button UI")]
    public TMP_Text txtMarkComplete;
    public Image imgMarkComplete;
    public Color colorMarkIncomplete = new Color(0.36f, 0.28f, 0.95f, 1f);
    public Color colorMarkComplete = new Color(0.20f, 0.72f, 0.38f, 1f);

    [Header("Bookmarks")]
    public Button btnBookmark;
    public TMP_Text txtBookmarkButton;
    public Image imgBookmarkButton;
    public Button btnOpenBookmarks;
    public Button btnCloseBookmarks;
    public GameObject bookmarkPanelRoot;
    public RectTransform bookmarkListContent;
    public BookmarkItemUI bookmarkItemPrefab;

    private string _selectedChipId = "all";
    private string _selectedOrganId = null;
    private bool _objectivesExpanded = false;
    private StudySection _currentSection = StudySection.Overview;

    private readonly List<OrganCardUI> _cards = new List<OrganCardUI>();

    public void OpenOrganFromButton(string organId)
    {
        OpenOrgan(organId);
    }

    private void Awake()
    {
        if (btnBack) btnBack.onClick.AddListener(ShowList);
        if (btnObjectivesHeader) btnObjectivesHeader.onClick.AddListener(ToggleObjectives);

        HookChip(chipAll, "all");
        HookChip(chipHeart, "heart");
        HookChip(chipLungs, "lungs");
        HookChip(chipKidney, "kidney");
        HookChip(chipLiver, "liver");
        HookChip(chipIntestine, "intestine");
        HookChip(chipStomach, "stomach");
        HookChip(chipPancreas, "pancreas");

        HookTab(tabOverview, ShowTabOverview);
        HookTab(tabAnatomy, ShowTabAnatomy);
        HookTab(tabPhysiology, ShowTabPhysiology);
        HookTab(tabNursing, ShowTabNursing);
        HookTab(tabFaqs, ShowTabFaqs);
        HookTab(tabCommonDisorders, ShowTabCommonDisorders);
        HookTab(tabGlossary, ShowTabGlossary);
        HookTab(tabReferences, ShowTabReferences);

        if (searchInput)
            searchInput.onValueChanged.AddListener(_ => ApplyFilters());

        if (btnMarkComplete)
        {
            btnMarkComplete.onClick.RemoveAllListeners();
            btnMarkComplete.onClick.AddListener(MarkComplete);
        }

        if (btnTakeQuiz)
        {
            btnTakeQuiz.onClick.RemoveAllListeners();
            btnTakeQuiz.onClick.AddListener(TakeQuiz);
        }

        if (btnAskAI)
        {
            btnAskAI.onClick.RemoveAllListeners();
            btnAskAI.onClick.AddListener(AskAI);
        }

        if (btnBookmark)
        {
            btnBookmark.onClick.RemoveAllListeners();
            btnBookmark.onClick.AddListener(ToggleCurrentBookmark);
        }

        if (btnOpenBookmarks)
        {
            btnOpenBookmarks.onClick.RemoveAllListeners();
            btnOpenBookmarks.onClick.AddListener(OpenBookmarksPanel);
        }

        if (btnCloseBookmarks)
        {
            btnCloseBookmarks.onClick.RemoveAllListeners();
            btnCloseBookmarks.onClick.AddListener(CloseBookmarksPanel);
        }
    }

    private void Start()
    {
        BuildCards();
        BuildContinueCard();
        ShowList();
        SelectChip("all");
        RefreshMarkCompleteButton();

        if (bookmarkPanelRoot)
            bookmarkPanelRoot.SetActive(false);

        RefreshBookmarkButton();
        RefreshBookmarksList();

        HandleIncomingStudySuggestion();
    }

    private void HookChip(TabPill pill, string id)
    {
        if (!pill) return;
        pill.SetSelected(false);
        pill.onClick = () => SelectChip(id);
    }

    private void HookTab(TabPill pill, Action onClick)
    {
        if (!pill) return;
        pill.SetSelected(false);
        pill.onClick = onClick;
    }

    private void SelectChip(string id)
    {
        _selectedChipId = string.IsNullOrEmpty(id) ? "all" : id.ToLowerInvariant();

        if (chipAll) chipAll.SetSelected(_selectedChipId == "all");
        if (chipHeart) chipHeart.SetSelected(_selectedChipId == "heart");
        if (chipLungs) chipLungs.SetSelected(_selectedChipId == "lungs");
        if (chipKidney) chipKidney.SetSelected(_selectedChipId == "kidney");
        if (chipLiver) chipLiver.SetSelected(_selectedChipId == "liver");
        if (chipIntestine) chipIntestine.SetSelected(_selectedChipId == "intestine");
        if (chipStomach) chipStomach.SetSelected(_selectedChipId == "stomach");
        if (chipPancreas) chipPancreas.SetSelected(_selectedChipId == "pancreas");

        ApplyFilters();
    }

    private void BuildCards()
    {
        if (!organDb || !organListContent || !OrganCardPrefab) return;

        ClearChildren(organListContent);
        _cards.Clear();

        var organs = organDb.AllOrgans;
        if (organs == null) return;

        for (int i = 0; i < organs.Count; i++)
        {
            var e = organs[i];
            if (!e) continue;

            var card = Instantiate(OrganCardPrefab, organListContent);

            int percent = ProgressStore.CompletionPercent(e.OrganId);
            card.Bind(
                e.OrganId,
                e.Icon,
                e.DisplayName,
                e.ShortDescription ?? "",
                percent,
                OpenOrgan,
                OpenQuizFromCard
            );

            _cards.Add(card);
        }

        ApplyFilters();
    }

    private void ApplyFilters()
    {
        string query = searchInput ? (searchInput.text ?? "") : "";
        query = query.Trim().ToLowerInvariant();

        bool isAll = string.IsNullOrEmpty(_selectedChipId) || _selectedChipId == "all";

        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!c) continue;

            string id = c.OrganId;
            var o = organDb ? organDb.FindById(id) : null;

            bool matchChip = isAll || string.Equals(id, _selectedChipId, StringComparison.OrdinalIgnoreCase);

            bool matchQuery = true;
            if (!string.IsNullOrEmpty(query))
            {
                string dn = o ? (o.DisplayName ?? "") : "";
                string sd = o ? (o.ShortDescription ?? "") : "";

                matchQuery =
                    dn.ToLowerInvariant().Contains(query) ||
                    sd.ToLowerInvariant().Contains(query) ||
                    (id ?? "").ToLowerInvariant().Contains(query);
            }

            c.gameObject.SetActive(matchChip && matchQuery);
        }
    }

    private void BuildContinueCard()
    {
        if (!continueCardRoot || !txtContinueOrgan || !txtContinueMeta) return;

        string lastOrganId = ProgressStore.GetLastOrganId();
        if (string.IsNullOrEmpty(lastOrganId) || !organDb)
        {
            continueCardRoot.SetActive(false);
            return;
        }

        var o = organDb.FindById(lastOrganId);
        if (!o)
        {
            continueCardRoot.SetActive(false);
            return;
        }

        continueCardRoot.SetActive(true);

        string lastSection = ProgressStore.Data != null ? ProgressStore.Data.lastSectionKey : "";
        if (string.IsNullOrEmpty(lastSection)) lastSection = "overview";

        txtContinueOrgan.text = o.DisplayName;
        txtContinueMeta.text = $"Last on: {lastSection}";

        if (btnContinue)
        {
            btnContinue.onClick.RemoveAllListeners();
            btnContinue.onClick.AddListener(() => OpenOrgan(o.OrganId));
        }
    }

    private void ShowList()
    {
        if (detailPanel) detailPanel.SetActive(false);
        if (listRoot) listRoot.SetActive(true);
        if (btnBack) btnBack.gameObject.SetActive(false);
    }

    private void ShowDetail()
    {
        if (listRoot) listRoot.SetActive(false);
        if (detailPanel) detailPanel.SetActive(true);
        if (btnBack) btnBack.gameObject.SetActive(true);
    }

    private void OpenOrgan(string organId)
    {
        _selectedOrganId = organId;

        var entry = organDb != null ? organDb.FindById(organId) : null;
        var view = entry != null ? entry.Data : null;

        if (detailIcon) detailIcon.sprite = entry ? entry.Icon : null;
        if (detailTitle) detailTitle.text = entry ? entry.DisplayName : "";
        if (detailSubtitle) detailSubtitle.text = entry ? (entry.ShortDescription ?? "") : "";

        int objCount = (entry != null && entry.LearningObjectives != null) ? entry.LearningObjectives.Count : 0;
        if (txtObjectivesHeader) txtObjectivesHeader.text = $"Learning Objectives ({objCount})";
        if (objectivesText) objectivesText.text = BuildNumbered(entry != null ? entry.LearningObjectives : null);

        _objectivesExpanded = false;
        ApplyObjectivesState();

        BuildOverview(entry);
        BuildBlocks(anatomyText, view != null ? view.anatomyBlocks : null);
        BuildBlocks(physiologyText, view != null ? view.physiologyBlocks : null);
        BuildNursing(view);
        BuildFaqs(organId);
        BuildCommonDisorders(view);
        BuildGlossary(view);
        BuildRefs(view);

        ShowTabOverview();
        RefreshMarkCompleteButton();
        RefreshBookmarkButton();
        ShowDetail();
    }

    private void HandleIncomingStudySuggestion()
    {
        if (!StudyContext.OpenFromSuggestion || string.IsNullOrEmpty(StudyContext.SelectedOrganId))
            return;

        OpenOrgan(StudyContext.SelectedOrganId);

        switch (StudyContext.SelectedSection)
        {
            case StudySection.Overview:
                ShowTabOverview();
                break;
            case StudySection.Anatomy:
                ShowTabAnatomy();
                break;
            case StudySection.Physiology:
                ShowTabPhysiology();
                break;
            case StudySection.Nursing:
                ShowTabNursing();
                break;
            case StudySection.FAQs:
                ShowTabFaqs();
                break;
            case StudySection.CommonDisorders:
                ShowTabCommonDisorders();
                break;
            case StudySection.Glossary:
                ShowTabGlossary();
                break;
            case StudySection.References:
                ShowTabReferences();
                break;
            default:
                ShowTabOverview();
                break;
        }

        StudyContext.Clear();
    }

    private void ToggleObjectives()
    {
        _objectivesExpanded = !_objectivesExpanded;
        ApplyObjectivesState();
    }

    private void ApplyObjectivesState()
    {
        if (objectivesBody) objectivesBody.SetActive(_objectivesExpanded);
        if (objectivesChevron && chevronDown && chevronUp)
            objectivesChevron.sprite = _objectivesExpanded ? chevronUp : chevronDown;
    }

    private void ShowTabOverview()
    {
        SetTabSelected(tabOverview);
        SetLastVisited(StudySection.Overview);

        if (panelOverview) panelOverview.SetActive(true);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabAnatomy()
    {
        SetTabSelected(tabAnatomy);
        SetLastVisited(StudySection.Anatomy);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(true);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabPhysiology()
    {
        SetTabSelected(tabPhysiology);
        SetLastVisited(StudySection.Physiology);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(true);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabNursing()
    {
        SetTabSelected(tabNursing);
        SetLastVisited(StudySection.Nursing);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(true);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabFaqs()
    {
        SetTabSelected(tabFaqs);
        SetLastVisited(StudySection.FAQs);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(true);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabCommonDisorders()
    {
        SetTabSelected(tabCommonDisorders);
        SetLastVisited(StudySection.CommonDisorders);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(true);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabGlossary()
    {
        SetTabSelected(tabGlossary);
        SetLastVisited(StudySection.Glossary);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(true);
        if (panelReferences) panelReferences.SetActive(false);

        RefreshBookmarkButton();
    }

    private void ShowTabReferences()
    {
        SetTabSelected(tabReferences);
        SetLastVisited(StudySection.References);

        if (panelOverview) panelOverview.SetActive(false);
        if (panelAnatomy) panelAnatomy.SetActive(false);
        if (panelPhysiology) panelPhysiology.SetActive(false);
        if (panelNursing) panelNursing.SetActive(false);
        if (panelFaqs) panelFaqs.SetActive(false);
        if (panelCommonDisorders) panelCommonDisorders.SetActive(false);
        if (panelGlossary) panelGlossary.SetActive(false);
        if (panelReferences) panelReferences.SetActive(true);

        RefreshBookmarkButton();
    }

    private void SetLastVisited(StudySection section)
    {
        if (string.IsNullOrEmpty(_selectedOrganId)) return;

        _currentSection = section;
        ProgressStore.SetLastVisited(_selectedOrganId, section);
        BuildContinueCard();
        RefreshMarkCompleteButton();
    }

    private void SetTabSelected(TabPill selected)
    {
        if (tabOverview) tabOverview.SetSelected(selected == tabOverview);
        if (tabAnatomy) tabAnatomy.SetSelected(selected == tabAnatomy);
        if (tabPhysiology) tabPhysiology.SetSelected(selected == tabPhysiology);
        if (tabNursing) tabNursing.SetSelected(selected == tabNursing);
        if (tabFaqs) tabFaqs.SetSelected(selected == tabFaqs);
        if (tabCommonDisorders) tabCommonDisorders.SetSelected(selected == tabCommonDisorders);
        if (tabGlossary) tabGlossary.SetSelected(selected == tabGlossary);
        if (tabReferences) tabReferences.SetSelected(selected == tabReferences);
    }

    private void BuildOverview(OrganDataSO entry)
    {
        if (overviewDescriptionText) overviewDescriptionText.text = entry ? (entry.OverviewDescription ?? "") : "";
        if (keyFunctionsText) keyFunctionsText.text = BuildBullets(entry != null ? entry.KeyFunctions : null);
    }

    private void BuildBlocks(TMP_Text target, List<StudyContentBlock> blocks)
    {
        if (!target) return;

        if (blocks == null || blocks.Count == 0)
        {
            target.text = "No content available yet.";
            return;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < blocks.Count; i++)
        {
            var b = blocks[i];
            if (b == null) continue;

            string heading = GetMemberString(b, "heading", "Heading", "title", "Title", "header", "Header");
            string body = GetMemberString(b, "body", "Body", "text", "Text", "content", "Content", "description", "Description");

            if (!string.IsNullOrWhiteSpace(heading))
                sb.AppendLine($"<b>{heading}</b>");

            if (!string.IsNullOrWhiteSpace(body))
                sb.AppendLine(body);

            if (i < blocks.Count - 1)
                sb.AppendLine();
        }

        target.text = sb.ToString().Trim();
    }

    private static string GetMemberString(object obj, params string[] names)
    {
        if (obj == null) return "";

        var t = obj.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        for (int i = 0; i < names.Length; i++)
        {
            var n = names[i];

            var p = t.GetProperty(n, flags);
            if (p != null && p.PropertyType == typeof(string))
            {
                var v = p.GetValue(obj) as string;
                if (!string.IsNullOrEmpty(v)) return v;
            }

            var f = t.GetField(n, flags);
            if (f != null && f.FieldType == typeof(string))
            {
                var v = f.GetValue(obj) as string;
                if (!string.IsNullOrEmpty(v)) return v;
            }
        }

        return "";
    }

    private void BuildNursing(OrganDataSO.DataView view)
    {
        if (nursingAssessmentText) nursingAssessmentText.text = BuildBullets(view != null ? view.nursingAssessment : null);
        if (nursingInterventionsText) nursingInterventionsText.text = BuildBullets(view != null ? view.nursingInterventions : null);
        if (nursingRedFlagsText) nursingRedFlagsText.text = BuildBullets(view != null ? view.nursingRedFlags : null);
    }

    private void BuildFaqs(string organId)
    {
        if (!faqListRoot || !faqRowPrefab || !faqDb) return;

        ClearChildren(faqListRoot);

        var set = faqDb.FindById(organId);
        if (set == null || set.faqs == null) return;

        for (int i = 0; i < set.faqs.Count; i++)
        {
            var f = set.faqs[i];
            if (f == null) continue;

            var row = Instantiate(faqRowPrefab, faqListRoot);
            row.Bind(f.question, f.answer);
        }
    }

    private void BuildCommonDisorders(OrganDataSO.DataView view)
    {
        if (!commonDisordersText) return;
        BuildBlocks(commonDisordersText, view != null ? view.commonDisordersBlocks : null);
    }

    private void BuildGlossary(OrganDataSO.DataView view)
    {
        if (!glossaryText) return;

        var glossary = view != null ? view.glossary : null;

        if (glossary == null || glossary.Count == 0)
        {
            glossaryText.text = "No glossary terms available yet.";
            return;
        }

        var sb = new StringBuilder();

        for (int i = 0; i < glossary.Count; i++)
        {
            var g = glossary[i];
            if (g == null) continue;

            string term = GetMemberString(g, "term", "Term");
            string definition = GetMemberString(g, "definition", "Definition", "body", "Body", "text", "Text");

            if (string.IsNullOrWhiteSpace(term) && string.IsNullOrWhiteSpace(definition))
                continue;

            if (!string.IsNullOrWhiteSpace(term))
                sb.AppendLine($"<b>{term}</b>");

            if (!string.IsNullOrWhiteSpace(definition))
                sb.AppendLine(definition);

            if (i < glossary.Count - 1)
                sb.AppendLine();
        }

        glossaryText.text = sb.ToString().Trim();
    }

    private void BuildRefs(OrganDataSO.DataView view)
    {
        if (!referencesText) return;

        var refs = view != null ? view.referencesApa : null;
        if (refs == null || refs.Count == 0)
        {
            referencesText.text = "No references available yet.";
            return;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < refs.Count; i++)
            sb.AppendLine($"{i + 1}. {refs[i]}");

        referencesText.text = sb.ToString().Trim();
    }

    private string GetMarkCompleteKey()
    {
        if (string.IsNullOrEmpty(_selectedOrganId)) return "";
        return $"OrganComplete_{_selectedOrganId}_{_currentSection}";
    }

    public void MarkComplete()
    {
        if (string.IsNullOrEmpty(_selectedOrganId)) return;

        string key = GetMarkCompleteKey();
        if (string.IsNullOrEmpty(key)) return;

        bool isCompleted = PlayerPrefs.GetInt(key, 0) == 1;
        isCompleted = !isCompleted;

        PlayerPrefs.SetInt(key, isCompleted ? 1 : 0);
        PlayerPrefs.Save();

        BuildContinueCard();
        BuildCards();
        RefreshMarkCompleteButton();
    }

    public void TakeQuiz()
    {
        if (string.IsNullOrEmpty(_selectedOrganId)) return;

        QuizContext.SelectedOrganId = _selectedOrganId;
        QuizContext.OpenWithPreselectedOrgan = true;

        SceneReturnData.PreviousSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(quizSceneName);
    }

    public void OpenQuizFromCard(string organId)
    {
        if (string.IsNullOrEmpty(organId)) return;

        _selectedOrganId = organId;
        QuizContext.SelectedOrganId = organId;
        QuizContext.OpenWithPreselectedOrgan = true;

        SceneReturnData.PreviousSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(quizSceneName);
    }

    public void AskAI()
    {
        if (string.IsNullOrEmpty(_selectedOrganId) || organDb == null) return;

        var entry = organDb.FindById(_selectedOrganId);
        if (!entry) return;

        ChatContext.SetFrom(entry);
        SceneReturnData.PreviousSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(chatSceneName);
    }

    private void RefreshMarkCompleteButton()
    {
        bool isCompleted = false;

        string key = GetMarkCompleteKey();
        if (!string.IsNullOrEmpty(key))
            isCompleted = PlayerPrefs.GetInt(key, 0) == 1;

        if (txtMarkComplete)
            txtMarkComplete.text = isCompleted ? "Completed" : "Mark as Complete";

        if (imgMarkComplete)
            imgMarkComplete.color = isCompleted ? colorMarkComplete : colorMarkIncomplete;
    }

    private void ToggleCurrentBookmark()
    {
        if (string.IsNullOrEmpty(_selectedOrganId) || organDb == null)
            return;

        var entry = organDb.FindById(_selectedOrganId);
        string organName = entry ? entry.DisplayName : _selectedOrganId;

        BookmarkStore.ToggleBookmark(_selectedOrganId, organName, _currentSection);

        RefreshBookmarkButton();
        RefreshBookmarksList();
    }

    private void RefreshBookmarkButton()
    {
        bool isBookmarked = false;

        if (!string.IsNullOrEmpty(_selectedOrganId))
            isBookmarked = BookmarkStore.IsBookmarked(_selectedOrganId, _currentSection);

        if (txtBookmarkButton)
            txtBookmarkButton.text = isBookmarked ? "Bookmarked" : "Bookmark";

        if (imgBookmarkButton)
            imgBookmarkButton.color = isBookmarked ? colorMarkComplete : colorMarkIncomplete;
    }

    private void OpenBookmarksPanel()
    {
        if (bookmarkPanelRoot)
            bookmarkPanelRoot.SetActive(true);

        RefreshBookmarksList();
    }

    private void CloseBookmarksPanel()
    {
        if (bookmarkPanelRoot)
            bookmarkPanelRoot.SetActive(false);
    }

    private void RefreshBookmarksList()
    {
        if (!bookmarkListContent || !bookmarkItemPrefab)
            return;

        ClearChildren(bookmarkListContent);

        var items = BookmarkStore.Load();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null) continue;

            var row = Instantiate(bookmarkItemPrefab, bookmarkListContent);

            string organId = item.organId;
            StudySection section = BookmarkStore.KeyToSection(item.sectionKey);

            row.Bind(
                string.IsNullOrWhiteSpace(item.organName) ? organId : item.organName,
                GetSectionDisplayName(section),
                () => OpenBookmarkedTopic(organId, section),
                () => DeleteBookmark(organId, section)
            );
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(bookmarkListContent);
        Canvas.ForceUpdateCanvases();
    }

    private void OpenBookmarkedTopic(string organId, StudySection section)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return;

        OpenOrgan(organId);

        switch (section)
        {
            case StudySection.Overview:
                ShowTabOverview();
                break;
            case StudySection.Anatomy:
                ShowTabAnatomy();
                break;
            case StudySection.Physiology:
                ShowTabPhysiology();
                break;
            case StudySection.Nursing:
                ShowTabNursing();
                break;
            case StudySection.FAQs:
                ShowTabFaqs();
                break;
            case StudySection.CommonDisorders:
                ShowTabCommonDisorders();
                break;
            case StudySection.Glossary:
                ShowTabGlossary();
                break;
            case StudySection.References:
                ShowTabReferences();
                break;
            default:
                ShowTabOverview();
                break;
        }

        CloseBookmarksPanel();
        RefreshBookmarkButton();
    }

    private void DeleteBookmark(string organId, StudySection section)
    {
        BookmarkStore.RemoveBookmark(organId, section);
        RefreshBookmarksList();
        RefreshBookmarkButton();
    }

    private string GetSectionDisplayName(StudySection section)
    {
        switch (section)
        {
            case StudySection.Overview: return "Overview";
            case StudySection.Anatomy: return "Anatomy";
            case StudySection.Physiology: return "Physiology";
            case StudySection.Nursing: return "Nursing";
            case StudySection.FAQs: return "FAQs";
            case StudySection.CommonDisorders: return "Common Disorders";
            case StudySection.Glossary: return "Glossary";
            case StudySection.References: return "References";
            default: return section.ToString();
        }
    }

    private static void ClearChildren(RectTransform root)
    {
        if (!root) return;

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var c = root.GetChild(i);
            if (c) Destroy(c.gameObject);
        }
    }

    private static string BuildBullets(IReadOnlyList<string> lines)
    {
        if (lines == null || lines.Count == 0) return "";

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            sb.Append("• ").AppendLine(line);
        }
        return sb.ToString().Trim();
    }

    private static string BuildNumbered(IReadOnlyList<string> lines)
    {
        if (lines == null || lines.Count == 0) return "";

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;
            sb.Append(i + 1).Append(". ").AppendLine(line);
        }
        return sb.ToString().Trim();
    }
}