using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class TrackedImageOrganSpawner : MonoBehaviour
{
    [Header("AR")]
    [SerializeField] private ARTrackedImageManager trackedImageManager;

    [Header("Data")]
    [SerializeField] private OrganDatabaseSO organDatabase;

    [Header("UI + Interaction")]
    [SerializeField] private OrganUIController ui;
    [SerializeField] private OrganGestureManipulator manipulator;

    [Header("Menu UI")]
    [SerializeField] private MarkerOrganUIController markerUI;

    // direct organ marker instances
    private readonly Dictionary<string, OrganInstanceController> directInstancesByName = new();
    private readonly Dictionary<TrackableId, string> directTrackableToName = new();

    // menu mode
    private ARTrackedImage currentMenuImage;
    private OrganInstanceController currentMenuInstance;
    private string selectedOrganId;

    private void Reset()
    {
        if (!trackedImageManager)
            trackedImageManager = FindFirstObjectByType<ARTrackedImageManager>();
    }

    private void OnEnable()
    {
        if (!trackedImageManager)
            trackedImageManager = FindFirstObjectByType<ARTrackedImageManager>();

        if (trackedImageManager == null)
        {
            Debug.LogError("TrackedImageOrganSpawner: ARTrackedImageManager is missing.");
            enabled = false;
            return;
        }

        trackedImageManager.trackablesChanged.AddListener(OnTrackablesChanged);
    }

    private void OnDisable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
    }

    private void Start()
    {
        markerUI?.Hide();
        ui?.SetTrackingVisible(false);
    }

    private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var img in args.added)
            HandleTrackedImage(img);

        foreach (var img in args.updated)
            HandleTrackedImage(img);

        foreach (var removed in args.removed)
            HandleRemovedTrackedImage(removed.Key);
    }

    private void HandleTrackedImage(ARTrackedImage img)
    {
        if (img == null || img.referenceImage.name == null)
            return;

        string markerName = img.referenceImage.name.Trim().ToLower();
        bool isTracking = img.trackingState == TrackingState.Tracking;

        Debug.Log($"Marker: {markerName}, tracking: {isTracking}");

        // =========================
        // MENU MARKER LOGIC
        // =========================
        if (markerName == "menu")
        {
            currentMenuImage = img;

            if (!isTracking)
            {
                markerUI?.Hide();

                if (currentMenuInstance != null)
                    currentMenuInstance.gameObject.SetActive(false);

                RefreshHUD();
                return;
            }

            // menu marker is tracked
            if (string.IsNullOrEmpty(selectedOrganId))
            {
                markerUI?.Show();

                if (currentMenuInstance == null)
                    RefreshHUD();
            }
            else
            {
                markerUI?.Hide();

                if (currentMenuInstance != null)
                {
                    currentMenuInstance.SetTrackedImage(img);
                    currentMenuInstance.gameObject.SetActive(true);

                    var data = organDatabase != null ? organDatabase.FindById(selectedOrganId) : null;
                    if (data != null)
                    {
                        ui?.Bind(currentMenuInstance, data);
                        ui?.SetTrackingVisible(true);
                    }
                    else
                    {
                        RefreshHUD();
                    }
                }
                else
                {
                    RefreshHUD();
                }
            }

            return;
        }

        // =========================
        // DIRECT ORGAN MARKER LOGIC
        // =========================
        var organData = organDatabase != null ? organDatabase.FindById(markerName) : null;

        // if marker is not menu and not a valid organ id, ignore
        if (organData == null || organData.OrganPrefab == null)
            return;

        directTrackableToName[img.trackableId] = markerName;

        if (!directInstancesByName.TryGetValue(markerName, out var inst) || inst == null)
        {
            GameObject holder = new GameObject("Spawn_" + markerName);
            holder.transform.SetParent(img.transform, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;

            inst = holder.AddComponent<OrganInstanceController>();
            inst.Initialize(organData, img, manipulator);

            directInstancesByName[markerName] = inst;
        }
        else
        {
            inst.SetTrackedImage(img);
        }

        inst.gameObject.SetActive(isTracking);

        if (isTracking)
        {
            markerUI?.Hide();

            ui?.Bind(inst, organData);
            ui?.SetTrackingVisible(true);
        }
        else
        {
            inst.gameObject.SetActive(false);
            RefreshHUD();
        }
    }

    private void HandleRemovedTrackedImage(TrackableId removedId)
    {
        // menu marker removed
        if (currentMenuImage != null && currentMenuImage.trackableId == removedId)
        {
            currentMenuImage = null;
            markerUI?.Hide();

            if (currentMenuInstance != null)
                currentMenuInstance.gameObject.SetActive(false);

            RefreshHUD();
            return;
        }

        // direct organ marker removed
        if (directTrackableToName.TryGetValue(removedId, out var organName))
        {
            directTrackableToName.Remove(removedId);

            if (directInstancesByName.TryGetValue(organName, out var inst) && inst != null)
                inst.gameObject.SetActive(false);

            RefreshHUD();
        }
    }

    private void RefreshHUD()
    {
        if (ui == null)
            return;

        // 1) Prefer menu-selected organ if menu marker is currently tracked
        if (currentMenuImage != null &&
            currentMenuImage.trackingState == TrackingState.Tracking &&
            currentMenuInstance != null &&
            !string.IsNullOrEmpty(selectedOrganId) &&
            currentMenuInstance.gameObject.activeSelf)
        {
            var menuData = organDatabase != null ? organDatabase.FindById(selectedOrganId) : null;
            if (menuData != null)
            {
                ui.Bind(currentMenuInstance, menuData);
                ui.SetTrackingVisible(true);
                return;
            }
        }

        // 2) Otherwise show any currently tracked direct organ
        if (trackedImageManager != null)
        {
            foreach (var tracked in trackedImageManager.trackables)
            {
                if (tracked == null || tracked.referenceImage.name == null)
                    continue;

                if (tracked.trackingState != TrackingState.Tracking)
                    continue;

                string markerName = tracked.referenceImage.name.Trim().ToLower();
                if (markerName == "menu")
                    continue;

                var organData = organDatabase != null ? organDatabase.FindById(markerName) : null;
                if (organData == null)
                    continue;

                if (directInstancesByName.TryGetValue(markerName, out var inst) &&
                    inst != null &&
                    inst.gameObject.activeSelf)
                {
                    ui.Bind(inst, organData);
                    ui.SetTrackingVisible(true);
                    return;
                }
            }
        }

        // 3) Nothing valid tracked
        ui.SetTrackingVisible(false);
    }

    public void SpawnOrganFromMenu(string organId)
    {
        if (string.IsNullOrWhiteSpace(organId))
        {
            Debug.LogWarning("SpawnOrganFromMenu: organId is empty.");
            return;
        }

        if (organDatabase == null)
        {
            Debug.LogError("SpawnOrganFromMenu: organDatabase is missing.");
            return;
        }

        var data = organDatabase.FindById(organId);
        if (data == null || data.OrganPrefab == null)
        {
            Debug.LogWarning("SpawnOrganFromMenu: No organ found for id: " + organId);
            return;
        }

        if (currentMenuImage == null || currentMenuImage.trackingState != TrackingState.Tracking)
        {
            Debug.LogWarning("SpawnOrganFromMenu: Menu marker is not currently tracked.");
            return;
        }

        if (currentMenuInstance != null)
            Destroy(currentMenuInstance.gameObject);

        GameObject holder = new GameObject("Spawn_" + organId);
        holder.transform.SetParent(currentMenuImage.transform, false);
        holder.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        holder.transform.localRotation = Quaternion.identity;

        var inst = holder.AddComponent<OrganInstanceController>();
        inst.Initialize(data, currentMenuImage, manipulator);

        currentMenuInstance = inst;
        selectedOrganId = organId;

        markerUI?.Hide();
        ui?.Bind(inst, data);
        ui?.SetTrackingVisible(true);

        Debug.Log("Spawned organ from menu: " + organId);
    }

    public void ResetToMenuSelection()
    {
        if (currentMenuImage == null || currentMenuImage.trackingState != TrackingState.Tracking)
        {
            markerUI?.Hide();
            ui?.SetTrackingVisible(false);
            return;
        }

        if (currentMenuInstance != null)
            Destroy(currentMenuInstance.gameObject);

        currentMenuInstance = null;
        selectedOrganId = null;

        ui?.SetTrackingVisible(false);
        markerUI?.Show();

        Debug.Log("Returned to organ selection menu.");
    }
}