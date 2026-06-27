using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeyboardAvoider : MonoBehaviour
{
    [Header("Assign")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform body;          // SafeArea/Body
    [SerializeField] private ScrollRect chatScroll;       // optional
    [SerializeField] private TMP_InputField chatInputField;
    [SerializeField] private TMP_InputField drawerSearchInput; // optional

    [Header("Tweak")]
    [SerializeField] private float extraPadding = 12f;
    [SerializeField] private float smooth = 18f;

    private float originalBottom;
    private float targetBottom;

    private void Awake()
    {
        if (body != null)
            originalBottom = body.offsetMin.y;
    }

    private void OnEnable()
    {
        if (body != null)
            originalBottom = body.offsetMin.y;
    }

    private void Update()
    {
        if (body == null || canvas == null)
            return;

        bool chatFocused = chatInputField != null && chatInputField.isFocused;
        bool drawerFocused = drawerSearchInput != null && drawerSearchInput.isFocused;
        bool wantsKeyboardAvoid = chatFocused || drawerFocused;

        float keyboardHeight = wantsKeyboardAvoid ? GetKeyboardHeightInCanvasUnits() : 0f;

        targetBottom = originalBottom + keyboardHeight;

        Vector2 offMin = body.offsetMin;
        offMin.y = Mathf.Lerp(offMin.y, targetBottom, Time.unscaledDeltaTime * smooth);
        body.offsetMin = offMin;

        if (keyboardHeight > 0f && chatScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            chatScroll.verticalNormalizedPosition = 0f;
        }
    }

    private float GetKeyboardHeightInCanvasUnits()
    {
        float keyboardPixels = 0f;

#if UNITY_ANDROID || UNITY_IOS
        if (TouchScreenKeyboard.visible)
        {
            Rect area = TouchScreenKeyboard.area;

            if (area.height > 0f)
            {
                keyboardPixels = area.height;
            }
            else
            {
                // fallback for devices where area reports late/zero
                keyboardPixels = Screen.height * 0.36f;
            }
        }
#endif

        if (keyboardPixels <= 0f)
            return 0f;

        float scaleFactor = canvas.scaleFactor;
        if (scaleFactor <= 0f) scaleFactor = 1f;

        return (keyboardPixels / scaleFactor) + extraPadding;
    }
}