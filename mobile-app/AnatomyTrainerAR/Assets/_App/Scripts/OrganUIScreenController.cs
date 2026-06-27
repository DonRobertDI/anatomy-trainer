using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class OrganUIScreenController : MonoBehaviour
{
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject organUIRoot;

    private void OnEnable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.AddListener(OnTrackedImagesChanged);
    }

    private void OnDisable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.RemoveListener(OnTrackedImagesChanged);
    }

    private void Start()
    {
        if (organUIRoot != null)
            organUIRoot.SetActive(false);
    }

    public void OnTrackedImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        bool hasTrackedOrgan = false;

        foreach (var trackedImage in args.added)
        {
            if (trackedImage != null && trackedImage.trackingState == TrackingState.Tracking)
            {
                hasTrackedOrgan = true;
                break;
            }
        }

        if (!hasTrackedOrgan)
        {
            foreach (var trackedImage in args.updated)
            {
                if (trackedImage != null && trackedImage.trackingState == TrackingState.Tracking)
                {
                    hasTrackedOrgan = true;
                    break;
                }
            }
        }

        if (!hasTrackedOrgan && trackedImageManager != null)
        {
            foreach (var trackedImage in trackedImageManager.trackables)
            {
                if (trackedImage != null && trackedImage.trackingState == TrackingState.Tracking)
                {
                    hasTrackedOrgan = true;
                    break;
                }
            }
        }

        if (organUIRoot != null)
            organUIRoot.SetActive(hasTrackedOrgan);
    }
}