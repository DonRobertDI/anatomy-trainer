using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[RequireComponent(typeof(Button))]
public class QuizOptionChip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Target UI")]
    public Image backgroundImage;
    public TMP_Text labelText;

    [Header("Normal State")]
    public Color normalBackground = new Color32(239, 242, 247, 255);
    public Color normalText = new Color32(90, 100, 120, 255);

    [Header("Hover State")]
    public Color hoverBackground = new Color32(225, 230, 240, 255);
    public Color hoverText = new Color32(35, 45, 70, 255);

    [Header("Selected State")]
    public Color selectedBackground = new Color32(10, 20, 45, 255);
    public Color selectedText = Color.white;

    [Header("State")]
    public bool selectedOnStart = false;

    private Button _button;
    private QuizOptionChipGroup _group;
    private bool _isSelected;
    private bool _isHovered;

    void Awake()
    {
        _button = GetComponent<Button>();
        _group = GetComponentInParent<QuizOptionChipGroup>();

        _button.onClick.AddListener(HandleClick);
    }

    void Start()
    {
        ApplyVisual(selectedOnStart, false);
    }

    void HandleClick()
    {
        if (_group != null)
            _group.Select(this);
        else
            SetSelected(true);
    }

    public void SetSelected(bool value)
    {
        _isSelected = value;
        ApplyCurrentState();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        ApplyCurrentState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        ApplyCurrentState();
    }

    void ApplyCurrentState()
    {
        if (_isSelected)
            ApplyVisual(true, false);
        else if (_isHovered)
            ApplyVisual(false, true);
        else
            ApplyVisual(false, false);
    }

    void ApplyVisual(bool selected, bool hovered)
    {
        if (backgroundImage != null)
        {
            if (selected) backgroundImage.color = selectedBackground;
            else if (hovered) backgroundImage.color = hoverBackground;
            else backgroundImage.color = normalBackground;
        }

        if (labelText != null)
        {
            if (selected) labelText.color = selectedText;
            else if (hovered) labelText.color = hoverText;
            else labelText.color = normalText;
        }
    }
}