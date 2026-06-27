using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OrganUIController : MonoBehaviour
{
    [Header("HUD Root (buttons + small texts)")]
    [SerializeField] private GameObject hudRoot;

    [Header("Popup Panel (long text)")]
    [SerializeField] private GameObject panelRoot;

    [Header("HUD Text (title only)")]
    [SerializeField] private TMP_Text txtTitle;

    [Header("Popup Texts (long)")]
    [SerializeField] private TMP_Text txtAnatomyInfo;
    [SerializeField] private TMP_Text txtNursingNotes;

    [Header("Buttons")]
    [SerializeField] private Button btnInfo;
    [SerializeField] private Button btnCloseInfo;
    [SerializeField] private Button btnReset;
    [SerializeField] private Button btnDissect;
    [SerializeField] private Button btnLabels;

    [Header("Optional button labels")]
    [SerializeField] private TMP_Text txtDissectButton;
    [SerializeField] private TMP_Text txtLabelsButton;

    [Header("Optional Slider (leave empty if using pinch)")]
    [SerializeField] private Slider sldScale;

    [Header("Interaction")]
    [SerializeField] private OrganGestureManipulator manipulator;

    [Header("Optional: auto-disable raycast on panel graphics/text")]
    [SerializeField] private bool disableRaycastOnPanelGraphics = true;

    private OrganInstanceController current;
    private bool labelsVisible;

    private void Awake()
    {
        if (btnInfo) btnInfo.onClick.RemoveListener(OpenInfo);
        if (btnCloseInfo) btnCloseInfo.onClick.RemoveListener(CloseInfo);
        if (btnReset) btnReset.onClick.RemoveListener(ResetCurrent);
        if (btnDissect) btnDissect.onClick.RemoveListener(ToggleDissectCurrent);
        if (btnLabels) btnLabels.onClick.RemoveListener(ToggleLabelsCurrent);

        if (btnInfo) btnInfo.onClick.AddListener(OpenInfo);
        if (btnCloseInfo) btnCloseInfo.onClick.AddListener(CloseInfo);
        if (btnReset) btnReset.onClick.AddListener(ResetCurrent);
        if (btnDissect) btnDissect.onClick.AddListener(ToggleDissectCurrent);
        if (btnLabels) btnLabels.onClick.AddListener(ToggleLabelsCurrent);

        if (sldScale)
        {
            sldScale.onValueChanged.RemoveListener(OnScaleSlider);
            sldScale.onValueChanged.AddListener(OnScaleSlider);
        }

        if (disableRaycastOnPanelGraphics)
            DisableRaycastTargetsInsidePanel();

        SetTrackingVisible(false);

        if (panelRoot) panelRoot.SetActive(false);
    }

    public void Bind(OrganInstanceController instance, OrganDataSO data)
    {
        bool changedInstance = current != instance;
        current = instance;

        if (txtTitle) txtTitle.text = data != null ? data.DisplayName : "—";
        if (txtAnatomyInfo) txtAnatomyInfo.text = data != null ? data.AnatomyInfo : "";
        if (txtNursingNotes) txtNursingNotes.text = data != null ? data.NursingNotes : "";

        if (current != null)
            labelsVisible = current.AreLabelsVisible();
        else
            labelsVisible = false;

        if (sldScale && current != null)
        {
            sldScale.minValue = current.MinScale;
            sldScale.maxValue = current.MaxScale;

            if (changedInstance)
                sldScale.value = current.CurrentScale;
        }

        if (manipulator != null && current != null && changedInstance)
            manipulator.BindInstance(current);

        RefreshDissectButton();
        RefreshLabelsButton();

        ChatContext.SetFrom(data);
    }

    public void SetTrackingVisible(bool visible)
    {
        if (hudRoot) hudRoot.SetActive(visible);

        if (!visible && panelRoot)
            panelRoot.SetActive(false);

        if (!visible)
        {
            current = null;
            labelsVisible = false;
        }

        RefreshDissectButton();
        RefreshLabelsButton();
    }

    public void OpenInfo()
    {
        if (current == null) return;

        if (panelRoot) panelRoot.SetActive(true);
    }

    public void CloseInfo()
    {
        if (panelRoot) panelRoot.SetActive(false);
    }

    public void ResetCurrent()
    {
        if (current != null)
        {
            current.ResetPoseAndScale();
            labelsVisible = false;

            if (sldScale)
                sldScale.value = current.CurrentScale;

            if (manipulator != null)
                manipulator.ResetDesiredScale();
        }

        if (panelRoot) panelRoot.SetActive(false);

        RefreshDissectButton();
        RefreshLabelsButton();
    }

    public void ToggleDissectCurrent()
    {
        if (current == null) return;

        current.ToggleDissected();
        labelsVisible = false;

        RefreshDissectButton();
        RefreshLabelsButton();
    }

    public void ToggleLabelsCurrent()
    {
        if (current == null) return;
        if (!current.HasLabels) return;

        current.ToggleLabels();
        labelsVisible = current.AreLabelsVisible();

        RefreshLabelsButton();
    }

    private void OnScaleSlider(float value)
    {
        if (current == null) return;

        current.SetScale(value);

        if (manipulator != null)
            manipulator.ResetDesiredScale();
    }

    private void RefreshDissectButton()
    {
        bool canUse = current != null && current.HasDissectedModel;

        if (btnDissect)
            btnDissect.gameObject.SetActive(canUse);

        if (txtDissectButton)
            txtDissectButton.text = (current != null && current.IsDissected) ? "NORMAL" : "DISSECT";
    }

    private void RefreshLabelsButton()
    {
        if (btnLabels)
            btnLabels.gameObject.SetActive(false);

        if (txtLabelsButton)
            txtLabelsButton.text = "LABEL";
    }

    private void DisableRaycastTargetsInsidePanel()
    {
        if (panelRoot == null) return;

        var graphics = panelRoot.GetComponentsInChildren<Graphic>(true);
        foreach (var g in graphics)
        {
            if (g == null) continue;
            if (g.GetComponent<Button>() != null) continue;
            if (g.transform.GetComponentInParent<Button>() != null) continue;

            g.raycastTarget = false;
        }

        var tmps = panelRoot.GetComponentsInChildren<TMP_Text>(true);
        foreach (var t in tmps)
        {
            if (t == null) continue;
            if (t.transform.GetComponentInParent<Button>() != null) continue;

            t.raycastTarget = false;
        }
    }
}