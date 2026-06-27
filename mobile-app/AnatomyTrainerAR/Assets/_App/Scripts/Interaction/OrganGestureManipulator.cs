using UnityEngine;
using UnityEngine.EventSystems;

public class OrganGestureManipulator : MonoBehaviour
{
    [Header("Rotation (1 finger)")]
    [SerializeField] private float degreesPerPixel = 0.25f;
    [SerializeField] private bool rotateX = true;
    [SerializeField] private bool rotateY = true;

    [Header("Pinch Scale (2 fingers)")]
    [SerializeField] private float pinchSensitivity = 0.01f;
    [SerializeField] private float scaleLerp = 18f;

    [Header("UI Blocking")]
    [SerializeField] private bool blockTouchesOverUI = false;

    private Transform targetRoot;
    private OrganInstanceController targetInstance;

    private float pitch;
    private float yaw;

    private float desiredScale;
    private float pinchStartDist;

    public void SetTarget(Transform target, OrganInstanceController instance)
    {
        targetRoot = target;
        targetInstance = instance;

        if (targetRoot != null)
        {
            Vector3 e = targetRoot.localEulerAngles;
            yaw = NormalizeAngle(e.y);
            pitch = NormalizeAngle(e.x);
        }
        else
        {
            yaw = 0f;
            pitch = 0f;
        }

        if (targetInstance != null)
            desiredScale = targetInstance.CurrentScale;

        pinchStartDist = 0f;
    }

    public void BindInstance(OrganInstanceController instance)
    {
        if (instance == null)
            return;

        if (targetInstance == instance)
            return;

        targetInstance = instance;
        desiredScale = targetInstance.CurrentScale;
        pinchStartDist = 0f;
    }

    public void ResetDesiredScale()
    {
        if (targetInstance != null)
            desiredScale = targetInstance.CurrentScale;
    }

    public void ClearTarget()
    {
        targetRoot = null;
        targetInstance = null;
        pinchStartDist = 0f;
    }

    private void Update()
    {
        if (targetRoot == null || targetInstance == null)
            return;

        float next = Mathf.Lerp(targetInstance.CurrentScale, desiredScale, Time.deltaTime * scaleLerp);
        targetInstance.SetScale(next);

        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);

            if (blockTouchesOverUI && IsTouchOverUI(t.fingerId))
                return;

            if (t.phase == TouchPhase.Moved)
            {
                Vector2 d = t.deltaPosition;

                if (rotateY) yaw += d.x * degreesPerPixel;
                if (rotateX) pitch -= d.y * degreesPerPixel;

                // No clamp = free rotation
                targetRoot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            pinchStartDist = 0f;
        }
        else if (Input.touchCount >= 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            if (blockTouchesOverUI && (IsTouchOverUI(t0.fingerId) || IsTouchOverUI(t1.fingerId)))
                return;

            float dist = Vector2.Distance(t0.position, t1.position);

            if (t0.phase == TouchPhase.Began ||
                t1.phase == TouchPhase.Began ||
                t0.phase == TouchPhase.Ended ||
                t1.phase == TouchPhase.Ended ||
                t0.phase == TouchPhase.Canceled ||
                t1.phase == TouchPhase.Canceled ||
                pinchStartDist <= 0f)
            {
                pinchStartDist = dist;
                return;
            }

            float delta = dist - pinchStartDist;
            pinchStartDist = dist;

            desiredScale += delta * pinchSensitivity;
            desiredScale = Mathf.Clamp(desiredScale, targetInstance.MinScale, targetInstance.MaxScale);
        }
        else
        {
            pinchStartDist = 0f;
        }
    }

    private bool IsTouchOverUI(int fingerId)
    {
        if (EventSystem.current == null) return false;
        return EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private float NormalizeAngle(float a)
    {
        while (a > 180f) a -= 360f;
        while (a < -180f) a += 360f;
        return a;
    }
}