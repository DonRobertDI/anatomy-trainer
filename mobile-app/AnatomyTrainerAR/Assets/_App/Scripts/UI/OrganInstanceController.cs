using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class OrganInstanceController : MonoBehaviour
{
    private Transform modelRoot;
    private OrganDataSO data;
    private ARTrackedImage trackedImage;
    private OrganGestureManipulator manipulator;

    private float minScale;
    private float maxScale;
    private float currentScale;
    private Vector3 baseLocalScale = Vector3.one;

    private bool isDissected;
    private readonly List<GameObject> labelObjects = new();

    public float MinScale => minScale;
    public float MaxScale => maxScale;
    public float CurrentScale => currentScale;
    public bool IsDissected => isDissected;
    public bool HasDissectedModel => data != null && data.DissectedPrefab != null;

    // labels only available when dissected and label objects exist
    public bool HasLabels => isDissected && labelObjects.Count > 0;

    public void Initialize(OrganDataSO organData, ARTrackedImage image, OrganGestureManipulator gestureManipulator)
    {
        data = organData;
        trackedImage = image;
        manipulator = gestureManipulator;

        if (data == null || data.OrganPrefab == null)
        {
            Debug.LogWarning("[OrganInstanceController] Missing data/prefab.");
            return;
        }

        minScale = Mathf.Max(0.01f, data.MinScaleMultiplier);
        maxScale = Mathf.Max(minScale, data.MaxScaleMultiplier);
        currentScale = Mathf.Clamp(data.DefaultScaleMultiplier, minScale, maxScale);

        isDissected = false;
        BuildModel(data.OrganPrefab, false);
    }

    public void SetTrackedImage(ARTrackedImage img)
    {
        trackedImage = img;
    }

    public void ResetPoseAndScale()
    {
        if (modelRoot == null || data == null) return;

        modelRoot.localPosition = data.LocalPosition;
        modelRoot.localRotation = Quaternion.Euler(data.LocalEulerAngles);

        currentScale = Mathf.Clamp(data.DefaultScaleMultiplier, minScale, maxScale);
        ApplyScale(currentScale);

        SetLabelsVisible(false);

        if (manipulator != null)
            manipulator.ResetDesiredScale();
    }

    public void SetScale(float s)
    {
        currentScale = Mathf.Clamp(s, minScale, maxScale);
        ApplyScale(currentScale);
    }

    public void AddScale(float delta)
    {
        SetScale(currentScale + delta);
    }

    public void ToggleDissected()
    {
        SetDissected(!isDissected);
    }

    public void SetDissected(bool dissected)
    {
        if (data == null) return;

        if (dissected && data.DissectedPrefab == null)
        {
            Debug.LogWarning("[OrganInstanceController] No dissected prefab assigned for " + data.DisplayName);
            return;
        }

        if (isDissected == dissected)
            return;

        isDissected = dissected;

        GameObject prefabToUse = isDissected ? data.DissectedPrefab : data.OrganPrefab;
        BuildModel(prefabToUse, true);
    }

    public void ToggleLabels()
    {
        if (!HasLabels)
            return;

        bool anyActive = false;
        for (int i = 0; i < labelObjects.Count; i++)
        {
            if (labelObjects[i] != null && labelObjects[i].activeSelf)
            {
                anyActive = true;
                break;
            }
        }

        SetLabelsVisible(!anyActive);
    }

    public void SetLabelsVisible(bool visible)
    {
        for (int i = 0; i < labelObjects.Count; i++)
        {
            if (labelObjects[i] != null)
                labelObjects[i].SetActive(visible);
        }
    }

    public bool AreLabelsVisible()
    {
        for (int i = 0; i < labelObjects.Count; i++)
        {
            if (labelObjects[i] != null && labelObjects[i].activeSelf)
                return true;
        }

        return false;
    }

    private void BuildModel(GameObject prefab, bool preservePose)
    {
        if (prefab == null)
            return;

        Vector3 savedPosition = data != null ? data.LocalPosition : Vector3.zero;
        Quaternion savedRotation = data != null ? Quaternion.Euler(data.LocalEulerAngles) : Quaternion.identity;
        float savedScale = currentScale;

        if (preservePose && modelRoot != null)
        {
            savedPosition = modelRoot.localPosition;
            savedRotation = modelRoot.localRotation;
        }

        if (modelRoot != null)
            Destroy(modelRoot.gameObject);

        labelObjects.Clear();

        var go = Instantiate(prefab, transform);
        go.name = (isDissected ? "Dissected_" : "Model_") + (data != null ? data.OrganId : "Organ");
        modelRoot = go.transform;

        modelRoot.localPosition = savedPosition;
        modelRoot.localRotation = savedRotation;
        modelRoot.localScale = Vector3.one;

        FitToTrackedImage();
        baseLocalScale = modelRoot.localScale;
        ApplyScale(savedScale);

        CollectLabels();
        SetLabelsVisible(false);

        if (manipulator != null)
            manipulator.SetTarget(modelRoot, this);
    }

    private void CollectLabels()
    {
        labelObjects.Clear();

        if (modelRoot == null)
            return;

        Transform[] all = modelRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t == modelRoot)
                continue;

            if (t.name.StartsWith("Label_"))
                labelObjects.Add(t.gameObject);
        }
    }

    private void ApplyScale(float multiplier)
    {
        if (modelRoot == null) return;

        Vector3 s = baseLocalScale * multiplier;

        if (data != null)
            s = Vector3.Scale(s, data.LocalScale);

        modelRoot.localScale = s;
    }

    private void FitToTrackedImage()
    {
        if (trackedImage == null || modelRoot == null) return;

        var renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        float currentWidth = b.size.x;
        if (currentWidth <= 0.0001f) return;

        float desiredWidth = Mathf.Max(0.02f, trackedImage.size.x * 0.8f);
        float factor = desiredWidth / currentWidth;

        modelRoot.localScale = Vector3.one * factor;
    }
}