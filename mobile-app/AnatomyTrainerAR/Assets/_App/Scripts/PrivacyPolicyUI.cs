using UnityEngine;

public class PrivacyPolicyUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject privacyPolicyPanel;

    public void OpenPrivacyPolicy()
    {
        if (privacyPolicyPanel != null)
            privacyPolicyPanel.SetActive(true);
    }

    public void ClosePrivacyPolicy()
    {
        if (privacyPolicyPanel != null)
            privacyPolicyPanel.SetActive(false);
    }
}