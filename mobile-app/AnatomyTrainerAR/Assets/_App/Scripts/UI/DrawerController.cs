using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DrawerController : MonoBehaviour
{
    [Header("Refs")]
    public RectTransform drawerPanel;
    public CanvasGroup overlay; // put this on the full-screen overlay object

    [Header("Anim")]
    [Range(0.05f, 1f)]
    public float duration = 0.2f;

    [Header("Behavior")]
    public bool closeOnOverlayClick = true;

    float closedX;
    float openX = 0f;
    Coroutine anim;

    // Use this for Android back logic
    public bool IsOpen => overlay != null && overlay.blocksRaycasts;

    IEnumerator Start()
    {
        // Optional: auto-wire overlay click to close (requires Button on the overlay object)
        if (closeOnOverlayClick && overlay != null)
        {
            var btn = overlay.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(Close);
                btn.onClick.AddListener(Close);
            }
        }

        // Wait 1 frame so CanvasScaler/layout sizes are correct (important on phone)
        yield return null;

        RecalcPositions();
        SetInstant(false); // start closed
    }

    void RecalcPositions()
    {
        if (drawerPanel == null) return;
        closedX = -drawerPanel.rect.width;
    }

    void OnRectTransformDimensionsChange()
    {
        // Recalc on rotation/resolution change
        if (drawerPanel == null) return;

        RecalcPositions();
        if (!IsOpen) SetInstant(false);
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open() => StartAnim(true);
    public void Close() => StartAnim(false);

    void StartAnim(bool open)
    {
        if (drawerPanel == null || overlay == null) return;

        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Animate(open));
    }

    public void SetInstant(bool open)
    {
        if (drawerPanel == null || overlay == null) return;

        overlay.alpha = open ? 1f : 0f;
        overlay.blocksRaycasts = open;
        overlay.interactable = open;

        var p = drawerPanel.anchoredPosition;
        p.x = open ? openX : closedX;
        drawerPanel.anchoredPosition = p;
    }

    IEnumerator Animate(bool open)
    {
        // While animating, keep overlay blocking touches behind
        overlay.blocksRaycasts = true;
        overlay.interactable = true;

        float t = 0f;
        float startX = drawerPanel.anchoredPosition.x;
        float endX = open ? openX : closedX;

        float startA = overlay.alpha;
        float endA = open ? 1f : 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);

            var p = drawerPanel.anchoredPosition;
            p.x = Mathf.Lerp(startX, endX, k);
            drawerPanel.anchoredPosition = p;

            overlay.alpha = Mathf.Lerp(startA, endA, k);
            yield return null;
        }

        overlay.alpha = endA;

        var p2 = drawerPanel.anchoredPosition;
        p2.x = endX;
        drawerPanel.anchoredPosition = p2;

        if (!open)
        {
            overlay.blocksRaycasts = false;
            overlay.interactable = false;
        }
    }
}