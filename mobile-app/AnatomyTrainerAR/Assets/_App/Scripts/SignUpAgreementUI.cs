using UnityEngine;
using UnityEngine.UI;

public class SignUpAgreementUI : MonoBehaviour
{
    public Toggle agreeToggle;
    public Button signUpButton;

    private void Start()
    {
        if (agreeToggle != null)
        {
            agreeToggle.onValueChanged.RemoveAllListeners();
            agreeToggle.onValueChanged.AddListener(_ => UpdateButtonState());
        }

        UpdateButtonState();
    }

    private void UpdateButtonState()
    {
        if (signUpButton != null && agreeToggle != null)
            signUpButton.interactable = agreeToggle.isOn;
    }
}