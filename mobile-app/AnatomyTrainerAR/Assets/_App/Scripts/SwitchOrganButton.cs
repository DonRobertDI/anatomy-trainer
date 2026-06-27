using UnityEngine;

public class SwitchOrganButton : MonoBehaviour
{
    [SerializeField] private TrackedImageOrganSpawner spawner;

    public void OnSwitchClicked()
    {
        if (spawner == null)
        {
            Debug.LogWarning("SwitchOrganButton: spawner is missing.");
            return;
        }

        spawner.ResetToMenuSelection();
    }
}