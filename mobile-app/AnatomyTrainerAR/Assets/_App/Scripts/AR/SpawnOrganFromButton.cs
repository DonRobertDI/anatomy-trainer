using UnityEngine;

public class SpawnOrganFromButton : MonoBehaviour
{
    [SerializeField] private TrackedImageOrganSpawner spawner;
    [SerializeField] private string organName;

    public void SpawnOrgan()
    {
        if (spawner == null)
        {
            Debug.LogWarning("SpawnOrganFromButton: spawner is missing.");
            return;
        }

        if (string.IsNullOrWhiteSpace(organName))
        {
            Debug.LogWarning("SpawnOrganFromButton: organName is empty.");
            return;
        }

        spawner.SpawnOrganFromMenu(organName);
    }
}