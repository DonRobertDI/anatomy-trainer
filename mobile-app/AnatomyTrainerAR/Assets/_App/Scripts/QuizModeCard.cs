using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class QuizModeCard : MonoBehaviour
{
    [Header("Target UI")]
    public Image cardBackground;     // main card image
    public Image iconBox;            // small rounded square behind icon
    public Image iconImage;          // the icon itself
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public Outline cardOutline;

    [Header("Normal State")]
    public Color normalBackground = Color.white;
    public Color normalIconBox = new Color32(239, 241, 247, 255);
    public Color normalIcon = Color.white;
    public Color normalTitle = new Color32(20, 30, 60, 255);
    public Color normalSubtitle = new Color32(110, 125, 150, 255);
    public Color normalOutline = new Color32(210, 216, 226, 255);

    [Header("Selected State")]
    public Color selectedBackground = new Color32(240, 242, 255, 255);
    public Color selectedIconBox = new Color32(85, 78, 255, 255);
    public Color selectedIcon = Color.white;
    public Color selectedTitle = new Color32(20, 30, 60, 255);
    public Color selectedSubtitle = new Color32(110, 125, 150, 255);
    public Color selectedOutline = new Color32(98, 92, 255, 255);

    [Header("Start State")]
    public bool selectedOnStart = false;

    private Button _button;
    private QuizModeCardGroup _group;

    void Awake()
    {
        _button = GetComponent<Button>();
        _group = GetComponentInParent<QuizModeCardGroup>();

        _button.onClick.AddListener(HandleClick);
    }

    void Start()
    {
        SetSelected(selectedOnStart);
    }

    void HandleClick()
    {
        if (_group != null)
            _group.Select(this);
        else
            SetSelected(true);
    }

    public void SetSelected(bool isSelected)
    {
        if (cardBackground != null)
            cardBackground.color = isSelected ? selectedBackground : normalBackground;

        if (iconBox != null)
            iconBox.color = isSelected ? selectedIconBox : normalIconBox;

        if (iconImage != null)
            iconImage.color = isSelected ? selectedIcon : normalIcon;

        if (titleText != null)
            titleText.color = isSelected ? selectedTitle : normalTitle;

        if (subtitleText != null)
            subtitleText.color = isSelected ? selectedSubtitle : normalSubtitle;

        if (cardOutline != null)
        {
            cardOutline.enabled = true;
            cardOutline.effectColor = isSelected ? selectedOutline : normalOutline;
        }
    }
}