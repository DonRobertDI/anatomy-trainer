using UnityEngine;

public class ShowOrganMenuButton : MonoBehaviour
{
    public MarkerOrganUIController markerUI;

    public void ShowMenu()
    {
        if (markerUI != null)
            markerUI.Show();
    }
}