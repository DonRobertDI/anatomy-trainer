using TMPro;
using UnityEngine;

public class PasswordToggleUI : MonoBehaviour
{
    public TMP_InputField targetInput;
    public TMP_Text buttonLabel;

    private bool isHidden = true;

    public void TogglePassword()
    {
        isHidden = !isHidden;

        targetInput.contentType = isHidden
            ? TMP_InputField.ContentType.Password
            : TMP_InputField.ContentType.Standard;

        targetInput.ForceLabelUpdate();

        if (buttonLabel != null)
            buttonLabel.text = isHidden ? "Show" : "Hide";
    }
}