using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LabelLineConnector : MonoBehaviour
{
    public Transform organAnchor;
    public Transform labelPoint;

    private LineRenderer lr;

    private void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
    }

    private void LateUpdate()
    {
        if (organAnchor == null || labelPoint == null) return;

        lr.SetPosition(0, organAnchor.position);
        lr.SetPosition(1, labelPoint.position);
    }
}